using CommunityToolkit.Mvvm.ComponentModel;
using CopySyncGUI.Models;
using CopySyncGUI.Services;

namespace CopySyncGUI.ViewModels;

/// <summary>One option row: whether it is on, and its value.</summary>
public sealed partial class OptionViewModel : ObservableObject
{
    private readonly Action _changed;
    private bool _loading;

    public OptionViewModel(OptionDefinition definition, Action changed)
    {
        Definition = definition;
        _changed = changed;
        _value = definition.DefaultValue ?? "";
        if (definition.Kind == OptionKind.Choice)
            _selectedChoice = definition.Choices[0];
    }

    public OptionDefinition Definition { get; }

    public string Id => Definition.Id;
    public string Title => Definition.Title;
    public string Summary => Definition.Summary;
    public string DisplaySwitch => Definition.DisplaySwitch;
    public string Category => Definition.Category;
    public OptionRisk Risk => Definition.Risk;
    public bool IsChoice => Definition.Kind == OptionKind.Choice;
    public bool IsList => Definition.Kind == OptionKind.List;
    public bool HasSuggestions => Definition.Suggestions.Count > 0;
    public bool IsFilePath => Definition.IsFilePath;
    public bool HasSingleLineValue => Definition.HasValue && !IsList;

    [ObservableProperty]
    private bool _isEnabled;

    [ObservableProperty]
    private string _value;

    [ObservableProperty]
    private ChoiceItem? _selectedChoice;

    /// <summary>What this option adds to the command, for the badge next to an enabled option.</summary>
    public string CommandText => IsActive
        ? string.Join(' ', CommandBuilder.Format(Definition, CurrentValue))
        : "";

    /// <summary>On, and with a value it can be written with.</summary>
    public bool IsActive => IsChoice ? SelectedChoice is { Token.Length: > 0 } : IsEnabled;

    private string CurrentValue => IsChoice ? SelectedChoice?.Token ?? "" : Value;

    partial void OnIsEnabledChanged(bool value) => Notify();
    partial void OnValueChanged(string value) => Notify();

    partial void OnSelectedChoiceChanged(ChoiceItem? value)
    {
        if (!_loading)
            IsEnabled = value is { Token.Length: > 0 };
        Notify();
    }

    private void Notify()
    {
        OnPropertyChanged(nameof(CommandText));
        OnPropertyChanged(nameof(IsActive));
        if (!_loading)
            _changed();
    }

    /// <summary>Writes this option into the settings if it is on.</summary>
    public void SaveTo(JobSettings settings)
    {
        if (IsActive)
            settings.Options[Id] = CurrentValue;
    }

    /// <summary>Shows the saved value, or resets to off.</summary>
    public void LoadFrom(JobSettings settings)
    {
        _loading = true;
        try
        {
            if (settings.Options.TryGetValue(Id, out var value))
            {
                if (IsChoice)
                {
                    SelectedChoice = Definition.Choices.FirstOrDefault(c => c.Token.Equals(value, StringComparison.OrdinalIgnoreCase))
                                     ?? Definition.Choices[0];
                    IsEnabled = SelectedChoice.Token.Length > 0;
                }
                else
                {
                    Value = value;
                    IsEnabled = true;
                }
            }
            else
            {
                IsEnabled = false;
                if (IsChoice)
                    SelectedChoice = Definition.Choices[0];
                else
                    Value = Definition.DefaultValue ?? "";
            }
        }
        finally
        {
            _loading = false;
        }
        OnPropertyChanged(nameof(CommandText));
        OnPropertyChanged(nameof(IsActive));
    }
}
