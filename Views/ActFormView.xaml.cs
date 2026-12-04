using ACTA.Data;
using ACTA.Data.Repositories;
using ACTA.Models;
using ACTA.Services;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ACTA.Views;

public partial class ActFormView : UserControl
{
    private const int MaxTextLength = 750;

    private static readonly Brush ValidBrush =
        new SolidColorBrush(Color.FromRgb(46, 125, 50));

    private static readonly Brush InvalidBrush =
        new SolidColorBrush(Color.FromRgb(198, 40, 40));

    private MeetingActRepository? _repository;

    public ObservableCollection<Participant> Participants { get; } = [];

    private FormMode _mode = FormMode.New;

    private long? _currentMeetingActId;

    private string _currentActCode = string.Empty;

    private enum FormMode
    {
        New,
        ReadOnly,
        Edit
    }



    public ActFormView()
    {
        InitializeComponent();

        MeetingDatePicker.SelectedDate = DateTime.Today;

        DataObject.AddPastingHandler(MotivesTextBox, ActTextBox_Pasting);

        DataObject.AddPastingHandler(AgreementsTextBox, ActTextBox_Pasting);

        DataObject.AddPastingHandler(CommitmentsTextBox, ActTextBox_Pasting);

        DataObject.AddPastingHandler(StartHourTextBox, TimeTextBox_Pasting);

        DataObject.AddPastingHandler(StartMinuteTextBox, TimeTextBox_Pasting);

        DataObject.AddPastingHandler(EndHourTextBox, TimeTextBox_Pasting);

        DataObject.AddPastingHandler(EndMinuteTextBox, TimeTextBox_Pasting);

        DataObject.AddPastingHandler(ObservationsTextBox, ActTextBox_Pasting);
    }
    

    public void Configure(Database database)
    {
        _repository = new MeetingActRepository(database);
    }

    public void NewAct()
    {
        _currentMeetingActId = null;
        _currentActCode = string.Empty;

        MeetingDatePicker.SelectedDate = DateTime.Today;

        ClearMeetingTimes();

        Participants.Clear();

        MotivesTextBox.Clear();
        AgreementsTextBox.Clear();
        CommitmentsTextBox.Clear();
        ObservationsTextBox.Clear();

        UpdateParticipantControls();

        SetFormMode(FormMode.New);
    }


    private void SetFormMode(FormMode mode)
    {
        _mode = mode;

        bool isNew = mode == FormMode.New;
        bool isReadOnly = mode == FormMode.ReadOnly;
        bool isEditing = mode == FormMode.Edit;

        SetFormEnabled(!isReadOnly);

        EditActButton.Visibility = isReadOnly
            ? Visibility.Visible
            : Visibility.Collapsed;

        ReuseButton.Visibility = isReadOnly
            ? Visibility.Visible
            : Visibility.Collapsed;

        CancelEditButton.Visibility = isEditing
            ? Visibility.Visible
            : Visibility.Collapsed;

        GenerateButton.Visibility = isReadOnly
            ? Visibility.Collapsed
            : Visibility.Visible;

        GenerateButton.Content = isEditing
            ? "Guardar cambios"
            : "Generar acta";

        GenerateButton.Width = isEditing ? 150 : 120;

        PreviewButton.Visibility = Visibility.Visible;

        if (isNew)
        {
            FormTitleTextBlock.Text = "Nueva Acta";
        }
        else if (isReadOnly)
        {
            FormTitleTextBlock.Text =
                $"Acta #{_currentActCode}";
        }
        else if (isEditing)
        {
            FormTitleTextBlock.Text =
                $"Editando acta #{_currentActCode}";
        }
    }

    private MeetingAct CreateMeetingAct()
    {
        if (!TryGetHeader(out Header header))
        {
            throw new InvalidOperationException(
                "La fecha u horario del acta no es válido."
            );
        }

        return new MeetingAct
        {
            Code = _currentActCode,

            Header = header,

            Participants =
            [
                .. Participants.Select(
                participant => new Participant
                {
                    Name = participant.Name,
                    Role = participant.Role,
                    Run = participant.Run,
                    Phone = participant.Phone
                }
            )
            ],

            Motives = MotivesTextBox.Text.Trim(),

            Agreements = AgreementsTextBox.Text.Trim(),

            Commitments = CommitmentsTextBox.Text.Trim(),

            Observations = ObservationsTextBox.Text.Trim()
        };
    }

    private async void GenerateButton_Click(object sender, RoutedEventArgs e)
    {
        if (_mode == FormMode.ReadOnly)
        {
            return;
        }

        if (!ValidateForm())
        {
            return;
        }

        if (_repository is null)
        {
            MessageBox.Show(
                "La base de datos no está disponible.",
                "ACTA",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );

            return;
        }

        GenerateButton.IsEnabled = false;

        try
        {
            MeetingAct meetingAct = CreateMeetingAct();

            long id;

            if (_mode == FormMode.Edit)
            {
                id = await UpdateMeetingActAsync(meetingAct);
            }
            else
            {
                id = await InsertMeetingActAsync(meetingAct);
            }

            await LoadMeetingActAsync(id);
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"No fue posible guardar el acta.\n\n{exception.Message}",
                "ACTA",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
        finally
        {
            GenerateButton.IsEnabled = true;
        }
    }

    private async Task<long> InsertMeetingActAsync(MeetingAct meetingAct)
    {
        if (_repository is null)
        {
            throw new InvalidOperationException("La base de datos no está disponible.");
        }

        long id = await _repository.InsertAsync(meetingAct);

        _currentMeetingActId = id;
        _currentActCode = meetingAct.Code;

        SetFormMode(FormMode.ReadOnly);

        MessageBox.Show(
            $"Acta #{meetingAct.Code} generada correctamente.",
            "ACTA",
            MessageBoxButton.OK,
            MessageBoxImage.Information
        );

        return id;
    }

    private async Task<long> UpdateMeetingActAsync( MeetingAct meetingAct)
    {
        if (_repository is null)
        {
            throw new InvalidOperationException(
                "La base de datos no está disponible."
            );
        }

        if (_currentMeetingActId is not long id)
        {
            throw new InvalidOperationException(
                "No se ha seleccionado un acta."
            );
        }

        bool updated =
            await _repository.UpdateAsync(id, meetingAct);

        if (!updated)
        {
            throw new InvalidOperationException(
                "No fue posible actualizar el acta seleccionada."
            );
        }

        SetFormMode(FormMode.ReadOnly);

        MessageBox.Show(
            $"Acta #{meetingAct.Code} actualizada correctamente.",
            "ACTA",
            MessageBoxButton.OK,
            MessageBoxImage.Information
        );

        return id;
    }


    private void SetFormEnabled(bool enabled)
    {

        StartHourTextBox.IsEnabled = enabled;
        StartMinuteTextBox.IsEnabled = enabled;

        EndHourTextBox.IsEnabled = enabled;
        EndMinuteTextBox.IsEnabled = enabled;

        MeetingDatePicker.IsEnabled = enabled;

        StartHourTextBox.IsEnabled = enabled;
        StartMinuteTextBox.IsEnabled = enabled;
        EndHourTextBox.IsEnabled = enabled;
        EndMinuteTextBox.IsEnabled = enabled;

        AddParticipantButton.IsEnabled = enabled;

        ParticipantsItemsControl.IsEnabled = enabled;

        MotivesTextBox.IsReadOnly = !enabled;
        AgreementsTextBox.IsReadOnly = !enabled;
        CommitmentsTextBox.IsReadOnly = !enabled;
        ObservationsTextBox.IsReadOnly = !enabled;
    }

    public async Task LoadMeetingActAsync(long id)
    {
        if (_repository is null)
        {
            return;
        }

        try
        {
            MeetingAct? meetingAct =
                await _repository.GetByIdAsync(id);

            if (meetingAct is null)
            {
                MessageBox.Show(
                    "No se encontró el acta seleccionada.",
                    "ACTA",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );

                return;
            }

            _currentMeetingActId = id;
            _currentActCode = meetingAct.Code;

            MeetingDatePicker.SelectedDate =
                meetingAct.Header.Date.ToDateTime(
                    TimeOnly.MinValue
                );

            LoadMeetingTimes(meetingAct.Header);

            Participants.Clear();

            foreach (Participant participant in meetingAct.Participants)
            {
                Participants.Add(participant);
            }

            MotivesTextBox.Text = meetingAct.Motives;

            AgreementsTextBox.Text = meetingAct.Agreements;

            CommitmentsTextBox.Text = meetingAct.Commitments;

            ObservationsTextBox.Text = meetingAct.Observations;

            UpdateParticipantControls();

            SetFormMode(FormMode.ReadOnly);
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"No fue posible cargar el acta.\n\n{exception.Message}",
                "ACTA",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
    }

    private void EditActButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentMeetingActId is null)
        {
            return;
        }

        SetFormMode(FormMode.Edit);
    }

    private async void CancelEditButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentMeetingActId is not long id)
        {
            return;
        }

        MessageBoxResult result = MessageBox.Show(
            "¿Desea descartar los cambios realizados?",
            "Cancelar edición",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question
        );

        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        await LoadMeetingActAsync(id);
    }

    private void PreviewButton_Click(object sender, RoutedEventArgs e)
    {
        if (!ValidateForm())
        {
            return;
        }

        try
        {
            Mouse.OverrideCursor =
                Cursors.Wait;

            MeetingAct meetingAct =
                CreateMeetingAct();

            string previewDirectory =
                Path.Combine(
                    Path.GetTempPath(),
                    "ACTA",
                    "Preview"
                );

            Directory.CreateDirectory(
                previewDirectory
            );

            string pdfPath = Path.Combine(previewDirectory, "preview.pdf");

            IDocumentService pdfService = new PdfDocumentService();

            pdfService.Create(pdfPath, meetingAct);

            MainWindow? mainWindow =
                Window.GetWindow(this) as MainWindow;

            mainWindow?.ShowPreview(pdfPath, meetingAct, _mode == FormMode.ReadOnly);
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"No fue posible generar la vista previa.\n\n{exception.Message}",
                "ACTA",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }
    }

    private static bool TryGetTime(TextBox hourTextBox, TextBox minuteTextBox, out TimeOnly time)
    {
        time = default;

        if (!int.TryParse(hourTextBox.Text, out int hour))
        {
            return false;
        }

        if (!int.TryParse(minuteTextBox.Text, out int minute))
        {
            return false;
        }

        if (hour < 0 || hour > 23)
        {
            return false;
        }

        if (minute < 0 || minute > 59)
        {
            return false;
        }

        time = new TimeOnly(hour, minute);

        return true;
    }

    private bool TryGetHeader(out Header header)
    {
        header = new Header();

        if (MeetingDatePicker.SelectedDate is not DateTime date)
        {
            return false;
        }

        if (!TryGetTime(StartHourTextBox, StartMinuteTextBox, out TimeOnly startTime))
        {
            return false;
        }

        if (!TryGetTime(EndHourTextBox, EndMinuteTextBox, out TimeOnly endTime))
        {
            return false;
        }

        if (!ValidationService.IsValidTimeRange(startTime, endTime))
        {
            return false;
        }

        header.Date = DateOnly.FromDateTime(date);
        header.StartTime = startTime;
        header.EndTime = endTime;

        return true;
    }

    private void ClearMeetingTimes()
    {
        StartHourTextBox.Clear();
        StartMinuteTextBox.Clear();

        EndHourTextBox.Clear();
        EndMinuteTextBox.Clear();
    }

    private void LoadMeetingTimes(Header header)
    {
        StartHourTextBox.Text = header.StartTime.ToString("HH");
        StartMinuteTextBox.Text = header.StartTime.ToString("mm");

        EndHourTextBox.Text = header.EndTime.ToString("HH");
        EndMinuteTextBox.Text = header.EndTime.ToString("mm");
    }

    private void AddParticipantButton_Click(object sender, RoutedEventArgs e)
    {
        ParticipantFormWindow dialog = new(Participants)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true &&
            dialog.Participant is not null)
        {
            Participants.Add(dialog.Participant);

            UpdateParticipantControls();
        }
    }

    private void EditParticipantButton_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (sender is not Button button ||
            button.DataContext is not Participant participant)
        {
            return;
        }

        ParticipantFormWindow dialog =
            new(Participants, participant)
            {
                Owner = Window.GetWindow(this)
            };

        if (dialog.ShowDialog() != true ||
            dialog.Participant is null)
        {
            return;
        }

        int index = Participants.IndexOf(participant);

        if (index >= 0)
        {
            Participants[index] = dialog.Participant;
        }
    }


    private void RemoveParticipantButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button &&
            button.DataContext is Participant participant)
        {
            Participants.Remove(participant);

            UpdateParticipantControls();
        }
    }

    private void UpdateParticipantControls()
    {
        ParticipantCountTextBlock.Text = $"({Participants.Count})";
    }

    
     


    private static void ShowValidationError(string message, Control? control = null)
    {
        MessageBox.Show(message, "Datos incompletos", MessageBoxButton.OK, MessageBoxImage.Warning);
        control?.Focus();
    }

    private static bool IsValidActTextCharacter(char character)
    {
        const string specialCharacters = ".,¿?¡!ñÑáéíóúÁÉÍÓÚäëïöüÄËÏÖÜ-@";

        return
            (character >= 'A' && character <= 'Z') ||
            (character >= 'a' && character <= 'z') ||
            (character >= '0' && character <= '9') ||
            character == ' ' ||
            character == '\r' ||
            character == '\n' ||
            specialCharacters.Contains(character);
    }

    private void ActTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = e.Text.Any(character => !IsValidActTextCharacter(character));
    }

    private void ActTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is not TextBox textBox)
            return;

        bool isValid = !string.IsNullOrWhiteSpace(textBox.Text) &&
            textBox.Text.Length <= MaxTextLength &&
            textBox.Text.All(IsValidActTextCharacter);

        if (string.IsNullOrWhiteSpace(textBox.Text))
        {
            textBox.ClearValue(BorderBrushProperty);
            return;
        }

        textBox.BorderBrush = isValid ? ValidBrush : InvalidBrush;
    }

    private static void ActTextBox_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (sender is not TextBox textBox || !e.DataObject.GetDataPresent(DataFormats.Text))
        {
            e.CancelCommand();
            return;
        }

        object data = e.DataObject.GetData(DataFormats.Text);

        if (data is not string text)
        {
            e.CancelCommand();
            return;
        }

        bool validCharacters = text.All(IsValidActTextCharacter);

        bool validLength = textBox.Text.Length - textBox.SelectionLength + text.Length <= MaxTextLength;

        bool consecutiveSpaces = text.Contains("  ");

        if (!validCharacters || !validLength || consecutiveSpaces)
        {
            e.CancelCommand();
        }
    }

    private void ActTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not TextBox textBox ||
            e.Key != Key.Space)
        {
            return;
        }

        int position = textBox.CaretIndex;

        bool previousIsSpace = position > 0 && textBox.Text[position - 1] == ' ';

        bool nextIsSpace = position < textBox.Text.Length && textBox.Text[position] == ' ';

        if (position == 0 || previousIsSpace || nextIsSpace)
        {
            e.Handled = true;
        }
    }

    private void TimeTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = e.Text.Any(character => !char.IsDigit(character));
    }

    private static void TimeTextBox_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (!e.DataObject.GetDataPresent(DataFormats.Text))
        {
            e.CancelCommand();
            return;
        }

        object data = e.DataObject.GetData(DataFormats.Text);

        if (data is not string text || text.Length > 2 || !text.All(char.IsDigit))
        {
            e.CancelCommand();
        }
    }

    private void HourTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is not TextBox textBox)
        {
            return;
        }

        if (textBox.Text.Length != 2 || !textBox.IsKeyboardFocused)
        {
            return;
        }

        TextBox? minuteTextBox = null;

        if (textBox == StartHourTextBox)
        {
            minuteTextBox = StartMinuteTextBox;
        }
        else if (textBox == EndHourTextBox)
        {
            minuteTextBox = EndMinuteTextBox;
        }

        if (minuteTextBox is not null)
        {
            minuteTextBox.Focus();
            minuteTextBox.SelectAll();
        }
    }

    private void TimeTextBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBox textBox)
        { 
            return;
        }
        if (!int.TryParse(textBox.Text, out int value))
        {  
            return;
        }
        textBox.Text = value.ToString("00");
    }


    private void ReuseButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentMeetingActId is null)
        {
            return;
        }

        string sourceCode = _currentActCode;

        _currentMeetingActId = null;
        _currentActCode = string.Empty;

        MeetingDatePicker.SelectedDate = DateTime.Today;

        ClearMeetingTimes();

        SetFormMode(FormMode.New);

        FormTitleTextBlock.Text =
            $"Nueva acta basada en #{sourceCode}";

        StartHourTextBox.Focus();
    }



    private bool ValidateForm()
    {
        if (MeetingDatePicker.SelectedDate is null)
        {
            ShowValidationError("Debe escribir la fecha del acta.", MeetingDatePicker);

            return false;
        }

        if (!TryGetTime(StartHourTextBox, StartMinuteTextBox, out TimeOnly startTime))
        {
            ShowValidationError("Ingrese una hora de inicio válida.", StartHourTextBox);
            return false;
        }

        if (!TryGetTime(EndHourTextBox, EndMinuteTextBox, out TimeOnly endTime))
        {
            ShowValidationError("Ingrese una hora de término válida.", EndHourTextBox);
            return false;
        }

        if (!ValidationService.IsValidTimeRange(startTime, endTime))
        {
            ShowValidationError("La hora de término debe ser posterior a la hora de inicio.", EndHourTextBox);
            return false;
        }
              

        if (Participants.Count < 2)
        {
            MessageBox.Show("Debe agregar al menos dos participantes.", "Datos incompletos", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
      

        foreach (Participant participant in Participants)
        {
            if (string.IsNullOrWhiteSpace(participant.Name))
            {
                ShowValidationError("Todos los participantes deben tener un nombre y apellido.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(participant.Role))
            {
                ShowValidationError($"Debe ingresar el rol de {participant.Name}.");
                return false;
            }

            if (!ValidationService.IsValidRun(participant.Run))
            {
                ShowValidationError($"El RUN de {participant.Name} no es válido.");
                return false;
            }

            if (!ValidationService.IsValidPhone(participant.Phone))
            {
                ShowValidationError($"El teléfono de {participant.Name} no es válido.");
                return false;
            }

            if (ValidationService.IsDuplicateRun(participant.Run, Participants, participant))
            {
                ShowValidationError($"El RUN de {participant.Name} está duplicado.");
                return false;
            }
        }       

        if (string.IsNullOrWhiteSpace(MotivesTextBox.Text))
        {
            ShowValidationError("Debe ingresar el motivo de la reunión.", MotivesTextBox);
            return false;
        }

        if (string.IsNullOrWhiteSpace(AgreementsTextBox.Text))
        {
            ShowValidationError("Debe ingresar los acuerdos de la reunión.", AgreementsTextBox);
            return false;
        }

        if (string.IsNullOrWhiteSpace(CommitmentsTextBox.Text))
        {
            ShowValidationError("Debe ingresar los compromisos de la reunión.", CommitmentsTextBox);
            return false;
        }

        if (ObservationsTextBox.Text.Length > MaxTextLength || !ObservationsTextBox.Text.All(IsValidActTextCharacter))
        {
            ShowValidationError("El campo de observaciones contiene datos no válidos.", ObservationsTextBox);
            return false;
        }



        return true;
    }
}