using Microsoft.Extensions.DependencyInjection;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.Services;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class TotpPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;
    private TotpViewModel? _viewModel;

    public TotpPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        _viewModel = _serviceProvider.GetRequiredService<TotpViewModel>();
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel is not null)
            _ = _viewModel.OnAppearingAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _viewModel?.OnDisappearing();
    }

    private async void OnAddClicked(object? sender, EventArgs e)
    {
        if (_viewModel is null)
            return;

        var local = LocalizationResourceManager.Instance;
        var title = local["TotpText"]?.ToString() ?? string.Empty;

        var input = await DisplayPromptAsync(title, local["TotpPastePromptText"]?.ToString());
        if (string.IsNullOrWhiteSpace(input))
            return;

        // Un otpauth:// trae servicio, cuenta, secreto y algoritmo: se agrega tal cual.
        if (OtpauthUri.TryParse(input, out var parsed))
        {
            await _viewModel.AddAsync(parsed);
            return;
        }

        // Si no es una URI, se asume el secreto y se piden servicio y cuenta.
        var issuer = await DisplayPromptAsync(title, local["TotpAddIssuerPromptText"]?.ToString());
        if (issuer is null)
            return;

        var account = await DisplayPromptAsync(title, local["TotpAddAccountPromptText"]?.ToString());
        if (account is null)
            return;

        await _viewModel.AddAsync(issuer, account, input);
    }
}
