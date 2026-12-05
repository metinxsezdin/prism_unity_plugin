using System.IO;
using UnityEditor;

namespace Prism.Unity.Editor
{
    /// <summary>Machine-specific paths, kept in EditorPrefs (not in the shared project).</summary>
    public static class PrismSettings
    {
        const string PrismRootKey = "PrismUnity.PrismRoot";
        public const string LegacyPrismRoot = @"C:\Program Files\Prism2";

        /// <summary>
        /// Where Prism is when EditorPrefs names no folder: the PRISM_ROOT environment variable, else the newest
        /// "Program Files\Prism Pipeline\v&lt;x.y.z&gt;" (the Prism 2.1.4+ installer's location; the team uses 2.1.4.3),
        /// else the old "Program Files\Prism2". Same order as Unity/Scripts/prism_root.py.
        /// </summary>
        public static string DefaultPrismRoot => FindPrismRoot(
            System.Environment.GetEnvironmentVariable("PRISM_ROOT"),
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFiles));

        public static string FindPrismRoot(string envRoot, string programFiles)
        {
            if (!string.IsNullOrEmpty(envRoot)) return envRoot;
            var baseDir = Path.Combine(string.IsNullOrEmpty(programFiles) ? @"C:\Program Files" : programFiles, "Prism Pipeline");
            string best = null;
            System.Version bestVersion = null;
            try
            {
                if (Directory.Exists(baseDir))
                    foreach (var dir in Directory.GetDirectories(baseDir, "v*"))
                    {
                        if (!File.Exists(Path.Combine(dir, "Scripts", "PrismCore.py"))) continue;
                        if (!System.Version.TryParse(Path.GetFileName(dir).Substring(1), out var v)) continue;
                        if (bestVersion == null || v > bestVersion) { best = dir; bestVersion = v; }
                    }
            }
            catch (IOException) { }
            catch (System.UnauthorizedAccessException) { }
            return best ?? LegacyPrismRoot;
        }

        public static string PrismRoot
        {
            get => EditorPrefs.GetString(PrismRootKey, DefaultPrismRoot);
            set => EditorPrefs.SetString(PrismRootKey, value);
        }

        /// <summary>The Prism plugin folder ("Unity") on this machine, or null (see PluginLocator).</summary>
        public static string PluginDir => PluginLocator.Find();

        public static string ProjectRoot => Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, ".."));
    }
}
