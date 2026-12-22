using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Core.ViewModels;

/// <summary>Formulario de alta de una cuenta 2FA con vista previa del código.</summary>
public partial class TotpEditorViewModel : BaseViewModel
{
    private readonly ITotpAccountRepository _repository;
    private readonly INavigationService _navigationService;
    private readonly ILanguageService _languageService;
    private readonly ILogger<TotpEditorViewModel> _logger;

    private CancellationTokenSource? _previewCts;
    private SynchronizationContext? _uiContext;

    [ObservableProperty]
    public partial string Issuer { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string AccountName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Secret { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PreviewCode { get; set; } = "------";

    [ObservableProperty]
    public partial int SecondsRemaining { get; set; }

    [ObservableProperty]
    public partial double PreviewProgress { get; set; }

    public TotpEditorViewModel(
        ITotpAccountRepository repository,
        INavigationService navigationService,
        ILanguageService languageService,
        ILogger<TotpEditorViewModel> logger)
    {
        _repository = repository;
        _navigationService = navigationService;
        _languageService = languageService;
        _logger = logger;
    }

    public void OnAppearing()
    {
        _uiContext = SynchronizationContext.Current;
        _previewCts?.Cancel();
        _previewCts?.Dispose();
        _previewCts = new CancellationTokenSource();
        _ = RunPreviewAsync(_previewCts.Token);
    }

    public void OnDisappearing()
    {
        _previewCts?.Cancel();
        _previewCts?.Dispose();
        _previewCts = null;
    }

    partial void OnSecretChanged(string value) => UpdatePreview();

    [RelayCommand]
    private async Task SaveAsync()
    {
        var account = new TotpAccount
        {
            Issuer = Issuer.Trim(),
            AccountName = AccountName.Trim(),
            Secret = Secret.Trim().ToUpperInvariant()
        };

        byte[] secretBytes;
        try
        {
            secretBytes = Base32.Decode(account.Secret);
        }
        catch (FormatException)
        {
            await ShowInvalidAsync();
            return;
        }

        if (secretBytes.Length == 0)
        {
            await ShowInvalidAsync();
            return;
        }

        try
        {
            if (!await _repository.AddAsync(account))
            {
                await ShowDuplicateAsync();
                return;
            }

            await _navigationService.PopAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al guardar la cuenta 2FA");
            await _navigationService.DisplayAlertAsync(
                _languageService.GetString("TotpErrorTitleText"),
                _languageService.GetString("TotpErrorLoadText"),
                _languageService.GetString("CommonOkText"));
        }
    }

    [RelayCommand]
    private async Task CancelAsync() => await _navigationService.PopAsync();

    private async Task RunPreviewAsync(CancellationToken token)
    {
        UpdatePreview();

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(token))
                Post(UpdatePreview);
        }
        catch (OperationCanceledException)
        {
            // Salida normal al salir de la página.
        }
    }

    private void UpdatePreview()
    {
        var now = DateTimeOffset.Now;

        try
        {
            var account = new TotpAccount
            {
                Secret = Secret.Trim().ToUpperInvariant(),
                Digits = 6,
                Period = 30
            };

            PreviewCode = TotpService.GenerateCode(account, now);

            var remaining = TotpService.SecondsRemaining(now, account.Period);
            SecondsRemaining = remaining;
            PreviewProgress = 1 - remaining / (double)account.Period;
        }
        catch (Exception)
        {
            // Secreto incompleto o inválido: no hay vista previa.
            PreviewCode = "------";
            SecondsRemaining = 0;
            PreviewProgress = 0;
        }
    }

    private void Post(Action action)
    {
        var context = _uiContext;
        if (context is null || SynchronizationContext.Current == context)
            action();
        else
            context.Post(_ => action(), null);
    }

    private Task ShowInvalidAsync() =>
        _navigationService.DisplayAlertAsync(
            _languageService.GetString("TotpErrorTitleText"),
            _languageService.GetString("TotpInvalidSecretText"),
            _languageService.GetString("CommonOkText"));

    private Task ShowDuplicateAsync() =>
        _navigationService.DisplayAlertAsync(
            _languageService.GetString("TotpErrorTitleText"),
            _languageService.GetString("TotpDuplicateText"),
            _languageService.GetString("CommonOkText"));
}
