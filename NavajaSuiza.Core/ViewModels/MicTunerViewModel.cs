using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace NavajaSuiza.Core.ViewModels;

public partial class MicTunerViewModel : BaseViewModel
{
    [ObservableProperty]
    public partial string Note { get; set; } = "--";

    [ObservableProperty]
    public partial int Cents { get; set; }

    [ObservableProperty]
    public partial double Frequency { get; set; }

    [ObservableProperty]
    public partial bool IsListening { get; set; }

    [RelayCommand]
    private void StartListening()
    {
        // Placeholder: la captura por micrófono se conecta en la fase de lógica.
        IsListening = true;
    }

    [RelayCommand]
    private void StopListening()
    {
        IsListening = false;
    }

    public override void Cleanup()
    {
        IsListening = false;
        base.Cleanup();
    }
}
