using System;
using System.IO;
using System.Net;
using System.Threading;
using UnityEditor;
using UnityEngine;

namespace ContactTime.EditorTools
{
    /// <summary>
    /// Opens the browser build on this computer. Menu: Contact Time > Open the Build in a Browser.
    /// A page opened straight from the disk cannot load the lab's files, so this serves
    /// the build (the folder docs) at http://localhost:8137/ from inside the editor and opens that address
    /// in the default browser. The address works for as long as the editor stays open and the
    /// scripts are not recompiled; choose the menu item again after that. Only this computer can
    /// reach it.
    /// </summary>
    public static class ContactServe
    {
        public const int Port = 8137;
        static HttpListener listener;
        static string root;

        public static string Address { get { return "http://localhost:" + Port + "/index.html"; } }

        [MenuItem("Contact Time/Open the Build in a Browser")]
        public static void Open()
        {
            if (StartServer()) Application.OpenURL(Address);
        }

        /// <summary>Starts serving the build, if it is not being served already. False when there is no build or the port is taken.</summary>
        public static bool StartServer()
        {
            string folder = Path.GetFullPath(Path.Combine(Directory.GetParent(Application.dataPath).FullName, ContactWebBuild.OutputFolder));
            if (!File.Exists(Path.Combine(folder, "index.html")))
            {
                Debug.LogWarning("Contact Time: there is no build yet. Run Contact Time > Build for the Browser first.");
                return false;
            }
            root = folder;
            if (listener != null) return true;
            try
            {
                var started = new HttpListener();
                started.Prefixes.Add("http://localhost:" + Port + "/");
                started.Start();
                listener = started;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Contact Time: could not serve the build at port " + Port + " (" + e.Message + ").");
                return false;
            }
            var thread = new Thread(Serve) { IsBackground = true, Name = "Contact Time build server" };
            thread.Start(listener);
            AssemblyReloadEvents.beforeAssemblyReload += StopServer;
            EditorApplication.quitting += StopServer;
            Debug.Log("Contact Time: serving " + root + " at " + Address);
            return true;
        }

        public static void StopServer()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= StopServer;
            EditorApplication.quitting -= StopServer;
            HttpListener stopping = listener;
            listener = null;
            if (stopping != null) { try { stopping.Close(); } catch (Exception) { /* already closed */ } }
        }

        static void Serve(object serving)
        {
            var l = (HttpListener)serving;
            while (l.IsListening)
            {
                HttpListenerContext context;
                try { context = l.GetContext(); }
                catch (Exception) { return; }           // the listener was closed
                try { Answer(context); }
                catch (Exception) { /* the browser went away mid-answer */ }
            }
        }

        static void Answer(HttpListenerContext context)
        {
            HttpListenerResponse response = context.Response;
            string path = Uri.UnescapeDataString(context.Request.Url.AbsolutePath).TrimStart('/');
            if (path == "") path = "index.html";
            string file = Path.GetFullPath(Path.Combine(root, path));
            // nothing outside the build folder is ever sent
            if (!file.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(file))
            {
                response.StatusCode = 404;
                response.Close();
                return;
            }
            byte[] bytes = File.ReadAllBytes(file);
            response.ContentType = ContentType(Path.GetExtension(file).ToLowerInvariant());
            response.AddHeader("Cache-Control", "no-store");      // a rebuilt lab is never shown from the browser's cache
            response.ContentLength64 = bytes.Length;
            if (context.Request.HttpMethod != "HEAD") response.OutputStream.Write(bytes, 0, bytes.Length);
            response.Close();
        }

        static string ContentType(string extension)
        {
            switch (extension)
            {
                case ".html": return "text/html; charset=utf-8";
                case ".js": return "application/javascript; charset=utf-8";
                case ".css": return "text/css; charset=utf-8";
                case ".json": return "application/json";
                case ".wasm": return "application/wasm";
                case ".png": return "image/png";
                case ".jpg": return "image/jpeg";
                case ".svg": return "image/svg+xml";
                default: return "application/octet-stream";      // the lab's own .unityweb files, unpacked by the page
            }
        }
    }
}
