using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;

namespace Victus
{
    public partial class MainWindow
    {
        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        bool ForegroundActive
        {
            get { return IsActive && IsVisible && GetForegroundWindow() == new WindowInteropHelper(this).Handle; }
        }

        int samples, grants, changes, eventsSeen, reportGeneration;
        bool? previous;
        bool mayRestart, offerRestart;
        string timing = "";

        void InitDiagnostics(bool offline)
        {
            mayRestart = !offline && !WindowsLighting.Administrator && WindowsLighting.Portable;
            Restart.Click += (sender, args) => RestartForHp();
            RefreshReport.Click += (sender, args) => ReadReport();
            Diagnostics.Expanded += (sender, args) => {
                if (!offline && !confirming) {
                    ReadReport();
                    Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,
                        new Action(() => Snapshot.BringIntoView()));
                }
            };
        }

        void RestartForHp()
        {
            if (!offerRestart || !mayRestart || windows || busy || confirming || !ForegroundActive) return;
            try
            {
                var file = Assembly.GetEntryAssembly().Location;
                var start = new ProcessStartInfo(file) {
                    UseShellExecute = true, Verb = "runas",
                    WorkingDirectory = System.IO.Path.GetDirectoryName(file)
                };
                using (var child = Process.Start(start))
                {
                    if (child == null) { Notice.Text = "Restart failed. The current window remains open."; return; }
                }
                Close();
            }
            catch (Win32Exception error)
            {
                Notice.Text = error.NativeErrorCode == 1223 ? "Administrator restart cancelled." :
                    "Windows could not start the elevated copy. Check device permissions.";
            }
            catch (Exception) { Notice.Text = "Could not restart. No action was replayed."; }
        }

        void ForgetSession()
        {
            ++reportGeneration;
            monitor.Stop();
            if (session != null) session.Unwatch();
            session = null;
            timing = "";
            previous = null;
            samples = grants = changes = eventsSeen = 0;
            Snapshot.Text = "Refresh for a current controller snapshot.";
            Live.Text = "No active LampArray session.";
            RefreshReport.IsEnabled = !confirming;
        }

        void WatchSession(LampSession opened)
        {
            session = opened;
            opened.AvailabilityChanged += () => Dispatcher.BeginInvoke(new Action(() => {
                if (closed || session != opened) return;
                ++eventsSeen;
                // A notification invalidates confirmation even if the state changes back.
                ready = false;
                if (request != null) request.Cancel();
                Disarm();
                Poll();
            }));
            opened.Watch();
            monitor.Start();
            if (Diagnostics.IsExpanded) ReadReport();
        }

        void TrackAccess(bool available)
        {
            samples++;
            if (available) grants++;
            if (previous.HasValue && previous.Value != available) changes++;
            previous = available;
            ShowLive();
        }

        void ShowLive()
        {
            if (session == null) return;
            Live.Text = "Foreground: " + ForegroundActive + "   |   Ready samples: " + grants + "/" + samples +
                "   |   Transitions: " + changes + "   |   " +
                (session.Watching ? "WinRT events: " + eventsSeen : "Polling only") + Environment.NewLine + timing;
        }

        async void ReadReport()
        {
            if (closed || confirming) return;
            int generation = ++reportGeneration;
            var target = session;
            RefreshReport.IsEnabled = false;
            Snapshot.Text = "Checking package identity and controller order…";
            try
            {
                string report = await Task.Run(() => target == null ?
                    WindowsLighting.ControllerReport() : target.ContextReport());
                if (closed || generation != reportGeneration) return;
                Snapshot.Text = report;
                ShowLive();
            }
            catch (Exception ex)
            {
                if (generation == reportGeneration) Snapshot.Text = "Snapshot unavailable: " + ex.GetBaseException().GetType().Name;
            }
            finally { if (generation == reportGeneration) RefreshReport.IsEnabled = true; }
        }
    }
}
