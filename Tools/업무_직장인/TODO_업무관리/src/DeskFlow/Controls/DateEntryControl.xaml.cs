using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DeskFlow.Services;

namespace DeskFlow.Controls;

public partial class DateEntryControl : UserControl
{
    private static readonly string[] AcceptedDateFormats = ["yyyyMMdd", "yyyy.MM.dd", "yyyy-MM-dd"];
    private bool _isUpdatingText;
    private string? _validationErrorSource;

    public static readonly DependencyProperty SelectedDateProperty = DependencyProperty.Register(
        nameof(SelectedDate), typeof(DateTime?), typeof(DateEntryControl),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedDateChanged));

    public DateTime? SelectedDate
    {
        get => (DateTime?)GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    public DateEntryControl()
    {
        InitializeComponent();
        UpdateInputText();
    }

    public event EventHandler? CommitRequested;

    public void FocusInput()
    {
        InputBox.Focus();
        InputBox.SelectAll();
    }

    public bool TryCommitInput(out DateTime? value)
    {
        var input = InputBox.Text.Trim();
        if (input.Length == 0)
        {
            SelectedDate = null;
            value = null;
            SetValidationError(null);
            return true;
        }

        if (DateTime.TryParseExact(input, AcceptedDateFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsedDate))
        {
            SelectedDate = parsedDate.Date;
            value = SelectedDate;
            SetValidationError(null);
            return true;
        }

        value = null;
        SetValidationError("날짜 형식이 올바르지 않습니다. 예: 2020.01.12");
        return false;
    }

    public void RefreshLocalizedText() => SetValidationError(_validationErrorSource);

    private static void OnSelectedDateChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
    {
        if (dependencyObject is DateEntryControl control)
            control.UpdateInputText();
    }

    private void UpdateInputText()
    {
        if (InputBox is null)
            return;

        _isUpdatingText = true;
        InputBox.Text = SelectedDate?.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture) ?? string.Empty;
        HintText.Visibility = InputBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        DateCalendar.DisplayDate = SelectedDate?.Date ?? DateTime.Today;
        DateCalendar.SelectedDate = SelectedDate?.Date;
        _isUpdatingText = false;
        SetValidationError(null);
    }

    private void InputBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isUpdatingText)
            return;

        HintText.Visibility = InputBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        SetValidationError(null);
    }

    private void InputBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (TryCommitInput(out _) && !InputSurface.IsKeyboardFocusWithin && !CalendarPopup.IsOpen)
            CommitRequested?.Invoke(this, EventArgs.Empty);
    }

    private void InputBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        if (TryCommitInput(out _))
            CommitRequested?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }

    private void CalendarButton_Click(object sender, RoutedEventArgs e)
    {
        DateCalendar.DisplayDate = SelectedDate?.Date ?? DateTime.Today;
        DateCalendar.SelectedDate = SelectedDate?.Date;
        CalendarPopup.IsOpen = !CalendarPopup.IsOpen;
    }

    private void CalendarPopup_Closed(object? sender, EventArgs e)
    {
        if (!InputSurface.IsKeyboardFocusWithin && TryCommitInput(out _))
            CommitRequested?.Invoke(this, EventArgs.Empty);
    }

    private void InputSurface_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!InputSurface.IsKeyboardFocusWithin && !CalendarPopup.IsOpen && TryCommitInput(out _))
            CommitRequested?.Invoke(this, EventArgs.Empty);
    }

    private void DateCalendar_SelectedDatesChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingText)
            return;

        if (DateCalendar.SelectedDate is not DateTime selectedDate)
            return;

        SelectedDate = selectedDate.Date;
        CalendarPopup.IsOpen = false;
        CommitRequested?.Invoke(this, EventArgs.Empty);
    }

    private void SetValidationError(string? message)
    {
        _validationErrorSource = message;
        var hasError = !string.IsNullOrEmpty(message);
        ValidationText.Text = message is null ? string.Empty : LocalizationService.GetText(message);
        ValidationText.Visibility = hasError ? Visibility.Visible : Visibility.Collapsed;
        InputSurface.BorderBrush = hasError ? new SolidColorBrush(Color.FromRgb(194, 65, 59))
            : new SolidColorBrush(Color.FromRgb(220, 227, 237));
    }
}
