using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;

namespace Victus
{
    public static partial class WindowsLighting
    {
        const string LightingExtension = "com.microsoft.windows.lighting";
        const string OmenFamily = "AD2F1837.OMENLightStudio_v10z8vjag6ke6";

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int GetCurrentPackageFamilyName(ref uint length, StringBuilder family);

        // Empty means unpackaged. Null means the query itself failed.
        static string Family()
        {
            uint length = 0;
            int result = GetCurrentPackageFamilyName(ref length, null);
            if (result == 15700) return "";
            if (result != 122 || length > 1024) return null;
            var family = new StringBuilder((int)length);
            return GetCurrentPackageFamilyName(ref length, family) == 0 ? family.ToString() : null;
        }

        public static bool Portable { get { return Family() == ""; } }

        public static bool Administrator
        {
            get
            {
                using (var user = WindowsIdentity.GetCurrent())
                    return new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        internal static string Provider(string name, string own)
        {
            if (string.IsNullOrEmpty(name)) return "Unknown";
            if (name.Equals("WindowsLighting", StringComparison.OrdinalIgnoreCase)) return "Windows";
            if (name.Equals(OmenFamily, StringComparison.OrdinalIgnoreCase)) return "OMEN";
            if (name.Equals(own, StringComparison.OrdinalIgnoreCase)) return "This app";
            return "Other";
        }

        static string Priority(RegistryKey key, string own)
        {
            if (key == null) return "unknown";
            var ranked = new List<string>();
            using (var providers = key.OpenSubKey("Providers"))
            {
                if (providers != null)
                    for (int i = 1; i <= 16; ++i)
                    {
                        var value = providers.GetValue(i.ToString()) as string;
                        if (value == null) break;
                        ranked.Add(Provider(value, own));
                    }
            }
            var flag = key.GetValue("AmbientLightingEnabled");
            return (object.Equals(flag, 1) ? "on" : object.Equals(flag, 0) ? "off" : "unknown") +
                " | background order: " + (ranked.Count == 0 ? "unknown" : string.Join(" > ", ranked));
        }

        static string Catalog(string own)
        {
            const string ns = "Windows.ApplicationModel.AppExtensions.";
            const string suffix = ", Windows.ApplicationModel, ContentType=WindowsRuntime";
            var catalog = Type.GetType(ns + "AppExtensionCatalog" + suffix, true);
            var extension = Type.GetType(ns + "AppExtension" + suffix, true);
            var package = Type.GetType("Windows.ApplicationModel.Package" + suffix, true);
            var packageId = Type.GetType("Windows.ApplicationModel.PackageId" + suffix, true);
            var instance = catalog.GetMethod("Open").Invoke(null, new object[] { LightingExtension });
            var find = catalog.GetMethod("FindAllAsync", Type.EmptyTypes);
            var list = (IEnumerable)Finish(find, find.Invoke(instance, null));
            bool omen = false, current = false;
            foreach (var item in list)
            {
                var pkg = extension.GetProperty("Package").GetValue(item);
                var id = package.GetProperty("Id").GetValue(pkg);
                var family = (string)packageId.GetProperty("FamilyName").GetValue(id);
                omen |= Provider(family, own) == "OMEN";
                current |= !string.IsNullOrEmpty(own) && family == own;
            }
            return "Lighting extension visible: OMEN=" + omen + " | this package=" +
                (string.IsNullOrEmpty(own) ? "n/a" : current.ToString());
        }

        static int Instances(string name)
        {
            var processes = Process.GetProcessesByName(name);
            foreach (var process in processes) process.Dispose();
            return processes.Length;
        }

        public static string ControllerReport(string deviceId = null)
        {
            string own = Family();
            var lines = new List<string>();
            lines.Add("Process: " + (Administrator ? "administrator" : "standard") +
                " | package identity: " + (own == null ? "unknown" : own == "" ? "absent" : "present"));
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Lighting"))
                {
                    lines.Add("Global setting: " + Priority(key, own));
                    if (key != null && deviceId != null)
                    {
                        string id = deviceId.StartsWith(@"\\?\", StringComparison.Ordinal) ? deviceId.Substring(4) : deviceId;
                        if (id.IndexOf('\\') < 0 && id.Length <= 240)
                            using (var device = key.OpenSubKey(@"Devices\" + id))
                                lines.Add("Device setting: " + Priority(device, own));
                        else lines.Add("Device setting: unknown");
                    }
                }
            }
            catch (Exception) { lines.Add("Priority hints unavailable."); }
            lines.Add("Running instances: Light Studio background=" + Instances("LightStudio-background") +
                " | helper=" + Instances("LightStudioHelper") + " | Victus desktop=" + Instances("Victus.Desktop"));
            try { lines.Add(Catalog(own)); }
            catch (Exception ex) { lines.Add("Extension catalog unavailable: " + ex.GetBaseException().GetType().Name); }
            lines.Add("Order and running apps do not identify the current owner.");
            return string.Join(Environment.NewLine, lines);
        }
    }
}
