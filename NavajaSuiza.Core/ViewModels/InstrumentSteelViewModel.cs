using System.Collections.ObjectModel;
using System.Diagnostics;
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
        var total = Stopwatch.StartNew();
        try
        {
            IsDropD = value;                // toggle visual instantáneo (no espera audio)

            var swRebuild = Stopwatch.StartNew();
            Rebuild(value);                 // swap solo la cuerda del grave in situ; no reconstruye el resto
            swRebuild.Stop();
            _logger.LogInformation("[DropD] Rebuild {ms} ms", swRebuild.ElapsedMilliseconds);

            _ = InstrumentAudioService.StopAllStringAsync();   // STOP al final; NO bloquea re-habilitar (tu requisito + perf)
        }
        finally
        {
            total.Stop();
            _logger.LogInformation("[DropD] total {ms} ms", total.ElapsedMilliseconds);
            _isProcessing = false;
            IsDropDEnabled = true;          // re-habilita inmediato, no espera STOP
        }
    }

    private void Rebuild(bool dropD)
    {
        // Drop D -> grave = D2; Standard -> grave = E2. Mismo lugar; sin re-renderizar las otras 5 ni `IsVisible`.
        var keepNote = dropD ? "D2" : "E2";
        var removeNote = dropD ? "E2" : "D2";

        var remove = InstrumentStrings.FirstOrDefault(s => s.Note == removeNote);
        if (remove is not null)
            InstrumentStrings.Remove(remove);

        if (InstrumentStrings.FirstOrDefault(s => s.Note == keepNote) is null)
        {
            var template = _allConfig.FirstOrDefault(s => s.Note == keepNote);
            if (template is not null)
                InstrumentStrings.Insert(0, template);
        }
    }
}
