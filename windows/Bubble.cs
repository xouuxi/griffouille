using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Text.RegularExpressions;

/// What the foreground window's title says about the page: loading, finished, or an error.
static class PageWatch
{
    static readonly Regex Loading = new Regex(@"^\s*(loading|chargement|connecting|connexion|waiting for|en attente de)\b|\b(loading|chargement)\W*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static readonly Regex Error = new Regex(@"\b(40[0-9]|50[0-9])\b|not found|introuvable|non trouv|can.t be reached|inaccessible|impossible d.acc|err_[a-z_]+|site can.t|connection (timed out|refused|reset)|bad gateway|forbidden|acc[eè]s refus|page cannot be displayed|aucune connexion|no internet|hors connexion", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    public static string Title()
    {
        if (Environment.GetEnvironmentVariable("CATCURSOR_TITLE") is string fake) return fake;       // tests pretend a page title
        var sb = new System.Text.StringBuilder(256); var h = Native.GetForegroundWindow(); if (h == IntPtr.Zero) return "";
        Native.GetWindowText(h, sb, 256); return sb.ToString();
    }
    public static bool IsLoading(string t) => t.Length > 0 && Loading.IsMatch(t);
    /// A short line for the cat to say, or null when the title is not an error page.
    public static string ErrorLine(string t)
    {
        if (t.Length == 0 || !Error.IsMatch(t)) return null;
        var c = Regex.Match(t, @"\b(40[0-9]|50[0-9])\b");
        switch (c.Success ? c.Value : "")
        {
            case "404": return "Erreur 404... cette page n'existe pas.";
            case "403": return "Erreur 403... on n'a pas le droit d'entrer.";
            case "401": return "Erreur 401... il faut se connecter.";
            case "500": case "502": case "503": case "504": return "Erreur " + c.Value + "... le serveur est en panne.";
        }
        if (Regex.IsMatch(t, "timed out|expir|injoignable|reached|accéder|acceder", RegexOptions.IgnoreCase)) return "Je n'arrive pas à joindre ce site...";
        if (Regex.IsMatch(t, "internet|connexion|hors", RegexOptions.IgnoreCase)) return "Plus de connexion internet...";
        return "Oups... une erreur est survenue.";
    }
}

/// A speech bubble that floats above the cat. Click-through, so it never gets in the way.
sealed class Bubble : IDisposable
{
    readonly Layer win = new Layer(false); string text = ""; double age = 99, life; int w, h; bool built;
    public bool Showing => age < life;
    public void Say(string t, double seconds) { if (t == text && Showing) { life = age + seconds; return; } text = t; age = 0; life = seconds; built = false; }
    public void Hush() { if (Showing) life = Math.Min(life, age + 0.35); }

    void Paint(double S)
    {
        using (var f = new Font("Segoe UI", (float)(11.5 * S), FontStyle.Bold, GraphicsUnit.Pixel)) using (var tmp = new Bitmap(1, 1)) using (var g0 = Graphics.FromImage(tmp))
        {
            var sz = g0.MeasureString(text, f, (int)(260 * S)); int pad = (int)(10 * S), tail = (int)(9 * S);
            w = (int)Math.Ceiling(sz.Width) + 2 * pad + 4; h = (int)Math.Ceiling(sz.Height) + 2 * pad + tail + 4;
            var c = win.Canvas(w, h); c.Clear();
            using (var g = Graphics.FromImage(c.bmp)) using (var path = new GraphicsPath()) using (var fill = new SolidBrush(Color.FromArgb(246, 255, 255, 255))) using (var ink = new SolidBrush(Color.FromArgb(255, 29, 29, 31)))
            using (var edge = new Pen(Color.FromArgb(60, 0, 0, 0), 1.2f))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
                float r = 13 * (float)S, bw = w - 3, bh = h - tail - 3;
                path.AddArc(1, 1, r * 2, r * 2, 180, 90); path.AddArc(bw - r * 2, 1, r * 2, r * 2, 270, 90); path.AddArc(bw - r * 2, bh - r * 2, r * 2, r * 2, 0, 90);
                path.AddLine(w / 2f + tail, bh, w / 2f, bh + tail); path.AddLine(w / 2f, bh + tail, w / 2f - tail, bh);
                path.AddArc(1, bh - r * 2, r * 2, r * 2, 90, 90); path.CloseFigure();
                g.FillPath(fill, path); g.DrawPath(edge, path);
                g.DrawString(text, f, ink, new RectangleF(pad, pad - 1, w - 2 * pad, h), new StringFormat { Alignment = StringAlignment.Center });
            }
        }
        built = true;
    }
    /// (x, y): where the tip of the bubble should point, in screen pixels.
    public void Step(double dt, double x, double y, double S)
    {
        if (!Showing) { if (age < 999) { win.Show(false); age = 999; } return; }
        age += dt; if (!built) { Paint(S); win.Show(true); }
        double a = Math.Min(1, age / 0.18) * Math.Min(1, (life - age) / 0.3); double rise = (1 - Math.Min(1, age / 0.25)) * 8 * S;
        win.Present((int)(x - w / 2.0), (int)(y - h + rise), Math.Max(0, a));
        if (age >= life) { win.Show(false); age = 999; }
    }
    public void Raise() => win.Raise();
    public void Dispose() => win.Dispose();
}
