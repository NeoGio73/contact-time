using System.Reflection;
using UnityEngine;

namespace ContactTime
{
    /// <summary>
    /// The lab's hand on Highlight Plus (the gold outline on what the pointer is over), reached
    /// through the component's own runtime type, so the lab still builds and runs without it.
    /// </summary>
    public static class PackageBridge
    {
        static System.Type outlineType;
        static PropertyInfo highlighted;

        /// <summary>Switches a Highlight Plus outline on or off.</summary>
        public static void SetOutline(Component outline, bool on)
        {
            if (outline == null) return;
            if (outline.GetType() != outlineType)
            {
                outlineType = outline.GetType();
                highlighted = outlineType.GetProperty("highlighted");
            }
            if (highlighted == null || (bool)highlighted.GetValue(outline, null) == on) return;
            highlighted.SetValue(outline, on, null);
        }
    }
}
