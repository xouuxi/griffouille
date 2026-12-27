using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

static class Store
{
    /// Tests set CATCURSOR_DIR and get their own settings, so they never touch the real ones.
    public static readonly string Folder = Pick();
    static string Pick()
    {
        if (Environment.GetEnvironmentVariable("CATCURSOR_DIR") is string test) return test;
        string data = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), now = Path.Combine(data, "Griffouille"), before = Path.Combine(data, "Cat Cursor");
        try { if (!Directory.Exists(now) && Directory.Exists(before)) Directory.Move(before, now); }      // the app used to be called Cat Cursor: keep the characters and settings
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        return now;
    }
    static Store() { Directory.CreateDirectory(Folder); }
    public static void Write(string name, object o)
    {
        string p = Path.Combine(Folder, name), t = p + ".new";
        File.WriteAllText(t, new JavaScriptSerializer().Serialize(o));
        if (File.Exists(p)) File.Replace(t, p, null); else File.Move(t, p);
    }
}

sealed class Settings
{
    public string selected = "midnight";
    public bool enabled = true, hidePointer = true, showDot = true, naps = true, sounds = true;
    public List<string> hidden = new List<string>();     // original characters the user deleted
    public double dotSize = 100;                          // size of the dot that replaces the arrow, in percent
    public int theme = -1;                          // -1 follow Windows, 0 light, 1 dark
    public int typingMode = 2;                      // 0 = ignore, 1 = step aside, 2 = the cat types too
    public bool reactErrors = true, reactLoading = true, speech = true, jumps = true;
    public double size = 72, opacity = 1, soundVolume = 0.5;
}

sealed class Model
{
    public Settings set = new Settings();
    public readonly List<Style> custom = new List<Style>();
    volatile Style now = Style.Builtins[0];
    public Style Current => now;                    // the cat's thread reads this, so a style is replaced, never changed in place
    public event Action Changed;                    // the style, or the list of styles
    public event Action Toggled;
    Timer saving;

    public Model()
    {
        var js = new JavaScriptSerializer(); string s = Path.Combine(Store.Folder, "settings.json"), l = Path.Combine(Store.Folder, "styles.json");
        try { if (File.Exists(s)) set = js.Deserialize<Settings>(File.ReadAllText(s)) ?? set; } catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is IOException) { }
        set.size = Math.Max(36, Math.Min(150, set.size)); set.opacity = Math.Max(0.3, Math.Min(1, set.opacity)); set.soundVolume = Math.Max(0.05, Math.Min(1, set.soundVolume));
        try { if (File.Exists(l)) custom.AddRange(js.Deserialize<List<Dictionary<string, object>>>(File.ReadAllText(l)).Select(Style.FromJson)); }
        catch (Exception e) when (!(e is OutOfMemoryException)) { custom.Clear(); try { File.Copy(l, Path.Combine(Store.Folder, "styles-unreadable-" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".json")); } catch (IOException) { } }
        now = Find();
    }
    /// Every character on the shelf, newest first, without the original ones that were deleted.
    public IEnumerable<Style> Gallery => custom.AsEnumerable().Reverse().Concat(Style.Builtins.Where(b => !set.hidden.Contains(b.id)));
    Style Find() => Gallery.FirstOrDefault(x => x.id == set.selected) ?? Gallery.FirstOrDefault() ?? Style.Builtins[0];
    public IEnumerable<Style> All => Style.Builtins.Where(b => !set.hidden.Contains(b.id)).Concat(custom);
    void Touch() { now = Find(); SaveSoon(); Changed?.Invoke(); }
    public void Select(string id) { set.selected = id; Touch(); }

    /// Changing a built-in style makes a copy first, so the originals always stay.
    public void Edit(Action<Style> change)
    {
        var old = now; var s = old.Copy(); change(s);
        if (s.Key == old.Key) return;
        if (s.IsBuiltin) { s.id = NewId(); if (s.name == old.name) s.name = "My " + old.name; custom.Add(s); set.selected = s.id; }
        else { int i = custom.FindIndex(x => x.id == s.id); if (i < 0) return; custom[i] = s; }
        Touch();
    }
    static string NewId() => Guid.NewGuid().ToString().ToUpperInvariant();
    public void Add(Style s) { custom.Add(s); Select(s.id); }
    public void Duplicate() { var s = now.Copy(); s.id = NewId(); s.name = "My " + s.name.Replace("My ", ""); Add(s); }
    /// Deletes a character. An original one is only hidden, and can be brought back. The last one cannot be deleted.
    public bool Delete(string id)
    {
        var s = Gallery.FirstOrDefault(x => x.id == id); if (s == null || Gallery.Count() <= 1) return false;
        if (s.IsBuiltin) { if (!set.hidden.Contains(id)) set.hidden.Add(id); } else custom.RemoveAll(x => x.id == id);
        if (set.selected == id) set.selected = Gallery.First().id;
        Touch(); return true;
    }
    public void RestoreBuiltins() { set.hidden.Clear(); Touch(); }
    public void Remove(Style s) { custom.RemoveAll(x => x.id == s.id); if (set.selected == s.id) set.selected = "midnight"; Touch(); }
    public void UsePicture(string file) { string n = NewId() + Path.GetExtension(file); File.Copy(file, Path.Combine(Store.Folder, n)); Edit(s => { s.animal = Animal.picture; s.imageFile = n; }); }

    public void Toggle(bool on) { if (set.enabled == on) return; set.enabled = on; SaveSoon(); Toggled?.Invoke(); }
    public void Sound(Act a) { if (set.sounds) Sounds.Play(a, now.animal, set.soundVolume); }

    public void SaveSoon() { if (saving == null) saving = new Timer(_ => Save()); saving.Change(400, Timeout.Infinite); }
    public void Save()
    {
        lock (custom) try { Store.Write("settings.json", set); Store.Write("styles.json", custom.ToArray().Select(s => s.ToJson()).ToArray()); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }        // disk full or locked: try again at the next change
    }

    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public bool AtLogin
    {
        get { using (var k = Registry.CurrentUser.OpenSubKey(Run)) return k?.GetValue("Griffouille") is string s && s.IndexOf(Program.Exe, StringComparison.OrdinalIgnoreCase) >= 0; }
        set { using (var k = Registry.CurrentUser.CreateSubKey(Run)) if (value) k.SetValue("Griffouille", "\"" + Program.Exe + "\" --background"); else k.DeleteValue("Griffouille", false); }
    }
}
