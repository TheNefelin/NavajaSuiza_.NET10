using Microsoft.Extensions.DependencyInjection;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class TotpListPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IAppLockService _lockService;

    private TotpViewModel? _viewModel;
    private bool _timerRunning;

    public TotpListPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
        _lockService = serviceProvider.GetRequiredService<IAppLockService>();
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        if (_viewModel is not null)
            return;

        _viewModel = _serviceProvider.GetRequiredService<TotpViewModel>();
        BindingContext = _viewModel;
        Start();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Start();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _timerRunning = false;
    }

    private void Start() => _ = StartAsync();

    /// <summary>
    /// Si hay PIN configurado y la sesión no está desbloqueada, no se cargan los códigos:
    /// se muestra el bloqueo hasta ingresar el PIN.
    /// </summary>
    private async Task StartAsync()
    {
        if (_viewModel is null)
            return;

        var hasPin = await _lockService.IsPinSetAsync();
        var locked = hasPin && !_lockService.IsUnlocked;

        LockOverlay.IsVisible = locked;
        if (locked)
            return;

        _ = _viewModel.OnAppearingAsync();

        if (_timerRunning)
            return;

        _timerRunning = true;
        Dispatcher.StartTimer(TimeSpan.FromSeconds(1), () =>
        {
            if (!_timerRunning)
                return false;

            _viewModel.Refresh();
            return true;
        });
    }

    private async void OnUnlockClicked(object? sender, EventArgs e)
    {
        var local = LocalizationResourceManager.Instance;

        switch (await _lockService.VerifyPinAsync(PinEntry.Text ?? string.Empty))
        {
            case PinVerifyResult.Success:
                PinEntry.Text = string.Empty;
                LockMessage.IsVisible = false;
                LockOverlay.IsVisible = false;
                Start();
                break;

            case PinVerifyResult.LockedOut:
                var remaining = await _lockService.GetRemainingLockoutAsync();
                LockMessage.Text = string.Format(
                    local["LockedOutText"]?.ToString() ?? string.Empty,
                    $"{(int)remaining.TotalMinutes:00}:{remaining.Seconds:00}");
                LockMessage.IsVisible = true;
                break;

            default:
                LockMessage.Text = local["PinWrongText"]?.ToString();
                LockMessage.IsVisible = true;
                break;
        }
    }
}
