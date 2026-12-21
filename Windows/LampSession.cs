using System;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Victus.Tests")]

namespace Victus
{
    public static partial class WindowsLighting
    {
        public static bool ReferenceArray(bool omen, int vendor, int product, int count, string kind)
        {
            return omen && vendor == 0x0461 && product == 1 && count == 4 && kind == "Scene";
        }

        // Open only on an explicit foreground request. Never select the first of several arrays.
        static string FindTarget(CancellationToken token, string selector)
        {
            Type lamp, device;
            var items = Enumerate(out lamp, out device, selector);
            CheckCount(items.Length, true);
            if (!Topology(device, items[0], ignored => {}))
                throw new Problem(Error.Unsupported, "OMEN virtual device ancestry required.");
            token.ThrowIfCancellationRequested();
            return (string)device.GetProperty("Id").GetValue(items[0]);
        }

        // Start the nonblocking WinRT request from the active window's dispatcher.
        // Enumeration, waits and physical calls stay off the UI thread.
        public static async Task<LampSession> ConnectAsync(CancellationToken token)
        {
            Type lamp = RuntimeType("Lights", "LampArray");
            var selector = (string)lamp.GetMethod("GetDeviceSelector", Type.EmptyTypes).Invoke(null, null);
            string id = await Task.Run(() => FindTarget(token, selector));
            token.ThrowIfCancellationRequested();
            var call = lamp.GetMethod("FromIdAsync", new[] { typeof(string) });
            var operation = call.Invoke(null, new object[] { id });
            var array = await Task.Run(() => Finish(call, operation)).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            if (array == null) throw new Problem(Error.Refused, "Windows denied access.");
            return new LampSession(lamp, array, id);
        }
    }

    public sealed class LampSession : ILampSession
    {
        readonly Type lamp;
        readonly object array;
        readonly MethodInfo setter, fromArgb;

        readonly string deviceId;
        public string ContextReport() { return WindowsLighting.ControllerReport(deviceId); }

        internal LampSession(Type lamp, object array, string deviceId = null)
        {
            this.deviceId = deviceId;
            this.lamp = lamp;
            this.array = array;
            if (!WindowsLighting.ReferenceArray(true, Convert.ToInt32(Read("HardwareVendorId")),
                Convert.ToInt32(Read("HardwareProductId")), (int)Read("LampCount"), Read("LampArrayKind").ToString()))
                throw new Problem(Error.Unsupported, "Requires OMEN 0461:0001 with four logical Scene lamps.");
            setter = lamp.GetMethod("SetColor");
            if (setter == null || setter.GetParameters().Length != 1 || setter.ReturnType != typeof(void))
                throw new Problem(Error.Unsupported, "SetColor is unavailable.");
            var color = setter.GetParameters()[0].ParameterType;
            fromArgb = color.GetMethod("FromArgb", new[] { typeof(byte), typeof(byte), typeof(byte), typeof(byte) });
            if (fromArgb == null || !fromArgb.IsStatic || fromArgb.ReturnType != color)
                throw new Problem(Error.Unsupported, "Windows color conversion unavailable.");
        }

        object Read(string name)
        {
            var property = lamp.GetProperty(name);
            if (property == null) throw new Problem(Error.Unsupported, "Missing LampArray property " + name);
            return property.GetValue(array);
        }

        object subscription;
        public bool Watching { get { return subscription != null; } }
        public event Action AvailabilityChanged;

        void OnAvailability(object sender, object args)
        {
            var handler = AvailabilityChanged;
            if (handler != null) handler();
        }

        // WinRT event accessors use a registration token. Keep polling if the projection
        // does not expose a compatible accessor on a particular Windows build.
        public void Watch()
        {
            if (Watching) return;
            try
            {
                var add = lamp.GetMethod("add_AvailabilityChanged");
                var remove = lamp.GetMethod("remove_AvailabilityChanged");
                if (add == null || remove == null) return;
                var callback = Delegate.CreateDelegate(add.GetParameters()[0].ParameterType,
                    this, GetType().GetMethod("OnAvailability", BindingFlags.Instance | BindingFlags.NonPublic));
                subscription = add.Invoke(array, new object[] { callback });
            }
            catch (Exception) { subscription = null; }
        }

        public void Unwatch()
        {
            AvailabilityChanged = null;
            if (!Watching) return;
            try { lamp.GetMethod("remove_AvailabilityChanged").Invoke(array, new[] { subscription }); }
            catch (Exception) { /* A removed device may no longer accept event calls. */ }
            finally { subscription = null; }
        }

        public string Timing()
        {
            return "OMEN 0461:0001 | 4 logical lamps | minimum interval: " +
                ((TimeSpan)Read("MinUpdateInterval")).TotalMilliseconds.ToString("0.####",
                    System.Globalization.CultureInfo.InvariantCulture) + " ms (reported)";
        }

        public bool Connected { get { return (bool)Read("IsConnected"); } }
        public bool Enabled { get { return (bool)Read("IsEnabled"); } }
        public bool Available { get { return (bool)Read("IsAvailable"); } }
        public bool Ready { get { return Connected && Enabled && Available; } }

        public void Send(Color color)
        {
            var value = fromArgb.Invoke(null, new object[] { (byte)255, color.R, color.G, color.B });
            if (!Ready) throw new Problem(Error.Refused, "LampArray access lost.");
            setter.Invoke(array, new[] { value });
        }
    }
}
