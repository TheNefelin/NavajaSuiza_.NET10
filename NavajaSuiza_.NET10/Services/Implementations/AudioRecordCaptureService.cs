using NavajaSuiza.Core.Interfaces;
#if ANDROID
using Android.Media;
#endif

namespace NavajaSuiza_.NET10.Services.Implementations;

public class AudioRecordCaptureService : IAudioCaptureService
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public bool IsCapturing { get; private set; }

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

            IsCapturing = true;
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
                        if (read <= 0)
                            continue;

                        onBuffer(buffer, read);
                    }
                }
                finally
                {
                    try { record.Stop(); } catch { }
                    record.Release();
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
            if (!IsCapturing)
                return;

            IsCapturing = false;
            _cts?.Cancel();

#if ANDROID
            try { _record?.Stop(); } catch { }
#endif

            if (_readTask is not null)
            {
                try { await _readTask; } catch { }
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
    private static AudioRecord? CreateRecord(int sampleRate, int bufferBytes)
    {
        foreach (var source in new[] { AudioSource.Unprocessed, AudioSource.Mic })
        {
            try
            {
                var record = new AudioRecord(source, sampleRate, ChannelIn.Mono, Encoding.Pcm16bit, bufferBytes);
                if (record.State == global::Android.Media.State.Initialized)
                    return record;

                record.Release();
            }
            catch
            {
                // Se prueba la siguiente fuente de audio.
            }
        }

        return null;
    }
#endif
}
