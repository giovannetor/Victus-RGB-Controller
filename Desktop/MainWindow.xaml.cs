using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using RGB = System.Drawing.Color;

namespace Victus
{
    public partial class MainWindow : Window
    {
        readonly Controller gate = Controller.Physical();
        readonly DispatcherTimer monitor = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        CancellationTokenSource request;
        LampSession session;
        bool windows, busy, polling, ready, confirming, closed;
        RGB pending;

        [STAThread]
        public static int Main(string[] args)
        {
            var app = new Application();
            if (args.Length == 1 && args[0] == "--smoke")
            {
                var test = new MainWindow(true);
                test.Measure(new Size(950, 760));
                test.Arrange(new Rect(0, 0, 950, 760));
                test.Play.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (!test.frames.IsEnabled || test.Apply.IsEnabled) return 1;
                test.StopPreview();
                test.Switch(true);
                if (test.frames.IsEnabled || test.Apply.IsEnabled || test.session != null ||
                    test.Keyboard.Children.Count < 90 || test.Hex.Text != "#00CAFF") return 2;
                if (test.Restart.Visibility != Visibility.Collapsed || !test.Diagnostics.IsEnabled) return 3;
                test.TrackAccess(false);
                test.TrackAccess(true);
                test.TrackAccess(false);
                if (test.grants != 1 || test.samples != 3 || test.changes != 2) return 4;
                test.Switch(false);
                if (test.samples != 0 || test.ready) return 5;
                return 0;
            }
            if (args.Length > 0) return 2;
            return app.Run(new MainWindow(false));
        }

        public MainWindow(bool offline)
        {
            InitializeComponent();
            InitDiagnostics(offline);
            InitPreview();
            HP.Click += (s,e) => Switch(false);
            Lamp.Click += (s,e) => Switch(true);
            Check.Click += (s,e) => {
                if (windows && session != null) Switch(true);
                else Execute(false);
            };
            Apply.Click += (s,e) => {
                if (!Apply.IsEnabled) return;
                pending = Selected;
                confirming = true;
                Notice.Text = "Type YES to send " + Code(pending) + (windows ?
                    " once via LampArray. Note the original color first." : " once via HP SDK.");
                RefreshControls();
                Word.Focus();
            };
            Word.TextChanged += (s,e) => Send.IsEnabled = confirming && Word.Text == "YES";
            Send.Click += (s,e) => {
                if (!confirming || Word.Text != "YES" || !ForegroundActive || !ready || busy || polling) return;
                Disarm();
                Execute(true);
            };
            Cancel.Click += (s,e) => Disarm();
            monitor.Tick += (s,e) => Poll();
            Activated += (s,e) => { RefreshControls(); Poll(); };
            Deactivated += (s,e) => {
                if (request != null) request.Cancel();
                if (windows) { ready = false; ShowLive(); }
                Disarm();
                if (session != null) State(false, "Paused", "Return to this window to check availability.");
            };
            PreviewKeyDown += (s,e) => {
                if (e.Key != Key.Escape) return;
                if (request != null) request.Cancel();
                Disarm();
                StopPreview();
            };
            Closed += (s,e) => {
                closed = true;
                if (request != null) request.Cancel();
                ForgetSession();
                frames.Stop();
            };
            bool lab = !offline && !WindowsLighting.Portable;
            Switch(lab);
            if (lab) Loaded += (s,e) => Diagnostics.IsExpanded = true;
            if (!offline && !lab) ContentRendered += OnFirstRender;
        }

        void OnFirstRender(object sender, EventArgs args)
        {
            ContentRendered -= OnFirstRender;
            if (!windows && !busy) Execute(false);
        }

        void Switch(bool useWindows)
        {
            ForgetSession();
            offerRestart = false;
            windows = useWindows;
            HP.Background = Paint(!windows ? "#365A70" : "#232D3D");
            Lamp.Background = Paint(windows ? "#365A70" : "#232D3D");
            Apply.Content = windows ? "Test once" : "Apply once";
            State(false, "Idle", windows ? "Connect while active. Opening LampArray can shift lighting priority."
                : "Check the installed OMEN SDK and keyboard.");
            Notice.Text = windows ? "Experimental. No automatic restore. Keep this window active." :
                "HP SDK sends one static color to the keyboard.";
        }

        void RefreshControls()
        {
            bool editing = !busy && !confirming;
            Restart.Visibility = offerRestart && mayRestart && !windows && !ready && editing ? Visibility.Visible : Visibility.Collapsed;
            Diagnostics.IsEnabled = !confirming;
            HP.IsEnabled = Lamp.IsEnabled = Check.IsEnabled = editing;
            Picker.IsEnabled = Modes.IsEnabled = Play.IsEnabled = !confirming && !busy;
            Apply.IsEnabled = ready && editing && IsActive && !frames.IsEnabled;
            Actions.Visibility = confirming ? Visibility.Collapsed : Visibility.Visible;
            Confirm.Visibility = confirming ? Visibility.Visible : Visibility.Collapsed;
            Send.IsEnabled = confirming && Word.Text == "YES" && ready && IsActive;
            Check.Content = !windows ? "Check device" : session == null ? "Connect" : "Disconnect";
        }

        void Disarm()
        {
            if (confirming) Notice.Text = "Confirmation cancelled.";
            confirming = false;
            Word.Clear();
            RefreshControls();
        }

        void State(bool ok, string status, string message)
        {
            ready = ok;
            Badge.Text = status;
            Details.Text = message;
            if (!ok && confirming) Disarm();
            RefreshControls();
        }

        void ShowError(Exception ex)
        {
            var cause = ex.GetBaseException();
            var problem = cause as Problem;
            if (!windows && mayRestart && (cause is UnauthorizedAccessException ||
                (problem != null && problem.Code == Error.Failure &&
                problem.Message.StartsWith("HP SDK error in ", StringComparison.Ordinal))))
            {
                offerRestart = true;
                State(false, "HP access", "HP request failed. The reference Victus required administrator access.");
                return;
            }
            if (windows && cause is UnauthorizedAccessException)
            {
                State(false, "Access denied", "Windows denied the request. Check device access and lighting priority.");
                return;
            }
            State(false, "Check needed", cause is OperationCanceledException ? "Cancelled. Check the device again." :
                problem == null ? cause.GetType().Name + " during device access." : problem.Message);
        }

        async void Poll()
        {
            if (closed || session == null || !IsActive || busy || polling) return;
            var current = session;
            if (!ForegroundActive) { State(false, "Paused", "Focus this window to check access."); ShowLive(); return; }
            int before = eventsSeen;
            polling = true;
            try
            {
                var result = await Task.Run(() => !current.Connected ? -1 : !current.Enabled ? -2 : current.Available ? 1 : 0);
                if (closed || session != current || !ForegroundActive || before != eventsSeen) return;
                TrackAccess(result == 1);
                if (result == -1) ForgetSession();
                State(result == 1, result == 1 ? "Available" : result == -2 ? "Disabled" : result == 0 ? "Unavailable" : "Disconnected",
                    result == 1 ? "OMEN 0461:0001   /   4 logical lamps   /   Access granted" :
                    result == 0 ? "Access withheld. Check foreground priority and expand diagnostics below. Admin rights do not grant control." :
                    result == -2 ? "Check Windows Dynamic Lighting settings." : "Reconnect the OMEN device.");
            }
            catch (Exception ex)
            {
                if (closed || session != current) return;
                ForgetSession(); ShowError(ex);
            }
            finally { polling = false; }
        }

        async void Execute(bool write)
        {
            if (busy || closed || ((write || windows) && !ForegroundActive)) return;
            offerRestart = false;
            busy = true;
            var color = pending;
            var current = session;
            request = new CancellationTokenSource();
            var token = request.Token;
            State(false, write ? "Sending" : "Checking", "Please wait…");
            Notice.Text = write ? "One request only. No retries." : "Reading device information…";
            try
            {
                if (windows)
                {
                    if (write)
                        await Task.Run(() => gate.TestLamp(current, color, token));
                    else
                    {
                        var opened = await WindowsLighting.ConnectAsync(token);
                        token.ThrowIfCancellationRequested();
                        timing = await Task.Run(() => opened.Timing());
                        token.ThrowIfCancellationRequested();
                        if (!ForegroundActive) throw new OperationCanceledException();
                        WatchSession(opened);
                    }
                }
                else
                {
                    HardwareInfo info = null;
                    await Task.Run(() => gate.Run(() => Discovery.Open(null), write ? color : (RGB?)null,
                        value => {
                            info = value;
                            if (value.Compatible && !value.On) throw new Problem(Error.Refused, "Turn on the keyboard and check again.");
                        }, token));
                    State(true, "Ready", info.Keyboard + "   /   Lighting on   /   HP SDK");
                }
                Notice.Text = write ? "Request returned for " + Code(color) + ". Verify the keyboard visually." :
                    windows ? "Experimental. Note the current color before testing." : "Device checked. No color sent.";
            }
            catch (Exception ex)
            {
                if (windows) ForgetSession();
                ShowError(ex);
                Notice.Text = write ? "Check the keyboard before trying again. No automatic retry." :
                    windows ? "No fallback or automatic retry. Check diagnostics below." :
                    offerRestart ? "Restart prompts for UAC. No color request is carried over." :
                    "Check OMEN installation and device permissions.";
            }
            finally
            {
                request.Dispose(); request = null; busy = false;
                RefreshControls();
                if (windows && session != null) Poll();
            }
        }
    }
}
