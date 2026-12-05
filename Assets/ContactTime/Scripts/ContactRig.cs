using System.Collections;
using UnityEngine;

namespace ContactTime
{
    /// <summary>
    /// The camera's named views (the whole room, then one for each station and each door). Each
    /// view is framed by what has to fit in it, so it holds up at any canvas shape. Copied from the
    /// Density Lab project's HandshakeLab rig. Moves to or from the whole room, or that turn the
    /// camera far round, take longer.
    /// </summary>
    public class ContactRig : MonoBehaviour
    {
        [System.Serializable]
        public class View
        {
            public string name;
            public Vector3 position;
            public Vector3 target;
            public float halfWidth = 3f;    // what must fit, measured at the target
            public float halfHeight = 2f;
        }

        public Camera cam;
        public View[] views = new View[0];
        public float travelTime = 0.65f;
        public float roomTravelTime = 1.3f;      // to or from the whole-room view, or across the room: further to go
        public float introHold = 0.9f;           // the opening look at the room before moving in
        public float introTravelTime = 2.0f;
        public bool calm;                        // true: cut between views instead of gliding
        public string startView = "bench";       // where the work starts: the opening look moves in to it

        struct Pose { public Vector3 position; public Quaternion rotation; public float fov; }

        Pose from;
        float t = 1f;
        float duration = 0.65f;
        string current = "room";
        bool introPlayed;

        public string Current { get { return current; } }
        public bool Moving { get { return t < 1f; } }

        void Start()
        {
            Apply(Solve(current));
        }

        View Find(string view)
        {
            foreach (View v in views) if (v != null && v.name == view) return v;
            return null;
        }

        public bool IsView(string view) { return Find(view) != null; }

        public void Go(string view, bool instant)
        {
            Go(view, instant, -1f);
        }

        /// <summary>Points a view somewhere else and says how much must fit in it.</summary>
        public void Aim(string view, Vector3 target, Vector3 position, float halfWidth, float halfHeight)
        {
            View v = Find(view);
            if (v == null) return;
            v.target = target;
            v.position = position;
            v.halfWidth = halfWidth;
            v.halfHeight = halfHeight;
        }

        /// <summary>Glides to a view even if it is the current one (after it has been aimed somewhere new).</summary>
        public void GoAgain(string view)
        {
            if (!IsView(view)) return;
            if (view != current) { Go(view, false); return; }
            if (calm) { Apply(Solve(current)); ContactBridge.Notify("{\"type\":\"arrived\",\"view\":\"" + current + "\"}"); return; }
            from = new Pose { position = cam.transform.position, rotation = cam.transform.rotation, fov = cam.fieldOfView };
            duration = travelTime * 0.7f;
            t = 0f;
        }

        public void Go(string view, bool instant, float seconds)
        {
            if (!IsView(view)) return;
            if (view == current && !instant) return;
            if (calm) instant = true;
            from = new Pose { position = cam.transform.position, rotation = cam.transform.rotation, fov = cam.fieldOfView };
            if (seconds <= 0f) seconds = Far(view, current) ? roomTravelTime : travelTime;
            duration = seconds;
            current = view;
            t = instant ? 1f : 0f;
            if (instant) Apply(Solve(current));
            ContactBridge.Notify("{\"type\":\"view\",\"view\":\"" + current + "\"}");
            if (instant) ContactBridge.Notify("{\"type\":\"arrived\",\"view\":\"" + current + "\"}");
        }

        /// <summary>
        /// Once, when the lab first appears: show the whole room for a moment, then move in to
        /// the start view, where the work starts.
        /// </summary>
        public void PlayIntro()
        {
            if (introPlayed) return;
            introPlayed = true;
            if (calm || !isActiveAndEnabled)
            {
                Go(startView, true);
                return;
            }
            Go("room", true);
            StartCoroutine(Intro());
        }

        IEnumerator Intro()
        {
            // Count in small steps so a hitch while the page is still starting does not eat the pause.
            float waited = 0f;
            while (waited < introHold)
            {
                waited += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                yield return null;
            }
            if (current == "room" && !Moving) Go(startView, false, introTravelTime);
        }

        void LateUpdate()
        {
            Pose to = Solve(current);
            if (t < 1f)
            {
                t = Mathf.Min(1f, t + Mathf.Min(Time.unscaledDeltaTime, 0.1f) / Mathf.Max(duration, 0.01f));
                float e = t * t * t * (t * (6f * t - 15f) + 10f);
                Apply(new Pose
                {
                    position = Vector3.Lerp(from.position, to.position, e),
                    rotation = Quaternion.Slerp(from.rotation, to.rotation, e),
                    // blend the zoom on a log scale so a big change of zoom feels even
                    fov = Mathf.Exp(Mathf.Lerp(Mathf.Log(from.fov), Mathf.Log(to.fov), e))
                });
                if (t >= 1f) ContactBridge.Notify("{\"type\":\"arrived\",\"view\":\"" + current + "\"}");
            }
            else
            {
                Apply(to);
            }
        }

        /// <summary>True for a long move: to or from the whole room, or between views that look different ways.</summary>
        bool Far(string a, string b)
        {
            if (a == "room" || b == "room") return true;
            View va = Find(a), vb = Find(b);
            if (va == null || vb == null) return false;
            return Vector3.Angle(va.target - va.position, vb.target - vb.position) > 60f;
        }

        Pose Solve(string view)
        {
            View v = Find(view) ?? Find("room");
            if (v == null) return new Pose { position = cam.transform.position, rotation = cam.transform.rotation, fov = cam.fieldOfView };
            float distance = Mathf.Max(0.01f, Vector3.Distance(v.position, v.target));
            float aspect = cam != null && cam.pixelHeight > 0 ? (float)cam.pixelWidth / cam.pixelHeight : 1.5f;
            float need = Mathf.Max(v.halfHeight, v.halfWidth / Mathf.Max(aspect, 0.1f));
            return new Pose
            {
                position = v.position,
                rotation = Quaternion.LookRotation(v.target - v.position, Vector3.up),
                fov = Mathf.Clamp(2f * Mathf.Atan(need / distance) * Mathf.Rad2Deg, 1f, 100f)
            };
        }

        void Apply(Pose pose)
        {
            if (cam == null) return;
            cam.transform.SetPositionAndRotation(pose.position, pose.rotation);
            cam.fieldOfView = pose.fov;
        }

        /// <summary>Used by the scene builder and by editor screenshots: jump to a view without telling the page.</summary>
        public void Snap(string view)
        {
            if (!IsView(view)) return;
            current = view;
            t = 1f;
            Apply(Solve(current));
        }
    }
}
