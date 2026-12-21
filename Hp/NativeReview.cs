using System;
using System.IO;
using System.Security.Cryptography;

namespace Victus
{
    // Match binary identities to the offline review. Never load a native SDK or infer an ABI.
    public static class NativeReview
    {
        static readonly string[,] Manifest = {
            { "OmenLightingSDK.dll", "0448C67304B43A0AB5A282B3C54AD131F436F1F7B5A57575CB75BFF976C29C93" },
            { "Aurora.dll", "76E9351A5F2B613CE9F5F62BEE653E5C95B16F0E5E0D7F58D60DC78B5804683A" },
            { "CommonLib.dll", "A1743922E43C47A243713293C5B1C29312806D32DCD0481A9E9D513839E8C2AE" },
            { "LightStudioHelper.exe", "BA71F646AC8D321B5960A2394A70575B048FE9DB55610CC236EED5D395507D30" },
            { "OmenFourZoneLighting.dll", "BCC6691FA3914FC281272A29346927D4F7F0E0DDC98510694B111496E2F00F74" }
        };

        public static void Report(string[] roots, Action<string> log)
        {
            if (roots.Length == 0) throw new Problem(Error.Missing, "Light Studio package not found.");
            if (roots.Length != 1) throw new Problem(Error.Ambiguous, "Multiple Light Studio packages.");
            bool missing = false, changed = false;
            log("Native review: file hashes only. LiveEffects=disabled");
            for (int i = 0; i < Manifest.GetLength(0); i++)
            {
                string name = Manifest[i, 0];
                string file = Path.Combine(roots[0], "LightStudio-ui", name);
                if (!File.Exists(file))
                {
                    missing = true;
                    log(name + " missing or inaccessible");
                    continue;
                }
                string digest;
                using (var stream = File.OpenRead(file))
                using (var hash = SHA256.Create())
                    digest = BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "");
                bool match = digest == Manifest[i, 1];
                log(name + (match ? " reviewed" : " unknown build"));
                if (!match) changed = true;
                if (match && name == "OmenLightingSDK.dll")
                    log("Reviewed 1.0.0.17 exports: OmenLighting_Keyboard_SetMultiColorAnimation, " +
                        "OmenLighting_Keyboard_SetPresetColorAnimation, OmenLighting_Keyboard_SetSingleColorAnimation");
            }
            if (missing) throw new Problem(Error.Missing, "Incomplete package review.");
            if (changed) throw new Problem(Error.InvalidSdk, "Build differs from reviewed files. Reinspect offline.");
            log("Reviewed routing: OneZoneWithNumpad excluded from FourZoneAniKb. Native compatibility unknown.");
        }
    }
}
