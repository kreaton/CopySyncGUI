using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using CopySyncGUI.Models;
using CopySyncGUI.Services;
using CopySyncGUI.ViewModels;

namespace CopySyncGUI.Views;

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        (value is true) ^ Invert ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        (value is Visibility.Visible) ^ Invert;
}

public sealed class NullToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        (value is not null) ^ Invert ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class EmptyToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        Invert ^ value switch
        {
            string s => s.Length > 0,
            int n => n > 0,
            System.Collections.ICollection c => c.Count > 0,
            null => false,
            _ => true,
        } ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class NotConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is not true;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => value is not true;
}

/// <summary>
/// Colour for risk badges, issues, output lines and results. Uses the Fluent theme's
/// status brushes, so it follows light and dark mode.
/// </summary>
public sealed class LevelToBrushConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        string? key = value switch
        {
            OptionRisk.Destructive or IssueLevel.Danger or IssueLevel.Error or OutputKind.Error => "SystemFillColorCriticalBrush",
            OptionRisk.Caution or IssueLevel.Warning or OutputKind.Extra => "SystemFillColorCautionBrush",
            IssueLevel.Info => "TextFillColorSecondaryBrush",
            OutputKind.Command => "AccentTextFillColorPrimaryBrush",
            OutputKind.Summary => "SystemFillColorSuccessBrush",
            true => "SystemFillColorCriticalBrush",   // "failed"
            false => "SystemFillColorSuccessBrush",
            _ => "TextFillColorPrimaryBrush",
        };
        return Application.Current.TryFindResource(key) as Brush ?? Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
