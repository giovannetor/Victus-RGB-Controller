using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using Victus;

namespace Omen.OmenFourZoneLighting
{
    public enum KeyboardType { OneZoneWithNumpad }
    public static class Stub
    {
        public static bool Fail;
        public static bool IsLightingSupported()
        {
            if (Fail) Console.WriteLine("SDK exception: synthetic");
            return !Fail;
        }
        public static KeyboardType GetKeyboardType() { return KeyboardType.OneZoneWithNumpad; }
        public static bool IsTurnOn() { return true; }
        public static bool GetLightBarSupport() { return false; }
        public static bool SetZoneColors(Color[] colors) { return colors.Length == 4; }
    }
}

static class Tests
{
    static int passed;
    static void Check(bool ok)
    {
        if (!ok) throw new Exception("Assertion failed");
    }

    static void Test(string name, Action run)
    {
        run();
        Console.WriteLine("PASS " + name);
        passed++;
    }

    static void Expect(Error error, Action run)
    {
        try { run(); }
        catch (Problem p) { if (p.Code == error) return; throw; }
        throw new Exception("Expected " + error);
    }

    static void TestDiagnostics(string root)
    {
        Func<string, Options> parse = text => Options.Parse(text.Split(' '));
        Test("passive windows", () => {
            var o = parse("diagnose windows");
            Check(o.Diagnostic == "windows" && !o.Probe && !o.Color.HasValue);
        });
        Test("explicit probe", () => Check(parse("diagnose windows --probe").Probe));
        Test("native metadata", () => Check(parse("diagnose native").Diagnostic == "native"));
        Test("legacy diagnose", () => Check(parse("diagnose --mock").Diagnostic == null));
        foreach (var bad in new[] { "diagnose native --probe", "diagnose native --sdk path",
            "diagnose windows --mock", "diagnose windows --probe extra", "diagnose --probe", "info native" })
            Test("reject " + bad, () => Expect(Error.Usage, () => parse(bad)));
        Test("zero interfaces", () => Expect(Error.Missing, () => WindowsLighting.CheckCount(0, true)));
        Test("multiple interfaces", () => {
            WindowsLighting.CheckCount(2, false);
            Expect(Error.Ambiguous, () => WindowsLighting.CheckCount(2, true));
        });
        Test("redaction", () => {
            Check(WindowsLighting.Model(@"HID#VID_1234&PID_ABCD#private") == "1234:ABCD");
            Check(WindowsLighting.Model(@"HID#private") == "unknown");
        });
        Test("model requires OMEN virtual ancestry", () => {
            Check(WindowsLighting.RoutingHint(false, "0461:0001") == "unknown");
            Check(WindowsLighting.RoutingHint(true, "0461:0001") == "FourZoneKb");
            Check(WindowsLighting.RoutingHint(true, "0461:0003") == "FourZoneAniKb");
            Check(WindowsLighting.RoutingHint(true, "0000:0001") == "unknown");
        });
        Test("availability transitions", () => {
            int calls = 0, waits = 0;
            string summary = "";
            WindowsLighting.Observe(() => ++calls >= 4 && calls <= 8, () => waits++, s => summary = s);
            Check(calls == 13 && waits == 12 && summary == "Samples=13 Changes=2 FinalAvailable=False");
        });
        Test("availability stable", () => {
            string summary = "";
            WindowsLighting.Observe(() => true, () => {}, s => summary = s);
            Check(summary == "Samples=13 Changes=0 FinalAvailable=True");
        });
        Test("missing package", () => Expect(Error.Missing, () => NativeReview.Report(new string[0], s => {})));
        Test("ambiguous package", () => Expect(Error.Ambiguous, () =>
            NativeReview.Report(new[] { root, root }, s => {})));
        string fixture = Path.Combine(root, "fixture");
        string ui = Path.Combine(fixture, "LightStudio-ui");
        Directory.CreateDirectory(ui);
        Test("missing native files", () => Expect(Error.Missing, () =>
            NativeReview.Report(new[] { fixture }, s => {})));
        foreach (string file in new[] { "OmenLightingSDK.dll", "OmenFourZoneLighting.dll",
            "LightStudioHelper.exe", "Aurora.dll", "CommonLib.dll" })
            File.WriteAllText(Path.Combine(ui, file), "synthetic");
        Test("unknown DLL never trusted", () => {
            string report = "";
            Expect(Error.InvalidSdk, () => NativeReview.Report(new[] { fixture }, s => report += s));
            Check(!report.Contains(fixture) && !report.Contains("exports:") && report.Contains("unknown build"));
        });
    }

    public struct StubColor
    {
        public byte A, R, G, B;
        public static StubColor FromArgb(byte a, byte r, byte g, byte b)
        {
            return new StubColor { A = a, R = r, G = g, B = b };
        }
    }

    public sealed class StubArray
    {
        public int HardwareVendorId { get { return 0x461; } }
        public int HardwareProductId { get { return 1; } }
        public int LampCount { get { return 4; } }
        public string LampArrayKind { get { return "Scene"; } }
        public bool IsEnabled { get; set; }
        public bool IsConnected { get; set; }
        public bool IsAvailable { get; set; }
        public int Calls;
        public Action<object, object> Handler;
        public int add_AvailabilityChanged(Action<object, object> callback)
        {
            if (Handler != null) throw new Exception("duplicate registration");
            Handler = callback;
            return 7;
        }

        public void remove_AvailabilityChanged(int token)
        {
            if (token == 7) Handler = null;
        }
        public TimeSpan MinUpdateInterval { get { return TimeSpan.FromMilliseconds(1); } }
        public StubColor Last;
        public void SetColor(StubColor color) { Calls++; Last = color; }
    }

    static void TestLampAdapter()
    {
        var device = new StubArray { IsEnabled = true, IsConnected = true, IsAvailable = true };
        var session = new LampSession(typeof(StubArray), device);
        Test("priority redaction", () => {
            Check(WindowsLighting.Provider("private-name", "our-family") == "Other");
            Check(WindowsLighting.Provider(null, null) == "Unknown");
            Check(WindowsLighting.Provider("WindowsLighting", "") == "Windows");
            Check(WindowsLighting.Provider("AD2F1837.OMENLightStudio_v10z8vjag6ke6", "") == "OMEN");
            Check(WindowsLighting.Provider("our-family", "our-family") == "This app");
        });
        Test("notification lifetime and no writes", () => {
            int changes = 0;
            session.AvailabilityChanged += () => changes++;
            session.Watch();
            session.Watch();
            Check(session.Watching && device.Handler != null);
            device.Handler(device, null);
            Check(changes == 1 && device.Calls == 0);
            session.Unwatch();
            session.Unwatch();
            Check(!session.Watching && device.Handler == null);
        });
        Test("reported timing only", () => Check(session.Timing().Contains("1 ms (reported)") && device.Calls == 0));
        Test("lamp adapter opens without writing", () => Check(session.Ready && device.Calls == 0));
        Test("opaque RGB in one setter call", () => {
            session.Send(Color.FromArgb(11, 42, 203));
            Check(device.Calls == 1 && device.Last.A == 255 && device.Last.R == 11 &&
                device.Last.G == 42 && device.Last.B == 203);
        });
        Test("last moment refusal", () => {
            device.IsAvailable = false;
            Expect(Error.Refused, () => session.Send(Color.Red));
            device.IsAvailable = true;
            device.IsConnected = false;
            Expect(Error.Refused, () => session.Send(Color.Red));
            device.IsConnected = true;
            device.IsEnabled = false;
            Expect(Error.Refused, () => session.Send(Color.Red));
            Check(device.Calls == 1);
        });
    }

    sealed class FakeLamp : ILampSession
    {
        public int Calls;
        public Color Last;
        public Func<bool> Access = () => true;
        public bool Ready { get { return Access(); } }
        public void Send(Color color) { Last = color; Calls++; }
    }

    static void TestDesktop(string root)
    {
        Test("strict OMEN target", () => {
            Check(WindowsLighting.ReferenceArray(true, 0x461, 1, 4, "Scene"));
            Check(!WindowsLighting.ReferenceArray(false, 0x461, 1, 4, "Scene"));
            Check(!WindowsLighting.ReferenceArray(true, 0x461, 3, 4, "Scene"));
            Check(!WindowsLighting.ReferenceArray(true, 0x461, 1, 3, "Scene"));
            Check(!WindowsLighting.ReferenceArray(true, 0x461, 1, 4, "Keyboard"));
            Check(!WindowsLighting.ReferenceArray(true, 0x1234, 1, 4, "Scene"));
        });
        var lamp = new FakeLamp();
        var hp = new MockLighting();
        DateTime clock = DateTime.UtcNow;
        string state = Path.Combine(root, "shared");
        var gate = new Controller(Guid.NewGuid().ToString("N"), state, () => clock);
        Action send = () => gate.TestLamp(lamp, Color.Aqua, CancellationToken.None);
        Test("cancel lamp", () => {
            try { gate.TestLamp(lamp, Color.Aqua, new CancellationToken(true)); }
            catch (OperationCanceledException) { Check(lamp.Calls == 0 && !File.Exists(state)); return; }
            throw new Exception();
        });
        Test("cancel HP after query", () => {
            var cts = new CancellationTokenSource();
            try { gate.Run(() => hp, Color.Red, i => cts.Cancel(), cts.Token); }
            catch (OperationCanceledException) { Check(hp.Calls == 0 && !File.Exists(state)); return; }
            throw new Exception();
        });
        Test("unavailable lamp", () => {
            lamp.Access = () => false;
            Expect(Error.Refused, send);
            Check(!File.Exists(state) && lamp.Calls == 0);
        });
        Test("lost access before send", () => {
            int polls = 0;
            lamp.Access = () => ++polls == 1;
            Expect(Error.Refused, send);
            Check(lamp.Calls == 0);
        });
        clock = clock.AddSeconds(31);
        Test("single lamp request", () => {
            lamp.Access = () => true;
            send();
            Check(lamp.Last == Color.Aqua && lamp.Calls == 1);
            Expect(Error.Duplicate, send);
            Check(lamp.Calls == 1);
        });
        Test("shared backend limits", () => {
            Expect(Error.Duplicate, () => gate.Run(() => hp, Color.Aqua, i => {}));
            Expect(Error.Busy, () => gate.Run(() => hp, Color.Red, i => {}));
            Check(hp.Calls == 0);
            clock = clock.AddSeconds(6);
            gate.Run(() => hp, Color.Red, i => {});
            Expect(Error.Busy, send);
            Check(hp.Calls == 1 && lamp.Calls == 1);
        });
    }

    static void TestEffects()
    {
        Func<string, Animation> parse = s => Options.Parse(("preview " + s).Split(' ')).Animation;
        var rainbow = parse("rainbow 6");
        var breath = parse("breathing 200 100 50");
        var pulse = parse("pulse 255 0 0");
        var fade = parse("fade 255 0 0 0 0 255 2");
        Test("rainbow wheel", () => {
            var colors = new[] { Color.Red, Color.Yellow, Color.Lime, Color.Cyan, Color.Blue, Color.Magenta, Color.Red };
            for (int i = 0; i < colors.Length; i++)
                Check(rainbow.Sample(i * 1000).ToArgb() == colors[i].ToArgb());
        });
        Test("breathing symmetry", () => {
            Check(breath.Sample(0).R == 0 && breath.Sample(4000).R == 0);
            Check(breath.Sample(1000) == breath.Sample(3000) && breath.Sample(1000).R == 100);
            Check(breath.Sample(2000) == Color.FromArgb(200, 100, 50));
        });
        Test("pulse and rest", () => Check(pulse.Sample(0).R == 0 && pulse.Sample(1000).R == 255 &&
            pulse.Sample(1500).R == 128 && pulse.Sample(2000).R == 0 && pulse.Sample(3500).R == 0));
        Test("fade endpoints and midpoint", () => Check(fade.Sample(0).R == 255 &&
            fade.Sample(1000) == Color.FromArgb(128, 0, 128) && fade.Sample(long.MaxValue).B == 255));
        foreach (string input in new[] { "rainbow 0", "rainbow 31", "rainbow --live", "rainbow --sdk path",
            "rainbow --mock", "fade 0 1 2", "breathing 256 0 0", "pulse -1 0 0", "unknown", "rainbow 1.5" })
            Test("reject " + input, () => Expect(Error.Usage, () => parse(input)));

        foreach (Animation animation in new[] { rainbow, breath, pulse, fade })
        {
            Test("fake clock duration " + animation.DurationMs, () => {
                long time = 0;
                var mock = new MockLighting();
                var player = new Preview(animation, mock, () => time);
                Check(player.Tick() == animation.Sample(0));
                Check(player.Tick() == null && mock.Calls == 1);
                time = animation.DurationMs / 4;
                Check(player.Tick() == animation.Sample(time) && mock.Calls == 2);
                time = animation.DurationMs + 300;
                player.Tick();
                Check(player.Finished && mock.Calls == 3 && mock.Last.All(c => c == animation.Sample(time)));
                Check(player.Tick() == null && mock.Calls == 3);
            });
        }
        Test("cancel", () => {
            var player = new Preview(fade, new MockLighting(), () => 0);
            player.Stop();
            Check(player.Tick() == null);
        });
        Test("deduplicate final black", () => {
            long time = 2500;
            var mock = new MockLighting();
            var player = new Preview(pulse, mock, () => time);
            player.Tick();
            time = 4000;
            Check(player.Tick() == null && player.Finished && mock.Calls == 1);
        });
        Test("no retries", () => {
            var mock = new MockLighting { Result = false };
            var player = new Preview(fade, mock, () => 0);
            Expect(Error.Refused, () => player.Tick());
            Check(player.Finished && player.Tick() == null && mock.Calls == 1);
        });
        Test("preview never opens HP", () => {
            bool opened = false;
            int rc = Program.Execute(new[] { "preview", "rainbow", "1" },
                path => { opened = true; throw new Exception(); });
            Check(rc == 0 && !opened);
        });
    }

    static int Main()
    {
        string id = Guid.NewGuid().ToString("N");
        string root = Path.Combine(Path.GetTempPath(), id);
        string ui = Path.Combine(root, "LightStudio-ui");
        string helper = Path.Combine(ui, "LightStudioHelper");
        string dll = Path.Combine(ui, Discovery.FileName);
        string second = Path.Combine(helper, Discovery.FileName);
        Directory.CreateDirectory(helper);
        try
        {
            Test("signature mismatch", () => Expect(Error.InvalidSdk, () => new HpLighting(typeof(Tests))));
            var adapter = new HpLighting(typeof(Omen.OmenFourZoneLighting.Stub));
            Test("reflection on stub", () => Check(adapter.Query().Compatible && adapter.Set(new Color[4])));
            Omen.OmenFourZoneLighting.Stub.Fail = true;
            Test("vendor exception text", () => Expect(Error.Failure, () => adapter.Query()));
            TestLampAdapter();
            TestDesktop(root);
            TestEffects();
            TestDiagnostics(root);
            var roots = new[] { root };
            Test("missing package", () => Expect(Error.Missing, () => Discovery.Select(roots, null)));
            Test("missing override", () => Expect(Error.Missing, () => Discovery.Open(dll)));
            File.WriteAllText(dll, "dummy");
            Test("primary discovery", () => Check(Discovery.Select(roots, null) == dll));
            Test("reject unknown bytes", () => Expect(Error.InvalidSdk, () => Discovery.Open(dll)));
            File.Copy(dll, second);
            Test("identical helper", () => Check(Discovery.Select(roots, null) == dll));
            File.WriteAllText(second, "different");
            Test("ambiguous", () => Expect(Error.Ambiguous, () => Discovery.Select(roots, null)));
            Test("override", () => Check(Discovery.Select(roots, second) == second));
            Test("help", () => Check(Options.Parse(new string[0]).Command == "help"));
            Test("parse color", () => {
                var o = Options.Parse("set 255 0 42 --mock".Split(' '));
                Check(o.Mock && o.Color.Value == Color.FromArgb(255, 0, 42));
            });
            Test("parse sdk", () => Check(Options.Parse(new[] { "info", "--sdk", dll }).Path == dll));
            foreach (string input in new[] { "set -1 0 0", "set 0 256 0", "set 0 0 x", "set 0 1",
                "set 1 2 3 extra", "info --sdk", "diagnose --mock --sdk path", "rainbow" })
                Test(input, () => Expect(Error.Usage, () => Options.Parse(input.Split(' '))));

            var mock = new MockLighting();
            DateTime clock = DateTime.UtcNow;
            string state = Path.Combine(root, "attempt");
            var gate = new Controller(id, state, () => clock);
            Action<Color?> request = color => gate.Run(() => mock, color, info => {});
            Test("read only", () => { request(null); Check(mock.Calls == 0 && !File.Exists(state)); });
            mock.Info.Supported = false;
            Test("unsupported", () => Expect(Error.Unsupported, () => request(Color.Red)));
            mock.Info.Supported = true;
            mock.Info.Keyboard = "Rgb";
            Test("unexpected keyboard", () => Expect(Error.Unsupported, () => request(Color.Red)));
            mock.Info.Keyboard = "OneZoneWithNumpad";
            Test("four equal slots", () => {
                request(Color.Red);
                Check(mock.Calls == 1 && mock.Last.Length == 4 && mock.Last.All(c => c == Color.Red));
            });
            Test("deduplicate across instances", () => Expect(Error.Duplicate, () =>
                new Controller(id, state, () => clock).Run(() => mock, Color.Red, i => {})));
            Test("throttle", () => Expect(Error.Busy, () => request(Color.Blue)));
            clock = clock.AddSeconds(6);
            mock.Result = false;
            Test("false stops without retry", () => {
                Expect(Error.Refused, () => request(Color.Blue));
                Check(mock.Calls == 2);
            });
            Test("exception mapped", () => Check(Program.Execute(new[] { "diagnose" },
                path => { throw new IOException(); }) == (int)Error.Failure));
            Test("mock bypasses SDK", () => Check(Program.Execute(new[] { "diagnose", "--mock" },
                path => { throw new Exception(); }) == 0));
            Test("concurrent request", () => {
                Exception caught = null;
                gate.Run(() => mock, null, info => {
                    var thread = new Thread(() => {
                        try { request(Color.Blue); } catch (Exception ex) { caught = ex; }
                    });
                    thread.Start();
                    Check(thread.Join(3000));
                });
                Check(caught is Problem && ((Problem)caught).Code == Error.Busy && mock.Calls == 2);
            });
            Console.WriteLine("{0} tests passed", passed);
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        finally { Directory.Delete(root, true); }
    }
}
