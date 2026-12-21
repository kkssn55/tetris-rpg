using System;
using Starlit.Core;

namespace Starlit.View
{
    // Short procedural cues with a decaying second harmonic. No external audio files.
    public static class Chimes
    {
        public const int Rate = 22050;

        public static float[] Synthesize(Cue cue)
        {
            switch (cue)
            {
                case Cue.Tap: return Notes(.07, .09, 700);
                case Cue.Shot: return Notes(.11, .09, 554);
                case Cue.Critical: return Notes(.105, .11, 554, 1108);
                case Cue.Hurt: return Notes(.10, .13, 165, 110);
                case Cue.Blocked: return Notes(.12, .13, 294, 440);
                case Cue.Defeated: return Notes(.10, .09, 392, 262);
                case Cue.Collected: return Notes(.12, .12, 830, 1244);
                case Cue.BoardOpened: return Notes(.16, .15, 440, 554, 659, 880);
                case Cue.Placed: return Notes(.10, .15, 330);
                case Cue.Cleared: return Notes(.115, .16, 659, 830, 988);
                case Cue.Triple: return Notes(.15, .20, 440, 659, 880, 1109, 1319, 1760);
                case Cue.Cast: return Notes(.18, .20, 262, 523, 659, 784);
                case Cue.Upgrade: return Notes(.14, .12, 659, 880, 1109);
                case Cue.Boss: return Notes(.27, .22, 147, 110, 147);
                case Cue.Win: return Notes(.24, .20, 523, 659, 784, 1047, 988, 1175, 1568);
                case Cue.Loss: return Notes(.29, .17, 440, 370, 294, 220);
                default: return null;
            }
        }

        private static float[] Notes(double seconds, double volume, params int[] hz)
        {
            int samples = (int)(seconds * Rate);
            var pcm = new float[samples * (hz.Length + 1)];
            for (int n = 0; n < hz.Length; n++)
            {
                double step = hz[n] * 2 * Math.PI / Rate;
                for (int j = 0; j < samples * 2; j++)
                {
                    double t = (double)j / samples;
                    double gain = Math.Min(1, j / 82.0) * Math.Exp(-3.6 * t) * (1 - t * .5);
                    double wave = Math.Sin(step * j) + .34 * Math.Sin(step * j * 2) * Math.Exp(-6 * t);
                    pcm[n * samples + j] += (float)(wave * volume * gain);
                }
            }
            return pcm;
        }
    }
}
