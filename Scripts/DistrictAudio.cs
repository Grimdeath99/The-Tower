using Godot;

namespace VerticalDistrict.Game;

/// <summary>Scene-owned players. Apply the saved bus levels before starting playback.</summary>
public partial class DistrictAudio : Node
{
    private const int Rate = 22050;
    private readonly AudioStreamPlayer _interface = new() { Name = "InterfaceCue", Bus = "Interface" };
    private readonly AudioStreamPlayer _effects = new() { Name = "EffectsCue", Bus = "Effects" };
    private readonly AudioStreamPlayer _preview = new() { Name = "TestCue", Bus = "Effects" };
    private AudioStreamPlayer? _music;
    private readonly Dictionary<(int Frequency, int Duration), AudioStreamWav> _cues = new();
    private ulong _nextFocus, _nextEffect;
    private Task<byte[]>? _score;
    private CancellationTokenSource? _stop;

    public bool MusicPlaying => _music?.Playing == true;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        AddChild(_interface);
        AddChild(_effects);
        AddChild(_preview);
        SetProcess(_score != null);
    }

    public void StartTitleMusic()
    {
        if (_score != null || _music?.Stream != null) return;
        _stop = new CancellationTokenSource();
        var token = _stop.Token;
        // The worker touches only plain sample buffers. No callbacks survive scene exit.
        _score = Task.Run(() => Compose(token), token);
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        if (_score is not { IsCompleted: true } score) return;
        SetProcess(false);
        _score = null;
        _stop?.Dispose();
        _stop = null;
        if (!score.IsCompletedSuccessfully)
        {
            if (score.IsFaulted) GD.PushWarning("Unable to play title music. " + score.Exception?.GetBaseException().Message);
            return;
        }
        if (_music == null)
        {
            _music = new AudioStreamPlayer { Name = "TitleMusic", Bus = "Music" };
            AddChild(_music);
        }
        _music.Stream = new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Stereo = true,
            Data = score.Result, LoopMode = AudioStreamWav.LoopModeEnum.Forward, LoopEnd = score.Result.Length / 4
        };
        _music.Play();
    }

    public void StopTitleMusic()
    {
        SetProcess(false);
        _stop?.Cancel();
        _stop?.Dispose();
        _stop = null;
        _score = null;
        if (_music == null) return;
        _music.Stop();
        _music.Stream = null;
    }

    public void StopAll()
    {
        StopTitleMusic();
        _interface.Stop();
        _interface.Stream = null;
        _effects.Stop();
        _effects.Stream = null;
        StopTest();
        _cues.Clear();
    }

    public override void _ExitTree() => StopAll();

    public void PlayCue(int frequency) => PlayTone(_effects, frequency, 150, 6500);
    public void PlayFocus() => PlayTone(_interface, 587, 70, 3500);
    public void PlayAccept() => PlayTone(_interface, 880, 175, 5300, priority: true);

    // Audition the construction cue on its actual bus without interrupting gameplay voices.
    public void PlayTest() => PlayTone(_preview, 660, 150, 6500);
    public void StopTest()
    {
        _preview.Stop();
        _preview.Stream = null;
    }

    private void PlayTone(AudioStreamPlayer player, int frequency, int durationMs, int amplitude, bool priority = false)
    {
        ulong now = Time.GetTicksMsec();
        if (player != _preview)
        {
            ref ulong next = ref (player == _interface ? ref _nextFocus : ref _nextEffect);
            if (!priority && now < next) return;
            next = now + (ulong)durationMs;
        }
        if (!_cues.TryGetValue((frequency, durationMs), out var tone))
        {
            int samples = Rate * durationMs / 1000;
            var data = new byte[samples * 2];
            for (int i = 0; i < samples; i++)
            {
                double f = Math.Tau * frequency * i / Rate;
                double decay = 1d - (double)i / samples;
                double wave = Math.Sin(f) + (priority ? .4 * Math.Sin(f * 2 / 3) : 0);
                short sample = (short)(wave * amplitude * Math.Min(1, i / 65d) * decay * decay);
                data[2 * i] = (byte)sample;
                data[2 * i + 1] = (byte)(sample >> 8);
            }
            tone = new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Data = data };
            _cues.Add((frequency, durationMs), tone);
        }
        player.Stream = tone;
        player.Play();
    }
}
