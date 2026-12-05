using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ContactTime.EditorTools
{
    /// <summary>
    /// Builds the Contact Time scene from code. Menu: Contact Time > Rebuild Scene.
    ///
    /// The scene holds the BSL-1 room (ContactSceneBuilder.Bsl1.cs, laid out by ContactRoom.cs)
    /// with the light, the camera, its views and the pointer. The rooms of the other three levels
    /// will stand in the same scene, further along, so that the page can move between them by
    /// moving the camera. Props from the Mixall pack go in through ContactSceneBuilder.Mixall.cs.
    /// Models made in Blender (Assets/ContactTime/Models, from Blender/contact_time_props.blend) go
    /// in through PlaceModelHeight. Everything under Assets/ContactTime/Materials and
    /// Assets/ContactTime/Meshes is regenerated each time.
    /// </summary>
    public static partial class ContactSceneBuilder
    {
        const string RootDir = "Assets/ContactTime";
        const string MatDir = RootDir + "/Materials";
        const string MeshDir = RootDir + "/Meshes";
        const string ModelDir = RootDir + "/Models";
        const string LabelSheet = RootDir + "/Textures/contact_labels.png";
        public const string ScenePath = RootDir + "/ContactTime.unity";
        const float Cm = ContactRoom.Cm;

        [MenuItem("Contact Time/Rebuild Scene")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(RootDir, "Materials");
            if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder(RootDir, "Meshes");
            mixallPaths = null;
            ContactPackages.EnsureOutlineFeature();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Lab");
            var lab = root.AddComponent<ContactManager>();
            var spots = new List<Spot>();

            BuildBsl1Room(root.transform, spots, lab);

            // Light: from the upper left, as in the Density Lab project's rooms.
            var sun = new GameObject("Sun");
            sun.transform.SetParent(root.transform, false);
            sun.transform.rotation = Quaternion.Euler(50f, 40f, 0f);
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.98f, 0.95f);
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.5f;

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.74f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.56f, 0.57f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.24f, 0.25f);
            RenderSettings.fog = false;
            RenderSettings.sun = light;

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(root.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.90f, 0.90f, 0.87f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 400f;
            cam.allowMSAA = true;
            cam.allowHDR = false;
            camGo.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = false;
            camData.antialiasing = AntialiasingMode.None;
            camData.renderShadows = true;

            var rig = camGo.AddComponent<ContactRig>();
            rig.cam = cam;
            var views = new List<ContactRig.View>();
            foreach (ContactViews.View v in ContactViews.All)
                views.Add(new ContactRig.View { name = v.name, position = v.Position, target = v.target, halfWidth = v.halfWidth, halfHeight = v.halfHeight });
            rig.views = views.ToArray();
            rig.startView = ContactViews.Start;
            rig.Snap("room");
            lab.rig = rig;
            lab.spots = spots.ToArray();

            var pointer = root.AddComponent<ContactPointer>();
            pointer.lab = lab;
            pointer.cam = cam;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Contact Time: scene rebuilt at " + ScenePath + " with " + spots.Count + " things that answer to a click");
        }

        // ---------------------------------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------------------------------

        /// <summary>Makes `go` answer to a click under the name `item`, with a gold outline if Highlight Plus is in the project.</summary>
        static Spot AddSpot(GameObject go, string item, List<Spot> spots)
        {
            var spot = go.AddComponent<Spot>();
            spot.item = item;
            spot.shapes = go.GetComponentsInChildren<Renderer>();
            spot.outline = ContactPackages.AddOutline(go);
            spots.Add(spot);
            return spot;
        }

        /// <summary>
        /// A box that answers to a click but is never drawn, for a part of something that is one
        /// model (the worktop of the bench, one bin of the four). Its middle and size are world units.
        /// </summary>
        static Spot AddZone(string name, Transform parent, Vector3 centre, Vector3 size, string item, Material material, List<Spot> spots)
        {
            GameObject go = Box(name, parent, centre, size, material, false);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.receiveShadows = false;
            renderer.forceRenderingOff = true;      // not saved with the scene: PointerZone sets it again when the lab starts
            go.AddComponent<PointerZone>();
            var spot = go.AddComponent<Spot>();
            spot.item = item;
            spot.shapes = new Renderer[] { renderer };
            spots.Add(spot);
            return spot;
        }

        /// <summary>
        /// One copy of a prefab or a model under `parent`, centred over `atCm` with its lowest point
        /// there, turned by `rotation`, and scaled so that it stands `heightCm` tall. Its colliders go.
        /// </summary>
        static Transform PlaceCopy(GameObject source, string name, Transform parent, Vector3 atCm, Quaternion rotation, float heightCm)
        {
            var go = (GameObject)Object.Instantiate(source);
            go.name = name;
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            Transform holder = Node(name + " Place", parent, atCm * Cm).transform;
            go.transform.SetParent(holder, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = rotation;
            go.transform.localScale = source.transform.localScale * 10f;     // metres to tenths of a metre
            Bounds b = WorldBounds(go);
            float lossy = holder.lossyScale.y;
            go.transform.localScale *= heightCm * Cm * lossy / Mathf.Max(1e-4f, b.size.y);
            b = WorldBounds(go);
            go.transform.position += new Vector3(holder.position.x - b.center.x, holder.position.y - b.min.y, holder.position.z - b.center.z);
            return go.transform;
        }

        /// <summary>
        /// One copy of a model made in Blender (Assets/ContactTime/Models/[model].fbx), placed as a
        /// Mixall prop is. The model keeps its own rotation under the turn about the vertical.
        /// </summary>
        static Transform PlaceModelHeight(string model, string name, Transform parent, Vector3 atCm, float turn, float heightCm)
        {
            string path = ModelDir + "/" + model + ".fbx";
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null) throw new System.InvalidOperationException("Missing model " + path + ": export it from Blender/contact_time_props.blend.");
            return PlaceCopy(source, name, parent, atCm, Quaternion.Euler(0f, turn, 0f) * source.transform.localRotation, heightCm);
        }

        /// <summary>Swaps a model's imported materials for this project's own, by the names they have in Blender.</summary>
        static void Dress(Transform model, Dictionary<string, Material> byName)
        {
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material own;
                    if (mats[i] != null && byName.TryGetValue(mats[i].name, out own)) mats[i] = own;
                    else Debug.LogWarning("Contact Time: " + model.name + " has a material with no match here: " + (mats[i] == null ? "none" : mats[i].name));
                }
                r.sharedMaterials = mats;
            }
        }

        /// <summary>A Lit material that takes its colour from a picture, given a crunched WebGL size of at most `size` pixels.</summary>
        static Material Textured(string name, string texturePath, float smoothness, int size)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex == null) throw new System.InvalidOperationException("Missing picture " + texturePath);
            var ti = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (ti != null)
            {
                TextureImporterPlatformSettings web = ti.GetPlatformTextureSettings("WebGL");
                if (!(web.overridden && web.maxTextureSize == size && web.crunchedCompression))
                {
                    web.overridden = true;
                    web.maxTextureSize = size;
                    web.format = TextureImporterFormat.Automatic;
                    web.crunchedCompression = true;
                    web.compressionQuality = 60;
                    ti.SetPlatformTextureSettings(web);
                    ti.SaveAndReimport();
                    tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                }
            }
            Material mat = Lit(name, Color.white, 0f, smoothness);
            mat.SetTexture("_BaseMap", tex);
            mat.SetTexture("_MainTex", tex);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// A label from the sheet (Tools/contact_labels.py draws it: cell 0 to 7, four across and two
        /// down). `centre` is the middle of its face, in the world; it faces the camera (-z), `width`
        /// by `height` world units, flat when `radius` is 0 and otherwise bent round a drum of that
        /// radius whose nearest point is `centre`.
        /// </summary>
        static GameObject Label(string name, Transform parent, Vector3 centre, float width, float height, float radius, int cell, Material sheet)
        {
            const int cols = 4, rows = 2;
            float u0 = (cell % cols) / (float)cols, u1 = u0 + 1f / cols;
            float v1 = 1f - (cell / cols) / (float)rows, v0 = v1 - 1f / rows;
            int n = radius > 0f ? 12 : 1;
            var verts = new Vector3[(n + 1) * 2];
            var normals = new Vector3[(n + 1) * 2];
            var uvs = new Vector2[(n + 1) * 2];
            var tris = new int[n * 6];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, x, z;
                Vector3 normal;
                if (radius > 0f)
                {
                    float a = (t - 0.5f) * (width / radius);
                    x = radius * Mathf.Sin(a);
                    z = radius * (1f - Mathf.Cos(a));
                    normal = new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a));
                }
                else
                {
                    x = (t - 0.5f) * width;
                    z = 0f;
                    normal = Vector3.back;
                }
                verts[i * 2] = new Vector3(x, -height * 0.5f, z);
                verts[i * 2 + 1] = new Vector3(x, height * 0.5f, z);
                normals[i * 2] = normals[i * 2 + 1] = normal;
                uvs[i * 2] = new Vector2(Mathf.Lerp(u0, u1, t), v0);
                uvs[i * 2 + 1] = new Vector2(Mathf.Lerp(u0, u1, t), v1);
            }
            for (int i = 0; i < n; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;      // bottom left, top left, bottom right, top right
                tris[i * 6] = a; tris[i * 6 + 1] = b; tris[i * 6 + 2] = d;
                tris[i * 6 + 3] = a; tris[i * 6 + 4] = d; tris[i * 6 + 5] = c;
            }
            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            string path = MeshDir + "/" + name + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = centre;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = sheet;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            return go;
        }

        /// <summary>A square label on the front of a bottle, two fifths of the way up it.</summary>
        static void LabelBottle(Transform bottle, int cell, Material sheet)
        {
            Bounds b = WorldBounds(bottle.gameObject);
            float side = Mathf.Min(b.size.x * 0.74f, b.size.y * 0.38f);
            Label(bottle.name + " Label", bottle.parent, new Vector3(b.center.x, b.min.y + b.size.y * 0.40f, b.center.z - b.extents.x - 0.015f), side, side, 0f, cell, sheet);
        }

        static GameObject Node(string name, Transform parent, Vector3 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go;
        }

        /// <summary>A plain box (Unity's own cube, without its collider): its middle and its size, in world units.</summary>
        static GameObject Box(string name, Transform parent, Vector3 centre, Vector3 size, Material material, bool shadows = true)
        {
            return Primitive(PrimitiveType.Cube, name, parent, centre, size, material, shadows);
        }

        /// <summary>A flat disc (Unity's own cylinder, without its collider): its middle, its diameter and its thickness, in world units.</summary>
        static GameObject Disc(string name, Transform parent, Vector3 centre, float diameter, float thickness, Material material)
        {
            return Primitive(PrimitiveType.Cylinder, name, parent, centre, new Vector3(diameter, thickness * 0.5f, diameter), material, false);
        }

        static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 centre, Vector3 scale, Material material, bool shadows)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = centre;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            return go;
        }

        static Bounds WorldBounds(GameObject go)
        {
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            bool first = true;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        /// <summary>
        /// A see-through, glossy Lit material for a film of liquid: `color`'s alpha is how much of it shows.
        /// Drawn after the solid things, without writing depth, and it casts no shadow.
        /// </summary>
        static Material Wet(string name, Color color)
        {
            Material mat = Lit(name, color, 0f, 0.96f);
            mat.SetFloat("_Surface", 1f);                      // transparent
            mat.SetFloat("_Blend", 0f);                        // alpha blending
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetShaderPassEnabled("DepthOnly", false);
            mat.SetShaderPassEnabled("ShadowCaster", false);
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>A Universal Render Pipeline Lit material kept under Assets/ContactTime/Materials, made or updated.</summary>
        static Material Lit(string name, Color color, float metallic, float smoothness)
        {
            string path = MatDir + "/" + name + ".mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader) { name = name }; AssetDatabase.CreateAsset(mat, path); }
            else if (mat.shader != shader) mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.SetColor("_Color", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
