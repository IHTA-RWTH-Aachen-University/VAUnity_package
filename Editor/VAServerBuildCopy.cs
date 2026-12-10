using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace VAUnityEditor
{
    /// <summary>
    /// After a Windows build: copies VAServer, the package's Resources (sounds etc.)
    /// and an empty runtime sound folder into the build's StreamingAssets.
    /// </summary>
    public class VAServerBuildCopy : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        private const string PackageRoot = "Packages/com.ihta.vaunity";

        public void OnPostprocessBuild(BuildReport report)
        {
            var target = report.summary.platform;
            if (target != BuildTarget.StandaloneWindows64 && target != BuildTarget.StandaloneWindows)
                return;

            string exePath = report.summary.outputPath;
            string dataDir = Path.Combine(Path.GetDirectoryName(exePath),
                                          Path.GetFileNameWithoutExtension(exePath) + "_Data");
            string streaming = Path.Combine(dataDir, "StreamingAssets");
            string resources = Path.GetFullPath(PackageRoot + "/VAResources");

            if (!Directory.Exists(resources))
            {
                Debug.LogError("Package Resources folder not found: " + resources);
                return;
            }

            // 1. VAServer
            CopyDir(Path.Combine(resources, "VAServer_v2024a"),
                    Path.Combine(streaming, "VAServer_v2024a"));

            // 2. Mirror of the package's Resources folder (sounds etc.), without VAServer
            CopyDir(resources,
                    Path.Combine(streaming, "com.ihta.vaunity", "VAResources"),
                    "VAServer_v2024a");

            // 3. Empty folder for sounds added at runtime
            Directory.CreateDirectory(Path.Combine(streaming, "VASounds"));

            Debug.Log("Copied VAServer and package resources into build: " + streaming);
        }

        private static void CopyDir(string src, string dst, string skipDir = null)
        {
            Directory.CreateDirectory(dst);

            foreach (var file in Directory.GetFiles(src))
            {
                if (file.EndsWith(".meta")) continue;
                File.Copy(file, Path.Combine(dst, Path.GetFileName(file)), true);
            }

            foreach (var dir in Directory.GetDirectories(src))
            {
                if (skipDir != null && Path.GetFileName(dir) == skipDir) continue;
                CopyDir(dir, Path.Combine(dst, Path.GetFileName(dir)));
            }
        }
    }
}