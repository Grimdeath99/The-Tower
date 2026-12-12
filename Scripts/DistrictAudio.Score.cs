namespace VerticalDistrict.Game;

public partial class DistrictAudio
{
    // “After Five” — original 16-bar loop in D major, 75 BPM. Note numbers use middle C = 60.
    // Render once per visit so the arrangement doesn't depend on frame rate or simulation time.
    private static byte[] Compose(CancellationToken token)
    {
        int[][] harmony =
        {
            new[] { 43, 50, 59, 66 }, new[] { 42, 57, 61, 64 }, new[] { 40, 55, 62, 66 }, new[] { 45, 55, 59, 62 },
            new[] { 47, 54, 57, 62 }, new[] { 42, 52, 57, 61 }, new[] { 43, 50, 59, 66 }, new[] { 45, 52, 55, 62 },
            new[] { 38, 54, 61, 64 }, new[] { 40, 55, 62, 66 }, new[] { 42, 57, 59, 64 }, new[] { 47, 54, 57, 61 },
            new[] { 43, 50, 59, 66 }, new[] { 40, 55, 62, 66 }, new[] { 45, 55, 59, 62 }, new[] { 38, 54, 61, 64 }
        };
        const int beat = Rate * 60 / 75;
        var mix = new float[harmony.Length * 4 * beat * 2];

        void Tone(double start, double key, double length, double level, double pan, double attackSeconds, int decay)
        {
            token.ThrowIfCancellationRequested();
            int offset = 2 * (int)(start * beat);
            int samples = (int)(length * beat);
            double left = level * Math.Sqrt(.5 - .5 * pan), right = level * Math.Sqrt(.5 + .5 * pan);
            double attack = 1 / (attackSeconds * Rate), fade = 1d / samples;
            double pitch = 440 * Math.Pow(2, (key - 69) / 12);
            double step = Math.Tau * pitch / Rate;
            double factor = 2 * Math.Cos(step), wave = 0, last = -Math.Sin(step);
            for (int i = 0; i < samples; i++)
            {
                // Wrap the tails of the final notes into the opening chord for a seamless loop.
                if (offset >= mix.Length) offset = 0;
                double tail = 1 - i * fade;
                double value = wave * Math.Min(1, i * attack) * Math.Min(1, tail * 3);
                for (int p = 0; p < decay; p++) value *= tail;
                mix[offset++] += (float)(value * left);
                mix[offset++] += (float)(value * right);
                (wave, last) = (factor * wave - last, wave);
            }
        }

        // Soft bass, wide slow strings and a slightly detuned companion to each string voice.
        for (int bar = 0; bar < harmony.Length; bar++)
        {
            var chord = harmony[bar];
            Tone(bar * 4, chord[0], 4.7, .14, 0, .13, 1);
            Tone(bar * 4, chord[0] + 12, 3.8, .035, 0, .05, 2);
            for (int part = 1; part <= 3; part++)
            {
                double pan = (part - 2) * .59;
                Tone(bar * 4, chord[part], 5.6, .05, pan, .76, 1);
                Tone(bar * 4, chord[part] + .043, 5.6, .028, -pan, .95, 1);
            }
        }

        // A sparse electric piano line with short higher partials.
        (double At, int Key)[] phrase =
        {
            (.25, 69), (1.75, 66), (2.5, 62), (4.5, 64), (6.25, 61),
            (8, 59), (9.5, 62), (10.25, 66), (12, 64), (15.5, 57),
            (16, 62), (17.5, 66), (18.25, 69), (20.5, 68), (22, 64),
            (24.25, 66), (25.5, 62), (26.25, 59), (28, 57), (30.5, 61),
            (32, 64), (33.75, 69), (34.5, 73), (36.25, 71), (38, 66),
            (40, 64), (41.5, 61), (42.5, 59), (44.25, 62), (46, 66),
            (48, 69), (49.5, 66), (50.25, 62), (52, 59), (54.25, 55),
            (56, 57), (57.75, 61), (58.5, 64), (60, 62), (62.5, 57)
        };
        foreach (var (at, key) in phrase)
        {
            double pan = (key - 64) * .04;
            double level = key >= 69 ? .135 : .17;
            Tone(at, key, 4, level, pan, .015, 3);
            Tone(at, key + 12.02, 2.4, level * .28, -pan, .009, 4);
            Tone(at, key + 24.09, 1.6, level * .12, pan, .006, 5);
        }

        // Two quiet stereo reflections. The input is periodic, including across the loop boundary.
        var pcm = new byte[mix.Length * 2];
        for (int i = 0; i < mix.Length; i++)
        {
            if ((i & 65535) == 0) token.ThrowIfCancellationRequested();
            int early = (i + mix.Length - beat) % mix.Length;
            int late = (i + mix.Length - 2 * beat) % mix.Length;
            double value = mix[i] + .19 * mix[early ^ 1] + .08 * mix[late];
            short sample = (short)(Math.Clamp(value, -1, 1) * short.MaxValue);
            pcm[2 * i] = (byte)sample;
            pcm[2 * i + 1] = (byte)(sample >> 8);
        }
        return pcm;
    }
}
