using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Victus.Tests")]

namespace Victus
{
    public static class Discovery
    {
        public const string FileName = "OmenFourZoneLighting.dll";
        const string Digest = "BCC6691FA3914FC281272A29346927D4F7F0E0DDC98510694B111496E2F00F74";

        public static string[] Installed()
        {
            var shell = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");
            var start = new ProcessStartInfo(shell,
                "-NoProfile -NonInteractive -Command \"[Console]::OutputEncoding=[Text.Encoding]::UTF8; " +
                "$ErrorActionPreference='Stop'; Get-AppxPackage -Name AD2F1837.OMENLightStudio | " +
                "Where-Object PublisherId -eq v10z8vjag6ke6 | ForEach-Object InstallLocation\"")
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8
            };
            using (var child = Process.Start(start))
            {
                var output = child.StandardOutput.ReadToEndAsync();
                if (!child.WaitForExit(15000))
                {
                    child.Kill();
                    throw new Problem(Error.Failure, "Package query timed out. Use --sdk.");
                }
                if (child.ExitCode != 0) throw new Problem(Error.Failure, "Package query failed. Use --sdk.");
                return output.Result.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            }
        }

        public static string Select(IEnumerable<string> roots, string path)
        {
            if (path != null)
            {
                if (!File.Exists(path)) throw new Problem(Error.Missing, "SDK file missing.");
                if (!FileName.Equals(Path.GetFileName(path), StringComparison.OrdinalIgnoreCase))
                    throw new Problem(Error.InvalidSdk, "Expected " + FileName);
                return Path.GetFullPath(path);
            }

            var matches = new List<string>();
            foreach (var root in roots)
            {
                var ui = Path.Combine(root, "LightStudio-ui");
                var primary = Path.Combine(ui, FileName);
                var helper = Path.Combine(ui, "LightStudioHelper", FileName);
                if (File.Exists(primary)) matches.Add(primary);
                if (File.Exists(helper) && (!File.Exists(primary) ||
                    !File.ReadAllBytes(primary).SequenceEqual(File.ReadAllBytes(helper))))
                    matches.Add(helper);
            }
            if (matches.Count == 0) throw new Problem(Error.Missing, "Install OMEN Light Studio or specify --sdk.");
            if (matches.Count > 1) throw new Problem(Error.Ambiguous, "Multiple SDK candidates. Specify --sdk.");
            return matches[0];
        }

        public static ILighting Open(string path)
        {
            var file = Select(path == null ? Installed() : null, path);
            // Load exactly the bytes inspected. No LoadFrom probing of sibling DLLs.
            byte[] data = File.ReadAllBytes(file);
            using (var sha = SHA256.Create())
                if (BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "") != Digest)
                    throw new Problem(Error.InvalidSdk, "Unreviewed HP SDK build. Expected Light Studio 1.0.72.0.");
            var assembly = Assembly.Load(data);
            if (assembly.GetName().Name != "OmenFourZoneLighting")
                throw new Problem(Error.InvalidSdk, "Unexpected assembly name.");
            foreach (var reference in assembly.GetReferencedAssemblies())
                if (!Assembly.Load(reference).GlobalAssemblyCache)
                    throw new Problem(Error.InvalidSdk, "Expected framework dependency.");
            return new HpLighting(assembly.GetType("Omen.OmenFourZoneLighting.FourZoneLighting", true));
        }
    }

    internal sealed class HpLighting : ILighting
    {
        readonly MethodInfo supported, keyboard, on, lightBar, set;

        internal HpLighting(Type type)
        {
            supported = Bind(type, "IsLightingSupported", typeof(bool));
            keyboard = Bind(type, "GetKeyboardType", type.Assembly.GetType("Omen.OmenFourZoneLighting.KeyboardType"));
            if (!keyboard.ReturnType.IsEnum) throw new Problem(Error.InvalidSdk, "Invalid KeyboardType.");
            on = Bind(type, "IsTurnOn", typeof(bool));
            lightBar = Bind(type, "GetLightBarSupport", typeof(bool));
            set = Bind(type, "SetZoneColors", typeof(bool), typeof(Color[]));
        }

        static MethodInfo Bind(Type type, string name, Type result, params Type[] args)
        {
            var method = type.GetMethod(name, BindingFlags.Public | BindingFlags.Static |
                BindingFlags.DeclaredOnly | BindingFlags.ExactBinding, null, args, null);
            if (method == null || method.ReturnType != result || method.ContainsGenericParameters)
                throw new Problem(Error.InvalidSdk, "Invalid SDK signature for " + name);
            return method;
        }

        // This build catches management exceptions, prints them and returns false.
        // Keep the vendor stack trace out of logs and distinguish that case from unsupported.
        static object Call(MethodInfo method, params object[] args)
        {
            var previous = Console.Out;
            using (var output = new StringWriter())
            {
                try
                {
                    Console.SetOut(output);
                    var result = method.Invoke(null, args);
                    if (output.ToString().IndexOf("exception", StringComparison.OrdinalIgnoreCase) >= 0)
                        throw new Problem(Error.Failure, "HP SDK error in " + method.Name +
                            ". Check device access and permissions. Compatibility is undetermined.");
                    return result;
                }
                finally { Console.SetOut(previous); }
            }
        }

        public HardwareInfo Query()
        {
            if (!(bool)Call(supported)) return new HardwareInfo { Keyboard = "Unknown" };
            return new HardwareInfo {
                Supported = true, Keyboard = Call(keyboard).ToString(),
                On = (bool)Call(on), LightBar = (bool)Call(lightBar)
            };
        }

        public bool Set(Color[] slots) { return (bool)Call(set, slots); }
    }
}
