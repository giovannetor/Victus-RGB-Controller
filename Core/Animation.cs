using System;
using System.Drawing;

namespace Victus
{
    public enum Effect { Rainbow, Breathing, Pulse, Fade }

    public sealed class Animation
    {
        static readonly Color[] Wheel = { Color.Red, Color.Yellow, Color.Lime, Color.Cyan,
            Color.Blue, Color.Magenta, Color.Red };

        readonly Effect effect;
        readonly Color start, end;
        public readonly int DurationMs;

        public Animation(Effect effect, Color start, Color end, int seconds)
        {
            if (!Enum.IsDefined(typeof(Effect), effect)) throw new ArgumentOutOfRangeException("effect");
            if (seconds < 1 || seconds > 30) throw new ArgumentOutOfRangeException("seconds");
            this.effect = effect;
            this.start = start;
            this.end = end;
            DurationMs = seconds * 1000;
        }

        static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t + 0.5),
                                  (int)(a.G + (b.G - a.G) * t + 0.5),
                                  (int)(a.B + (b.B - a.B) * t + 0.5));
        }

        public Color Sample(long milliseconds)
        {
            if (milliseconds < 0) throw new ArgumentOutOfRangeException("milliseconds");
            double t = Math.Min(milliseconds, DurationMs) / (double)DurationMs;
            switch (effect)
            {
                case Effect.Rainbow:
                    double hue = 6 * t;
                    int sector = Math.Min(5, (int)hue);
                    return Mix(Wheel[sector], Wheel[sector + 1], hue - sector);
                case Effect.Breathing:
                    double amplitude = Math.Sin(Math.PI * t);
                    return Mix(Color.Black, start, amplitude * amplitude);
                case Effect.Pulse:
                    return Mix(Color.Black, start, Math.Max(0, 1 - Math.Abs(4 * t - 1)));
                default:
                    return Mix(start, end, t);
            }
        }
    }

    // One finite preview. A late tick samples the present instead of replaying missed frames.
    public sealed class Preview
    {
        readonly Animation animation;
        readonly MockLighting mock;
        readonly Func<long> elapsedMs;
        long previous = -1;
        Color? last;
        public bool Finished { get; private set; }

        public Preview(Animation animation, MockLighting mock, Func<long> elapsedMs)
        {
            this.animation = animation;
            this.mock = mock;
            this.elapsedMs = elapsedMs;
        }

        public void Stop() { Finished = true; }

        public Color? Tick()
        {
            if (Finished) return null;
            long time = elapsedMs();
            if (time < 0 || time < previous)
            {
                Stop();
                throw new InvalidOperationException("Preview clock moved backwards.");
            }
            previous = time;
            if (time >= animation.DurationMs) Stop();
            Color color = animation.Sample(time);
            if (last == color) return null;
            if (!mock.Set(new[] { color, color, color, color }))
            {
                Stop();
                throw new Problem(Error.Refused, "Mock preview failed.");
            }
            last = color;
            return color;
        }
    }
}
