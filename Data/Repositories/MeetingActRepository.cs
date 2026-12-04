using Microsoft.Data.Sqlite;
using System.Globalization;
using ACTA.Models;
using ACTA.Services;

namespace ACTA.Data.Repositories;

public sealed class MeetingActRepository
{
    private readonly Database _database;

    public MeetingActRepository(Database database)
    {
        _database = database;
    }

    // INSERTAR ACTA

    public async Task<long> InsertAsync(MeetingAct meetingAct)
    {
        ArgumentNullException.ThrowIfNull(meetingAct);

        ValidateMeetingAct(meetingAct);

        await using SqliteConnection connection =
            _database.CreateConnection();

        await connection.OpenAsync();

        using SqliteTransaction transaction =
            connection.BeginTransaction();

        string originalCode = meetingAct.Code;

        try
        {
            List<string> codes = await GetCodesAsync(
                connection,
                transaction
            );

            meetingAct.Code =
                ActCodeGenerator.GenerateUnique(codes);

            long meetingActId = await InsertMeetingActAsync(
                connection,
                transaction,
                meetingAct
            );

            await InsertParticipantsAsync(
                connection,
                transaction,
                meetingActId,
                meetingAct.Participants
            );

            transaction.Commit();

            meetingAct.CreatedAt = DateTime.UtcNow;
            meetingAct.UpdatedAt = meetingAct.CreatedAt;

            return meetingActId;
        }
        catch
        {
            transaction.Rollback();
            meetingAct.Code = originalCode;

            throw;
        }
    }

    private static async Task<long> InsertMeetingActAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        MeetingAct meetingAct)
    {
        const string sql = """
            INSERT INTO meeting_acts (
                code,
                city,
                meeting_date,
                start_time,
                end_time,
                motives,
                agreements,
                commitments,
                observations
            )
            VALUES (
                $code,
                $city,
                $meetingDate,
                $startTime,
                $endTime,
                $motives,
                $agreements,
                $commitments,
                $observations
            );

            SELECT last_insert_rowid();
            """;

        await using SqliteCommand command =
            connection.CreateCommand();

        command.Transaction = transaction;
        command.CommandText = sql;

        command.Parameters.AddWithValue(
            "$code", meetingAct.Code
        );

        AddMeetingActParameters(command, meetingAct);

        object? result = await command.ExecuteScalarAsync();

        if (result is null)
        {
            throw new InvalidOperationException(
                "No fue posible obtener el ID del acta."
            );
        }

        return Convert.ToInt64(result);
    }

    // INSERTAR PARTICIPANTES

    private static async Task InsertParticipantsAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        long meetingActId,
        IReadOnlyList<Participant> participants)
    {
        const string sql = """
            INSERT INTO act_participants (
                meeting_act_id,
                full_name,
                role,
                run,
                phone,
                sort_order
            )
            VALUES (
                $meetingActId,
                $fullName,
                $role,
                $run,
                $phone,
                $sortOrder
            );
            """;

        for (int index = 0; index < participants.Count; index++)
        {
            Participant participant = participants[index];

            await using SqliteCommand command =
                connection.CreateCommand();

            command.Transaction = transaction;
            command.CommandText = sql;

            command.Parameters.AddWithValue(
                "$meetingActId", meetingActId
            );

            command.Parameters.AddWithValue(
                "$fullName", participant.Name
            );

            command.Parameters.AddWithValue(
                "$role", participant.Role
            );

            command.Parameters.AddWithValue(
                "$run",
                ValidationService.NormalizeRun(participant.Run)
            );

            command.Parameters.AddWithValue(
                "$phone", participant.Phone
            );

            command.Parameters.AddWithValue(
                "$sortOrder", index
            );

            await command.ExecuteNonQueryAsync();
        }
    }

    // RECUPERAR ACTA

    public async Task<MeetingAct?> GetByIdAsync(long id)
    {
        await using SqliteConnection connection =
            _database.CreateConnection();

        await connection.OpenAsync();

        MeetingAct? meetingAct =
            await GetMeetingActAsync(connection, id);

        if (meetingAct is null)
        {
            return null;
        }

        meetingAct.Participants =
            await GetParticipantsAsync(connection, id);

        return meetingAct;
    }

    private static async Task<MeetingAct?> GetMeetingActAsync(
        SqliteConnection connection,
        long id)
    {
        const string sql = """
            SELECT
                code,
                meeting_date,
                start_time,
                end_time,
                motives,
                agreements,
                commitments,
                observations,
                created_at,
                updated_at
            FROM meeting_acts
            WHERE id = $id;
            """;

        await using SqliteCommand command =
            connection.CreateCommand();

        command.CommandText = sql;
        command.Parameters.AddWithValue("$id", id);

        await using SqliteDataReader reader =
            await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new MeetingAct
        {
            Code = GetString(reader, "code"),

            Header = new Header
            {
                Date = ReadDate(reader, "meeting_date"),

                StartTime = ReadTime(reader, "start_time"),

                EndTime = ReadTime(reader, "end_time")
            },

            Motives = GetString(reader, "motives"),

            Agreements = GetString(reader, "agreements"),

            Commitments = GetString(reader, "commitments"),

            Observations = GetString(reader, "observations"),

            CreatedAt = ReadDateTime(reader, "created_at"),

            UpdatedAt = ReadDateTime(reader, "updated_at")
        };
    }

    // RECUPERAR PARTICIPANTES

    private static async Task<List<Participant>>
        GetParticipantsAsync(
            SqliteConnection connection,
            long meetingActId)
    {
        const string sql = """
            SELECT
                full_name,
                role,
                run,
                phone
            FROM act_participants
            WHERE meeting_act_id = $meetingActId
            ORDER BY sort_order ASC;
            """;

        await using SqliteCommand command =
            connection.CreateCommand();

        command.CommandText = sql;

        command.Parameters.AddWithValue(
            "$meetingActId", meetingActId
        );

        await using SqliteDataReader reader =
            await command.ExecuteReaderAsync();

        List<Participant> participants = [];

        while (await reader.ReadAsync())
        {
            participants.Add(new Participant
            {
                Name = GetString(reader, "full_name"),

                Role = GetString(reader, "role"),

                Run = ValidationService.FormatRun(GetString(reader, "run")),

                Phone = GetString(reader, "phone")
            });
        }

        return participants;
    }

    // ACTUALIZAR ACTA

    public async Task<bool> UpdateAsync(long id, MeetingAct meetingAct)
    {
        ArgumentNullException.ThrowIfNull(meetingAct);

        ValidateMeetingAct(meetingAct);

        await using SqliteConnection connection =
            _database.CreateConnection();

        await connection.OpenAsync();

        using SqliteTransaction transaction =
            connection.BeginTransaction();

        try
        {
            bool updated = await UpdateMeetingActAsync(
                connection,
                transaction,
                id,
                meetingAct
            );

            if (!updated)
            {
                transaction.Rollback();

                return false;
            }

            await DeleteParticipantsAsync(
                connection,
                transaction,
                id
            );

            await InsertParticipantsAsync(
                connection,
                transaction,
                id,
                meetingAct.Participants
            );

            transaction.Commit();

            meetingAct.UpdatedAt = DateTime.UtcNow;

            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static async Task<bool> UpdateMeetingActAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        long id,
        MeetingAct meetingAct)
    {
        const string sql = """
            UPDATE meeting_acts
            SET
                city = $city,
                meeting_date = $meetingDate,
                start_time = $startTime,
                end_time = $endTime,
                motives = $motives,
                agreements = $agreements,
                commitments = $commitments,
                observations = $observations,
                updated_at = strftime(
                    '%Y-%m-%dT%H:%M:%fZ', 'now'
                )
            WHERE id = $id AND code = $code;
            """;

        await using SqliteCommand command =
            connection.CreateCommand();

        command.Transaction = transaction;
        command.CommandText = sql;

        command.Parameters.AddWithValue("$id", id);

        command.Parameters.AddWithValue(
            "$code", meetingAct.Code
        );

        AddMeetingActParameters(command, meetingAct);

        return await command.ExecuteNonQueryAsync() > 0;
    }

    // ELIMINAR PARTICIPANTES

    private static async Task DeleteParticipantsAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        long meetingActId)
    {
        const string sql = """
            DELETE FROM act_participants
            WHERE meeting_act_id = $meetingActId;
            """;

        await using SqliteCommand command =
            connection.CreateCommand();

        command.Transaction = transaction;
        command.CommandText = sql;

        command.Parameters.AddWithValue(
            "$meetingActId", meetingActId
        );

        await command.ExecuteNonQueryAsync();
    }

    // ELIMINAR ACTA

    public async Task<bool> DeleteAsync(long id)
    {
        await using SqliteConnection connection =
            _database.CreateConnection();

        await connection.OpenAsync();

        const string sql = """
            DELETE FROM meeting_acts
            WHERE id = $id;
            """;

        await using SqliteCommand command =
            connection.CreateCommand();

        command.CommandText = sql;
        command.Parameters.AddWithValue("$id", id);

        return await command.ExecuteNonQueryAsync() > 0;
    }

    // RECUPERAR HISTORIAL

    public async Task<List<MeetingActSummary>> GetAllAsync()
    {
        await using SqliteConnection connection =
            _database.CreateConnection();

        await connection.OpenAsync();

        const string sql = """
            SELECT
                m.id,
                m.code,
                m.meeting_date,
                m.start_time,
                m.end_time,
                m.motives,
                COUNT(p.id) AS participant_count
            FROM meeting_acts AS m
            LEFT JOIN act_participants AS p
                ON p.meeting_act_id = m.id
            GROUP BY m.id
            ORDER BY
                m.meeting_date DESC,
                m.start_time DESC,
                m.id DESC;
            """;

        await using SqliteCommand command =
            connection.CreateCommand();

        command.CommandText = sql;

        await using SqliteDataReader reader =
            await command.ExecuteReaderAsync();

        List<MeetingActSummary> meetingActs = [];

        while (await reader.ReadAsync())
        {
            meetingActs.Add(new MeetingActSummary
            {
                Id = reader.GetInt64(
                    reader.GetOrdinal("id")
                ),

                Code = GetString(reader, "code"),

                Date = ReadDate(reader, "meeting_date"),

                StartTime = ReadTime(reader, "start_time"),

                EndTime = ReadTime(reader, "end_time"),

                Motives = GetString(reader, "motives"),

                ParticipantCount = reader.GetInt32(
                    reader.GetOrdinal("participant_count")
                )
            });
        }

        return meetingActs;
    }

    // RECUPERAR CÓDIGOS

    public async Task<List<string>> GetCodesAsync()
    {
        await using SqliteConnection connection =
            _database.CreateConnection();

        await connection.OpenAsync();

        return await GetCodesAsync(connection);
    }

    private static async Task<List<string>> GetCodesAsync(
        SqliteConnection connection,
        SqliteTransaction? transaction = null)
    {
        const string sql = """
            SELECT code
            FROM meeting_acts;
            """;

        await using SqliteCommand command =
            connection.CreateCommand();

        command.Transaction = transaction;
        command.CommandText = sql;

        await using SqliteDataReader reader =
            await command.ExecuteReaderAsync();

        List<string> codes = [];

        while (await reader.ReadAsync())
        {
            codes.Add(reader.GetString(0));
        }

        return codes;
    }

    // PARÁMETROS COMUNES

    private static void AddMeetingActParameters(
        SqliteCommand command,
        MeetingAct meetingAct)
    {
        command.Parameters.AddWithValue(
            "$city", meetingAct.Header.City
        );

        command.Parameters.AddWithValue(
            "$meetingDate",
            meetingAct.Header.Date.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture
            )
        );

        command.Parameters.AddWithValue(
            "$startTime",
            meetingAct.Header.StartTime.ToString(
                "HH:mm",
                CultureInfo.InvariantCulture
            )
        );

        command.Parameters.AddWithValue(
            "$endTime",
            meetingAct.Header.EndTime.ToString(
                "HH:mm",
                CultureInfo.InvariantCulture
            )
        );

        command.Parameters.AddWithValue(
            "$motives", meetingAct.Motives
        );

        command.Parameters.AddWithValue(
            "$agreements", meetingAct.Agreements
        );

        command.Parameters.AddWithValue(
            "$commitments", meetingAct.Commitments
        );

        command.Parameters.AddWithValue(
            "$observations", meetingAct.Observations
        );
    }

    // LECTURA DE DATOS

    private static string GetString(
        SqliteDataReader reader,
        string column)
    {
        return reader.GetString(reader.GetOrdinal(column));
    }

    private static DateOnly ReadDate(
        SqliteDataReader reader,
        string column)
    {
        return DateOnly.ParseExact(
            GetString(reader, column),
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture
        );
    }

    private static TimeOnly ReadTime(
        SqliteDataReader reader,
        string column)
    {
        return TimeOnly.ParseExact(
            GetString(reader, column),
            "HH:mm",
            CultureInfo.InvariantCulture
        );
    }

    private static DateTime ReadDateTime(
        SqliteDataReader reader,
        string column)
    {
        return DateTime.Parse(
            GetString(reader, column),
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind
        );
    }

    // VALIDACIONES

    private static void ValidateMeetingAct(
        MeetingAct meetingAct)
    {
        TimeOnly startTime = new(
            meetingAct.Header.StartTime.Hour,
            meetingAct.Header.StartTime.Minute
        );

        TimeOnly endTime = new(
            meetingAct.Header.EndTime.Hour,
            meetingAct.Header.EndTime.Minute
        );

        if (!ValidationService.IsValidTimeRange(
            startTime,
            endTime))
        {
            throw new ArgumentException(
                "La hora de término debe ser posterior " +
                "a la hora de inicio."
            );
        }

        ValidateTextLength(meetingAct.Motives, "Motivos");

        ValidateTextLength(meetingAct.Agreements, "Acuerdos");

        ValidateTextLength(meetingAct.Commitments, "Compromisos");

        ValidateTextLength(meetingAct.Observations, "Observaciones");

        HashSet<string> runs = [];

        foreach (Participant participant in meetingAct.Participants)
        {
            if (!ValidationService.IsValidRun(participant.Run))
            {
                throw new ArgumentException(
                    $"RUN inválido: {participant.Run}."
                );
            }

            string run =
                ValidationService.NormalizeRun(participant.Run);

            if (!runs.Add(run))
            {
                throw new ArgumentException(
                    $"RUN duplicado: {participant.Run}."
                );
            }
        }
    }

    private static void ValidateTextLength(
        string value,
        string fieldName)
    {
        const int maximumLength = 750;

        if (value.Length > maximumLength)
        {
            throw new ArgumentException(
                $"El campo {fieldName} supera los " +
                $"{maximumLength} caracteres permitidos."
            );
        }
    }
}