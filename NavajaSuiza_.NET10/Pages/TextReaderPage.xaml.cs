using Microsoft.Extensions.DependencyInjection;
using NavajaSuiza_.NET10.Extensions;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza_.NET10.Pages;

public partial class TextReaderPage : ContentPage
{
    private readonly IServiceProvider _serviceProvider;

    public TextReaderPage(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        var navigation = _serviceProvider.GetRequiredService<INavigationService>();
        var parameter = navigation.TakeNavigationParameter();
        if (parameter is not string path || string.IsNullOrEmpty(path))
        {
            _ = navigation.DisplayAlertAsync(
                string.Empty,
                LocalizationResourceManager.Instance["TextReaderOpenErrorText"]?.ToString() ?? string.Empty,
                LocalizationResourceManager.Instance["CommonOkText"]?.ToString() ?? string.Empty);
            return;
        }

        var viewModel = _serviceProvider.GetRequiredService<TextReaderViewModel>();
        BindingContext = viewModel;
        viewModel.Load(path);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (BindingContext is TextReaderViewModel viewModel)
            viewModel.Unload();
    }
}