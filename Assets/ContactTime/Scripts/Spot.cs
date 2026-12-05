using UnityEngine;

namespace ContactTime
{
    /// <summary>
    /// Something in the room that answers to a click: the sink, a bottle of disinfectant, the autoclave, a door.
    /// </summary>
    public class Spot : MonoBehaviour
    {
        public string item;          // the name the page knows it by (ContactManager.Click, app.js click)
        public int n = -1;           // unused for now
        public Renderer[] shapes;    // what the pointer is tested against
        public Component outline;    // Highlight Plus outline, if the package is in the project

        /// <summary>The box around everything this spot is made of; false when it has no shape.</summary>
        public bool Box(out Bounds box)
        {
            box = new Bounds();
            bool any = false;
            if (shapes == null) return false;
            foreach (Renderer r in shapes)
            {
                // a part that is hidden has no place on screen
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!any) { box = r.bounds; any = true; }
                else box.Encapsulate(r.bounds);
            }
            return any;
        }
    }
}
