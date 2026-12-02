using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.ViewModels;

public partial class InstrumentSteelViewModel : InstrumentViewModelBase
{
    private readonly List<InstrumentStringData> _allConfig;

    public InstrumentSteelViewModel(
        ILogger<InstrumentSteelViewModel> logger,
        IInstrumentAudioService instrumentAudioService)
        : base(logger, instrumentAudioService, instrumentAudioService.GetSteelStringConfig())
    {
        _allConfig = InstrumentStrings.ToList();
        Rebuild(false);
    }

    [ObservableProperty]
    public partial bool IsDropD { get; set; }

    [ObservableProperty]
    public partial bool IsDropDEnabled { get; set; } = true;

    private bool _isProcessing;

    // Switch con Toggled (no usar Mode=TwoWay en IsToggled + OnXxxChanged)
    public async void HandleDropDToggled(bool value)
    {
        if (_isProcessing) return;          // no permite clicks reentrantes mientras procesa
        _isProcessing = true;
        IsDropDEnabled = false;             // deshabilita el botón
        try
        {
            IsDropD = value;                // one-way enlace refleja
            Rebuild(value);
            await InstrumentAudioService.StopAllStringAsync();   // misma acción que Detener; se espera
            await Task.Yield();             // deja asentar un turno antes de re-habilitar
        }
        finally
        {
            _isProcessing = false;
            IsDropDEnabled = true;          // re-habilita solo al terminar
        }
    }

    private void Rebuild(bool dropD)
    {
        var filtered = _allConfig
            .Where(s => !(s.Note == "E2" && dropD))     // Drop D -> quita E2
            .Where(s => !(s.Note == "D2" && !dropD))    // Standard -> quita D2
            .ToList();

        InstrumentStrings = new ObservableCollection<InstrumentStringData>(filtered);
    }
}
