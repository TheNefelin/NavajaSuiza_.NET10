using Microsoft.Extensions.Logging;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza_.NET10.Pages;
using NavajaSuiza.Core.Interfaces;

namespace NavajaSuiza_.NET10;

public partial class AppShell : Shell
{
    private readonly ILogger<AppShell> _logger;
    private readonly ILanguageService _languageService;
    private bool _isResettingTabRoot;

    public AppShell(
        ILogger<AppShell> logger,
        ILanguageService languageService)
    {
        InitializeComponent();
        _logger = logger;
        _languageService = languageService;

        UpdateToolbarForCurrentLanguage();
    }

    protected override void OnNavigated(ShellNavigatedEventArgs args)
    {
        base.OnNavigated(args);

        if (_isResettingTabRoot || args.Source != ShellNavigationSource.ShellSectionChanged)
            return;

        var selectedContentRoute = CurrentItem?.CurrentItem?.CurrentItem?.Route;
        if (selectedContentRoute == "AboutPage" && CurrentPage is not AboutPage)
        {
            _ = ResetAboutRootAsync();
            return;
        }

        if (selectedContentRoute == "MenuPage")
            _ = ResetTotpRootAsync();
    }

    private async Task ResetAboutRootAsync()
    {
        _isResettingTabRoot = true;
        try
        {
            await GoToAsync("//AboutPage");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[AppShell] No se pudo restablecer Acerca de a su página raíz");
        }
        finally
        {
            _isResettingTabRoot = false;
        }
    }

    private async Task ResetTotpRootAsync()
    {
        if (CurrentPage is not (TotpListPage or TotpEditorPage or TotpScanPage))
            return;

        var navigation = CurrentPage.Navigation;
        var hubIndex = navigation.NavigationStack.ToList().FindLastIndex(page => page is TotpPage);
        if (hubIndex < 0)
            return;

        _isResettingTabRoot = true;
        try
        {
            while (navigation.NavigationStack.Count - 1 > hubIndex)
                await navigation.PopAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[AppShell] No se pudo volver a la raíz de la función TOTP");
        }
        finally
        {
            _isResettingTabRoot = false;
        }
    }

    private void UpdateToolbarForCurrentLanguage()
    {
        var currentLanguage = _languageService.GetCurrentLanguage();

        var toolbarItem = ToolbarItems.FirstOrDefault();
        if (toolbarItem != null)
        {
            toolbarItem.Text = currentLanguage switch
            {
                "en" => "🇬🇧 UK",
                "sv" => "🇸🇪 SE",
                _ => "🇨🇱 CL"
            };

            _logger.LogInformation("[AppShell] - Toolbar initialized to: {Text}", toolbarItem.Text);
        }
    }

    private async void OnLanguageClicked(object sender, EventArgs e)
    {
        _logger.LogInformation("[AppShell] - Language button clicked");

        var selectLanguage = LocalizationResourceManager.Instance["SelectLanguageText"].ToString();
        var cancelText = LocalizationResourceManager.Instance["CancelText"]?.ToString();

        string result = await DisplayActionSheetAsync(
            selectLanguage,
            cancelText,
            null,
            "🇨🇱 CL - Español",
            "🇬🇧 UK - English",
            "🇸🇪 SE - Svenska");

        if (result != null && result != cancelText)
        {
            _logger.LogInformation("[AppShell] - User selected: {Language}", result);

            string languageCode = _languageService.ExtractLanguageCode(result);
            _languageService.SetLanguage(languageCode);
            UpdateToolbarItem(languageCode);
        }
    }

    private void UpdateToolbarItem(string languageCode)
    {
        var toolbarItem = this.ToolbarItems.FirstOrDefault();
        if (toolbarItem != null)
        {
            toolbarItem.Text = languageCode switch
            {
                "en" => "🇬🇧 UK",
                "sv" => "🇸🇪 SE",
                _ => "🇨🇱 CL"
            };

            _logger.LogInformation("[AppShell] - Toolbar updated to: {Text}", toolbarItem.Text);
        }
    }
}
