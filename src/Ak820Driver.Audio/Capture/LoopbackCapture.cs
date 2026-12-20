using System.Runtime.Versioning;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace Ak820Driver.Audio.Capture;

/// <summary>
/// Records what the default output device plays (WASAPI loopback) into a <see cref="SampleHistory"/>,
/// and restarts on the new device when the default output changes (headphones to speakers and back).
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class LoopbackCapture : IDisposable
{
    private const int CaptureBufferMilliseconds = 20;

    private readonly Lock gate = new();
    private readonly SampleHistory history;
    private readonly MMDeviceEnumerator deviceEnumerator = new();
    private readonly MMDeviceNotificationClient notifications;
    private WasapiRecorder? recorder;
    private int channels;
    private bool disposed;

    /// <param name="history">Where captured samples go.</param>
    public LoopbackCapture(SampleHistory history)
    {
        this.history = history;
        notifications = deviceEnumerator.CreateNotificationClient(false);
        notifications.DefaultDeviceChanged += OnDefaultDeviceChanged;
    }

    /// <summary>Raised after capture (re)starts, with the device's friendly name.</summary>
    public event Action<string>? DeviceStarted;

    /// <summary>Starts capturing the current default output device.</summary>
    public void Start()
    {
        lock (gate)
        {
            StartOnDefaultDevice();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
            StopRecorder();
        }

        notifications.DefaultDeviceChanged -= OnDefaultDeviceChanged;
        notifications.Dispose();
        deviceEnumerator.Dispose();
    }

    private void OnDefaultDeviceChanged(object? sender, DefaultDeviceChangedEventArgs eventArgs)
    {
        if (eventArgs.Flow != DataFlow.Render || eventArgs.Role != Role.Multimedia)
        {
            return;
        }

        // Endpoint callbacks must not block; restart on the thread pool.
        ThreadPool.QueueUserWorkItem(_ =>
        {
            lock (gate)
            {
                if (!disposed)
                {
                    StartOnDefaultDevice();
                }
            }
        });
    }

    private void StartOnDefaultDevice()
    {
        StopRecorder();
        var device = deviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        using var audioClient = device.CreateAudioClient();
        var mixFormat = audioClient.MixFormat;
        var floatFormat = WaveFormat.CreateIeeeFloatWaveFormat(mixFormat.SampleRate, mixFormat.Channels);

        recorder = new WasapiRecorderBuilder()
            .WithDevice(device)
            .WithLoopbackCapture()
            .WithFormat(floatFormat)
            .WithBufferLength(CaptureBufferMilliseconds)
            .Build();
        channels = floatFormat.Channels;
        history.Reset(floatFormat.SampleRate);
        recorder.DataAvailable += OnDataAvailable;
        recorder.StartRecording();
        DeviceStarted?.Invoke(device.FriendlyName);
    }

    private void StopRecorder()
    {
        if (recorder is null)
        {
            return;
        }

        recorder.DataAvailable -= OnDataAvailable;
        recorder.StopRecording();
        recorder.Dispose();
        recorder = null;
    }

    private void OnDataAvailable(ReadOnlySpan<byte> buffer, AudioClientBufferFlags flags, long devicePosition, long qpcPosition)
    {
        if (flags.HasFlag(AudioClientBufferFlags.Silent))
        {
            history.Append(new float[SampleDecoder.FrameCount(buffer.Length, channels)]);
            return;
        }

        history.Append(SampleDecoder.DownmixToMono(buffer, channels));
    }
}
