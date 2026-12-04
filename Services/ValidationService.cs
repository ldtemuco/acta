using System.Text.RegularExpressions;
using System.Globalization;
using ACTA.Models;
namespace ACTA.Services;

public static partial class ValidationService
{

    public static string NormalizeRun(string? run)
    {
        if (string.IsNullOrWhiteSpace(run))
        {
            return string.Empty;
        }

        return run
            .Replace(".", "")
            .Replace("-", "")
            .Replace(" ", "")
            .Trim()
            .ToUpperInvariant()
            .TrimStart('0');
    }

    public static string FormatRun(string? run)
    {
        string normalizedRun = NormalizeRun(run);

        if (normalizedRun.Length < 2)
        {
            return normalizedRun;
        }

        string number = normalizedRun[..^1];
        char verificationDigit = normalizedRun[^1];

        List<char> formattedNumber = [];
        int digitCount = 0;

        for (int index = number.Length - 1; index >= 0; index--)
        {
            if (digitCount > 0 && digitCount % 3 == 0)
            {
                formattedNumber.Add('.');
            }

            formattedNumber.Add(number[index]);
            digitCount++;
        }

        formattedNumber.Reverse();

        return $"{new string([.. formattedNumber])}-{verificationDigit}";
    }


    public static bool IsValidRun(string? run)
    {
        string cleanRun = NormalizeRun(run);

        if (cleanRun.Length < 2 || cleanRun.Length > 9)
        {
            return false;
        }

        string numberPart = cleanRun[..^1];
        char verifier = cleanRun[^1];

        if (!int.TryParse(numberPart, NumberStyles.None,
            CultureInfo.InvariantCulture, out int number))
        {
            return false;
        }

        if (number <= 0)
        {
            return false;
        }

        int sum = 0;
        int multiplier = 2;

        while (number > 0)
        {
            sum += number % 10 * multiplier;
            number /= 10;

            multiplier++;

            if (multiplier > 7)
            {
                multiplier = 2;
            }
        }

        int result = 11 - sum % 11;

        char expectedVerifier = result switch
        {
            11 => '0',
            10 => 'K',
            _ => result.ToString()[0]
        };

        return verifier == expectedVerifier;
    }

    public static bool IsDuplicateRun(string run, IEnumerable<Participant> participants, Participant? excludedParticipant = null)
    {
        string normalizedRun = NormalizeRun(run);

        if (string.IsNullOrEmpty(normalizedRun))
        {
            return false;
        }

        foreach (Participant participant in participants)
        {
            if (ReferenceEquals(participant, excludedParticipant))
            {
                continue;
            }

            if (NormalizeRun(participant.Run) == normalizedRun)
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsValidPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return false;

        return Regex.IsMatch(phone, @"^\d{8}$");
    }

    public static bool TryParseTime(string? value, out TimeOnly time)
    {
        return TimeOnly.TryParseExact(
            value?.Trim(),
            "HH:mm",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out time
        );
    }

    public static bool IsValidTimeRange(TimeOnly startTime, TimeOnly endTime)
    {
        return endTime > startTime;
    }
}