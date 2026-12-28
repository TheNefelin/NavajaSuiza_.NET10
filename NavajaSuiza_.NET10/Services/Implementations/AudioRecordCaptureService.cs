using Microsoft.Extensions.Logging;
using NavajaSuiza.Core.Interfaces;
#if ANDROID
using Android.Media;
#endif

namespace NavajaSuiza_.NET10.Services.Implementations;

public class AudioRecordCaptureService : IAudioCaptureService
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly ILogger<AudioRecordCaptureService> _logger;
    private volatile bool _isCapturing;

    public bool IsCapturing => _isCapturing;

    public event EventHandler? CaptureFailed;

    public AudioRecordCaptureService(ILogger<AudioRecordCaptureService> logger) => _logger = logger;

#if ANDROID
    private AudioRecord? _record;
#endif
    private CancellationTokenSource? _cts;
    private Task? _readTask;

    public async Task<bool> StartAsync(int sampleRate, Action<short[], int> onBuffer)
    {
        await _gate.WaitAsync();
        try
        {
            if (IsCapturing)
                return true;

            var status = await Permissions.RequestAsync<Permissions.Microphone>();
            if (status != PermissionStatus.Granted)
                return false;

#if ANDROID
            var minBuffer = AudioRecord.GetMinBufferSize(sampleRate, ChannelIn.Mono, Encoding.Pcm16bit);
            if (minBuffer <= 0)
                return false;

            var bufferSamples = Math.Max(minBuffer / 2, sampleRate / 10);

            var record = CreateRecord(sampleRate, bufferSamples * 2);
            if (record is null)
                return false;

            _record = record;
            record.StartRecording();
            if (record.RecordingState != RecordState.Recording)
            {
                record.Release();
                _record = null;
                return false;
            }

            _isCapturing = true;
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            _readTask = Task.Run(() =>
            {
                var buffer = new short[bufferSamples];
                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        var read = record.Read(buffer, 0, buffer.Length);
                        if (read < 0)
                        {
                            if (token.IsCancellationRequested)
                                break;

                            throw new InvalidOperationException($"AudioRecord.Read devolvió el error {read}.");
                        }

                        if (read == 0)
                        {
                            Thread.Sleep(10);
                            continue;
                        }

                        onBuffer(buffer, read);
                    }
                }
                catch (Exception ex) when (!token.IsCancellationRequested)
                {
                    _isCapturing = false;
                    _logger.LogError(ex, "Falló la lectura de audio del afinador.");
                    try
                    {
                        CaptureFailed?.Invoke(this, EventArgs.Empty);
                    }
                    catch (Exception callbackException)
                    {
                        _logger.LogError(callbackException, "Falló el notificador de error de captura de audio.");
                    }
                }
                finally
                {
                    try
                    {
                        record.Stop();
                    }
                    catch (Exception ex) when (!token.IsCancellationRequested)
                    {
                        _logger.LogWarning(ex, "No se pudo detener AudioRecord después del fallo.");
                    }

                    try
                    {
                        record.Release();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "No se pudo liberar AudioRecord.");
                    }

                    _record = null;
                }
            }, token);

            await Task.CompletedTask;
            return true;
#else
            await Task.CompletedTask;
            return false;
#endif
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task StopAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (!IsCapturing && _readTask is null && _cts is null)
                return;

            _isCapturing = false;
            _cts?.Cancel();

#if ANDROID
            try
            {
                _record?.Stop();
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "AudioRecord ya estaba detenido durante la limpieza.");
            }
#endif

            if (_readTask is not null)
            {
                try
                {
                    await _readTask;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Falló la tarea de captura de audio durante la limpieza.");
                }
            }

            _cts?.Dispose();
            _cts = null;
            _readTask = null;
        }
        finally
        {
            _gate.Release();
        }
    }

#if ANDROID
    private AudioRecord? CreateRecord(int sampleRate, int bufferBytes)
    {
        foreach (var source in new[] { AudioSource.Unprocessed, AudioSource.Mic })
        {
            try
            {
                var record = new AudioRecord(source, sampleRate, ChannelIn.Mono, Encoding.Pcm16bit, bufferBytes);
                if (record.State == global::Android.Media.State.Initialized)
                    return record;

                _logger.LogWarning("AudioRecord no se inicializó para la fuente {AudioSource}; estado {AudioRecordState}.", source, record.State);
                record.Release();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudo crear AudioRecord para la fuente {AudioSource}.", source);
            }
        }

        return null;
    }
#endif
}
