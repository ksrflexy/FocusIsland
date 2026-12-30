
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Net;
using Windows.Media.Control;
using Windows.Devices.Enumeration;
using Windows.Devices.Bluetooth;
using Windows.Storage.Streams;
using Windows.Foundation;
using Timer = System.Windows.Forms.Timer;
using Point = System.Drawing.Point;
using Size = System.Drawing.Size;
[assembly:System.Reflection.AssemblyVersion("0.2.1.0")]
[assembly:System.Reflection.AssemblyProduct("FocusIsland")]
[assembly:System.Reflection.AssemblyCompany("Batuhan Keser")]
namespace FocusIsland
{
class Track
{
    public string title = "", artist = "";
    public Bitmap image;
    public bool playing;
}
class State
{
    public bool english = true, always = true, animate = true, alerts = true, updates, wireless;
    public int theme, minutes = 25, battery = -1;
    public string device = "", notice = "";
    public Track song = new Track();
    public double[] peaks = new double[37];
    public bool done;
    public Stopwatch sw = new Stopwatch();
    public int left
    {
        get {
            return Math.Max(0, minutes * 60 - (int)sw.Elapsed.TotalSeconds);
        }
    }
    public string Clock
    {
        get {
            return Fmt(left);
        }
    }
    public static string Fmt(int s)
    {
        s = Math.Max(0, s);
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }
    public void Reset(int m)
    {
        minutes = m;
        done = false;
        sw.Reset();
        notice = "";
    }
    public void Toggle()
    {
        if (done)
            Reset(minutes);
        if (sw.IsRunning)
            sw.Stop();
        else
            sw.Start();
    }
    public void Peak(double v)
    {
        Array.Copy(peaks, 1, peaks, 0, peaks.Length - 1);
        peaks[peaks.Length - 1] = Math.Min(1, Math.Max(0, v));
    }
    public string T(string tr, string en) { return english ? en : tr; }
    public string Title
    {
        get {
            return string.IsNullOrEmpty(song.title) ? T("Medya bekleniyor", "Ready for music") : song.title;
        }
    }
    public string Artist
    {
        get {
            return string.IsNullOrEmpty(song.artist) ? T("Bir oynatıcı aç", "Open a media player")
                                                     : song.artist;
        }
    }
    public Color Accent
    {
        get {
            return Art.Palette[theme];
        }
    }
}
static class Art
{
    public static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }
    public static Color[] Palette = { C(255, 181, 91), C(98, 232, 193), C(178, 152, 255), C(255, 129, 150) };
    public static Color ink = C(248, 249, 253), muted = C(162, 170, 191), slate = C(38, 43, 56),
                        night = C(13, 15, 22), panel = C(23, 26, 36);
    public static Color tint(Color c, double f)
    {
        return C((int)(night.R * (1 - f) + c.R * f), (int)(night.G * (1 - f) + c.G * f),
                 (int)(night.B * (1 - f) + c.B * f));
    }
    public static GraphicsPath R(float x, float y, float w, float h, float r)
    {
        var p = new GraphicsPath();
        float d = Math.Min(r * 2, Math.Min(w, h));
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
    public static void Box(Graphics g, Color c, float x, float y, float w, float h, float r,
                           Color? edge = null)
    {
        using (var p = R(x, y, w, h, r)) using (var b = new SolidBrush(c))
        {
            g.FillPath(b, p);
            if (edge.HasValue)
                using (var pen = new Pen(edge.Value, 1)) g.DrawPath(pen, p);
        }
    }
    public static void Dot(Graphics g, Color c, float x, float y, float r)
    {
        using (var b = new SolidBrush(c)) g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
    }
    public static void Line(Graphics g, Color color, float w, params float[] xy)
    {
        using (var p = new Pen(color, w) { LineJoin = LineJoin.Round, StartCap = LineCap.Round,
                                           EndCap = LineCap.Round }) for (int i = 2; i < xy.Length; i += 2)
            g.DrawLine(p, xy[i - 2], xy[i - 1], xy[i], xy[i + 1]);
    }
    public static void Text(Graphics g, string s, float x, float y, float w, float h, float z, Color c,
                            bool bold = false, bool center = false)
    {
        using (var f = new Font(
                   "Segoe UI", z, bold ? FontStyle.Bold : FontStyle.Regular,
                   GraphicsUnit.Pixel)) using (var b = new SolidBrush(c)) using (var sf = new StringFormat {
            Alignment = center ? StringAlignment.Center : StringAlignment.Near,
            LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap,
            Trimming = StringTrimming.EllipsisCharacter
        }) g.DrawString(s, f, b, new RectangleF(x, y, w, h), sf);
    }
    public static void Init(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
    }
    public static void Cover(Graphics g, State s, float x, float y, float size)
    {
        var saved = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(size / 100, size / 100);
        using (var r = R(0, 0, 100, 100, 21))
        {
            g.SetClip(r, CombineMode.Intersect);
            if (s.song.image != null)
                g.DrawImage(s.song.image, 0, 0, 100, 100);
            else
            {
                using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 100), C(98, 56, 143),
                                                       C(253, 118, 53), 76))
                    g.FillRectangle(b, 0, 0, 100, 100);
                Dot(g, C(255, 218, 129), 54, 45, 26);
                for (int k = 0; k < 5; k++)
                {
                    using (var p = new GraphicsPath())
                    {
                        p.AddBezier(-5, 54 + k * 8, 24, 30 + k * 12, 42, 97 - k * 5, 108, 38 + k * 12);
                        p.AddLine(108, 110, -5, 110);
                        p.CloseFigure();
                        using (var b = new SolidBrush(C(156 - 33 * k, 47 - 6 * k, 86 - 10 * k)))
                            g.FillPath(b, p);
                    }
                }
            }
        }
        g.Restore(saved);
    }
    public static void Waves(Graphics g, State s, float x, float y, float span, float height, int bars)
    {
        for (int i = 0; i < bars; i++)
        {
            float a = (float)Math.Pow(s.peaks[37 - bars + i], .6);
            float h = 3 + height * a;
            float px = x + i * span / bars;
            Box(g, tint(s.Accent, .52 + .48 * i / bars), px, y - h / 2, span / bars * .61f, h, 2);
        }
    }
    public static void Play(Graphics g, float x, float y, int dir, Color c, bool pause = false)
    {
        if (pause)
        {
            Box(g, c, x - 7, y - 8, 5, 16, 2);
            Box(g, c, x + 2, y - 8, 5, 16, 2);
            return;
        }
        using (var b = new SolidBrush(c))
            g.FillPolygon(b, new[] { new PointF(x - dir * 5, y - 8), new PointF(x + dir * 8, y),
                                     new PointF(x - dir * 5, y + 8) });
    }
    public static void Battery(Graphics g, State s, float x, float y)
    {
        Box(g, night, x, y, 24, 13, 3, muted);
        Box(g, muted, x + 26, y + 4, 2, 5, 1);
        if (s.battery > 0)
            Box(g, s.Accent, x + 2, y + 2, Math.Max(1, s.battery * .2f), 9, 2);
        Text(g, s.battery < 0 ? "AC" : s.battery + "%", x + 34, y - 7, 53, 26, 14, ink, true);
    }
    public static void Ring(Graphics g, State s, float x, float y, float radius, float pen)
    {
        using (var p = new Pen(slate, pen))
        {
            g.DrawEllipse(p, x - radius, y - radius, radius * 2, radius * 2);
            p.Color = s.Accent;
            p.StartCap = p.EndCap = LineCap.Round;
            g.DrawArc(p, x - radius, y - radius, radius * 2, radius * 2, -90,
                      Math.Max(.01f, s.left * 359.9f / (s.minutes * 60)));
        }
    }
    public static void Pill(Graphics g, State s, float open)
    {
        Init(g);
        Color a = s.Accent;
        float h = 72 + open * 166;
        using (var path = R(1, 1, 430, h - 2, 33)) using (
            var b = new LinearGradientBrush(new RectangleF(0, 0, 432, h), tint(a, .087), night,
                                            80f)) using (var pen = new Pen(tint(a, .33), 1.3f))
        {
            g.FillPath(b, path);
            g.DrawPath(pen, path);
        }
        if (open < .36)
        {
            Cover(g, s, 13, 12, 48);
            if (s.notice.Length > 0)
            {
                Text(g, s.notice, 75, 6, 304, 59, 16, ink, true);
                return;
            }
            Waves(g, s, 78, 36, 89, 37, 15);
            Line(g, slate, 1, 184, 20, 184, 52);
            Ring(g, s, 210, 36, 10, 2.5f);
            Text(g, s.Clock, 230, 11, 86, 50, 21, ink, true);
            Battery(g, s, 314, 30);
            Line(g, muted, 2, 400, 33, 405, 38, 410, 33);
            return;
        }
        Cover(g, s, 20, 18, 69);
        Text(g, s.Title, 103, 16, 260, 34, 21, ink, true);
        Text(g, s.Artist, 103, 48, 245, 27, 15, muted);
        Line(g, muted, 2, 390, 42, 397, 35, 404, 42);
        Waves(g, s, 23, 120, 179, 39, 37);
        Play(g, 251, 120, -1, ink);
        Line(g, ink, 3, 242, 113, 242, 127);
        Dot(g, a, 311, 120, 23);
        Play(g, 311, 120, 1, night, s.song.playing);
        Play(g, 371, 120, 1, ink);
        Line(g, ink, 3, 380, 113, 380, 127);
        Line(g, slate, 1, 22, 155, 410, 155);
        Ring(g, s, 42, 193, 17, 3);
        Play(g, 42, 193, 1, a, s.sw.IsRunning);
        Text(g, s.Clock, 70, 171, 92, 43, 22, ink, true);
        Text(g,
             s.notice.Length > 0   ? s.notice
             : s.device.Length > 0 ? s.device
                                   : s.T("Odak", "Focus"),
             166, 171, 145, 43, 14, muted, true);
        Battery(g, s, 327, 187);
    }

    public static void Button(Graphics g, string title, int x, int y, int w, Color bg, Color fg,
                              int height = 41)
    {
        Box(g, bg, x, y, w, height, 13);
        Text(g, title, x, y, w, height, 15, fg, true, true);
    }
    public static void Dash(Graphics g, State s, bool shown, bool settings)
    {
        Init(g);
        Color a = s.Accent;
        g.Clear(night);
        Box(g, a, 27, 24, 44, 44, 14);
        Text(g, "F", 27, 24, 44, 44, 28, night, true, true);
        Text(g, "FocusIsland", 83, 18, 287, 52, 26, ink, true);
        Button(g, s.english ? "TR" : "EN", 598, 25, 60, slate, ink);
        Button(g, settings ? s.T("Geri", "Back") : s.T("Ayarlar", "Settings"), 670, 25, 122, slate, ink);
        if (settings)
        {
            Text(g, s.T("Tercihler", "Preferences"), 29, 91, 550, 44, 26, ink, true);
            string[] labels = {
                s.T("Üstte tut", "Always on top"), s.T("Panel animasyonu", "Animate the island"),
                s.T("Ses ve süre uyarıları", "Chimes and timer alerts"),
                s.T("Bluetooth durumunu göster", "Show connected Bluetooth devices"),
                s.T("Güncellemeleri otomatik kontrol et", "Check GitHub for updates on launch")
            };
            bool[] flags = { s.always, s.animate, s.alerts, s.wireless, s.updates };
            for (int k = 0; k < 5; k++)
            {
                int y = 150 + k * 58;
                Box(g, panel, 28, y, 764, 53, 12);
                Text(g, labels[k], 46, y, 650, 53, 17, ink, true);
                Box(g, flags[k] ? a : slate, 720, y + 12, 52, 28, 14);
                Dot(g, flags[k] ? night : muted, flags[k] ? 758 : 734, y + 26, 10);
            }
            Button(g, "GitHub Releases", 29, 454, 184, slate, ink);
            Text(g,
                 s.T("Sürüm denetimi GitHub’a bağlanır. Kurulum elle yapılır.",
                     "Update checks contact GitHub. Install updates manually."),
                 231, 453, 555, 46, 14, muted);
        }
        else
        {
            Box(g, panel, 27, 96, 355, 405, 24);
            Text(g, s.T("ODAK SÜRESİ", "FOCUS SESSION"), 50, 105, 310, 54, 14, a, true, true);
            Ring(g, s, 204, 253, 93, 7);
            Text(g, s.Clock, 66, 206, 276, 76, 46, ink, true, true);
            Text(g,
                 s.done                         ? s.T("Bitti", "Complete")
                 : s.sw.IsRunning               ? s.T("Çalışıyor", "Focusing")
                 : s.sw.ElapsedMilliseconds > 0 ? s.T("Duraklatıldı", "Paused")
                                                : s.T("Hazır", "Ready"),
                 79, 271, 250, 26, 15, muted, false, true);
            int i = 0;
            foreach (int t in new[] { 5, 15, 25, 50 })
            {
                Button(g, t + s.T(" dk", " min"), 45 + i * 81, 370, 74, s.minutes == t ? tint(a, .21) : slate,
                       s.minutes == t ? a : ink, 37);
                i++;
            }
            Button(g, s.sw.IsRunning ? s.T("Duraklat", "Pause") : s.T("Başlat", "Start"), 45, 430, 190, a,
                   night, 49);
            Button(g, s.T("Sıfırla", "Reset"), 246, 430, 118, slate, ink, 49);
            Box(g, panel, 401, 96, 391, 201, 24);
            Cover(g, s, 422, 116, 70);
            Text(g, s.Title, 506, 117, 255, 38, 20, ink, true);
            Text(g, s.Artist, 506, 151, 257, 30, 15, muted);
            Waves(g, s, 426, 240, 132, 49, 23);
            Play(g, 602, 240, -1, ink);
            Line(g, ink, 3, 593, 233, 593, 247);
            Dot(g, a, 663, 240, 24);
            Play(g, 663, 240, 1, night, s.song.playing);
            Play(g, 724, 240, 1, ink);
            Line(g, ink, 3, 733, 233, 733, 247);
            Box(g, panel, 401, 314, 391, 187, 24);
            Text(g, s.T("Panel rengi", "Island color"), 423, 330, 180, 40, 17, ink, true);
            for (int j = 0; j < 4; j++)
            {
                Dot(g, Palette[j], 615 + j * 43, 350, 14);
                if (j == s.theme)
                    Line(g, night, 2.3f, 609 + j * 43, 350, 613 + j * 43, 354, 621 + j * 43, 345);
            }
            Battery(g, s, 426, 393);
            Text(g,
                 s.wireless
                     ? (s.device.Length == 0 ? s.T("Bağlı cihaz yok", "No connected devices") : s.device)
                     : s.T("Bluetooth kapalı", "Bluetooth display off"),
                 530, 377, 238, 42, 14, muted);
            Button(g, shown ? s.T("Adayı gizle", "Hide island") : s.T("Adayı göster", "Show island"), 421,
                   430, 350, a, night, 49);
        }
        Text(g,
             s.notice.Length == 0
                 ? s.T("Paneli taşı • Genişletmek için dokun", "Drag to move the island. Click to expand.")
                 : s.notice,
             29, 506, 676, 39, 14, muted);
        Text(g, "v0.2.1", 721, 506, 71, 39, 14, a, true);
    }
}
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class MMDevices
{
}
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Devices
{
    void EnumAudioEndpoints(int a, int b, out IntPtr p);
    void GetDefaultAudioEndpoint(int flow, int role, out Device d);
}
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Device
{
    void Activate(ref Guid iid, uint flags, IntPtr data, [MarshalAs(UnmanagedType.IUnknown)] out object obj);
}
[ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Meter
{
    void GetPeakValue(out float v);
}
static class WindowsInfo
{
    public static Meter Output()
    {
        Device dev;
        object obj;
        var api = (Devices) new MMDevices();
        api.GetDefaultAudioEndpoint(0, 1, out dev);
        Guid id = typeof(Meter).GUID;
        dev.Activate(ref id, 23, IntPtr.Zero, out obj);
        return (Meter)obj;
    }
    static T Wait<T>(Windows.Foundation.IAsyncOperation<T> job)
    {
        try
        {
            for (int i = 0; i < 200 && job.Status == AsyncStatus.Started; i++)
                System.Threading.Thread.Sleep(20);
            if (job.Status == AsyncStatus.Started)
            {
                job.Cancel();
                throw new TimeoutException();
            }
            return job.GetResults();
        }
        finally
        {
            job.Close();
        }
    }
    public static string Bluetooth()
    {
        var result = Wait(DeviceInformation.FindAllAsync(
            BluetoothDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected)));
        return string.Join(", ", result.Select(d => d.Name).Where(x => x.Length > 0).Distinct().Take(2));
    }
    public static Track Current(string title, string artist)
    {
        var current =
            Wait(GlobalSystemMediaTransportControlsSessionManager.RequestAsync()).GetCurrentSession();
        if (current == null)
            return new Track();
        var m = Wait(current.TryGetMediaPropertiesAsync());
        var item = new Track { title = m.Title ?? "", artist = m.Artist ?? "",
                               playing = current.GetPlaybackInfo().PlaybackStatus ==
                                         GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing };
        if (m.Thumbnail != null && (item.title != title || item.artist != artist))
            try
            {
                using (var stream = Wait(m.Thumbnail.OpenReadAsync()))
                {
                    if (stream.Size > 0 && stream.Size < 5000000)
                        using (var r = new DataReader(stream))
                        {
                            uint count = Wait(r.LoadAsync((uint)stream.Size));
                            byte[] arr = new byte[count];
                            r.ReadBytes(arr);
                            using (var ms = new MemoryStream(arr)) using (var image = Image.FromStream(ms))
                                item.image = new Bitmap(image, 256, 256);
                        }
                }
            }
            catch (Exception)
            {
            }
        return item;
    }
    public static bool Update()
    {
        using (var c = new WebClient())
        {
            c.Headers["User-Agent"] = "FocusIsland/0.2.1";
            var response =
                c.DownloadString("https://api.github.com/repos/ksrflexy/FocusIsland/releases?per_page=10");
            var entries = new System.Web.Script.Serialization.JavaScriptSerializer()
                              .Deserialize<List<Dictionary<string, object>>>(response);
            return entries.Any(x =>
                                   x.ContainsKey("tag_name") &&
                                   Version.TryParse(x["tag_name"].ToString().TrimStart('v'), out Version v) &&
                                   v > new Version(0, 2, 1));
        }
    }
}
class Island : Form
{
    public bool expanded;
    public float amount;
    State state;
    Action<int> action;
    Point drag, at;
    bool moving, held;
    protected override bool ShowWithoutActivation
    {
        get {
            return true;
        }
    }
    public Island(State s, Action<int> a, Rectangle area)
    {
        state = s;
        action = a;
        DoubleBuffered = true;
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Art.night;
        ShowInTaskbar = false;
        TopMost = s.always;
        StartPosition = FormStartPosition.Manual;
        ClientSize = new Size(432, 72);
        Location = new Point(area.Left + (area.Width - 432) / 2, area.Top + 16);
        Cursor = Cursors.Hand;
        Crop();
    }
    void Crop()
    {
        using (var p = Art.R(0, 0, 432, Height, 34))
        {
            var old = Region;
            Region = new Region(p);
            if (old != null)
                old.Dispose();
        }
    }
    public bool Animating { get { return amount != (expanded ? 1 : 0); } }
    public void Step(bool redraw = true)
    {
        float target = expanded ? 1 : 0;
        float d = target - amount;
        if (d != 0)
        {
            amount = state.animate && Math.Abs(d) > .005 ? amount + d * .20f : target;
            Height = 72 + (int)Math.Round(166 * amount);
            Crop();
            var r = Screen.FromControl(this).WorkingArea;
            if (Bottom > r.Bottom)
                Top = r.Bottom - Height;
        }
        if (redraw || d != 0)
            Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e) { Art.Pill(e.Graphics, state, amount); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
            return;
        drag = Cursor.Position;
        at = Location;
        held = Capture = true;
        moving = false;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!held || !Capture)
            return;
        Point pt = Cursor.Position;
        int x = pt.X - drag.X, y = pt.Y - drag.Y;
        if (Math.Abs(x) + Math.Abs(y) > 5)
            moving = true;
        if (moving)
        {
            var r = Screen.FromPoint(pt).WorkingArea;
            Location = new Point(Math.Max(r.Left, Math.Min(r.Right - Width, at.X + x)),
                                 Math.Max(r.Top, Math.Min(r.Bottom - Height, at.Y + y)));
        }
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        held = Capture = false;
        if (e.Button == MouseButtons.Right)
        {
            action(4);
            return;
        }
        if (moving || e.Button != MouseButtons.Left)
            return;
        if (expanded && e.Y >= 89 && e.Y <= 150 && e.X >= 220)
        {
            action(e.X < 280 ? 0 : e.X < 342 ? 1 : 2);
            return;
        }
        if (expanded && e.Y >= 156 && e.X < 164)
        {
            action(3);
            return;
        }
        expanded = !expanded;
    }
}

class Dashboard : Form
{
    [DllImport("user32.dll")]
    static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    State s = new State();
    Island dock;
    bool settings, reading, radio;
    Timer timer = new Timer { Interval = 33 };
    Meter meter;
    readonly Stopwatch uptime = Stopwatch.StartNew();
    long nextTrack, nextRadio, nextBattery, nextEndpoint, nextPeak, nextPaint;
    int lastSecond = -1;
    bool activeAudio;
    static bool Due(long now, ref long next, int delay)
    {
        if (now < next)
            return false;
        next = now + delay;
        return true;
    }
    DateTime clearAt;
    string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                              "FocusIsland");
    string Pref
    {
        get {
            return Path.Combine(dir, "preferences-v2.txt");
        }
    }
    void Save()
    {
        try
        {
            Directory.CreateDirectory(dir);
            File.WriteAllLines(Pref, new[] { s.theme.ToString(), s.english.ToString(), s.always.ToString(),
                                             s.animate.ToString(), s.alerts.ToString(), s.wireless.ToString(),
                                             s.updates.ToString() });
        }
        catch
        {
            Flash(s.T("Ayarlar kaydedilemedi", "Unable to save settings"));
        }
    }
    void LoadPrefs()
    {
        s.english = File.Exists(Path.Combine(dir, "EN")) ||
                    System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "tr";
        try
        {
            if (!File.Exists(Pref))
                return;
            var f = File.ReadAllLines(Pref);
            if (f.Length == 7)
            {
                s.theme = Math.Min(3, Math.Max(0, int.Parse(f[0])));
                s.english = f[1] == "True";
                s.always = f[2] == "True";
                s.animate = f[3] == "True";
                s.alerts = f[4] == "True";
                s.wireless = f[5] == "True";
                s.updates = f[6] == "True";
            }
        }
        catch
        {
        }
    }
    void Flash(string text)
    {
        s.notice = text;
        clearAt = DateTime.Now.AddSeconds(5);
    }
    void Operate(int a)
    {
        if (a == 4)
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            return;
        }
        if (a == 3)
        {
            s.Toggle();
            Invalidate();
            dock?.Invalidate();
            return;
        }
        byte key = (byte)(a == 0 ? 177 : a == 1 ? 179 : 176);
        keybd_event(key, 0, 1, UIntPtr.Zero);
        keybd_event(key, 0, 3, UIntPtr.Zero);
    }
    void ToggleDock()
    {
        if (dock != null)
        {
            dock.Close();
            return;
        }
        dock = new Island(s, Operate, Screen.FromControl(this).WorkingArea);
        dock.FormClosed += (o, e) => dock = null;
        dock.Show();
    }
    async void ReadTrack()
    {
        if (reading)
            return;
        reading = true;
        try
        {
            string title = s.song.title, artist = s.song.artist;
            Track t = await Task.Run(() => WindowsInfo.Current(title, artist));
            if (IsDisposed)
            {
                t.image?.Dispose();
                return;
            }
            if (title == t.title && artist == t.artist)
                s.song.playing = t.playing;
            else
            {
                if (s.alerts && t.title.Length > 0 && s.notice == "")
                    Flash(t.title);
                s.song.image?.Dispose();
                s.song = t;
            }
        }
        catch
        {
            if (s.song.title != "")
            {
                s.song.image?.Dispose();
                s.song = new Track();
            }
        }
        finally
        {
            reading = false;
        }
    }
    async void Bluetooth()
    {
        if (radio || !s.wireless)
            return;
        radio = true;
        try
        {
            string name = await Task.Run(() => WindowsInfo.Bluetooth());
            if (!s.wireless)
                return;
            if (s.alerts && name != s.device)
                Flash(name.Length == 0 ? s.T("Bağlantı kesildi", "Disconnected") : name);
            s.device = name;
        }
        catch
        {
            s.device = s.T("Bilgi alınamadı", "Unavailable");
        }
        finally
        {
            radio = false;
        }
    }
    async void CheckRelease()
    {
        try
        {
            bool newer = await Task.Run(() => WindowsInfo.Update());
            if (newer && !IsDisposed)
            {
                Flash(s.T("Yeni sürüm var", "Update available"));
                if (MessageBox.Show(
                        this,
                        s.T("Yeni sürüm var. GitHub açılsın mı?", "New release available. Open GitHub?"),
                        Text, MessageBoxButtons.YesNo) == DialogResult.Yes)
                    Releases();
            }
        }
        catch
        {
            Flash(s.T("Sürüm denetlenemedi", "Update check failed"));
        }
    }
    void Releases()
    {
        try
        {
            Process.Start(new ProcessStartInfo(
                "https://github.com/ksrflexy/FocusIsland/releases") { UseShellExecute = true });
        }
        catch
        {
            Flash("github.com/ksrflexy/FocusIsland");
        }
    }
    protected override void OnPaint(PaintEventArgs e) { Art.Dash(e.Graphics, s, dock != null, settings); }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
            return;
        int x = e.X, y = e.Y;
        if (y >= 25 && y <= 66)
        {
            if (x >= 598 && x <= 658)
            {
                s.english = !s.english;
                Save();
            }
            if (x >= 670 && x <= 792)
                settings = !settings;
            Invalidate();
            return;
        }
        if (settings)
        {
            if (y >= 150 && y <= 433 && x >= 28 && x <= 792)
            {
                switch ((y - 150) / 58)
                {
                case 0:
                    s.always = !s.always;
                    if (dock != null)
                        dock.TopMost = s.always;
                    break;
                case 1:
                    s.animate = !s.animate;
                    break;
                case 2:
                    s.alerts = !s.alerts;
                    break;
                case 3:
                    s.wireless = !s.wireless;
                    s.device = "";
                    if (s.wireless)
                        Bluetooth();
                    break;
                case 4:
                    s.updates = !s.updates;
                    if (s.updates)
                        CheckRelease();
                    break;
                }
                Save();
            }
            if (x >= 29 && x <= 213 && y >= 454 && y <= 495)
                Releases();
        }
        else
        {
            if (y >= 370 && y <= 407 && x >= 45 && x < 369 && (x - 45) % 81 < 74)
                s.Reset(new[] { 5, 15, 25, 50 }[(x - 45) / 81]);
            if (y >= 430 && y <= 479)
            {
                if (x >= 45 && x <= 235)
                    Operate(3);
                if (x >= 246 && x <= 364)
                    s.Reset(s.minutes);
                if (x >= 421 && x <= 771)
                    ToggleDock();
            }
            if (y >= 329 && y <= 371 && x >= 594 && x < 766)
            {
                s.theme = (x - 594) / 43;
                Save();
            }
            if (y >= 206 && y <= 273 && x >= 573 && x <= 753)
                Operate(x < 633 ? 0 : x < 694 ? 1 : 2);
        }
        Invalidate();
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Space)
            Operate(3);
        if (e.KeyCode == Keys.I)
            ToggleDock();
        if (e.KeyCode == Keys.Escape)
            settings = false;
        if (e.KeyCode == Keys.S)
            settings = !settings;
        Invalidate();
    }
    void RefreshData()
    {
        long now = uptime.ElapsedMilliseconds;
        bool visible = WindowState != FormWindowState.Minimized && Visible;
        bool visualizer = dock != null || (visible && !settings);
        bool redraw = Due(now, ref nextPaint, 1000) || lastSecond != s.left;
        lastSecond = s.left;
        if (s.notice != "" && DateTime.Now >= clearAt)
            s.notice = "";
        if (!s.done && s.left == 0)
        {
            s.sw.Stop();
            s.done = true;
            if (s.alerts)
            {
                System.Media.SystemSounds.Asterisk.Play();
                Flash(s.T("Mola zamanı", "Time for a break"));
                if (dock != null)
                    dock.expanded = true;
            }
        }
        if (Environment.OSVersion.Platform == PlatformID.Win32NT)
        {
            if (Due(now, ref nextTrack, 2000))
                ReadTrack();
            if (Due(now, ref nextRadio, 10000))
                Bluetooth();
            if (Due(now, ref nextBattery, 5000))
            {
                try
                {
                    var ps = SystemInformation.PowerStatus;
                    s.battery = ps.BatteryChargeStatus == BatteryChargeStatus.NoSystemBattery ||
                                        ps.BatteryLifePercent < 0 || ps.BatteryLifePercent > 1
                                    ? -1
                                    : (int)Math.Round(ps.BatteryLifePercent * 100);
                }
                catch
                {
                    s.battery = -1;
                }
            }
            if (visualizer && Due(now, ref nextPeak, activeAudio ? 60 : 160))
            {
                float v = 0;
                try
                {
                    if (Due(now, ref nextEndpoint, 15000))
                        meter = WindowsInfo.Output();
                    if (meter != null)
                        meter.GetPeakValue(out v);
                }
                catch
                {
                    meter = null;
                    nextEndpoint = now + 2000;
                }
                // Drain the last non-zero bars, then stop repainting silent frames.
                if (v > 0 || activeAudio)
                {
                    s.Peak(v);
                    activeAudio = s.peaks.Any(value => value > 0);
                    redraw = true;
                }
            }
        }
        if (!visualizer && activeAudio)
        {
            Array.Clear(s.peaks, 0, s.peaks.Length);
            activeAudio = false;
        }
        if (dock != null)
            dock.Step(redraw);
        if (visible && redraw)
            Invalidate();
        // The countdown uses Stopwatch, independent of the display cadence.
        int interval = dock != null && dock.Animating ? 33 : activeAudio ? 66 : visualizer ? 160 : 400;
        if (timer.Interval != interval)
            timer.Interval = interval;
    }
    public Dashboard()
    {
        LoadPrefs();
        Text = "FocusIsland";
        ClientSize = new Size(820, 550);
        BackColor = Art.night;
        DoubleBuffered = true;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Shown += (o, e) =>
        {
            timer.Tick += (a, b) => RefreshData();
            timer.Start();
            if (s.updates)
                CheckRelease();
        };
        FormClosed += (o, e) =>
        {
            timer.Dispose();
            dock?.Close();
            s.song.image?.Dispose();
        };
    }
    public static int Test()
    {
        var s = new State();
        if (State.Fmt(0) != "00:00" || State.Fmt(-4) != "00:00" || State.Fmt(1500) != "25:00")
            return 1;
        s.Reset(15);
        s.Toggle();
        if (!s.sw.IsRunning)
            return 2;
        s.Toggle();
        if (s.sw.IsRunning)
            return 3;
        s.Reset(5);
        if (s.Clock != "05:00")
            return 4;
        s.Peak(2);
        s.Peak(-1);
        if (s.peaks[35] != 1 || s.peaks[36] != 0)
            return 5;
        using (var b = new Bitmap(820, 550)) using (var g = Graphics.FromImage(b))
        {
            for (int i = 0; i < 4; i++)
            {
                s.theme = i;
                s.english = i % 2 == 0;
                Art.Dash(g, s, true, false);
                Art.Dash(g, s, false, true);
                Art.Pill(g, s, 0);
                Art.Pill(g, s, 1);
            }
            if (b.GetPixel(10, 10).A == 0)
                return 6;
        }
        return 0;
    }
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--test")
            return Test();
        using (var one = new System.Threading.Mutex(true, @"Local\Batuhan.FocusIsland", out bool created))
        {
            if (!created)
                return 0;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Dashboard());
        }
        return 0;
    }
}
}
