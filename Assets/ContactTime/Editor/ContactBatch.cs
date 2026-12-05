using UnityEditor;

namespace ContactTime.EditorTools
{
    /// <summary>
    /// Command-line entry points, for building while the editor is closed (the Density Lab
    /// project's pattern):
    /// "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" -batchmode -quit
    ///   -projectPath "C:\Users\giova\Contact Time" -buildTarget WebGL
    ///   -executeMethod ContactTime.EditorTools.ContactBatch.All -logFile Builds/contact_time_batch.log
    /// Scene = rebuild the scene; Views = that and render the views; All = those and the browser build.
    /// </summary>
    public static class ContactBatch
    {
        public static void Scene()
        {
            ContactSceneBuilder.Build();
        }

        public static void Views()
        {
            ContactSceneBuilder.Build();
            ContactViews.RenderAll();
        }

        public static void All()
        {
            ContactSceneBuilder.Build();
            ContactViews.RenderAll();
            ContactWebBuild.Build();
        }
    }
}
