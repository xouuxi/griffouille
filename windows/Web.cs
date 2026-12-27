using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Skin = global::Style;

/// The settings window. The interface is a web app (React) shown inside the window by WebView2, which is already part of Windows 11.
/// The cat itself is still drawn here: every frame is sent to the page as a small picture.
sealed class WebStudio : Window
{
    public static string UiFolder => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ui");
    public static bool Available { get { try { return Directory.Exists(UiFolder) && !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString()); } catch (Exception) { return false; } } }

    readonly Model model; readonly Animator anim = new Animator(); readonly WebView2 web = new WebView2();
    readonly JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
    readonly DispatcherTimer pump = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
    readonly Dictionary<string, string> thumbs = new Dictionary<string, string>();
    readonly List<Skin> history = new List<Skin>(); string histId = "", histKey = ""; Skin histCopy; DateTime histAt; bool restoring;
    Microsoft.Web.WebView2.Core.CoreWebView2SharedBuffer shared; Act act = Act.idle; bool bones; Surface canvas; DateTime lastTick = DateTime.Now; int sentAct = -1;
    public bool Ready { get; private set; }
    public readonly List<string> Errors = new List<string>();

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    static bool SystemIsLight() { try { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) return k?.GetValue("AppsUseLightTheme") is int v && v == 1; } catch (Exception) { return false; } }
    /// The accent colour chosen in the computer's settings (null when it cannot be read).
    static string Accent
    {
        get
        {
            try   // the colour picked in Windows settings (stored as AABBGGRR)
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM"))
                    if (k?.GetValue("AccentColor") is int v) return (v & 0xFF).ToString("X2") + ((v >> 8) & 0xFF).ToString("X2") + ((v >> 16) & 0xFF).ToString("X2");
                var c = SystemParameters.WindowGlassColor; return c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
            }
            catch (Exception) { return null; }
        }
    }
    bool IsDark => model.set.theme == 1 || (model.set.theme < 0 && !SystemIsLight());

    readonly Action toggleYarn; readonly Func<bool> hasYarn;
    public WebStudio(Model m, Action toggleYarn = null, Func<bool> hasYarn = null)
    {
        model = m; this.toggleYarn = toggleYarn; this.hasYarn = hasYarn ?? (() => false); Title = "Griffouille"; Width = 1180; Height = 860; MinWidth = 1060; MinHeight = 720; MaxHeight = SystemParameters.WorkArea.Height; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Content = web; Chrome();
        SourceInitialized += (o, e) => Chrome();
        Loaded += async (o, e) => { try { await Init(); } catch (Exception x) { Errors.Add("init: " + x.Message); } };
        pump.Tick += (o, e) => Tick();
        model.Changed += OnModel; model.Toggled += OnModel;
        SystemParameters.StaticPropertyChanged += OnSystem;
        Closed += (o, e) => { SystemParameters.StaticPropertyChanged -= OnSystem; pump.Stop(); model.Changed -= OnModel; model.Toggled -= OnModel; canvas?.Dispose(); web.Dispose(); model.Save(); };
    }

    void Chrome()
    {
        bool dark = IsDark; var c = dark ? System.Drawing.Color.FromArgb(0x11, 0x11, 0x15) : System.Drawing.Color.FromArgb(0xF3, 0xF0, 0xE9);
        Background = new SolidColorBrush(Color.FromRgb(c.R, c.G, c.B)); web.DefaultBackgroundColor = c;
        var h = new WindowInteropHelper(this).Handle; if (h != IntPtr.Zero) { int d = dark ? 1 : 0; DwmSetWindowAttribute(h, 20, ref d, 4); }
    }

    async Task Init()
    {
        var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Store.Folder, "webview"));
        await web.EnsureCoreWebView2Async(env);
        var c = web.CoreWebView2; var st = c.Settings;
        st.AreDefaultContextMenusEnabled = false; st.IsStatusBarEnabled = false; st.IsZoomControlEnabled = false; st.IsPinchZoomEnabled = false; st.IsSwipeNavigationEnabled = false; st.AreBrowserAcceleratorKeysEnabled = false;
        st.AreDevToolsEnabled = Environment.GetEnvironmentVariable("CATCURSOR_DEBUG") != null;
        c.SetVirtualHostNameToFolderMapping("griffouille.local", UiFolder, CoreWebView2HostResourceAccessKind.Allow);
        c.WebMessageReceived += (s, e) => { try { OnMessage(e.TryGetWebMessageAsString()); } catch (Exception x) { Errors.Add("message: " + x); } };
        c.Navigate("https://griffouille.local/index.html");
    }

    void Post(string s) { try { web.CoreWebView2?.PostWebMessageAsString(s); } catch (Exception) { } }
    void OnSystem(object o, System.ComponentModel.PropertyChangedEventArgs e) { if (Ready) Dispatcher.BeginInvoke(new Action(() => { Chrome(); SendState(); })); }       // the user changed the accent colour or light/dark in Windows
    void OnModel() { Track(model.Current); if (Ready) { Chrome(); SendState(); } }

    // ---- state the page shows
    Dictionary<string, object> SettingsJson() { var d = new Dictionary<string, object>(); foreach (var f in typeof(Settings).GetFields()) if (f.FieldType != typeof(List<string>)) d[f.Name] = f.GetValue(model.set); return d; }
    void SendState()
    {
        var items = model.Gallery.Select(s => new Dictionary<string, object> { { "style", s.ToWeb() }, { "builtin", s.IsBuiltin } }).ToList();
        Post("s:" + js.Serialize(new Dictionary<string, object> {
            { "selected", model.Current.id }, { "items", items }, { "settings", SettingsJson() }, { "acts", Acts.Labels }, { "canUndo", history.Count > 0 },
            { "atLogin", model.AtLogin }, { "dark", IsDark }, { "accent", Accent }, { "yarn", hasYarn() }, { "hiddenCount", model.set.hidden.Count } }));
    }

    // ---- undo: remembers how the style looked before you started changing it. A quick series of changes (a slider drag) counts as one.
    void Track(Skin s)
    {
        if (restoring) return;
        if (s.id != histId) { history.Clear(); histId = s.id; histKey = s.Key; histCopy = s.Copy(); return; }
        if (s.Key == histKey) return;
        if ((DateTime.Now - histAt).TotalMilliseconds > 700) { history.Add(histCopy); if (history.Count > 60) history.RemoveAt(0); histAt = DateTime.Now; }
        histKey = s.Key; histCopy = s.Copy();
    }
    void Undo()
    {
        if (history.Count == 0) return;
        var old = history[history.Count - 1]; history.RemoveAt(history.Count - 1); restoring = true; histAt = DateTime.MinValue;
        try
        {
            if (old.id != model.Current.id) { var copy = model.Current.id; model.Select(old.id); model.Delete(copy); histId = old.id; histKey = old.Key; histCopy = old.Copy(); }   // back to the original
            else { histKey = old.Key; histCopy = old.Copy(); model.Edit(s => s.Restore(old)); }
        }
        finally { restoring = false; }
        SendState();
    }

    // ---- what the page asks for
    static string Str(IDictionary<string, object> m, string k) => Convert.ToString(m[k]);
    void OnMessage(string raw)
    {
        var m = js.Deserialize<Dictionary<string, object>>(raw); string t = Str(m, "t");
        switch (t)
        {
            case "ready": try { shared = web.CoreWebView2.Environment.CreateSharedBuffer(480 * 440 * 4); web.CoreWebView2.PostSharedBufferToScript(shared, CoreWebView2SharedBufferAccess.ReadOnly, null); } catch (Exception) { shared = null; }     // without it, frames go as pictures
                Ready = true; Chrome(); Track(model.Current); SendState(); Play(Act.idle); lastTick = DateTime.Now; pump.Start(); break;
            case "log": Errors.Add(Str(m, "text")); break;
            case "select": model.Select(Str(m, "id")); break;
            case "edit":
                {
                    var patch = (IDictionary<string, object>)m["patch"]; var before = model.Current.Copy(); model.Edit(s => s.Patch(patch));
                    if (model.Current.id != before.id) { history.Add(before); histAt = DateTime.Now; SendState(); }      // the first change to an original made your own copy: undo goes back to the original
                }
                break;
            case "undo": Undo(); break;
            case "random": model.Add(Skin.Surprise()); break;
            case "duplicate": model.Duplicate(); break;
            case "delete": model.Delete(Str(m, "id")); SendState(); break;
            case "restore": model.RestoreBuiltins(); SendState(); break;
            case "setting": Setting(Str(m, "key"), m["value"]); break;
            case "play": Play((Act)Convert.ToInt32(m["act"])); model.Sound(act); break;
            case "bones": bones = Convert.ToBoolean(m["on"]); break;
            case "turn": anim.heading = M.wrapAngle(anim.heading + (float)Convert.ToDouble(m["dx"]) * 0.014f); break;
            case "picture": Picture(); break;
            case "yarn": toggleYarn?.Invoke(); var later = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) }; later.Tick += (o, e) => { later.Stop(); SendState(); }; later.Start(); break;
            case "login": try { model.AtLogin = Convert.ToBoolean(m["on"]); } catch (Exception e) when (e is UnauthorizedAccessException || e is System.Security.SecurityException) { MessageBox.Show(this, "Windows a refusé : " + e.Message, "Griffouille"); } SendState(); break;
            case "req": Answer(m); break;
        }
    }

    void Setting(string key, object value)
    {
        var f = typeof(Settings).GetField(key); if (f == null || f.FieldType == typeof(string) || f.FieldType == typeof(List<string>)) return;
        object v = f.FieldType == typeof(bool) ? (object)Convert.ToBoolean(value) : f.FieldType == typeof(int) ? (object)(int)Math.Round(Convert.ToDouble(value)) : Convert.ToDouble(value);
        if (key == "enabled") { model.Toggle((bool)v); SendState(); return; }       // Toggle checks the old value itself
        if (key == "size") v = Math.Max(36, Math.Min(150, (double)v)); else if (key == "opacity") v = Math.Max(0.3, Math.Min(1, (double)v)); else if (key == "dotSize") v = Math.Max(40, Math.Min(300, (double)v)); else if (key == "soundVolume") v = Math.Max(0.05, Math.Min(1, (double)v));
        f.SetValue(model.set, v); model.SaveSoon(); if (key == "theme") Chrome(); SendState();
    }

    void Picture()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Choisis une image. Un PNG à fond transparent est idéal.", Filter = "Images|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.tif;*.tiff" };
        if (d.ShowDialog(this) != true) return;
        try { using (System.Drawing.Image.FromFile(d.FileName)) { } model.UsePicture(d.FileName); }
        catch (Exception e) when (e is OutOfMemoryException || e is IOException || e is UnauthorizedAccessException) { MessageBox.Show(this, "Impossible d'ouvrir cette image. Essaie un PNG ou un JPEG.", "Griffouille"); }
    }

    void Play(Act a) { act = a; anim.play(a, true); sentAct = (int)a; Post("a:" + sentAct); }

    // A picture of a character, on request. Cached, because the page asks for the same ones again and again.
    void Answer(IDictionary<string, object> m)
    {
        var args = (IDictionary<string, object>)m["args"]; string op = Str(m, "op"), data = null;
        if (op == "thumb")
        {
            var s = new Skin(); s.Patch((IDictionary<string, object>)args["style"]); bool head = Str(args, "kind") == "head"; string key = (head ? "h" : "b") + s.Key;
            if (!thumbs.TryGetValue(key, out data))
            {
                if (thumbs.Count > 400) thumbs.Clear();
                using (var bmp = head ? Still.Head(s, 96) : Still.Thumb(s, 144)) using (var ms = new MemoryStream()) { bmp.Save(ms, ImageFormat.Png); data = "data:image/png;base64," + Convert.ToBase64String(ms.ToArray()); }
                thumbs[key] = data;
            }
        }
        Post("r:" + js.Serialize(new Dictionary<string, object> { { "id", Convert.ToInt32(m["id"]) }, { "data", data } }));
    }

    // ---- the live cat, about thirty times a second
    void Tick()
    {
        if (!Ready || WindowState == WindowState.Minimized || !IsVisible) return;
        var now = DateTime.Now; float dt = M.clamp((float)(now - lastTick).TotalSeconds, 0.001f, 0.05f); lastTick = now;
        anim.gait = act == Act.run ? 2.7f : 1.5f; anim.step(dt);
        if (act.Duration() != null && anim.finished) Play(Act.idle);
        if (canvas == null) canvas = new Surface(480, 440);
        Still.Live(canvas, anim, model.Current, 2f, 0, 0, bones && model.Current.animal != Animal.picture);
        Native.GdiFlush();
        if (shared != null) { Unpremultiply(canvas, shared.Buffer); Post("f:"); return; }
        using (var ms = new MemoryStream()) { canvas.bmp.Save(ms, ImageFormat.Png); Post("f:" + Convert.ToBase64String(ms.ToArray())); }
    }

    /// The surface holds premultiplied BGRA; a web canvas wants plain RGBA.
    static unsafe void Unpremultiply(Surface s, IntPtr to)
    {
        byte* a = (byte*)s.bits, b = (byte*)to; int n = 480 * 440;
        for (int i = 0; i < n; i++, a += 4, b += 4)
        {
            int al = a[3];
            if (al == 0) { b[0] = b[1] = b[2] = b[3] = 0; continue; }
            if (al == 255) { b[0] = a[2]; b[1] = a[1]; b[2] = a[0]; b[3] = 255; continue; }
            b[0] = (byte)Math.Min(255, a[2] * 255 / al); b[1] = (byte)Math.Min(255, a[1] * 255 / al); b[2] = (byte)Math.Min(255, a[0] * 255 / al); b[3] = (byte)al;
        }
    }

    // ---- for the tests
    public Task<string> Eval(string script) => web.CoreWebView2.ExecuteScriptAsync(script);
    public async Task Shot(string path) { using (var f = File.Create(path)) await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, f); }
}
