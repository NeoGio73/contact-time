using System.IO;
using UnityEditor;
using UnityEngine;

namespace ContactTime.EditorTools
{
    /// <summary>
    /// The room's named views, and a menu item that renders each one to a picture to look at before
    /// the rest is built: Contact Time > Render Views writes Builds/ContactTimeViews/*.png (1500 by
    /// 950, the size the Density Lab project's labs are tested at). A view is framed so that a box
    /// of halfWidth by halfHeight round its target fits, whatever the picture's shape. These are
    /// the BSL-1 room's: the whole room, then one view for each station of the storyboard.
    /// </summary>
    public static class ContactViews
    {
        public struct View
        {
            public string name;
            public Vector3 target;
            public float pitch, yaw, distance, halfWidth, halfHeight;
            public Vector3 Position { get { return target + Quaternion.Euler(pitch, yaw, 0f) * Vector3.back * distance; } }
        }

        static View V(string name, Vector3 target, float pitch, float yaw, float distance, float halfWidth, float halfHeight)
        {
            return new View { name = name, target = target, pitch = pitch, yaw = yaw, distance = distance, halfWidth = halfWidth, halfHeight = halfHeight };
        }

        /// <summary>Where the work starts: the opening look at the whole room moves in to this view.</summary>
        public const string Start = "bench";

        public static readonly View[] All =
        {
            // the whole room from its open side: the door and the sink on the left, the bench, the bins on the right
            V("room", new Vector3(1f, 3.5f, -4f), 12f, 0f, 150f, 49f, 14f),
            // the worktop from end to end: the residue, the steel tray and the timer
            V("bench", new Vector3(ContactRoom.BenchX, 0.6f, ContactRoom.BenchZ - 0.3f), 30f, 0f, 46f, 17f, 4.2f),
            // the lower shelf with the seven things on it
            V("shelf", new Vector3(ContactRoom.BenchX, ContactRoom.ShelfY + 1.4f, ContactRoom.ShelfZ), 10f, 0f, 42f, 15.5f, 3.2f),
            // the hand-washing sink, with the soap, the paper towels and the gloves on the wall
            V("sink", new Vector3(ContactRoom.SinkX + 1.8f, 3.1f, ContactRoom.SinkZ), 14f, 0f, 32f, 8.2f, 6.0f),
            // the four bins
            V("waste", new Vector3(ContactRoom.WasteX, ContactRoom.FloorY + 4.6f, ContactRoom.WasteZ), 16f, 0f, 40f, 14f, 6f),
            // the door and its exit sign
            V("door", new Vector3(ContactRoom.DoorX, ContactRoom.FloorY + 11.5f, ContactRoom.WallZ - 0.6f), 6f, 0f, 60f, 8f, 13f),
        };

        public static View Find(string name)
        {
            foreach (View v in All) if (v.name == name) return v;
            throw new System.ArgumentException("No view " + name);
        }

        /// <summary>Puts the camera at the view and sets its field of view so the framing box fits at this aspect.</summary>
        public static void Aim(Camera cam, View v, float aspect)
        {
            cam.transform.position = v.Position;
            cam.transform.rotation = Quaternion.LookRotation(v.target - v.Position, Vector3.up);
            float half = Mathf.Max(v.halfHeight, v.halfWidth / aspect);
            cam.fieldOfView = 2f * Mathf.Atan(half / v.distance) * Mathf.Rad2Deg;
        }

        [MenuItem("Contact Time/Render Views")]
        public static void RenderAll()
        {
            Camera cam = Camera.main;
            if (cam == null) throw new System.InvalidOperationException("Open the Contact Time scene first.");
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/ContactTimeViews"));
            Directory.CreateDirectory(dir);
            const int w = 1500, h = 950;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            Vector3 pos = cam.transform.position; Quaternion rot = cam.transform.rotation; float fov = cam.fieldOfView;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            foreach (View v in All)
            {
                Aim(cam, v, (float)w / h);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, v.name + ".png"), tex.EncodeToPNG());
            }

            // the bench once more as the page shows it mid-level: the residue cleaned off, the worktop and the tray wet
            var lab = Object.FindAnyObjectByType<ContactManager>();
            if (lab != null && lab.worktopFilm != null && lab.trayFilm != null)
            {
                bool residue = lab.residue != null && lab.residue.activeSelf;
                if (lab.residue != null) lab.residue.SetActive(false);
                lab.worktopFilm.SetActive(true); lab.trayFilm.SetActive(true);
                foreach (View v in All)
                {
                    if (v.name != "bench") continue;
                    Aim(cam, v, (float)w / h);
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    tex.Apply();
                    File.WriteAllBytes(Path.Combine(dir, "bench_wet.png"), tex.EncodeToPNG());
                }
                lab.worktopFilm.SetActive(false); lab.trayFilm.SetActive(false);
                if (lab.residue != null) lab.residue.SetActive(residue);
            }
            cam.targetTexture = null; RenderTexture.active = null;
            cam.transform.SetPositionAndRotation(pos, rot); cam.fieldOfView = fov;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            Debug.Log("Contact Time: views rendered to " + dir);
        }
    }
}
