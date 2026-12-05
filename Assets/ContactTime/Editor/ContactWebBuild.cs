using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ContactTime.EditorTools
{
    /// <summary>
    /// Makes the browser version of Contact Time. Menu: Contact Time > Build for the Browser. The
    /// finished site lands in the folder docs next to the Assets folder, because GitHub Pages serves
    /// a repository's docs folder: pushed to GitHub it is the live site, and the folder can also be
    /// uploaded whole to another web host (D2L file storage). The result is written to
    /// Builds/contact_time_build_result.txt. The settings are the Density Lab project's. The project
    /// has to be on the WebGL platform: the first run switches it and asks to be run again.
    /// </summary>
    public static class ContactWebBuild
    {
        public const string OutputFolder = "docs";
        const string ResultFile = "Builds/contact_time_build_result.txt";

        [MenuItem("Contact Time/Build for the Browser")]
        public static void Build()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string output = Path.Combine(projectRoot, OutputFolder);
            string resultPath = Path.Combine(projectRoot, ResultFile);
            Directory.CreateDirectory(Path.GetDirectoryName(resultPath));
            // The scripts only compile for the browser when the browser is the project's active
            // platform (building straight from the Windows platform failed on WebGLInput), so the
            // first build in a project switches to it and stops there: run the build again after.
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                File.WriteAllText(resultPath, "SWITCHING\nThe project was on " + EditorUserBuildSettings.activeBuildTarget +
                    ". It is being switched to WebGL: run the build again when the import has finished.");
                Debug.Log("Contact Time: switching the project to the WebGL platform; run the build again when the import has finished.");
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
                return;
            }
            File.WriteAllText(resultPath, "RUNNING");
            var setAside = new List<string>();
            try
            {
                // Everything in a folder named Resources goes into every build: a package the scene
                // does not use has its Resources folder renamed for the length of the build.
                foreach (string folder in LeftOut)
                {
                    if (!AssetDatabase.IsValidFolder(folder)) continue;
                    string error = AssetDatabase.MoveAsset(folder, folder + Aside);
                    if (!string.IsNullOrEmpty(error)) throw new System.InvalidOperationException("Could not set aside " + folder + ": " + error);
                    setAside.Add(folder);
                }
                ConfigurePlayer();
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { ContactSceneBuilder.ScenePath },
                    locationPathName = output,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;
                string text = summary.result + "\nerrors=" + summary.totalErrors + "\nwarnings=" + summary.totalWarnings +
                    "\nbytes=" + summary.totalSize + "\nseconds=" + summary.totalTime.TotalSeconds.ToString("F0") + "\noutput=" + summary.outputPath;
                foreach (BuildStep step in report.steps)
                    foreach (BuildStepMessage message in step.messages)
                        if (message.type == LogType.Error || message.type == LogType.Exception) text += "\nERROR: " + message.content;
                File.WriteAllText(resultPath, text);
                // tells GitHub Pages to serve the folder as it is, without its site generator
                if (summary.result == BuildResult.Succeeded) File.WriteAllText(Path.Combine(output, ".nojekyll"), "");
                Debug.Log("Contact Time: browser build " + summary.result + " -> " + output);
            }
            catch (System.Exception e)
            {
                File.WriteAllText(resultPath, "EXCEPTION\n" + e);
                throw;
            }
            finally
            {
                foreach (string folder in setAside) AssetDatabase.MoveAsset(folder + Aside, folder);
            }
        }

        /// <summary>
        /// Resources folders of packages the scene does not use, once they are in the project (in the
        /// Density Lab project: "Assets/LiquidVolumePro/Resources", 7 MB of textures). None yet.
        /// </summary>
        static readonly string[] LeftOut = { };
        const string Aside = " (left out of this build)";

        /// <summary>Player settings a static web host needs (the same as the Density Lab project's labs, with its own name and page).</summary>
        public static void ConfigurePlayer()
        {
            PlayerSettings.productName = "Contact Time";
            PlayerSettings.runInBackground = true;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.WebGL.template = "PROJECT:ContactTime";
            // Gzip plus the in-page decompressor works on hosts that cannot set response headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = false;  // hashed names sent this Unity version's build into a retry loop
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
            AssetDatabase.SaveAssets();
        }
    }
}
