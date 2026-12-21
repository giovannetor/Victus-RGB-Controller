using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;

namespace Victus
{
    public sealed class Options
    {
        public string Command, Path;
        public bool Mock;
        public Color? Color;
        public Animation Animation;
        public string Diagnostic;
        public bool Probe;
        public const string Usage = "Victus.Cli help | info | diagnose | set R G B  [--mock | --sdk DLL_PATH]\n" +
            "Victus.Cli diagnose native | diagnose windows [--probe] (probe may affect lighting priority)\n" +
            "Victus.Cli preview rainbow [seconds]\n" +
            "Victus.Cli preview breathing|pulse R G B [seconds]\n" +
            "Victus.Cli preview fade R G B R G B [seconds]\n" +
            "Preview is mock-only, 1 to 30 seconds (default 4). Ctrl+C stops.";

        static Color ParseColor(string[] args, int i)
        {
            return System.Drawing.Color.FromArgb(Channel(args[i]), Channel(args[i+1]), Channel(args[i+2]));
        }

        static Animation ParseAnimation(string[] args)
        {
            if (args.Length < 2) throw Invalid();
            Effect effect;
            switch (args[1])
            {
                case "rainbow": effect = Effect.Rainbow; break;
                case "breathing": effect = Effect.Breathing; break;
                case "pulse": effect = Effect.Pulse; break;
                case "fade": effect = Effect.Fade; break;
                default: throw Invalid();
            }
            int count = effect == Effect.Rainbow ? 2 : effect == Effect.Fade ? 8 : 5;
            if (args.Length != count && args.Length != count + 1) throw Invalid();
            int seconds = args.Length == count ? 4 : Channel(args[count]);
            if (seconds < 1 || seconds > 30) throw Invalid();
            return new Animation(effect, count >= 5 ? ParseColor(args, 2) : System.Drawing.Color.Empty,
                count == 8 ? ParseColor(args, 5) : System.Drawing.Color.Empty, seconds);
        }

        static Problem Invalid() { return new Problem(Error.Usage, Usage + " (RGB decimal 0..255)"); }

        static int Channel(string value)
        {
            byte channel;
            if (!byte.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out channel)) throw Invalid();
            return channel;
        }

        public static Options Parse(string[] args)
        {
            if (args.Length == 0) return new Options { Command = "help" };
            var o = new Options { Command = args[0] };
            int index = 1;
            switch (o.Command)
            {
                case "--help":
                case "-h":
                case "help":
                    if (args.Length != 1) throw Invalid();
                    o.Command = "help";
                    return o;
                case "preview":
                    o.Mock = true;
                    o.Animation = ParseAnimation(args);
                    return o;
                case "info": break;
                case "diagnose":
                    if (args.Length > 1 && (args[1] == "native" || args[1] == "windows"))
                    {
                        o.Diagnostic = args[1];
                        o.Probe = args.Length == 3 && args[2] == "--probe" && args[1] == "windows";
                        if (args.Length != 2 && !o.Probe) throw Invalid();
                        return o;
                    }
                    break;
                case "set":
                    if (args.Length < 4) throw Invalid();
                    o.Color = ParseColor(args, 1);
                    index = 4;
                    break;
                default: throw Invalid();
            }
            if (args.Length == index) return o;
            if (args.Length == index + 1 && args[index] == "--mock") o.Mock = true;
            else if (args.Length == index + 2 && args[index] == "--sdk" &&
                !string.IsNullOrWhiteSpace(args[index+1]) && !args[index+1].StartsWith("-"))
                o.Path = args[index+1];
            else throw Invalid();
            return o;
        }
    }

    public static class Program
    {
        static int Main(string[] args)
        {
            return Execute(args, path => Discovery.Open(path));
        }

        public static int Execute(string[] args, Func<string, ILighting> open)
        {
            var timer = Stopwatch.StartNew();
            int result = 0;
            try
            {
                var o = Options.Parse(args);
                if (o.Command == "help") { Console.WriteLine(Options.Usage); return 0; }
                if (o.Animation != null) return PreviewConsole.Play(o.Animation);
                if (o.Diagnostic != null)
                {
                    if (o.Diagnostic == "native") NativeReview.Report(Discovery.Installed(), Console.WriteLine);
                    else WindowsLighting.Report(o.Probe, Console.WriteLine);
                    return 0;
                }
                string mode = o.Mock ? "Mock" : "HP";
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "VictusRGB");
                var controller = !o.Mock ? Controller.Physical() : new Controller(@"Global\VictusRGB." + mode, Path.Combine(folder, mode + ".state"),
                    () => DateTime.UtcNow);
                Console.WriteLine("Backend={0}", mode);
                if (!o.Mock && o.Color.HasValue)
                {
                    if (Console.IsInputRedirected || Console.IsOutputRedirected)
                        throw new Problem(Error.Refused, "Use an interactive console for physical writes.");
                    Console.Write("Apply RGB {0} {1} {2} once? Type YES to confirm: ",
                        o.Color.Value.R, o.Color.Value.G, o.Color.Value.B);
                    if (Console.ReadLine() != "YES") throw new Problem(Error.Refused, "Cancelled.");
                }
                controller.Run(() => o.Mock ? new MockLighting() : open(o.Path), o.Color, info =>
                {
                    Console.WriteLine("Supported={0} Keyboard={1}", info.Supported, info.Keyboard);
                    if (o.Command == "diagnose")
                    {
                        Console.WriteLine("Source={0} Compatible={1} LiveEffects=disabled",
                            o.Mock ? "mock" : o.Path == null ? "package" : "override", info.Compatible);
                        if (info.Supported) Console.WriteLine("On={0} LightBarSupport={1}", info.On, info.LightBar);
                    }
                });
                if (o.Color.HasValue) Console.WriteLine("Backend accepted request. Verify the color visually.");
            }
            catch (Problem p)
            {
                result = (int)p.Code;
                Console.Error.WriteLine("{0}: {1}", p.Code, p.Message);
            }
            catch (Exception ex)
            {
                result = (int)Error.Failure;
                Console.Error.WriteLine("Failure: {0}", ex.GetBaseException().GetType().Name);
            }
            finally
            {
                Console.Error.WriteLine("{0:o} exit={1} elapsed_ms={2}", DateTime.UtcNow, result, timer.ElapsedMilliseconds);
            }
            return result;
        }
    }
}
