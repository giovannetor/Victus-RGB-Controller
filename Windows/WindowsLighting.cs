using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Victus
{
    // Resolve WinRT on demand. No Windows SDK build dependency.
    public static partial class WindowsLighting
    {
        static Type RuntimeType(string group, string name)
        {
            string ns = "Windows.Devices." + group;
            var type = Type.GetType(ns + "." + name + ", " + ns + ", ContentType=WindowsRuntime");
            if (type == null) throw new Problem(Error.Unsupported, "Windows lighting API unavailable.");
            return type;
        }

        static object Await(Type type, string method, string argument)
        {
            var call = type.GetMethod(method, new[] { typeof(string) });
            return Complete(call, argument);
        }

        static object Complete(MethodInfo call, params object[] args)
        {
            return Finish(call, call.Invoke(null, args));
        }

        static object Finish(MethodInfo call, object operation)
        {
            var extensions = Type.GetType("System.WindowsRuntimeSystemExtensions, System.Runtime.WindowsRuntime, " +
                "Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089", true);
            var convert = extensions.GetMethods().Single(m => m.Name == "AsTask" &&
                m.IsGenericMethodDefinition && m.GetParameters().Length == 1 &&
                m.GetParameters()[0].ParameterType.Name == "IAsyncOperation`1");
            var task = (Task)convert.MakeGenericMethod(call.ReturnType.GetGenericArguments())
                .Invoke(null, new[] { operation });
            if (!task.Wait(8000)) throw new Problem(Error.Failure, "Windows lighting query timed out.");
            return task.GetType().GetProperty("Result").GetValue(task);
        }

        static string Property(Type device, object item, string key)
        {
            var props = (IReadOnlyDictionary<string, object>)device.GetProperty("Properties").GetValue(item);
            object value;
            return props.TryGetValue(key, out value) ? value as string : null;
        }

        // Only report known categories. Instance identifiers stay inside the query.
        static bool Topology(Type device, object item, Action<string> log)
        {
            const string parent = "System.Devices.Parent";
            const string service = "{A45C254E-DF1C-4EFD-8020-67D146A850E0} 6";
            string id = Property(device, item, "System.Devices.DeviceInstanceId");
            if (string.IsNullOrEmpty(id)) { log("Topology=unknown"); return false; }
            Type kind = RuntimeType("Enumeration", "DeviceInformationKind");
            var create = device.GetMethod("CreateFromIdAsync", new[] { typeof(string), typeof(IEnumerable<string>), kind });
            var deviceKind = Enum.Parse(kind, "Device");
            bool virtualHid = false, omen = false;
            for (int level = 0; level < 3 && !string.IsNullOrEmpty(id); level++)
            {
                virtualHid |= id.StartsWith(@"VHF\", StringComparison.OrdinalIgnoreCase);
                var node = Complete(create, id, new[] { parent, service }, deviceKind);
                if (node == null) break;
                omen |= string.Equals(Property(device, node, service), "OMENLighting", StringComparison.OrdinalIgnoreCase);
                id = Property(device, node, parent);
            }
            log("VirtualHidObserved=" + virtualHid + " OmenLightingServiceObserved=" + omen);
            return virtualHid && omen;
        }

        public static string RoutingHint(bool omenVhf, string model)
        {
            if (omenVhf && model == "0461:0001") return "FourZoneKb";
            if (omenVhf && model == "0461:0003") return "FourZoneAniKb";
            return "unknown";
        }

        // Read the same optional per-user hint as the reviewed OMEN client.
        // Neither the registry nor a process name establishes device ownership.
        static string GlobalHint()
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Lighting"))
                {
                    object flag = key == null ? null : key.GetValue("AmbientLightingEnabled");
                    return object.Equals(flag, 1) ? "1" : object.Equals(flag, 0) ? "0" : "unknown";
                }
            }
            catch (Exception) { return "unknown"; }
        }

        public static string Model(string id)
        {
            var match = Regex.Match(id, @"VID_([0-9A-F]{4})&PID_([0-9A-F]{4})", RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value + ":" + match.Groups[2].Value : "unknown";
        }

        public static void CheckCount(int count, bool probe)
        {
            if (count < 1) throw new Problem(Error.Missing, "No enabled LampArray interface found.");
            if (probe && count != 1)
                throw new Problem(Error.Ambiguous, "Probe requires a single LampArray. No device opened.");
        }

        static object[] Enumerate(out Type lamp, out Type device, string selector = null)
        {
            lamp = RuntimeType("Lights", "LampArray");
            device = RuntimeType("Enumeration", "DeviceInformation");
            if (selector == null) selector = (string)lamp.GetMethod("GetDeviceSelector", Type.EmptyTypes).Invoke(null, null);
            var find = device.GetMethod("FindAllAsync", new[] { typeof(string), typeof(IEnumerable<string>) });
            return  ((IEnumerable)Complete(find, selector, new[] { "System.Devices.DeviceInstanceId" }))
                .Cast<object>().ToArray();
        }

        public static void Report(bool probe, Action<string> log)
        {
            log("Windows Dynamic Lighting. LiveEffects=disabled");
            log("GlobalAmbientLightingHint=" + GlobalHint());
            foreach (string name in new[] { "LightStudio-ui", "OMENCommandCenter" })
            {
                var processes = Process.GetProcessesByName(name);
                log(name + " running=" + (processes.Length > 0));
                foreach (var process in processes) process.Dispose();
            }
            Type lamp, device;
            var devices = Enumerate(out lamp, out device);
            log(ControllerReport(devices.Length == 1 ? (string)device.GetProperty("Id").GetValue(devices[0]) : null));
            log("Interfaces=" + devices.Length);
            foreach (object item in devices.Take(16))
                log("InterfaceVID:PID=" + Model((string)device.GetProperty("Id").GetValue(item)));
            CheckCount(devices.Length, probe);
            bool omenVhf = false;
            if (devices.Length == 1)
            {
                try { omenVhf = Topology(device, devices[0], log); }
                catch (Exception ex) { log("Topology unavailable: " + ex.GetBaseException().GetType().Name); }
            }
            if (!probe) { log("Enumeration only. Use --probe to inspect the sole array."); return; }

            log("Opening one LampArray may temporarily affect priority. No color commands.");
            var array = Await(lamp, "FromIdAsync", (string)device.GetProperty("Id").GetValue(devices[0]));
            if (array == null) throw new Problem(Error.Refused, "Windows did not grant a LampArray.");
            try
            {
                Func<string, object> read = property => lamp.GetProperty(property).GetValue(array);
                string model = string.Format(CultureInfo.InvariantCulture, "{0:X4}:{1:X4}",
                    read("HardwareVendorId"), read("HardwareProductId"));
                log("HardwareVID:PID=" + model + " RoutingHintForOLS1.0.72=" + RoutingHint(omenVhf, model));
                int count = (int)read("LampCount");
                log("Kind=" + read("LampArrayKind") + " Connected=" + read("IsConnected") +
                    " Enabled=" + read("IsEnabled") + " LogicalLamps=" + count +
                    " VirtualKeys=" + read("SupportsVirtualKeys"));
                log("MinUpdateIntervalMs=" + Milliseconds(read("MinUpdateInterval")));
                var get = lamp.GetMethod("GetLampInfo");
                for (int i = 0; i < Math.Min(count, 16); i++)
                {
                    var info = get.Invoke(array, new object[] { i });
                    Func<string, object> field = property => get.ReturnType.GetProperty(property).GetValue(info);
                    log("Lamp=" + i + " Purpose=" + field("Purposes") + " RGBLevels=" +
                        field("RedLevelCount") + "/" + field("GreenLevelCount") + "/" + field("BlueLevelCount") +
                        " UpdateLatencyMs=" + Milliseconds(field("UpdateLatency")));
                }
                if (count > 16) log("Lamp details truncated at 16.");
                var available = lamp.GetProperty("IsAvailable");
                if (available == null) throw new Problem(Error.Unsupported, "Availability API unavailable.");
                Observe(() => (bool)available.GetValue(array), () => Thread.Sleep(250), log);
            }
            finally
            {
                var disposable = array as IDisposable;
                if (disposable != null) disposable.Dispose();
            }
        }

        static string Milliseconds(object value)
        {
            return ((TimeSpan)value).TotalMilliseconds.ToString("0.####", CultureInfo.InvariantCulture);
        }

        public static void Observe(Func<bool> sample, Action wait, Action<string> log)
        {
            bool last = sample();
            log("Sample=0 Available=" + last);
            int changes = 0;
            for (int i = 1; i <= 12; i++)
            {
                wait();
                bool current = sample();
                if (current != last)
                {
                    changes++;
                    log("Sample=" + i + " Available=" + current);
                }
                last = current;
            }
            log("Samples=13 Changes=" + changes + " FinalAvailable=" + last);
        }
    }
}
