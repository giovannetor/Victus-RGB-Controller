using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace Victus
{
    internal static class PreviewConsole
    {
        [DllImport("kernel32.dll")]
        static extern IntPtr GetStdHandle(int handle);
        [DllImport("kernel32.dll")]
        static extern bool GetConsoleMode(IntPtr handle, out uint mode);
        [DllImport("kernel32.dll")]
        static extern bool SetConsoleMode(IntPtr handle, uint mode);

        public static int Play(Animation animation)
        {
            Console.WriteLine("Mock preview only. No HP access. Press Ctrl+C to stop.");
            var clock = new Stopwatch();
            var preview = new Preview(animation, new MockLighting(), () => clock.ElapsedMilliseconds);
            var handle = GetStdHandle(-11);
            uint original = 0;
            bool redirected = Console.IsOutputRedirected;
            bool ansi = !redirected && GetConsoleMode(handle, out original) &&
                SetConsoleMode(handle, original | 0x0005);
            var cancel = new CancellationTokenSource();
            ConsoleCancelEventHandler handler = (sender, e) => { e.Cancel = true; cancel.Cancel(); };
            try
            {
                Console.CancelKeyPress += handler;
                preview.TickAndDisplay(ansi, redirected);
                clock.Start();
                while (!preview.Finished)
                {
                    if (cancel.Token.WaitHandle.WaitOne(50))
                    {
                        preview.Stop();
                        break;
                    }
                    preview.TickAndDisplay(ansi, redirected);
                }
            }
            finally
            {
                if (ansi) SetConsoleMode(handle, original);
                Console.CancelKeyPress -= handler;
                if (!redirected) Console.WriteLine();
            }
            Console.WriteLine(cancel.IsCancellationRequested ? "Stopped." : "Complete.");
            cancel.Dispose();
            return 0;
        }

        static void TickAndDisplay(this Preview preview, bool ansi, bool redirected)
        {
            var frame = preview.Tick();
            if (!frame.HasValue) return;
            var c = frame.Value;
            if (!redirected) Console.Write('\r');
            if (ansi) Console.Write("\x1b[48;2;{0};{1};{2}m                        \x1b[0m ", c.R, c.G, c.B);
            Console.Write("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
            if (redirected) Console.WriteLine();
        }
    }
}
