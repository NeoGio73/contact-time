using UnityEngine;
using UnityEngine.InputSystem;

namespace ContactTime
{
    /// <summary>
    /// Mouse and touch handling (copied from the Density Lab project's HandshakeLab pointer): a
    /// click on a spot in the room goes to the page, which keeps the procedure; a click on nothing
    /// in the whole-room view moves in to the rig's start view.
    /// </summary>
    public class ContactPointer : MonoBehaviour
    {
        public ContactManager lab;
        public Camera cam;

        string hoverItem = "";
        int hoverN = -1;
        int generation = -1;

        // Where the pointer was at the instant the button went down and came up (see ContactBridge).
        InputAction pointAction;
        InputAction pressAction;
        bool pressQueued, releaseQueued;
        Vector2 pressPosition, releasePosition;
        int pagePresses, pageReleases;
        bool pageSeen;

        void OnEnable()
        {
            ContactBridge.WatchPointer();
            pointAction = new InputAction("Point", InputActionType.PassThrough, "<Pointer>/position");
            pressAction = new InputAction("Press", InputActionType.Button, "<Pointer>/press");
            pressAction.started += OnPress;
            pressAction.canceled += OnRelease;
            pointAction.Enable();
            pressAction.Enable();
        }

        void OnDisable()
        {
            if (pressAction != null)
            {
                pressAction.started -= OnPress;
                pressAction.canceled -= OnRelease;
                pressAction.Disable();
                pressAction.Dispose();
                pressAction = null;
            }
            if (pointAction != null)
            {
                pointAction.Disable();
                pointAction.Dispose();
                pointAction = null;
            }
        }

        void OnPress(InputAction.CallbackContext context)
        {
            pressQueued = true;
            releaseQueued = false;
            pressPosition = PositionAt(context);
        }

        void OnRelease(InputAction.CallbackContext context)
        {
            releaseQueued = true;
            releasePosition = PositionAt(context);
        }

        Vector2 PositionAt(InputAction.CallbackContext context)
        {
            var pointer = context.control != null ? context.control.device as Pointer : null;
            return pointer != null ? pointer.position.ReadValue() : pointAction.ReadValue<Vector2>();
        }

        void ReadPointer(out Vector2 screen, out bool pressed, out bool released, out bool down)
        {
            ContactBridge.PointerRecord page;
            if (ContactBridge.ReadPointer(out page))
            {
                if (!pageSeen)
                {
                    pageSeen = true;
                    pagePresses = page.pressCount;
                    pageReleases = page.releaseCount;
                }
                screen = page.position;
                pressed = page.pressCount != pagePresses;
                released = page.releaseCount != pageReleases;
                pagePresses = page.pressCount;
                pageReleases = page.releaseCount;
                if (pressed) pressPosition = page.pressPosition;
                if (released) releasePosition = page.releasePosition;
                down = page.down;
            }
            else
            {
                screen = pointAction.ReadValue<Vector2>();
                pressed = pressQueued;
                released = releaseQueued;
                down = pressAction.IsPressed();
            }
            pressQueued = false;
            releaseQueued = false;
        }

        void Update()
        {
            if (cam == null || lab == null || pointAction == null) return;

            if (lab.Generation != generation)
            {
                generation = lab.Generation;
                hoverItem = "";
                hoverN = -1;
            }

            Vector2 screen;
            bool pressed, released, down;
            ReadPointer(out screen, out pressed, out released, out down);

            Vector2 probe = pressed ? pressPosition : screen;
            bool inside = Inside(probe);
            string view = lab.rig != null ? lab.rig.Current : "room";
            bool moving = lab.rig != null && lab.rig.Moving;

            string item = "";
            int n = -1;
            if (inside && !moving) Pick(probe, out item, out n);
            SetHover(item, n);

            string cursor = "default";
            if (view == "room" && inside && !moving && item == "") cursor = "zoom-in";
            else if (item != "") cursor = "pointer";
            ContactBridge.Cursor(cursor);

            if (pressed && inside && !moving)
            {
                if (item != "") lab.Click(item, n);
                else if (view == "room" && lab.rig != null) lab.SetView(lab.rig.startView);
            }
        }

        // ---- What is under the pointer -----------------------------------------------------------

        bool Inside(Vector2 screen)
        {
            return screen.x >= 0 && screen.y >= 0 && screen.x <= cam.pixelWidth && screen.y <= cam.pixelHeight;
        }

        void Pick(Vector2 screen, out string item, out int n)
        {
            item = ""; n = -1;
            if (lab.spots == null) return;
            float pad = Mathf.Max(4f, cam.pixelHeight * 0.008f);
            float best = float.MaxValue, score;
            foreach (Spot spot in lab.spots)
            {
                Bounds box;
                if (spot == null || !spot.isActiveAndEnabled || !spot.Box(out box)) continue;
                if (!lab.Clickable(spot.item, spot.n)) continue;
                if (Hit(box, screen, pad, pad, out score) && score < best) { best = score; item = spot.item; n = spot.n; }
            }
        }

        void SetHover(string item, int n)
        {
            if (item == hoverItem && n == hoverN) return;
            hoverItem = item;
            hoverN = n;
            lab.NotifyHover(item, n);
        }

        // ---- Geometry helpers ------------------------------------------------------------------------

        /// <summary>
        /// Whether the pointer is over the box as it appears on screen. `score` is smaller the
        /// nearer the pointer is to the middle of it, to choose between neighbours.
        /// </summary>
        bool Hit(Bounds bounds, Vector2 screen, float padX, float padY, out float score)
        {
            score = float.MaxValue;
            Rect r;
            if (!ScreenRect(bounds, out r)) return false;
            r.xMin -= padX; r.xMax += padX; r.yMin -= padY; r.yMax += padY;
            if (!r.Contains(screen)) return false;
            float dx = (screen.x - r.center.x) / Mathf.Max(r.width, 1f), dy = (screen.y - r.center.y) / Mathf.Max(r.height, 1f);
            score = dx * dx + dy * dy;
            return true;
        }

        bool ScreenRect(Bounds bounds, out Rect rect)
        {
            Vector3 c = bounds.center, e = bounds.extents;
            float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
            rect = new Rect();
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3(c.x + ((i & 1) == 0 ? -e.x : e.x), c.y + ((i & 2) == 0 ? -e.y : e.y), c.z + ((i & 4) == 0 ? -e.z : e.z));
                Vector3 s = cam.WorldToScreenPoint(corner);
                if (s.z <= 0f) return false;
                xMin = Mathf.Min(xMin, s.x); xMax = Mathf.Max(xMax, s.x);
                yMin = Mathf.Min(yMin, s.y); yMax = Mathf.Max(yMax, s.y);
            }
            rect = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
            return true;
        }
    }
}
