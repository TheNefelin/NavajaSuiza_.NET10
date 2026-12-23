using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NavajaSuiza.Core.Interfaces;

namespace NavajaSuiza.Core.ViewModels;

/// <summary>Definir, cambiar o quitar el PIN de bloqueo.</summary>
public partial class PinSetupViewModel : BaseViewModel
{
    private const int MinLength = 4;

    private readonly IAppLockService _lockService;
    private readonly INavigationService _navigationService;
    private readonly ILanguageService _languageService;

    [ObservableProperty]
    public partial string Pin { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ConfirmPin { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasPin { get; set; }

    public PinSetupViewModel(
        IAppLockService lockService,
        INavigationService navigationService,
        ILanguageService languageService)
    {
        _lockService = lockService;
        _navigationService = navigationService;
        _languageService = languageService;
    }

    public async Task InitializeAsync() => HasPin = await _lockService.IsPinSetAsync();

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (Pin.Length < MinLength || Pin != ConfirmPin)
        {
            await _navigationService.DisplayAlertAsync(
                _languageService.GetString("SecurityText"),
                _languageService.GetString("PinMismatchText"),
                _languageService.GetString("CommonOkText"));
            return;
        }

        await _lockService.SetPinAsync(Pin);
        await _navigationService.PopAsync();
    }

    [RelayCommand]
    private async Task RemoveAsync()
    {
        var confirmed = await _navigationService.DisplayAlertConfirmAsync(
            _languageService.GetString("SecurityText"),
            _languageService.GetString("PinRemoveConfirmText"),
            _languageService.GetString("CommonYesText"),
            _languageService.GetString("CommonNoText"));

        if (!confirmed)
            return;

        await _lockService.RemovePinAsync();
        await _navigationService.PopAsync();
    }
}
