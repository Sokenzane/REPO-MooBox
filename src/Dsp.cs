using System;

namespace MooBox
{
    /// <summary>
    /// The sound of the box: a reed, a tin body and a small grille. No Unity in here, so it runs on a worker thread
    /// and in the tests. Everything is mono, <see cref="Hz"/> samples a second, between -1 and 1.
    /// </summary>
    internal static class Dsp
    {
        internal const int Hz = 22050, TapeHz = 11025;
        const double Tau = 2 * Math.PI;

        // ---- Filters ----

        /// <summary>One second-order filter (the usual audio cookbook formulas).</summary>
        struct Biquad
        {
            double b0, b1, b2, a1, a2, z1, z2;

            static Biquad Make(double b0, double b1, double b2, double a0, double a1, double a2) =>
                new Biquad { b0 = b0 / a0, b1 = b1 / a0, b2 = b2 / a0, a1 = a1 / a0, a2 = a2 / a0 };

            internal static Biquad Low(double f, double q = .7071)
            {
                double w = Tau * f / Hz, c = Math.Cos(w), al = Math.Sin(w) / (2 * q);
                return Make((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + al, -2 * c, 1 - al);
            }

            internal static Biquad High(double f, double q = .7071)
            {
                double w = Tau * f / Hz, c = Math.Cos(w), al = Math.Sin(w) / (2 * q);
                return Make((1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + al, -2 * c, 1 - al);
            }

            /// <summary>Lets one tone through, at the same level.</summary>
            internal static Biquad Peak(double f, double width)
            {
                double w = Tau * f / Hz, al = Math.Sin(w) / (2 * f / width);
                return Make(al, 0, -al, 1 + al, -2 * Math.Cos(w), 1 - al);
            }

            internal double Run(double x)
            {
                double y = b0 * x + z1;
                z1 = b1 * x - a1 * y + z2;
                z2 = b2 * x - a2 * y;
                return y;
            }
        }

        static double[] Through(double[] x, params Biquad[] chain)
        {
            var y = new double[x.Length];
            for (int i = 0; i < y.Length; i++)
            {
                double v = x[i];
                for (int k = 0; k < chain.Length; k++) v = chain[k].Run(v);
                y[i] = v;
            }
            return y;
        }

        static double[] Band(double[] x, double low, double high) => Through(x, Biquad.High(low), Biquad.Low(high));

        static double[] Narrow(double[] x, double low, double high)
        {
            double middle = Math.Sqrt(low * high), width = (high - low) / .644;
            return Through(x, Biquad.Peak(middle, width), Biquad.Peak(middle, width));
        }

        /// <summary>How loud it is, smoothed over some milliseconds.</summary>
        static double[] Loudness(double[] x, double ms)
        {
            double k = 1 - Math.Exp(-Tau * (500 / ms) / Hz), v = 0;
            var y = new double[x.Length];
            for (int i = 0; i < y.Length; i++) { v += k * (x[i] * x[i] - v); y[i] = Math.Sqrt(v); }
            return y;
        }

        // ---- Helpers ----

        static double[] Noise(int n, int seed)
        {
            var r = new Random(seed);
            var y = new double[n];
            for (int i = 0; i < n; i++) y[i] = Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(Tau * r.NextDouble());
            return y;
        }

        /// <summary>A curve through points spread between 0 and 1.</summary>
        static double Curve(double t, double[] xs, double[] ys)
        {
            if (t <= xs[0]) return ys[0];
            for (int i = 1; i < xs.Length; i++)
                if (t <= xs[i]) return ys[i - 1] + (ys[i] - ys[i - 1]) * (t - xs[i - 1]) / (xs[i] - xs[i - 1]);
            return ys[ys.Length - 1];
        }

        static double Max(double[] x) { double m = 1e-9; foreach (double v in x) m = Math.Max(m, Math.Abs(v)); return m; }
        static double Rms(double[] x) { double s = 1e-12; foreach (double v in x) s += v * v; return Math.Sqrt(s / Math.Max(1, x.Length)); }
        static double[] To(double[] x, double peak) { double k = peak / Max(x); for (int i = 0; i < x.Length; i++) x[i] *= k; return x; }

        // ---- The box ----

        /// <summary>The reed: a buzz whose pitch is never quite steady.</summary>
        static double[] Reed(int n, Func<double, double> pitch, int seed)
        {
            var wobble = Through(Noise(n, seed), Biquad.Low(18));
            double k = .012 / Rms(wobble), phase = 0;
            var y = new double[n];
            for (int i = 0; i < n; i++)
            {
                phase += pitch((double)i / n) * (1 + k * wobble[i]) / Hz;
                phase -= Math.Floor(phase);
                double open = phase < .32 ? Math.Sin(Math.PI * phase / .32) : 0;
                y[i] = open * open - .16 + .5 * Math.Exp(-phase * 14) - .036;
            }
            return y;
        }

        /// <summary>What the tin body and its grille do to any sound.</summary>
        static double[] Can(double[] x)
        {
            Biquad a = Biquad.Peak(540, 130), b = Biquad.Peak(1180, 190), c = Biquad.Peak(2250, 300);
            var y = new double[x.Length];
            for (int i = 0; i < y.Length; i++) y[i] = .55 * x[i] + 1.5 * a.Run(x[i]) + 1.1 * b.Run(x[i]) + .7 * c.Run(x[i]);
            y = To(Band(y, 330, 3100), 1);
            for (int i = 0; i < y.Length; i++) y[i] = Math.Tanh(2.3 * y[i]) / .98;
            return Through(y, Biquad.Low(3400));
        }

        /// <summary>The weight reaching the end of the tube, then the sound, with soft ends.</summary>
        static float[] Finish(double[] body, double knock, double level)
        {
            int hit = (int)(.09 * Hz), n = hit + body.Length, soft = Hz / 100;
            var noise = Noise(hit, 5);
            var y = new float[n];
            for (int i = 0; i < hit; i++)
            {
                double t = (double)i / Hz;
                y[i] = (float)(knock * .5 * (Math.Sin(Tau * 310 * t) * Math.Exp(-t * 70) + .5 * Math.Sin(Tau * 1270 * t) * Math.Exp(-t * 110) + .4 * noise[i] * Math.Exp(-t * 260)));
            }
            for (int i = 0; i < body.Length; i++)
                y[hit + i] = (float)(level * body[i] * Math.Min(1, Math.Min(i, body.Length - 1 - i) / (double)soft));
            for (int i = 0; i < n; i++) y[i] = Math.Max(-1, Math.Min(1, y[i]));
            return y;
        }

        /// <summary>The samples of a 16-bit mono WAV file at <see cref="Hz"/> (assets/moo.wav, a real moo box).</summary>
        internal static float[] Wav(byte[] file)
        {
            var x = new float[(file.Length - 44) / 2];
            for (int i = 0; i < x.Length; i++) x[i] = BitConverter.ToInt16(file, 44 + 2 * i) / 32768f;
            return x;
        }

        /// <summary>The bellows filling up again.</summary>
        internal static float[] Wheeze()
        {
            int n = (int)(.55 * Hz);
            var y = Band(Noise(n, 9), 900, 2600);
            for (int i = 0; i < n; i++)
                y[i] *= Math.Pow(Math.Sin(Math.PI * i / n), .7) * (1 + .4 * Math.Sin(Tau * 31 * i / Hz));
            return Finish(To(y, 1), .25, .42);
        }

        /// <summary>The weight starts slowly, runs, then loses its breath: the pitch follows.</summary>
        static double[] Sag(double[] x)
        {
            int n = (int)(x.Length * 1.12);
            double[] at = { 0, .08, .2, .65, 1 }, speed = { .80, 1, 1.06, 1, .70 };
            var place = new double[n];
            double sum = 0;
            for (int i = 0; i < n; i++) place[i] = sum += Curve((double)i / n, at, speed);
            var y = new double[n];
            for (int i = 0; i < n; i++)
            {
                double p = place[i] / sum * (x.Length - 1);
                int k = Math.Min((int)p, x.Length - 2);
                y[i] = x[k] + (x[k + 1] - x[k]) * (p - k);
            }
            return y;
        }

        /// <summary>Seconds a tape lasts once played by the box.</summary>
        internal static float Played(int tapeSamples) => tapeSamples / (float)TapeHz * 1.12f + .09f;

        /// <summary>A recording as the box plays it. "cow": the voice shapes the moo; else the voice itself, stuck in the tin.</summary>
        internal static float[] Box(float[] tape, bool cow)
        {
            var y = new double[tape.Length * (Hz / TapeHz)];
            if (y.Length < 64) return new float[64];
            for (int i = 0; i < y.Length; i++)
            {
                int k = i / 2;
                y[i] = (i & 1) == 0 || k + 1 >= tape.Length ? tape[k] : .5 * (tape[k] + tape[k + 1]);
            }
            y = Sag(y);
            return Finish(To(Can(cow ? Speak(y) : Squeeze(y)), 1), .35, .85);
        }

        static double[] Squeeze(double[] v)
        {
            int n = v.Length;
            var y = To(Band(v, 200, 3600), 1);
            var loud = Loudness(y, 8);
            var buzz = Reed(n, _ => 185, 4);
            var air = Band(Noise(n, 6), 700, 3000);
            for (int i = 0; i < n; i++)
                y[i] = y[i] / (loud[i] + .1) * .35 * (1 + .16 * Math.Sin(Tau * 23 * i / Hz)) + .1 * buzz[i] * Math.Min(1, loud[i] * 6) + .018 * air[i];
            return y;
        }

        static double[] Speak(double[] v)
        {
            int n = v.Length;
            const int bands = 18;
            double[] at = { 0, .1, .3, .65, 1 }, pitch = { 165, 215, 236, 205, 125 };
            v = To(v, 1);
            var reed = Reed(n, u => Curve(u, at, pitch), 4);
            var hiss = Noise(n, 8);
            for (int i = 0; i < n; i++) reed[i] += .03 * hiss[i];
            var y = new double[n];
            for (int b = 0; b < bands; b++)
            {
                double low = 180 * Math.Pow(4200 / 180.0, b / (double)bands), high = 180 * Math.Pow(4200 / 180.0, (b + 1) / (double)bands);
                var carrier = Narrow(reed, low, high);
                var loud = Loudness(Narrow(v, low, high), 14);
                double k = Math.Pow(high / 800, .25) / Rms(carrier);
                for (int i = 0; i < n; i++) y[i] += carrier[i] * loud[i] * k;
            }
            To(y, 1);
            var s = Band(hiss, 2600, 4500);
            var sharp = Loudness(Band(v, 3000, 5000), 8);
            var plain = To(Band(v, 300, 3000), 1);
            for (int i = 0; i < n; i++) y[i] += .8 * s[i] * sharp[i] + .1 * plain[i];
            return y;
        }

        // ---- The tape: what travels between players ----

        /// <summary>
        /// Cuts the silence around a recording and brings it to 11 kHz, 8 bits. Null when there was nothing to hear.
        /// </summary>
        internal static byte[] Record(float[] x, int hz)
        {
            if (hz <= 0 || x.Length < hz / 10) return null;
            // Slow rumble and the microphone's own offset would pass for a voice.
            var y = new double[x.Length];
            double keep = Math.Exp(-Tau * 90 / hz), last = x[0], v = 0;
            for (int i = 0; i < y.Length; i++) { v = keep * (v + x[i] - last); last = x[i]; y[i] = v; }
            double peak = Max(y);
            if (peak < .008) return null;
            int a = 0, b = y.Length - 1, room = hz / 20;
            double gate = Math.Max(.005, peak * .06);
            while (a < b && Math.Abs(y[a]) < gate) a++;
            while (b > a && Math.Abs(y[b]) < gate) b--;
            a = Math.Max(0, a - room);
            b = Math.Min(y.Length - 1, b + room);
            // Each kept sample is the average of the ones it stands for, enough to avoid harsh aliasing.
            int n = (int)((long)(b - a) * TapeHz / hz);
            if (n < TapeHz / 12) return null;
            double step = hz / (double)TapeHz;
            var tape = new byte[n];
            for (int i = 0; i < n; i++)
            {
                double from = a + i * step - step * .5, sum = 0, weight = 0;
                for (int k = Math.Max(0, (int)Math.Floor(from)); k <= Math.Min(y.Length - 1, (int)Math.Ceiling(from + 2 * step)); k++)
                {
                    double w = Math.Max(0, 1 - Math.Abs(k - (from + step * .5)) / Math.Max(1, step));
                    sum += w * y[k]; weight += w;
                }
                tape[i] = Encode(weight > 0 ? sum / weight / peak * .95 : 0);
            }
            return tape;
        }

        static byte Encode(double x)
        {
            double a = Math.Log(1 + 255 * Math.Min(1, Math.Abs(x))) / Math.Log(256);
            return (byte)(128 + Math.Sign(x) * (int)Math.Round(a * 127));
        }

        internal static float[] Decode(byte[] tape)
        {
            var x = new float[tape.Length];
            for (int i = 0; i < x.Length; i++)
            {
                int c = tape[i] - 128;
                x[i] = (float)(Math.Sign(c) * (Math.Pow(256, Math.Min(1, Math.Abs(c) / 127.0)) - 1) / 255);
            }
            return x;
        }

        /// <summary>A number that is the same on every computer for the same tape, never 0.</summary>
        internal static int Mark(byte[] tape, bool cow)
        {
            unchecked
            {
                uint h = cow ? 2166136261u : 84696351u;
                foreach (byte b in tape) h = (h ^ b) * 16777619u;
                return h == 0 ? 1 : (int)h;
            }
        }

        /// <summary>Mouth opening over time, one value every 1/50 s.</summary>
        internal static float[] Mouth(float[] x)
        {
            const int step = Hz / 50;
            var y = new float[x.Length / step + 1];
            float top = .001f;
            for (int i = 0; i < y.Length; i++)
            {
                double s = 0;
                int from = i * step, to = Math.Min(x.Length, from + step);
                for (int k = from; k < to; k++) s += x[k] * x[k];
                y[i] = to > from ? (float)Math.Sqrt(s / (to - from)) : 0;
                top = Math.Max(top, y[i]);
            }
            for (int i = 0; i < y.Length; i++) y[i] = Math.Min(1, y[i] / top * 1.1f);
            return y;
        }

        /// <summary>A robot babble ("ba-do-ba-wi"), to try the recording without a microphone.</summary>
        internal static float[] Babble()
        {
            const int hz = Hz;
            double[][] vowels = { new[] { 730.0, 1090, 2440 }, new[] { 400.0, 800, 2600 }, new[] { 730.0, 1090, 2440 }, new[] { 300.0, 2200, 2950 } };
            int each = (int)(.3 * hz), n = each * vowels.Length;
            var y = new float[n];
            double phase = 0;
            for (int s = 0; s < vowels.Length; s++)
            {
                Biquad a = Biquad.Peak(vowels[s][0], 80), b = Biquad.Peak(vowels[s][1], 100), c = Biquad.Peak(vowels[s][2], 160);
                for (int i = 0; i < each; i++)
                {
                    double u = (double)i / each;
                    phase += (125 + 25 * Math.Sin(Math.PI * u) - 8 * s) / hz;
                    phase -= Math.Floor(phase);
                    double saw = 1 - 2 * phase;
                    y[s * each + i] = (float)((a.Run(saw) + .7 * b.Run(saw) + .35 * c.Run(saw)) * Math.Pow(Math.Sin(Math.PI * Math.Min(1, u * 1.08)), .5) * .6);
                }
            }
            return y;
        }
    }
}
