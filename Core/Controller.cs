using System;
using System.Drawing;
using System.IO;
using System.Threading;

namespace Victus
{
    public enum Error { Usage = 2, Missing, Ambiguous, InvalidSdk, Unsupported, Busy, Duplicate, Refused, Failure }

    public sealed class Problem : Exception
    {
        public readonly Error Code;
        public Problem(Error code, string message) : base(message) { Code = code; }
    }

    public class HardwareInfo
    {
        public bool Supported, On, LightBar;
        public string Keyboard;
        public bool Compatible { get { return Supported && Keyboard == "OneZoneWithNumpad"; } }
    }

    public interface ILighting
    {
        HardwareInfo Query();
        bool Set(Color[] slots);
    }

    public sealed class MockLighting : ILighting
    {
        public HardwareInfo Info = new HardwareInfo { Supported = true, Keyboard = "OneZoneWithNumpad", On = true };
        public Color[] Last;
        public bool Result = true;
        public int Calls;
        public HardwareInfo Query() { return Info; }
        public bool Set(Color[] slots) { Calls++; Last = slots; return Result; }
    }

    public interface ILampSession
    {
        bool Ready { get; }
        void Send(Color color);
    }

    public sealed class Controller
    {
        readonly string mutexName, state;
        readonly Func<DateTime> utcNow;

        public Controller(string mutexName, string state, Func<DateTime> utcNow)
        {
            this.mutexName = mutexName;
            this.state = state;
            this.utcNow = utcNow;
        }

        public static Controller Physical()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return new Controller(@"Global\VictusRGB.HP", Path.Combine(root, "VictusRGB", "HP.state"),
                () => DateTime.UtcNow);
        }

        public void Run(Func<ILighting> open, Color? color, Action<HardwareInfo> report)
        {
            Run(open, color, report, CancellationToken.None);
        }

        public void Run(Func<ILighting> open, Color? color, Action<HardwareInfo> report, CancellationToken token)
        {
            Exclusive(() =>
            {
                token.ThrowIfCancellationRequested();
                var backend = open();
                var info = backend.Query();
                report(info);
                if (!info.Compatible)
                    throw new Problem(Error.Unsupported, "Requires lighting support and OneZoneWithNumpad.");
                if (!color.HasValue) return;
                var c = color.Value;
                token.ThrowIfCancellationRequested();
                Reserve(c);
                token.ThrowIfCancellationRequested();
                if (!backend.Set(new[] { c, c, c, c }))
                    throw new Problem(Error.Refused, "SetZoneColors returned false.");
            });
        }

        public void TestLamp(ILampSession lamp, Color color, CancellationToken token)
        {
            Exclusive(() =>
            {
                token.ThrowIfCancellationRequested();
                if (!lamp.Ready) throw new Problem(Error.Refused, "LampArray unavailable.");
                Reserve(color);
                token.ThrowIfCancellationRequested();
                if (!lamp.Ready) throw new Problem(Error.Refused, "LampArray access lost.");
                token.ThrowIfCancellationRequested();
                lamp.Send(color);
            });
        }

        void Exclusive(Action action)
        {
            using (var mutex = new Mutex(false, mutexName))
            {
                try
                {
                    if (!mutex.WaitOne(0)) throw new Problem(Error.Busy, "Another request is active.");
                }
                catch (AbandonedMutexException) { /* Ownership has transferred to us. */ }
                try { action(); }
                finally { mutex.ReleaseMutex(); }
            }
        }

        // Record attempts before either physical backend, including failures with unknown device state.
        void Reserve(Color color)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(state));
            long now = utcNow().Ticks;
            using (var file = new FileStream(state, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                if (file.Length != 0)
                {
                    if (file.Length != 12) throw new InvalidDataException();
                    var input = new BinaryReader(file);
                    var age = TimeSpan.FromTicks(checked(now - input.ReadInt64()));
                    int last = input.ReadInt32();
                    if (age < TimeSpan.Zero) throw new Problem(Error.Busy, "Check the system clock.");
                    if (last == color.ToArgb() && age.TotalSeconds < 30)
                        throw new Problem(Error.Duplicate, "Identical request within 30 seconds.");
                    if (age.TotalSeconds < 5)
                        throw new Problem(Error.Busy, "Wait at least five seconds between attempts.");
                }
                file.Position = 0;
                var output = new BinaryWriter(file);
                output.Write(now);
                output.Write(color.ToArgb());
                file.Flush(true);
            }
        }
    }
}
