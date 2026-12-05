using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ContactTime.EditorTools
{
    /// <summary>
    /// Pictures of every prefab under a folder, to choose props from. Contact Time > Survey Props
    /// writes Builds/ContactTimeSurvey/[set]_NN.png (24 to a sheet, numbered left to right and top
    /// to bottom) and [set].txt with each prefab's number, name and size in cm, taking the pack's
    /// unit as 1 m. Add a line to Sets when a new pack is imported; its third entry, when not
    /// empty, is a regular expression that a prefab's name has to match to be pictured.
    /// </summary>
    public static class ContactSurvey
    {
        const string Mixall = "Assets/Mixall_Studio/Laboratories - Mega Bundle/";

        /// <summary>A short name for the files, the folder to look in, and which names to picture (empty for all).</summary>
        public static readonly string[,] Sets =
        {
            { "school", Mixall + "School laboratory - interior and props", "" },
            { "laboratory", Mixall + "Laboratory - interior and props", "" },
            { "big_small", Mixall + "Big_laboratory/models/props/S_props", "^(s_bottles_1_|s_bottles_2_[1-6]$|bottles_1|trash|dispenser|hourglass|safety_system|bag_|cap_)" },
            { "big_large", Mixall + "Big_laboratory/models/props", "^(trashcan|boller|Vosher|b_cabinet|cabinet_|table_|w_|door|glove_box|dry_heat|Distiller_1|rack_)" },
        };

        [MenuItem("Contact Time/Survey Props")]
        public static void Run()
        {
            for (int i = 0; i < Sets.GetLength(0); i++)
                if (AssetDatabase.IsValidFolder(Sets[i, 1])) Survey(Sets[i, 1], Sets[i, 0], Sets[i, 2]);
        }

        /// <summary>Only the sets not yet pictured, so a new pack does not redo the old ones.</summary>
        [MenuItem("Contact Time/Survey New Props")]
        public static void RunNew()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/ContactTimeSurvey"));
            for (int i = 0; i < Sets.GetLength(0); i++)
                if (AssetDatabase.IsValidFolder(Sets[i, 1]) && !File.Exists(Path.Combine(dir, Sets[i, 0] + ".txt"))) Survey(Sets[i, 1], Sets[i, 0], Sets[i, 2]);
        }

        public static void Survey(string folder, string tag, string pattern)
        {
            const int cell = 256, cols = 6, rows = 4;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/ContactTimeSurvey"));
            Directory.CreateDirectory(dir);
            var paths = new List<string>();
            var filter = string.IsNullOrEmpty(pattern) ? null : new System.Text.RegularExpressions.Regex(pattern);
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (filter == null || filter.IsMatch(Path.GetFileNameWithoutExtension(path))) paths.Add(path);
            }
            paths.Sort(System.StringComparer.OrdinalIgnoreCase);

            var camGo = new GameObject("Survey Camera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.80f, 0.82f, 0.85f);
            cam.fieldOfView = 30f;
            cam.enabled = false;
            var lightGo = new GameObject("Survey Light") { hideFlags = HideFlags.HideAndDontSave };
            lightGo.transform.rotation = Quaternion.Euler(40f, 20f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;

            var rt = new RenderTexture(cell, cell, 24) { antiAliasing = 4 };
            var shot = new Texture2D(cell, cell, TextureFormat.RGB24, false);
            Texture2D sheet = null;
            var list = new StringBuilder();
            list.AppendLine("# number\tname\twidth x height x depth, cm\tpath");
            Vector3 far = new Vector3(5000f, 0f, 5000f);
            Quaternion look = Quaternion.Euler(18f, 28f, 0f);
            int perSheet = cols * rows;
            try
            {
                for (int i = 0; i < paths.Count; i++)
                {
                    int slot = i % perSheet;
                    if (slot == 0)
                    {
                        sheet = new Texture2D(cols * cell, rows * cell, TextureFormat.RGB24, false);
                        var fill = new Color32[cols * cell * rows * cell];
                        for (int k = 0; k < fill.Length; k++) fill[k] = new Color32(40, 42, 46, 255);
                        sheet.SetPixels32(fill);
                    }
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
                    string name = Path.GetFileNameWithoutExtension(paths[i]);
                    var go = (GameObject)Object.Instantiate(prefab);
                    go.hideFlags = HideFlags.HideAndDontSave;
                    go.transform.position = far;
                    Bounds b = new Bounds(far, Vector3.zero);
                    bool any = false;
                    foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                    {
                        if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                    }
                    if (any)
                    {
                        float radius = Mathf.Max(b.extents.magnitude, 0.01f);
                        float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
                        cam.transform.SetPositionAndRotation(b.center - look * Vector3.forward * dist, look);
                        cam.nearClipPlane = Mathf.Max(0.01f, dist - radius * 1.5f);
                        cam.farClipPlane = dist + radius * 2f;
                        cam.targetTexture = rt;
                        cam.Render();
                        RenderTexture.active = rt;
                        shot.ReadPixels(new Rect(0, 0, cell, cell), 0, 0);
                        shot.Apply();
                        sheet.SetPixels(slot % cols * cell, (rows - 1 - slot / cols) * cell, cell, cell, shot.GetPixels());
                    }
                    list.AppendLine((i + 1) + "\t" + name + "\t" + (any ? (b.size.x * 100f).ToString("0") + " x " + (b.size.y * 100f).ToString("0") + " x " + (b.size.z * 100f).ToString("0") : "no shape") + "\t" + paths[i]);
                    Object.DestroyImmediate(go);
                    if (slot == perSheet - 1 || i == paths.Count - 1)
                    {
                        sheet.Apply();
                        File.WriteAllBytes(Path.Combine(dir, tag + "_" + (i / perSheet + 1).ToString("00") + ".png"), sheet.EncodeToPNG());
                        Object.DestroyImmediate(sheet);
                    }
                }
                File.WriteAllText(Path.Combine(dir, tag + ".txt"), list.ToString());
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(shot);
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(lightGo);
            }
            Debug.Log("Contact Time: " + paths.Count + " props of " + tag + " pictured in " + dir);
        }
    }
}
