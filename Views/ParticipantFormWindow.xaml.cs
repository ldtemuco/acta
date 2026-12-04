using ACTA.Models;
using ACTA.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Globalization;

namespace ACTA.Views;

public partial class ParticipantFormWindow : Window
{



    // Indica si se está ejecutando la lógica de formateo del RUN para evitar bucles infinitos.
    private bool _isFormattingRun;

    // Color del borde de los TextBox cuando el valor es válido.
    private static readonly Brush ValidBrush = new SolidColorBrush(Color.FromRgb(46, 125, 50));

    // Color del borde de los TextBox cuando el valor es inválido.
    private static readonly Brush InvalidBrush = new SolidColorBrush(Color.FromRgb(198, 40, 40));

    private readonly IEnumerable<Participant> _participants;

    private readonly Participant? _excludedParticipant;

    private bool _isInitialized;

    public Participant? Participant
    {
        get;
        private set;
    }
    public ParticipantFormWindow(IEnumerable<Participant> participants, Participant? participant = null)
    {
        _participants = participants;
        _excludedParticipant = participant;

        InitializeComponent();

        DataObject.AddPastingHandler(RunTextBox, RunTextBox_Pasting);
        DataObject.AddPastingHandler(PhoneTextBox, PhoneTextBox_Pasting);
        DataObject.AddPastingHandler(NameTextBox, TextField_Pasting);
        DataObject.AddPastingHandler(RoleTextBox, TextField_Pasting);

        if (participant is not null)
        {
            Title = "Editar participante";

            AddButton.Content = "Guardar";

            NameTextBox.Text = participant.Name;
            RoleTextBox.Text = participant.Role;
            RunTextBox.Text = participant.Run;
            PhoneTextBox.Text = participant.Phone;
        }

        _isInitialized = true;

        ValidateFields();

        Loaded += (_, _) => NameTextBox.Focus();
    }

    //=================================================================================================================
    // VALIDACIÓN DE NOMBRE Y ROL
    //=================================================================================================================


    private static bool IsValidTextCharacter(char character)
    {
        const string specialCharacters =
            "áéíóúÁÉÍÓÚäëïöüÄËÏÖÜñÑ-:;,.()";

        return
            (character >= 'A' && character <= 'Z') ||
            (character >= 'a' && character <= 'z') ||
            character == ' ' ||
            specialCharacters.Contains(character);
    }

    private void TextField_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = e.Text.Any(character => !IsValidTextCharacter(character));
    }

    private static void TextField_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (!e.DataObject.GetDataPresent(DataFormats.Text))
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

        bool isValid = text.All(IsValidTextCharacter);

        if (!isValid)
        {
            e.CancelCommand();
        }
    }

    private void TextField_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBox textBox)
        { 
            return;
        }
        textBox.Text = NormalizeText(textBox.Text);
    }

    private static string NormalizeText(string text)
    {
        string[] words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        string normalizedText = string.Join(" ", words);

        TextInfo textInfo = CultureInfo.GetCultureInfo("es-CL").TextInfo;

        return textInfo.ToTitleCase(normalizedText.ToLower());
    }

    //=================================================================================================================
    // VALIDACIÓN DE TELÉFONO
    //=================================================================================================================

    private void PhoneTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = e.Text.Any(character => !char.IsDigit(character));
    }

    private void PhoneTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Space)
        {
            e.Handled = true;
        }
    }

    private static void PhoneTextBox_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (!e.DataObject.GetDataPresent(DataFormats.Text))
        {
            e.CancelCommand();
            return;
        }

        string text = e.DataObject.GetData(DataFormats.Text) as string ?? string.Empty;

        if (!text.All(char.IsDigit))
        {
            e.CancelCommand();
        }
    }

    //=================================================================================================================
    // VALIDACIÓN DEL RUN
    //=================================================================================================================

    private void RunTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = e.Text.Any(character =>
            !char.IsDigit(character) &&
            character is not 'K' and not 'k'
        );
    }

    private void RunTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitialized || _isFormattingRun)
        {
            return;
        }

        ValidateFields();
    }

    private static void RunTextBox_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (!e.DataObject.GetDataPresent(DataFormats.Text))
        {
            e.CancelCommand();
            return;
        }

        string text = e.DataObject.GetData(DataFormats.Text) as string ?? string.Empty;

        bool valid = text.All(character => char.IsDigit(character) || character is 'K' or 'k' or '.' or '-'
        );

        if (!valid)
            e.CancelCommand();
    }


    private void RunTextBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (!_isInitialized)
        {
            return;
        }

        if (ValidationService.IsValidRun(RunTextBox.Text))
        {
            _isFormattingRun = true;

            try
            {
                RunTextBox.Text =
                    ValidationService.FormatRun(RunTextBox.Text);
            }
            finally
            {
                _isFormattingRun = false;
            }
        }

        ValidateFields();
    }

    private void Field_TextChanged(object sender, TextChangedEventArgs e)
    {
        ValidateFields();
    }

    private void ValidateFields()
    {
        if (!_isInitialized)
        {
            return;
        }

        bool nameValid =
            !string.IsNullOrWhiteSpace(NameTextBox.Text);

        bool roleValid =
            !string.IsNullOrWhiteSpace(RoleTextBox.Text);

        bool runValid =
            ValidationService.IsValidRun(RunTextBox.Text);

        bool phoneValid =
            ValidationService.IsValidPhone(PhoneTextBox.Text);

        bool runDuplicate = runValid &&
            ValidationService.IsDuplicateRun(
                RunTextBox.Text,
                _participants,
                _excludedParticipant
            );

        SetValidationState(NameTextBox, nameValid, NameTextBox.Text);

        SetValidationState(RoleTextBox, roleValid, RoleTextBox.Text);

        SetValidationState(RunTextBox, runValid && !runDuplicate, RunTextBox.Text);

        SetValidationState(PhoneTextBox, phoneValid, PhoneTextBox.Text);

        UpdateRunValidationMessage(runValid, runDuplicate);

        AddButton.IsEnabled =
            nameValid &&
            roleValid &&
            runValid &&
            !runDuplicate &&
            phoneValid;
    }

    private void UpdateRunValidationMessage(bool runValid, bool runDuplicate)
    {
        RunValidationTextBlock.Text = string.Empty;

        RunValidationTextBlock.Visibility = Visibility.Collapsed;

        if (string.IsNullOrWhiteSpace(RunTextBox.Text))
        {
            return;
        }

        if (!runValid)
        {
            RunValidationTextBlock.Text = "El RUN ingresado no es válido.";
        }
        else if (runDuplicate)
        {
            RunValidationTextBlock.Text = "Este RUN ya se encuentra registrado en el acta.";
        }
        else
        {
            return;
        }

        RunValidationTextBlock.Visibility = Visibility.Visible;
    }

    private static void SetValidationState(TextBox textBox, bool isValid, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            textBox.ClearValue(BorderBrushProperty);
            return;
        }

        textBox.BorderBrush = isValid ? ValidBrush : InvalidBrush;
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        if (!ValidateForm())
        {
            return;
        }

        Participant = new Participant
        {
            Name = NormalizeText(NameTextBox.Text),

            Role = NormalizeText(RoleTextBox.Text),

            Run = ValidationService.FormatRun(RunTextBox.Text),

            Phone = PhoneTextBox.Text.Trim()
        };

        DialogResult = true;
    }


    private bool ValidateForm()
    {
        return
            !string.IsNullOrWhiteSpace(NameTextBox.Text) &&

            !string.IsNullOrWhiteSpace(RoleTextBox.Text) &&

            ValidationService.IsValidRun(RunTextBox.Text) &&

            !ValidationService.IsDuplicateRun(RunTextBox.Text, _participants, _excludedParticipant) &&

            ValidationService.IsValidPhone(PhoneTextBox.Text);
    }
}