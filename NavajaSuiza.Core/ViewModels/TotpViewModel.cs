using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.Services;

namespace NavajaSuiza.Core.ViewModels;

/// <summary>Generador de códigos 2FA (TOTP) con actualización cada segundo.</summary>
public partial class TotpViewModel : BaseViewModel
{
    private readonly ITotpAccountRepository _repository;
    private readonly INavigationService _navigationService;
    private readonly ILanguageService _languageService;
    private readonly ILogger<TotpViewModel> _logger;

    private CancellationTokenSource? _refreshCts;
    private SynchronizationContext? _uiContext;
    private readonly SemaphoreSlim _reloadGate = new(1, 1);

    public ObservableCollection<TotpAccountItem> Accounts { get; } = [];

    [ObservableProperty]
    public partial bool HasAccounts { get; set; }

    public TotpViewModel(
        ITotpAccountRepository repository,
        INavigationService navigationService,
        ILanguageService languageService,
        ILogger<TotpViewModel> logger)
    {
        _repository = repository;
        _navigationService = navigationService;
        _languageService = languageService;
        _logger = logger;
    }

    public async Task OnAppearingAsync()
    {
        _uiContext = SynchronizationContext.Current;
        await ReloadAsync();
        StartRefreshLoop();
    }

    public void OnDisappearing()
    {
        _refreshCts?.Cancel();
        _refreshCts?.Dispose();
        _refreshCts = null;
    }

    public Task AddAsync(string issuer, string accountName, string secret) =>
        AddAsync(new TotpAccount
        {
            Issuer = issuer?.Trim() ?? string.Empty,
            AccountName = accountName?.Trim() ?? string.Empty,
            Secret = secret?.Trim() ?? string.Empty
        });

    public async Task AddAsync(TotpAccount account)
    {
        byte[] secretBytes;
        try
        {
            secretBytes = Base32.Decode(account.Secret);   // valida el secreto antes de guardarlo
        }
        catch (FormatException)
        {
            await ShowInvalidSecretAsync();
            return;
        }

        if (secretBytes.Length == 0)
        {
            await ShowInvalidSecretAsync();
            return;
        }

        if (!await _repository.AddAsync(account with { Secret = account.Secret.ToUpperInvariant() }))
        {
            await _navigationService.DisplayAlertAsync(
                _languageService.GetString("TotpErrorTitleText"),
                _languageService.GetString("TotpDuplicateText"),
                _languageService.GetString("CommonOkText"));
            return;
        }

        await ReloadAsync();
    }

    [RelayCommand]
    private async Task DeleteAsync(TotpAccountItem item)
    {
        if (item is null)
            return;

        var confirmed = await _navigationService.DisplayAlertConfirmAsync(
            _languageService.GetString("TotpDeleteTitleText"),
            _languageService.GetString("TotpDeleteConfirmationText"),
            _languageService.GetString("CommonYesText"),
            _languageService.GetString("CommonNoText"));

        if (!confirmed)
            return;

        await _repository.DeleteAsync(item.Account);
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task AddAccountAsync() => await _navigationService.PushAsync("TotpEditorPage");

    private async Task ReloadAsync()
    {
        // OnAppearing puede repetirse (p. ej. al cerrar cada diálogo): sin serializar,
        // dos Clear/Add intercalados duplican los ítems en la lista.
        await _reloadGate.WaitAsync();
        try
        {
            var accounts = await _repository.GetAllAsync();

            Accounts.Clear();
            foreach (var account in accounts)
                Accounts.Add(new TotpAccountItem(account));

            RefreshCodes();
            HasAccounts = Accounts.Count > 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar las cuentas 2FA");
            await _navigationService.DisplayAlertAsync(
                _languageService.GetString("TotpErrorTitleText"),
                _languageService.GetString("TotpErrorLoadText"),
                _languageService.GetString("CommonOkText"));
        }
        finally
        {
            _reloadGate.Release();
        }
    }

    private void RefreshCodes()
    {
        var now = DateTimeOffset.Now;

        foreach (var item in Accounts)
        {
            try
            {
                item.Code = TotpService.GenerateCode(item.Account, now);

                var remaining = TotpService.SecondsRemaining(now, item.Account.Period);
                item.SecondsRemaining = remaining;
                item.Progress = 1 - remaining / (double)item.Account.Period;
            }
            catch (Exception ex)
            {
                // Una cuenta con datos inválidos no debe romper el refresco de las demás.
                _logger.LogWarning(ex, "No se pudo generar el código 2FA");
                item.Code = "------";
            }
        }
    }

    private void StartRefreshLoop()
    {
        _refreshCts?.Cancel();
        _refreshCts?.Dispose();
        _refreshCts = new CancellationTokenSource();

        _ = RunRefreshAsync(_refreshCts.Token);
    }

    private async Task RunRefreshAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(token))
            {
                try
                {
                    Post(RefreshCodes);
                }
                catch (Exception ex)
                {
                    // El bucle debe sobrevivir a un fallo puntual de refresco.
                    _logger.LogError(ex, "Error al refrescar los códigos 2FA");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Salida normal al abandonar la página.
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

    private Task ShowInvalidSecretAsync() =>
        _navigationService.DisplayAlertAsync(
            _languageService.GetString("TotpErrorTitleText"),
            _languageService.GetString("TotpInvalidSecretText"),
            _languageService.GetString("CommonOkText"));
}
