using Microsoft.Maui.Graphics;
using NavajaSuiza_.NET10.Components;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class BoardPage : ContentPage
{
    private const string LightBoardHex = "#F2F2EE";
    private const string DarkBoardHex = "#17171B";

    private readonly IServiceProvider _serviceProvider;
    private BoardViewModel? _viewModel;
    private StrokeDrawable? _drawable;
    private const double ActionMenuWidth = 280;
    private bool _isMenuBusy;

    public BoardPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        var viewModel = _serviceProvider.GetRequiredService<BoardViewModel>();
        _viewModel = viewModel;
        viewModel.BoardColor = IsDarkThemeActive() ? DarkBoardHex : LightBoardHex;

        _drawable = new StrokeDrawable(viewModel);
        DrawingSurface.Drawable = _drawable;
        BindingContext = viewModel;

        viewModel.CanvasChanged += OnCanvasChanged;
        DrawingSurface.SizeChanged += OnDrawingSurfaceSizeChanged;
        UpdateCanvasSize();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        // El menú lateral no debe quedar abierto al salir de la pizarra.
        ActionMenuOverlay.IsVisible = false;
        ActionMenuPanel.TranslationX = ActionMenuWidth;

        if (_viewModel is not null)
        {
            _viewModel.CanvasChanged -= OnCanvasChanged;
            DrawingSurface.SizeChanged -= OnDrawingSurfaceSizeChanged;
            _viewModel.Cleanup();
        }
    }

    private void OnCanvasChanged() => DrawingSurface.Invalidate();

    private void OnDrawingSurfaceSizeChanged(object? sender, EventArgs e) => UpdateCanvasSize();

    private void UpdateCanvasSize()
    {
        if (_viewModel is null)
            return;

        _viewModel.CanvasWidth = (float)DrawingSurface.Width;
        _viewModel.CanvasHeight = (float)DrawingSurface.Height;
        _viewModel.RenderScale = (float)DeviceDisplay.Current.MainDisplayInfo.Density;
    }

    private void OnBoardClicked(object? sender, EventArgs e)
    {
        _ = ShowBoardPickerAsync();
    }

    private void OnColorPickerScrimTapped(object? sender, TappedEventArgs e)
    {
        _viewModel?.CloseColorPickerCommand.Execute(null);
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        var viewModel = _viewModel;
        if (viewModel is null)
            return;

        await viewModel.SaveCommand.ExecuteAsync(null);

        var local = LocalizationResourceManager.Instance;

        var messageKey = viewModel.LastExportResult switch
        {
            BoardExportResult.NotAvailable => "BoardExportUnavailableText",
            BoardExportResult.Failed => "BoardExportFailedText",
            _ => "BoardSavedConfirmText"
        };

        var title = local["BoardText"]?.ToString() ?? string.Empty;
        var message = local[messageKey]?.ToString() ?? string.Empty;
        var okText = local["CommonOkText"]?.ToString() ?? string.Empty;

        await DisplayAlertAsync(title, message, okText);
    }

    private async Task ShowBoardPickerAsync()
    {
        if (_viewModel is null)
            return;

        var title = LocalizationResourceManager.Instance["BoardText"]?.ToString() ?? string.Empty;
        var cancelText = LocalizationResourceManager.Instance["CancelText"]?.ToString() ?? string.Empty;
        var boardLightText = LocalizationResourceManager.Instance["BoardLightText"]?.ToString() ?? string.Empty;
        var boardDarkText = LocalizationResourceManager.Instance["BoardDarkText"]?.ToString() ?? string.Empty;

        var result = await DisplayActionSheetAsync(title, cancelText, null, boardLightText, boardDarkText);

        if (string.IsNullOrEmpty(result) || result == cancelText)
            return;

        var hex = result == boardLightText ? LightBoardHex : DarkBoardHex;
        _viewModel.SetBoardColorCommand.Execute(hex);
    }

    private void OnStartInteraction(object? sender, TouchEventArgs e)
    {
        var viewModel = _viewModel;
        var touches = e.Touches;
        if (viewModel is null || touches.Length == 0)
            return;

        var touch = touches[0];

        if (viewModel.IsTextModeActive)
        {
            _ = PromptTextAsync(touch.X, touch.Y);
            return;
        }

        viewModel.StartStroke(touch.X, touch.Y);
    }

    private void OnDragInteraction(object? sender, TouchEventArgs e)
    {
        var viewModel = _viewModel;
        var touches = e.Touches;
        if (viewModel is null || touches.Length == 0 || viewModel.IsTextModeActive)
            return;

        var touch = touches[0];
        viewModel.AddPoint(touch.X, touch.Y);
    }

    private void OnEndInteraction(object? sender, TouchEventArgs e)
    {
        _viewModel?.EndStroke();
    }

    private void OnCancelInteraction(object? sender, EventArgs e)
    {
        _viewModel?.EndStroke();
    }

    private async Task PromptTextAsync(float x, float y)
    {
        var viewModel = _viewModel;
        if (viewModel is null)
            return;

        var local = LocalizationResourceManager.Instance;
        var title = local["BoardEnterTextTitle"]?.ToString() ?? string.Empty;
        var prompt = local["BoardEnterTextPrompt"]?.ToString() ?? string.Empty;
        var cancelText = local["CancelText"]?.ToString() ?? string.Empty;

        var content = await DisplayPromptAsync(title, prompt, "OK", cancelText);
        if (string.IsNullOrWhiteSpace(content))
            return;

        viewModel.AddText(content, x, y);
    }

    private static bool IsDarkThemeActive() =>
        Application.Current?.RequestedTheme == AppTheme.Dark;

    private void OnMenuClicked(object? sender, EventArgs e) => _ = OpenActionMenuAsync();

    private void OnActionMenuScrimTapped(object? sender, TappedEventArgs e) => _ = CloseActionMenuAsync();

    private async Task OpenActionMenuAsync()
    {
        if (_isMenuBusy || ActionMenuOverlay.IsVisible)
            return;

        _isMenuBusy = true;
        try
        {
            ActionMenuPanel.TranslationX = ActionMenuWidth;
            ActionMenuOverlay.IsVisible = true;
            await ActionMenuPanel.TranslateToAsync(0, 0, 200, Easing.CubicOut);
        }
        finally
        {
            _isMenuBusy = false;
        }
    }

    private async Task CloseActionMenuAsync()
    {
        if (_isMenuBusy || !ActionMenuOverlay.IsVisible)
            return;

        _isMenuBusy = true;
        try
        {
            await ActionMenuPanel.TranslateToAsync(ActionMenuWidth, 0, 160, Easing.CubicIn);
            ActionMenuOverlay.IsVisible = false;
        }
        finally
        {
            _isMenuBusy = false;
        }
    }

    private async void OnMenuClearTapped(object? sender, TappedEventArgs e) => await RunMenuActionAsync("clear");

    private async void OnMenuUndoTapped(object? sender, TappedEventArgs e) => await RunMenuActionAsync("undo");

    private async void OnMenuColorsTapped(object? sender, TappedEventArgs e) => await RunMenuActionAsync("colors");

    private async void OnMenuTextTapped(object? sender, TappedEventArgs e) => await RunMenuActionAsync("text");

    private async void OnMenuPenTapped(object? sender, TappedEventArgs e) => await RunMenuActionAsync("pen");

    private async void OnMenuSaveTapped(object? sender, TappedEventArgs e) => await RunMenuActionAsync("save");

    private async void OnMenuBoardTapped(object? sender, TappedEventArgs e) => await RunMenuActionAsync("board");

    private async Task RunMenuActionAsync(string action)
    {
        await CloseActionMenuAsync();

        switch (action)
        {
            case "clear":
                _viewModel?.ClearCommand.Execute(null);
                break;
            case "undo":
                _viewModel?.UndoCommand.Execute(null);
                break;
            case "colors":
                _viewModel?.OpenColorPickerCommand.Execute(null);
                break;
            case "text":
                _viewModel?.ActivateTextModeCommand.Execute(null);
                break;
            case "pen":
                _viewModel?.ActivatePenModeCommand.Execute(null);
                break;
            case "save":
                OnSaveClicked(null, EventArgs.Empty);
                break;
            case "board":
                OnBoardClicked(null, EventArgs.Empty);
                break;
        }
    }
}