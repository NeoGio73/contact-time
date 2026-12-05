using UnityEngine;
using UnityEngine.Scripting;

namespace ContactTime
{
    /// <summary>
    /// The simulation's manager, on the root object "Lab". The page keeps the procedure and the
    /// decontamination rules (model.js, where Node can test them); this draws what the page says
    /// the room looks like (Show), passes the room's clicks and hovers back to the page, and moves
    /// the camera between the room's views when the page asks. RoomView gains fields, and Draw
    /// something to do, as the storyboards say what changes in each room.
    /// </summary>
    public class ContactManager : MonoBehaviour
    {
        public ContactRig rig;
        public Spot[] spots = new Spot[0];

        [Header("The bench")]
        public GameObject residue;       // the dried residue on the worktop, until it is cleaned off
        public GameObject worktopFilm;   // the wet sheen on the worktop while a liquid is on it
        public GameObject trayFilm;      // the same, in the steel tray

        /// <summary>What the page says the room looks like (app.js roomView): plain flags and numbers.</summary>
        [System.Serializable]
        public class RoomView
        {
            public int level = 1;        // the biosafety level whose room is shown, 1 to 4
            public bool residue = true;  // the dried residue is still on the worktop
            public bool worktopWet;      // the worktop is wet (with a disinfectant or with rinse water)
            public bool trayWet;         // the steel tray is wet
        }

        [System.Serializable]
        class Config
        {
            public bool calm;
            public bool intro;
            public string view;
            public RoomView room;
        }

        RoomView v = new RoomView();
        string hoverItem = "";
        int hoverN = -1;

        /// <summary>Goes up by one whenever the page changes the room, so the pointer drops what it was over.</summary>
        public int Generation { get; private set; }

        /// <summary>The room as the page last described it.</summary>
        public RoomView Shown { get { return v; } }

        void Start()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // Let the page's own text boxes receive typing: without this Unity takes every key on the page.
            WebGLInput.captureAllKeyboardInput = false;
#endif
            Draw(true);
            ContactBridge.WatchPointer();
            ContactBridge.Notify("{\"type\":\"ready\"}");
        }

        // ---- From the page --------------------------------------------------------------------------

        /// <summary>{"calm": false, "intro": true, "view": "bench", "room": {...}}, once the page is ready.</summary>
        [Preserve]
        public void Configure(string json)
        {
            Config c = JsonUtility.FromJson<Config>(string.IsNullOrEmpty(json) ? "{}" : json) ?? new Config();
            v = c.room ?? new RoomView();
            Generation++;
            Draw(true);
            if (rig != null)
            {
                rig.calm = c.calm;
                if (c.intro) rig.PlayIntro();
                else rig.Go(string.IsNullOrEmpty(c.view) ? rig.startView : c.view, true);
            }
            ContactBridge.Notify("{\"type\":\"configured\"}");
        }

        /// <summary>The room after every step (app.js roomView).</summary>
        [Preserve]
        public void Show(string json)
        {
            v = JsonUtility.FromJson<RoomView>(string.IsNullOrEmpty(json) ? "{}" : json) ?? new RoomView();
            Generation++;
            Draw(rig != null && rig.calm);
        }

        [Preserve] public void SetView(string view) { if (rig != null) rig.Go(view, false); }
        [Preserve] public void SetCalm(string on) { if (rig != null) rig.calm = on == "1"; }

        // ---- From the room --------------------------------------------------------------------------

        public void Click(string item, int n)
        {
            ContactBridge.Notify("{\"type\":\"click\",\"item\":\"" + item + "\",\"n\":" + n + "}");
        }

        /// <summary>Whether a click on this could do anything (the page has the last word, and says why not).</summary>
        public bool Clickable(string item, int n) { return true; }

        public void NotifyHover(string item, int n)
        {
            foreach (Spot s in spots)
                if (s != null) PackageBridge.SetOutline(s.outline, s.item == item && s.n == n && item != "");
            if (item == hoverItem && n == hoverN) return;
            hoverItem = item; hoverN = n;
            ContactBridge.Notify("{\"type\":\"hover\",\"item\":\"" + item + "\",\"n\":" + n + "}");
        }

        // ---- Drawing -------------------------------------------------------------------------------

        /// <summary>Makes the room match `v`.</summary>
        void Draw(bool instant)
        {
            if (residue != null) residue.SetActive(v.residue);
            if (worktopFilm != null) worktopFilm.SetActive(v.worktopWet);
            if (trayFilm != null) trayFilm.SetActive(v.trayWet);
        }
    }
}
