namespace NavajaSuiza_.NET10.Pages.Components;

/// <summary>
/// Indicador de carga reutilizable: spinner con color y texto opcionales.
/// Solo anima mientras está visible.
/// </summary>
public partial class LoadingComponent : ContentView
{
    public static readonly BindableProperty IndicatorColorProperty = BindableProperty.Create(
        nameof(IndicatorColor),
        typeof(Color),
        typeof(LoadingComponent),
        Color.FromArgb("#2196F3"),
        propertyChanged: OnIndicatorColorChanged);

    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text),
        typeof(string),
        typeof(LoadingComponent),
        string.Empty,
        propertyChanged: OnTextChanged);

    public LoadingComponent()
    {
        InitializeComponent();
        Indicator.Color = IndicatorColor;
    }

    public Color IndicatorColor
    {
        get => (Color)GetValue(IndicatorColorProperty);
        set => SetValue(IndicatorColorProperty, value);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    private static void OnIndicatorColorChanged(BindableObject bindable, object oldValue, object newValue) =>
        UpdateIndicator(bindable);

    private static void OnTextChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not LoadingComponent component)
            return;

        var text = newValue as string ?? string.Empty;
        component.Message.Text = text;
        component.Message.IsVisible = !string.IsNullOrEmpty(text);
    }

    private static void UpdateIndicator(BindableObject bindable)
    {
        if (bindable is LoadingComponent component && component.IndicatorColor is { } color)
            component.Indicator.Color = color;
    }
}
