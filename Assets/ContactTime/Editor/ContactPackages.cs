using System.Reflection;
using UnityEngine;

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
