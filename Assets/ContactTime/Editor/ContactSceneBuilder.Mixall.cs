using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ContactTime.EditorTools
{
    /// <summary>
    /// Props from the Mixall pack "Laboratories - Big Pack", placed as in the Density Lab project's
    /// labs: a copy keeps the prop's meshes and materials, drops its colliders, and gets crunched
    /// WebGL textures. A prop is sized by the height it should have, since the pack's sizes vary.
    /// Three of the pack's sets are in the project (Big_laboratory's props, School laboratory and
    /// Laboratory - interior and props); Contact Time > Survey Props pictures what they hold.
    /// </summary>
    public static partial class ContactSceneBuilder
    {
        const string MixallDir = "Assets/Mixall_Studio/Laboratories - Mega Bundle";
        static List<string> mixallPaths;

        /// <summary>
        /// One copy of a Mixall prefab under `parent`, centred over `atCm` with its lowest point there,
        /// turned about the vertical by `turn`, and scaled so that it stands `heightCm` tall.
        /// </summary>
        static Transform PlaceMixallHeight(string prefab, string name, Transform parent, Vector3 atCm, float turn, float heightCm, int textureSize)
        {
            GameObject source = MixallPrefab(prefab);
            ShrinkTextures(source, textureSize);
            return PlaceCopy(source, name, parent, atCm, Quaternion.Euler(0f, turn, 0f), heightCm);
        }

        /// <summary>
        /// A prefab of the pack by name. Two sets can have a prefab of the same name (door, chair_2):
        /// then say which, with the start of the set's folder name in front, as in
        /// "Laboratory - interior/door" or "Big_laboratory/chair_2".
        /// </summary>
        static GameObject MixallPrefab(string prefab)
        {
            if (mixallPaths == null)
            {
                mixallPaths = new List<string>();
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { MixallDir })) mixallPaths.Add(AssetDatabase.GUIDToAssetPath(guid));
            }
            int slash = prefab.LastIndexOf('/');
            string set = slash < 0 ? null : prefab.Substring(0, slash), name = prefab.Substring(slash + 1);
            string found = null;
            foreach (string path in mixallPaths)
            {
                if (System.IO.Path.GetFileNameWithoutExtension(path) != name) continue;
                if (set != null && path.IndexOf("/" + set, System.StringComparison.Ordinal) < 0) continue;
                if (found != null) throw new System.InvalidOperationException("Two Mixall prefabs are called " + name + ": say which set, as in \"Big_laboratory/" + name + "\".");
                found = path;
            }
            if (found == null)
                throw new System.InvalidOperationException("Missing Mixall prefab " + prefab + ": is that set of the Laboratories pack imported under " + MixallDir + "?");
            return AssetDatabase.LoadAssetAtPath<GameObject>(found);
        }

        /// <summary>Gives every texture of a prop a crunched WebGL size of at most `size` pixels (a shared texture keeps the larger).</summary>
        static void ShrinkTextures(GameObject prefab, int size)
        {
            var seen = new HashSet<string>();
            foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
                foreach (Material mat in r.sharedMaterials)
                {
                    if (mat == null) continue;
                    foreach (int id in mat.GetTexturePropertyNameIDs())
                    {
                        Texture tex = mat.GetTexture(id);
                        string path = tex == null ? null : AssetDatabase.GetAssetPath(tex);
                        if (string.IsNullOrEmpty(path) || !seen.Add(path)) continue;
                        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                        if (ti == null) continue;
                        TextureImporterPlatformSettings web = ti.GetPlatformTextureSettings("WebGL");
                        int want = web.overridden ? Mathf.Max(size, web.maxTextureSize) : size;
                        if (web.overridden && web.maxTextureSize == want && web.crunchedCompression && web.compressionQuality == 50) continue;
                        web.overridden = true;
                        web.maxTextureSize = want;
                        web.format = TextureImporterFormat.Automatic;
                        web.crunchedCompression = true;
                        web.compressionQuality = 50;
                        ti.SetPlatformTextureSettings(web);
                        ti.SaveAndReimport();
                    }
                }
        }
    }
}
