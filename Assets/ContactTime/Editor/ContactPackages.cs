using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ContactTime.EditorTools
{
    /// <summary>
    /// Adds Highlight Plus's gold outline when the scene is built, set up by name as in the other labs,
    /// so a renamed setting only gives a warning (copied from the Density Lab project's HandPackages).
    /// </summary>
    public static class ContactPackages
    {
        /// <summary>The layer lettering is put on, so that outlines leave it out.</summary>
        public const int LetteringLayer = 2;

        static System.Type Find(string fullName)
        {
            foreach (Assembly a in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                System.Type t = a.GetType(fullName);
                if (t != null) return t;
            }
            return null;
        }

        static void Set(object target, string member, object value)
        {
            System.Type t = target.GetType();
            FieldInfo f = t.GetField(member, BindingFlags.Public | BindingFlags.Instance);
            if (f != null) { f.SetValue(target, value); return; }
            PropertyInfo p = t.GetProperty(member, BindingFlags.Public | BindingFlags.Instance);
            if (p != null && p.CanWrite) p.SetValue(target, value, null);
            else Debug.LogWarning("Contact Time: " + t.Name + " has no setting called " + member);
        }

        static object Enum(System.Type owner, string enumName, string value)
        {
            System.Type e = Find(enumName) ?? owner.Assembly.GetType(enumName);
            if (e == null) return null;
            try { return System.Enum.Parse(e, value); } catch { return null; }
        }

        /// <summary>
        /// Highlight Plus draws nothing until its renderer feature is on the pipeline's renderer. This
        /// adds it, once, to every renderer under Assets/Settings (the browser build uses Mobile_Renderer,
        /// the editor PC_Renderer). Does nothing without the package.
        /// </summary>
        public static void EnsureOutlineFeature()
        {
            System.Type featureType = Find("HighlightPlus.HighlightPlusRenderPassFeature");
            if (featureType == null) return;
            bool changed = false;
            foreach (string guid in AssetDatabase.FindAssets("t:ScriptableRendererData", new[] { "Assets/Settings" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
                if (data == null) continue;
                bool has = false;
                foreach (ScriptableRendererFeature f in data.rendererFeatures)
                    if (f != null && f.GetType() == featureType) has = true;
                if (has) continue;

                var feature = (ScriptableRendererFeature)ScriptableObject.CreateInstance(featureType);
                feature.name = "HighlightPlusRenderPassFeature";
                AssetDatabase.AddObjectToAsset(feature, data);
                string unused; long localId;
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out unused, out localId);
                // the renderer keeps its features in a list and their file ids in a second list beside it
                var so = new SerializedObject(data);
                SerializedProperty features = so.FindProperty("m_RendererFeatures");
                SerializedProperty map = so.FindProperty("m_RendererFeatureMap");
                features.arraySize++;
                features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
                map.arraySize++;
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
                changed = true;
                Debug.Log("Contact Time: Highlight Plus's renderer feature added to " + path);
            }
            if (changed) AssetDatabase.SaveAssets();
        }

        /// <summary>A gold outline round `go` and everything under it except lettering, off until the lab switches it on. Null without the package.</summary>
        public static Component AddOutline(GameObject go)
        {
            System.Type t = Find("HighlightPlus.HighlightEffect");
            if (t == null) return null;
            Component h = go.GetComponent(t) ?? go.AddComponent(t);
            Set(h, "highlighted", false);
            Set(h, "outline", 1f);
            Set(h, "outlineColor", new Color(1f, 0.85f, 0.25f, 1f));
            Set(h, "outlineWidth", 0.5f);
            Set(h, "glow", 0f);
            Set(h, "overlay", 0f);
            Set(h, "innerGlow", 0f);
            object group = Enum(t, "HighlightPlus.TargetOptions", "Children");
            if (group != null) Set(h, "effectGroup", group);
            Set(h, "effectGroupLayer", (LayerMask)(~(1 << LetteringLayer)));
            object seeThrough = Enum(t, "HighlightPlus.SeeThroughMode", "Never");
            if (seeThrough != null) Set(h, "seeThrough", seeThrough);
            return h;
        }
    }
}
