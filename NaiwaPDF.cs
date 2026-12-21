using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using System.Web.Script.Serialization;

[assembly: System.Reflection.AssemblyVersion("2.0.4.0")]
[assembly: System.Reflection.AssemblyDescription("奶蛙文献翻译，一款基于 BabelDOC 的本地学术文献翻译工具，支持多语言 PDF 翻译、双语对照、本地学术词库及多种 AI 翻译服务。")]
[assembly: System.Reflection.AssemblyTitle("奶蛙文献翻译")]
[assembly: System.Reflection.AssemblyProduct("奶蛙文献翻译")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
namespace BabelDOC
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string warning;I18n.Set(Settings.Load(out warning).Options.Language);
            Application.Run(new MainForm());
        }
    }

    static class Theme
    {
        public static readonly Color Background = Color.FromArgb(255, 249, 228);
        public static readonly Color Ink = Color.FromArgb(67, 46, 24);
        public static readonly Color Muted = Color.FromArgb(110, 88, 56);
        public static readonly Color Honey = Color.FromArgb(255, 207, 69); public static readonly Color Sage = Color.FromArgb(82, 112, 46);
        public static readonly Color Header = Color.FromArgb(255, 226, 129);
        public static readonly Color Accent = Color.FromArgb(137, 79, 9);
        public static readonly Color AccentPale = Color.FromArgb(255, 231, 144);
        public static readonly Color Border = Color.FromArgb(232, 211, 157);
        public static readonly Color Log = Color.FromArgb(255, 252, 239);
        public static readonly Color White = Color.White;
        public static Font Font(float size, FontStyle style) { return new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Point); }
        public static void Rounded(Graphics g, Rectangle rect, int radius, Color fill, Color border)
        {
            if (rect.Width < 2 || rect.Height < 2) return;
            int d = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddArc(rect.X, rect.Y, d, d, 180, 90);
                p.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
                p.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
                p.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
                p.CloseFigure();
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                using (Pen pen = new Pen(border)) g.DrawPath(pen, p);
            }
        }
    }

    class Card : Panel
    {
        public Card() { BackColor = Theme.Background; Padding = new Padding(20); DoubleBuffered = true; }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.Rounded(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1),
                (int)(14 * e.Graphics.DpiX / 96f), Theme.White, Theme.Border);
        }
    }

    class RoseProgress : Control
    {
        int value, phase;
        ProgressBarStyle style = ProgressBarStyle.Continuous;
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        public RoseProgress()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            AccessibleRole = AccessibleRole.ProgressBar;
            timer.Interval = 35;
            timer.Tick += delegate { phase = (phase + 3) % 200; Invalidate(); };
        }
        public int Value { get { return value; } set { this.value = Math.Max(0, Math.Min(100, value)); Invalidate(); } }
        public ProgressBarStyle Style
        {
            get { return style; }
            set { style = value; timer.Enabled = style == ProgressBarStyle.Marquee; Invalidate(); }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle track = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.Rounded(g, track, Math.Max(2, Height / 2), Theme.AccentPale, Theme.Border);
            if (Width < 4 || Height < 4) return;
            int width = style == ProgressBarStyle.Marquee ? Math.Max(8, Width / 4) : (Width - 2) * value / 100;
            if (width <= 0) return;
            int x = style == ProgressBarStyle.Marquee ? (Width - width) * (phase <= 100 ? phase : 200 - phase) / 100 : 1;
            Theme.Rounded(g, new Rectangle(x, 1, Math.Min(width, Width - x - 1), Height - 3),
                Math.Max(2, Height / 2), Theme.Honey, Color.FromArgb(221, 158, 22));
        }
        protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
    }

    class RoseButton : Button
    {
        bool hover, pressed;
        public RoseButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            UseVisualStyleBackColor = false;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Parent == null ? Theme.White : Parent.BackColor)) e.Graphics.FillRectangle(b, ClientRectangle);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.White); Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            Color fill = !Enabled ? Color.FromArgb(245, 238, 214) : BackColor == Theme.Honey ?
                (pressed ? Color.FromArgb(235, 159, 25) : hover ? Color.FromArgb(255, 189, 42) : Theme.Honey) :
                pressed ? Color.FromArgb(255, 221, 111) : hover ? Theme.AccentPale : BackColor;
            Color border = BackColor == Theme.Honey ? Color.FromArgb(224, 167, 39) : Theme.Border;
            Color text = Enabled ? ForeColor : Theme.Muted;
            Theme.Rounded(g, new Rectangle(0, 0, Width - 1, Height - 1), (int)(9 * g.DpiX / 96f), fill, border);
            if(Tag is string){
                int unit=Height;
                using(var icon=new Font("Segoe MDL2 Assets",12))TextRenderer.DrawText(g,(string)Tag,icon,new Rectangle(0,0,unit,unit),text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g,Text,Font,new Rectangle(unit,0,Width-unit,Height),text,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);return;
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -5, -5), text, fill);
        }
    }

    static class TaskDirectory
    {
        const string Marker = ".babeldoc-task-owner";
        static string Root { get { return Path.GetFullPath(Path.Combine(Path.GetTempPath(), "BabelDOC-tasks")); } }
        static bool IsReparse(string path) { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; }
        public static string Create()
        {
            string root = Root;
            Directory.CreateDirectory(root);
            if (IsReparse(root)) throw new IOException(I18n.T("临时目录根路径为重解析点，已拒绝使用。"));
            string id = Guid.NewGuid().ToString("N");
            string path = Path.Combine(root, id);
            if (Directory.Exists(path) || File.Exists(path)) throw new IOException(I18n.T("临时目录名称冲突。"));
            Directory.CreateDirectory(path);
            if (IsReparse(path)) throw new IOException(I18n.T("临时目录为重解析点，已拒绝使用。"));
            try { File.WriteAllText(Path.Combine(path, Marker), id, Encoding.ASCII); }
            catch
            {
                // Remove only an empty directory created for this task.
                try { if (!IsReparse(root) && !IsReparse(path)) Directory.Delete(path, false); } catch { }
                throw;
            }
            return path;
        }
        static string Validate(string path)
        {
            string full = Path.GetFullPath(path), id = Path.GetFileName(full);
            Guid parsed;
            if (!Guid.TryParseExact(id, "N", out parsed) ||
                !String.Equals(full, Path.Combine(Root, parsed.ToString("N")), StringComparison.OrdinalIgnoreCase))
                throw new IOException(I18n.T("临时目录路径未通过校验。"));
            if (IsReparse(Root) || IsReparse(full)) throw new IOException(I18n.T("临时目录路径包含重解析点。"));
            string marker = Path.Combine(full, Marker);
            if (IsReparse(marker) || File.ReadAllText(marker, Encoding.ASCII) != id)
                throw new IOException(I18n.T("临时目录所有权校验失败。"));
            return full;
        }
        static void RemoveEntry(string path)
        {
            FileAttributes attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.Directory) != 0)
            {
                if ((attributes & FileAttributes.ReparsePoint) == 0)
                    foreach (string child in Directory.GetFileSystemEntries(path)) RemoveEntry(child);
                Directory.Delete(path, false);
            }
            else File.Delete(path);
        }
        public static void Sweep(){
            if(!Directory.Exists(Root)||IsReparse(Root))return;
            foreach(string d in Directory.GetDirectories(Root)){
                if(IsReparse(d)||!File.Exists(Path.Combine(d,Marker))||Directory.GetLastWriteTimeUtc(d)>DateTime.UtcNow.AddDays(-1))continue;
                Validate(d);
                if(File.Exists(Path.Combine(d,".running")))continue;
                string error=Clean(d);if(error!=null)throw new IOException(error);
            }
        }
        public static string Clean(string path)
        {
            Exception last = null;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                try
                {
                    string full = Validate(path);
                    string marker = Path.Combine(full, Marker);
                    foreach (string child in Directory.GetFileSystemEntries(full))
                        if (!String.Equals(child, marker, StringComparison.OrdinalIgnoreCase)) RemoveEntry(child);
                    File.Delete(marker);
                    try { Directory.Delete(full, false); }
                    catch
                    {
                        // Preserve the ownership marker for a later retry if the directory is still safe.
                        if (Directory.Exists(full) && !IsReparse(Root) && !IsReparse(full) && !File.Exists(marker))
                            File.WriteAllText(marker, Path.GetFileName(full), Encoding.ASCII);
                        throw;
                    }
                    return null;
                }
                catch (Exception ex) { last = ex; }
                if (attempt < 5) Thread.Sleep(250 * (1 << attempt));
            }
            return last == null ? I18n.T("未知错误") : last.Message;
        }
    }

    class BrandBar : Panel
    {
        Bitmap brandImage;
        public BrandBar()
        {
            BackColor = Theme.Header; DoubleBuffered = true;
            try
            {
                using (Icon icon = new Icon(Path.Combine(Path.GetDirectoryName(typeof(BrandBar).Assembly.Location), "NaiwaPDF.ico"), 256, 256))
                    brandImage = icon.ToBitmap();
            }
            catch
            {
                using (Icon icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                    if (icon != null) brandImage = icon.ToBitmap();
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing && brandImage != null) { brandImage.Dispose(); brandImage = null; }
            base.Dispose(disposing);
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (ClientSize.Width < 2 || ClientSize.Height < 2) return;
            using (LinearGradientBrush b = new LinearGradientBrush(ClientRectangle, Theme.Header, Color.FromArgb(255, 250, 226), LinearGradientMode.Horizontal))
                e.Graphics.FillRectangle(b, ClientRectangle);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            float scale = g.DpiX / 96f;
            Func<int, int> px = delegate(int n) { return (int)Math.Round(n * scale); };
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            if (brandImage != null) g.DrawImage(brandImage, new Rectangle(px(16), px(7), px(66), px(66)));
            using (Font f = Theme.Font(19, FontStyle.Bold))
                TextRenderer.DrawText(g, I18n.T("奶蛙PDF文献翻译"), f, new Point(px(88), px(10)), Theme.Ink);
            using (Font f = Theme.Font(9, FontStyle.Regular))
                TextRenderer.DrawText(g, I18n.T("PDF 翻译工作台  ·  v2.0.4"), f, new Point(px(90), px(48)), Theme.Muted);
        }
    }

    public class Settings
    {
        public class ApiProfile
        {
            public string Name = "默认 API", Url = "", Model = "", KeyProtected = "";
        }
        public bool UseCodex = false, Glossary = false;
        public string Url = "https://api.openai.com/v1";
        public string Model = "gpt-5-nano";
        public string Key = "";
        public Preferences Options=new Preferences();
        public List<ApiProfile> Profiles = new List<ApiProfile>();
        public int ActiveProfile;
        public static string Folder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BabelDOC"); } }
        static string FileName { get { return Path.Combine(Folder, "settings.txt"); } }
        public static Settings Load(out string warning)
        {
            warning = "";
            Settings s = new Settings();
            if (!File.Exists(FileName)) {
                string marker=Path.Combine(Folder,"first-run-language.txt");
                try {
                    if(File.Exists(marker)) {
                        int choice;
                        if(Int32.TryParse(File.ReadAllText(marker).Trim(),out choice) && (choice==1 || choice==2)) {
                            s.Options.Language=choice;
                            s.Save();
                        }
                        File.Delete(marker);
                    }
                } catch { }
                return s;
            }
            try
            {
                string[] lines = File.ReadAllLines(FileName, Encoding.UTF8);
                if (lines.Length < 3 || lines.Length > 6) throw new InvalidDataException();
                // Older settings belong to API users and keep their existing mode.
                s.Glossary = lines.Length >= 5 && lines[4] == "on"; s.UseCodex = lines.Length >= 4 && lines[3] == "codex";
                if(lines.Length==6)s.Options=new JavaScriptSerializer().Deserialize<Preferences>(lines[5])??new Preferences();
                if(s.Options.ApiProfiles!=null && s.Options.ApiProfiles.Count>0){s.Profiles=s.Options.ApiProfiles;s.ActiveProfile=s.Options.ActiveApi;}
                if(s.Options.Language<0||s.Options.Language>2)s.Options.Language=0;
                if(s.Options.Direction==37&&!String.IsNullOrWhiteSpace(s.Options.CustomTarget)){
                    string old=(s.Options.CustomTarget??"").Trim();
                    s.Options.Direction=Array.FindIndex(MainForm.Codes,c=>String.Equals(c,old,StringComparison.OrdinalIgnoreCase));
                }
                if(s.Options.Direction<0||s.Options.Direction>=MainForm.Codes.Length)s.Options.Direction=0;
                if(s.Options.Format<0||s.Options.Format>2)s.Options.Format=0;
                if(s.Options.CodexModel<0||s.Options.CodexModel>1)s.Options.CodexModel=0;
                s.Url = Encoding.UTF8.GetString(Convert.FromBase64String(lines[0]));
                s.Model = Encoding.UTF8.GetString(Convert.FromBase64String(lines[1]));
                if (lines[2].Length > 0)
                    s.Key = Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(lines[2]), null, DataProtectionScope.CurrentUser));
                s.EnsureProfiles();
            }
            catch { warning = I18n.T("无法读取已保存的设置，请重新填写并保存。"); s = new Settings(); }
            return s;
        }
        public static string ProtectKey(string value) {
            if(String.IsNullOrEmpty(value)) return "";
            return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser));
        }
        public static string UnprotectKey(string value) {
            if(String.IsNullOrEmpty(value)) return "";
            try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(value), null, DataProtectionScope.CurrentUser)); }
            catch { return ""; }
        }
        public void EnsureProfiles() {
            if(Profiles==null) Profiles=new List<ApiProfile>();
            if(Profiles.Count==0) Profiles.Add(new ApiProfile{Name="默认 API",Url=Url,Model=Model,KeyProtected=ProtectKey(Key)});
            if(ActiveProfile<0 || ActiveProfile>=Profiles.Count) ActiveProfile=0;
            ApiProfile p=Profiles[ActiveProfile];
            Url=p.Url??""; Model=p.Model??""; Key=UnprotectKey(p.KeyProtected);
            UseCodex=false;
        }
        public void Save()
        {
            Directory.CreateDirectory(Folder);
            EnsureProfiles();
            ApiProfile active=Profiles[ActiveProfile];
            active.Url=Url??""; active.Model=Model??""; active.KeyProtected=ProtectKey(Key??"");
            Options.ApiProfiles=Profiles; Options.ActiveApi=ActiveProfile;
            string key = ProtectKey(Key);
            string[] lines = { Convert.ToBase64String(Encoding.UTF8.GetBytes(Url)), Convert.ToBase64String(Encoding.UTF8.GetBytes(Model)), key, UseCodex ? "codex" : "api", Glossary ? "on" : "off", new JavaScriptSerializer().Serialize(Options) };
            string tmp=FileName+"."+Guid.NewGuid().ToString("N");
            try{
                File.WriteAllLines(tmp, lines, new UTF8Encoding(false));
                if(File.Exists(FileName))File.Replace(tmp,FileName,null);else File.Move(tmp,FileName);
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
    }

    class TermRow
    {
        public int id { get; set; }
        public string en { get; set; }
        public string zh { get; set; }
        public string source_lang { get; set; }
        public string target_lang { get; set; }
        public string languages { get { return LanguageName(source_lang) + " → " + LanguageName(target_lang); } }
        static string LanguageName(string code) {
            int i = Array.IndexOf(MainForm.Codes, code);
            return i < 0 ? code : I18n.T(MainForm.Targets[i]);
        }
        public string origin { get; set; }
    }
    class TermsReply
    {
        public string error { get; set; }
        public TermRow[] rows { get; set; }
    }

    class TermsForm : Form
    {
        TextBox search, english, chinese;
        ComboBox sourceLang, targetLang;
        DataGridView grid;
        Label count, origin, state;
        Button add, refresh, save, delete;
        TermRow[] rows = new TermRow[0];
        int editingId;
        bool binding, busy;

        static Label Caption(string text, float size, bool bold, Color color)
        {
            return new Label { Text = text, AutoSize = true, ForeColor = color,
                Font = Theme.Font(size, bold ? FontStyle.Bold : FontStyle.Regular), Margin = new Padding(0, 0, 0, 6) };
        }
        static void Row(TableLayoutPanel panel, Control control)
        {
            int i = panel.RowCount; panel.RowCount = i + 1;
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize)); panel.Controls.Add(control, 0, i);
        }
        static TextBox Entry()
        {
            return new TextBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle, ForeColor = Theme.Ink };
        }
        public TermsForm()
        {
            SuspendLayout();
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); Text = I18n.T("学术词库 · 奶蛙文献翻译"); Font = Theme.Font(10, FontStyle.Regular); ForeColor = Theme.Ink;
            BackColor = Theme.Background; AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterParent; Size = new Size(960, 650); MinimumSize = new Size(760, 550);
            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 1, RowCount = 3 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);
            TableLayoutPanel title = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, Margin = new Padding(0, 0, 0, 10) };
            title.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Row(title, Caption(I18n.T("学术词库"), 17, true, Theme.Ink));
            Row(title, Caption(I18n.T("按术语或语言代码搜索，例如 ja、zh-TW 或机会成本。"), 9, false, Theme.Muted));
            root.Controls.Add(title, 0, 0);
            TableLayoutPanel tools = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 4, Margin = new Padding(0, 0, 0, 12) };
            tools.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112)); tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            var template = MainForm.ButtonOf(I18n.T("保存 CSV 模板"), false);
            template.Dock = DockStyle.Fill;
            template.Click += delegate { SaveTemplate(); };
            search = Entry(); search.Margin = new Padding(0, 4, 10, 0); search.AccessibleName = I18n.T("搜索术语或语言代码");
            add = MainForm.ButtonOf(I18n.T("新增术语"), true); add.Dock = DockStyle.Fill; add.Margin = new Padding(0, 0, 8, 0);
            refresh = MainForm.ButtonOf(I18n.T("刷新"), false); refresh.Dock = DockStyle.Fill; refresh.Margin = Padding.Empty;
            tools.Controls.Add(search, 0, 0); tools.Controls.Add(add, 1, 0); tools.Controls.Add(refresh, 2, 0); tools.Controls.Add(template,3,0); root.Controls.Add(tools, 0, 1);
            search.Text = ""; search.TextChanged += delegate { Render(editingId, null, null); };
            TableLayoutPanel body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); root.Controls.Add(body, 0, 2);
            Card listCard = new Card { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0), Padding = new Padding(14) };
            Card editCard = new Card { Dock = DockStyle.Fill, Margin = Padding.Empty, Padding = new Padding(14), AutoScroll = true };
            body.Controls.Add(listCard, 0, 0); body.Controls.Add(editCard, 1, 0);
            TableLayoutPanel list = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Theme.White, ColumnCount = 1, RowCount = 2 };
            list.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); list.RowStyles.Add(new RowStyle(SizeType.AutoSize)); list.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            listCard.Controls.Add(list);
            count = Caption(I18n.T("术语数量 · 0"), 10, true, Theme.Ink); list.Controls.Add(count, 0, 0);
            grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
                AllowUserToDeleteRows = false, AllowUserToResizeRows = false, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Theme.Log, BorderStyle = BorderStyle.None,
                EnableHeadersVisualStyles = false, GridColor = Theme.Border };
            grid.RowTemplate.Height = Font.Height + 14; grid.ColumnHeadersHeight = Font.Height + 16; grid.DefaultCellStyle.BackColor = Theme.White; grid.DefaultCellStyle.ForeColor = Theme.Ink;
            grid.DefaultCellStyle.SelectionBackColor = Theme.AccentPale; grid.DefaultCellStyle.SelectionForeColor = Theme.Ink;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Header; grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Ink;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Header; grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Theme.Ink;
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = I18n.T("原文术语"), DataPropertyName = "en", FillWeight = 33 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = I18n.T("译文术语"), DataPropertyName = "zh", FillWeight = 33 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = I18n.T("语言方向"), DataPropertyName = "languages", FillWeight = 34 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = I18n.T("来源"), DataPropertyName = "origin", AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells });
            list.Controls.Add(grid, 0, 1);
            TableLayoutPanel editor = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, BackColor = Theme.White, ColumnCount = 1 };
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); editCard.Controls.Add(editor);
            Row(editor, Caption(I18n.T("术语编辑"), 13, true, Theme.Ink));
            origin = Caption(I18n.T("新增术语"), 9, false, Theme.Muted); Row(editor, origin);
            sourceLang = LanguagePicker(1, "原文语言"); targetLang = LanguagePicker(0, "译文语言");
            Row(editor, Caption(I18n.T("原文语言"), 10, true, Theme.Ink)); Row(editor, sourceLang);
            Row(editor, new Panel { Height = 8 });
            Row(editor, Caption(I18n.T("译文语言"), 10, true, Theme.Ink)); Row(editor, targetLang);
            Row(editor, new Panel { Height = 8 });
            Row(editor, Caption(I18n.T("原文术语"), 10, true, Theme.Ink)); english = Entry(); Row(editor, english);
            Row(editor, new Panel { Height = 12 }); Row(editor, Caption(I18n.T("译文术语"), 10, true, Theme.Ink)); chinese = Entry(); Row(editor, chinese);
            Row(editor, new Panel { Height = 16 });
            save = MainForm.ButtonOf(I18n.T("保存术语"), true); save.Dock = DockStyle.Fill; save.Margin = new Padding(0, 0, 0, 8); Row(editor, save);
            delete = MainForm.ButtonOf(I18n.T("删除术语"), false); delete.Dock = DockStyle.Fill; delete.Margin = Padding.Empty; Row(editor, delete);
            Row(editor, new Panel { Height = 12 }); state = Caption(I18n.T("正在加载…"), 9, false, Theme.Muted); Row(editor, state);
            grid.SelectionChanged += delegate { if (!binding) ReadSelection(); };
            add.Click += delegate { NewEntry(); }; refresh.Click += delegate { Request(new { action = "list" }, 0, null, null); };
            save.Click += delegate { SaveEntry(); }; delete.Click += delegate { DeleteEntry(); };
            Shown += delegate { Request(new { action = "list" }, 0, null, null); };
            AutoScaleDimensions = new SizeF(96f, 96f); ResumeLayout(true);
        }
        void ReadSelection()
        {
            TermRow row = grid.SelectedRows.Count > 0 ? grid.SelectedRows[0].DataBoundItem as TermRow : null;
            editingId = row == null ? 0 : row.id;
            english.Text = row == null ? "" : row.en ?? ""; chinese.Text = row == null ? "" : row.zh ?? "";
            if(row != null) {
                sourceLang.SelectedIndex = Array.IndexOf(MainForm.Codes,row.source_lang);
                targetLang.SelectedIndex = Array.IndexOf(MainForm.Codes,row.target_lang);
            }
            origin.Text = row == null ? I18n.T("新增术语") : I18n.T("来源 · ") + (row.origin ?? I18n.T("未知"));
            delete.Enabled = !busy && editingId != 0;
        }
        void Render(int preferred, string en, string zh)
        {
            if (grid == null) return;
            string q = search.Text.Trim(); List<TermRow> visible = new List<TermRow>();
            int index = -1;
            foreach (TermRow row in rows)
            {
                if (q.Length > 0 && (row.en ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    (row.zh ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    (row.source_lang ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    (row.target_lang ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    (row.languages ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if ((preferred != 0 && row.id == preferred) || (en != null && String.Equals(row.en, en, StringComparison.OrdinalIgnoreCase) && row.zh == zh)) index = visible.Count;
                visible.Add(row);
            }
            binding = true;
            try
            {
                grid.DataSource = null; grid.DataSource = visible;
                grid.ClearSelection();
                if (visible.Count > 0)
                {
                    if (index < 0) index = 0;
                    grid.CurrentCell = grid.Rows[index].Cells[0]; grid.Rows[index].Selected = true;
                }
            }
            finally { binding = false; }
            count.Text = I18n.T("术语数量 · ") + (q.Length == 0 ? rows.Length.ToString() : visible.Count + " / " + rows.Length);
            ReadSelection();
        }
        void NewEntry()
        {
            binding = true; grid.ClearSelection(); grid.CurrentCell = null; binding = false;
            editingId = 0; english.Clear(); chinese.Clear(); origin.Text = I18n.T("新增术语"); delete.Enabled = false; english.Focus();
        }
        static ComboBox LanguagePicker(int selected, string label) {
            var picker = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList,
                                         AccessibleName = I18n.T(label), MaxDropDownItems = 12 };
            picker.Items.AddRange(Array.ConvertAll(MainForm.Targets, I18n.T));
            picker.SelectedIndex = selected;
            return picker;
        }
        void SaveTemplate() {
            using(var dlg = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "NaiwaPDF-glossary-template.csv" }) {
                if(dlg.ShowDialog(this) != DialogResult.OK) return;
                try {
                    File.Copy(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "glossary-template.csv"), dlg.FileName, true);
                    state.Text = I18n.T("已保存 CSV 模板。");
                }
                catch(IOException) { state.Text = I18n.T("无法保存 CSV 模板，请检查目标文件夹。"); }
                catch(UnauthorizedAccessException) { state.Text = I18n.T("无法保存 CSV 模板，请检查目标文件夹。"); }
            }
        }
        void SaveEntry()
        {
            string en = english.Text.Trim(), zh = chinese.Text.Trim();
            if (en.Length == 0 || zh.Length == 0) { MessageBox.Show(this, I18n.T("请填写原文术语和译文术语。"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (sourceLang.SelectedIndex < 0 || targetLang.SelectedIndex < 0 || sourceLang.SelectedIndex == targetLang.SelectedIndex) {
                MessageBox.Show(this, I18n.T("原文语言与译文语言必须不同。"),Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
                return;
            }
            Request(new { action = "save", id = editingId, source_term = en, target_term = zh,
                          source_lang = MainForm.Codes[sourceLang.SelectedIndex], target_lang = MainForm.Codes[targetLang.SelectedIndex] }, editingId, en, zh);
        }
        void DeleteEntry()
        {
            if (editingId == 0) return;
            if (MessageBox.Show(this, I18n.T("确定删除选中的术语及其译法？"), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                Request(new { action = "delete", id = editingId }, 0, null, null);
        }
        void SetBusy(bool value)
        {
            busy = value; add.Enabled = refresh.Enabled = save.Enabled = !value;
            delete.Enabled = !value && editingId != 0; search.Enabled = grid.Enabled = english.Enabled = chinese.Enabled = sourceLang.Enabled = targetLang.Enabled = !value;
        }
        void Request(object payload, int preferred, string en, string zh)
        {
            if (busy) return;
            SetBusy(true); state.Text = I18n.T("正在读取术语库…");
            ThreadPool.QueueUserWorkItem(delegate {
                TermsReply reply = null; string error = null;
                try { reply = CallBackend(payload); if (reply == null) error = I18n.T("术语库返回为空。"); else if (!String.IsNullOrEmpty(reply.error)) error = reply.error; }
                catch (Exception ex) { error = ex.Message; }
                try
                {
                    if (!IsDisposed && IsHandleCreated) BeginInvoke((MethodInvoker)delegate {
                        SetBusy(false);
                        if (error != null) { state.Text = I18n.T("操作失败。"); MessageBox.Show(this, I18n.T(error), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                        rows = reply.rows ?? new TermRow[0];foreach(var item in rows)item.origin=I18n.T(item.origin);
                        if (en != null) { preferred = 0; if (search.Text.Length > 0) search.Clear(); }
                        Render(preferred, en, zh); state.Text = I18n.T("术语库已更新。");
                    });
                }
                catch (InvalidOperationException) { }
            });
        }
        internal static TermsReply CallBackend(object payload)
        {
            string home = AppDomain.CurrentDomain.BaseDirectory;
            string python = Path.Combine(home, ".venv", "Scripts", "python.exe");
            if (!File.Exists(python) || !File.Exists(Path.Combine(home, "terms.py"))) throw new IOException(I18n.T("未找到术语库运行环境。"));
            JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 16777216 };
            ProcessStartInfo si = new ProcessStartInfo { FileName = python, Arguments = "-B terms.py", WorkingDirectory = home,
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
            si.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8"; si.EnvironmentVariables["PYTHONUTF8"] = "1";
            List<string> remove = new List<string>();
            foreach (string key in si.EnvironmentVariables.Keys)
                if (key.StartsWith("BD_", StringComparison.OrdinalIgnoreCase) || key.StartsWith("OPENAI_", StringComparison.OrdinalIgnoreCase) || key.StartsWith("CODEX_", StringComparison.OrdinalIgnoreCase)) remove.Add(key);
            foreach (string key in remove) si.EnvironmentVariables.Remove(key);
            using (Process p = new Process { StartInfo = si })
            {
                p.Start();
                var output = p.StandardOutput.ReadToEndAsync(); var errors = p.StandardError.ReadToEndAsync();
                using (StreamWriter writer = new StreamWriter(p.StandardInput.BaseStream, new UTF8Encoding(false))) writer.WriteLine(json.Serialize(payload));
                if (!p.WaitForExit(20000)) { try { p.Kill(); } catch { } throw new TimeoutException(I18n.T("术语库响应超时。")); }
                if (!output.Wait(5000) || !errors.Wait(5000)) throw new IOException(I18n.T("术语库输出读取超时。"));
                if (p.ExitCode != 0) throw new IOException(I18n.T("术语库进程失败，退出码 ") + p.ExitCode + "。");
                return json.Deserialize<TermsReply>(output.Result.Trim());
            }
        }
    }

    class PdfDrop : Control
    {
        public string FileName { get; private set; }
        readonly Action<string> select;
        readonly ToolTip tip = new ToolTip();
        bool hover;
        int drag;
        public PdfDrop(Action<string> callback)
        {
            select = callback;
            FileName = "";
            DoubleBuffered = true; ResizeRedraw = true;
            AllowDrop = true; TabStop = true; Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton; AccessibleName = I18n.T("拖入或选择一个 PDF 文件");
            Dock = DockStyle.Top; Height = 160; Margin = new Padding(0,0,0,14);
            BackColor = Theme.White;
        }
        internal void Choose(string path)
        {
            if (!Enabled || !File.Exists(path)) return;
            FileName = path; tip.SetToolTip(this,path); AccessibleDescription = path;
            select(path); Invalidate();
        }
        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Browse();
        }
        internal void Browse(){
            using (OpenFileDialog d = new OpenFileDialog { Filter = I18n.T("PDF 文档 (*.pdf)|*.pdf") })
                if (d.ShowDialog(this) == DialogResult.OK) Choose(d.FileName);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { e.SuppressKeyPress = true; OnClick(EventArgs.Empty); }
            else base.OnKeyDown(e);
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover=true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover=false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); drag=0; hover=false; Invalidate(); }
        static string Valid(DragEventArgs e)
        {
            if (e.Data==null || (e.AllowedEffect & DragDropEffects.Copy)==0) return null;
            string[] files=e.Data.GetData(DataFormats.FileDrop) as string[];
            return files!=null && files.Length==1 && files[0].EndsWith(".pdf",StringComparison.OrdinalIgnoreCase)
                && File.Exists(files[0]) ? files[0] : null;
        }
        protected override void OnDragEnter(DragEventArgs e)
        {
            drag=Enabled && Valid(e)!=null ? 1 : -1;
            OnDragOver(e); Invalidate();
        }
        protected override void OnDragOver(DragEventArgs e) { e.Effect=drag==1 ? DragDropEffects.Copy : DragDropEffects.None; }
        protected override void OnDragLeave(EventArgs e) { drag=0; hover=false; Invalidate(); }
        protected override void OnDragDrop(DragEventArgs e)
        {
            string path=Enabled ? Valid(e) : null;
            drag=0; hover=false; Invalidate();
            e.Effect=path==null ? DragDropEffects.None : DragDropEffects.Copy;
            if(path!=null) Choose(path);
        }
        protected override void Dispose(bool disposing) { if(disposing) tip.Dispose(); base.Dispose(disposing); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
            float s=g.DpiX/96f; int cx=Width/2, cy=Height/2;
            bool loaded=FileName.Length>0;
            Color accent=drag<0 ? Color.Firebrick : (loaded && drag==0 ? Theme.Sage : Theme.Accent);
            Color fill=drag<0 ? Color.MistyRose : drag>0 ? Theme.AccentPale : hover ? Theme.Background : Theme.Log;
            if(Width<45*s || Height<50*s) return;
            using(GraphicsPath border=new GraphicsPath())
            using(Pen pen=new Pen(drag!=0 || hover || Focused ? accent : Color.FromArgb(201,152,50), (drag!=0 ? 2.6f : 1.4f)*s))
            {
                float d=24*s, m=3*s;
                border.AddArc(m,m,d,d,180,90); border.AddArc(Width-m-d,m,d,d,270,90);
                border.AddArc(Width-m-d,Height-m-d,d,d,0,90); border.AddArc(m,Height-m-d,d,d,90,90); border.CloseFigure();
                if(drag==0 && !loaded) pen.DashPattern=new float[]{5,4};
                using(SolidBrush brush=new SolidBrush(fill)) g.FillPath(brush,border);
                g.DrawPath(pen,border);
            }
            GraphicsState saved=g.Save(); g.TranslateTransform(cx,cy-32*s); g.ScaleTransform(s,s);
            using(SolidBrush circle=new SolidBrush(drag==0 ? (loaded ? Color.FromArgb(227, 239, 201) : Theme.AccentPale) : accent)) g.FillEllipse(circle,-21,-21,42,42);
            using(Pen p=new Pen(drag==0 ? accent : Color.White,2.2f))
            {
                p.StartCap=p.EndCap=LineCap.Round; p.LineJoin=LineJoin.Round;
                if(drag<0) { g.DrawLine(p,-6,-6,6,6); g.DrawLine(p,-6,6,6,-6); }
                else if(loaded && drag==0) g.DrawLines(p,new Point[]{new Point(-9,0),new Point(-3,6),new Point(9,-7)});
                else {
                    if(drag>0) g.ScaleTransform(1,-1);
                    g.DrawLine(p,0,-10,0,4); g.DrawLines(p,new Point[]{new Point(-6,-4),new Point(0,-10),new Point(6,-4)});
                    g.DrawLines(p,new Point[]{new Point(-10,4),new Point(-10,10),new Point(10,10),new Point(10,4)});
                }
            }
            g.Restore(saved);
            string title=drag<0 ? I18n.T("一次只能拖入一个 PDF 文件") : drag>0 ? (loaded ? I18n.T("松开以替换文档") : I18n.T("松开以添加文档")) : loaded ? Path.GetFileName(FileName) : I18n.T("将 PDF 拖到这里");
            string hint=drag<0 ? I18n.T("请从文件夹中选择单个 PDF") : drag>0 ? I18n.T("添加后可设置翻译选项") : !Enabled ? I18n.T("正在处理文档") : loaded ? I18n.T("点击或拖入其他 PDF 更换文件") : I18n.T("也可以点击此处选择文件");
            TextFormatFlags flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix;
            using(Font f=Theme.Font(12,FontStyle.Bold)) TextRenderer.DrawText(g,title,f,new Rectangle((int)(14*s),cy-(int)(6*s),Width-(int)(28*s),(int)(29*s)),drag!=0 ? accent : Theme.Ink,flags);
            using(Font f=Theme.Font(9,FontStyle.Regular)) TextRenderer.DrawText(g,hint,f,new Rectangle(0,cy+(int)(24*s),Width,(int)(24*s)),Theme.Muted,flags);
        }
    }

    partial class MainForm : Form
    {
        PdfDrop fileBox;
        Companion pet;
        TextBox outputBox, urlBox, modelBox, keyBox;
        CheckBox glossaryBox;
        ComboBox toBox;
        internal static readonly string[] Codes = {"zh", "en", "zh-TW", "zh-HK", "ja", "ko", "fr", "pl", "ru", "pt-PT", "pt-BR", "vi", "de", "es", "it", "nl", "uk", "tr", "sv", "da", "fi", "no", "cs", "sk", "hu", "ro", "id", "ms", "el", "bg", "hr", "sl", "ca", "et", "lv", "lt", "sw", "is", "ga", "es-MX", "es-419", "eu", "gl", "af", "sq", "bs", "sr-Latn", "sr-Cyrl", "mk", "be", "kk", "ky", "uz-Latn", "az-Latn", "ka", "hy", "mn", "tl", "cy", "la", "mt", "lb", "rm"};
        internal static readonly string[] Targets = {"简体中文", "英文", "繁体中文（台湾）", "繁体中文（香港）", "日语", "韩语", "法语", "波兰语", "俄语", "葡萄牙语（葡萄牙）", "葡萄牙语（巴西）", "越南语", "德语", "西班牙语", "意大利语", "荷兰语", "乌克兰语", "土耳其语", "瑞典语", "丹麦语", "芬兰语", "挪威语", "捷克语", "斯洛伐克语", "匈牙利语", "罗马尼亚语", "印尼语", "马来语", "希腊语", "保加利亚语", "克罗地亚语", "斯洛文尼亚语", "加泰罗尼亚语", "爱沙尼亚语", "拉脱维亚语", "立陶宛语", "斯瓦希里语", "冰岛语", "爱尔兰语", "西班牙语（墨西哥）", "西班牙语（拉丁美洲）", "巴斯克语", "加利西亚语", "南非荷兰语", "阿尔巴尼亚语", "波斯尼亚语", "塞尔维亚语（拉丁字母）", "塞尔维亚语（西里尔字母）", "马其顿语", "白俄罗斯语", "哈萨克语（西里尔字母）", "吉尔吉斯语", "乌兹别克语（拉丁字母）", "阿塞拜疆语（拉丁字母）", "格鲁吉亚语", "亚美尼亚语", "蒙古语（西里尔字母）", "菲律宾语（塔加洛语）", "威尔士语", "拉丁语", "马耳他语", "卢森堡语", "罗曼什语"};
        static readonly string[] ExtraEnglishTargets = {"Icelandic", "Irish", "", "", "Basque", "Galician", "Afrikaans", "Albanian", "", "", "", "Macedonian", "Belarusian", "", "Kyrgyz", "", "", "Georgian", "Armenian", "", "", "Welsh", "Latin", "Maltese", "Luxembourgish", "Romansh"};
        string TargetCode(out string name) {
            int index=toBox.SelectedIndex;
            name=index>=37 ? ExtraEnglishTargets[index-37] : "";
            return index<0 ? "" : Codes[index];
        }
        static ComboBox Language(int index)
        {
            ComboBox box = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            StyleCombo(box);
            box.Items.AddRange(Array.ConvertAll(Targets,I18n.T)); box.MaxDropDownItems=12;
            box.SelectedIndex = index;
            return box;
        }
        static void StyleCombo(ComboBox box)
        {
            box.DrawMode = DrawMode.OwnerDrawFixed;
            box.BackColor = Theme.White; box.ForeColor = Theme.Ink;
            box.DrawItem += delegate(object sender, DrawItemEventArgs e)
            {
                bool selected = (e.State & DrawItemState.Selected) != 0;
                using (SolidBrush b = new SolidBrush(selected ? Theme.AccentPale : Theme.White)) e.Graphics.FillRectangle(b, e.Bounds);
                if (e.Index < 0) return;
                TextRenderer.DrawText(e.Graphics, box.GetItemText(box.Items[e.Index]), box.Font, e.Bounds,
                    selected ? Theme.Accent : Theme.Ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            };
        }
        ComboBox modeBox;
        RichTextBox log;
        RoseProgress progress;
        Label progressLabel, testStatus;
        Button taskNav, settingsNav, termsNav, start, cancel, open, save, test;
        Panel taskPage, settingsPage;
        Process active;
        bool testing, cancelling, closing;
        string currentSecret = "";

        public MainForm()
        {
            SuspendLayout();
            Text = I18n.T("奶蛙PDF文献翻译");
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Font = Theme.Font(10, FontStyle.Regular);
            ForeColor = Theme.Ink;
            BackColor = Theme.Background;
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1100, 770);
            MinimumSize = new Size(850, 630);
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill; root.ColumnCount = 1; root.RowCount = 3;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Margin = Padding.Empty; root.Padding = Padding.Empty;
            Controls.Add(root);
            BrandBar brand = new BrandBar(); brand.Dock = DockStyle.Fill; brand.Margin = Padding.Empty; root.Controls.Add(brand, 0, 0);
            FlowLayoutPanel nav = new FlowLayoutPanel(); nav.Dock = DockStyle.Fill; nav.BackColor = Theme.White;
            nav.Padding = new Padding(18, 4, 0, 0); nav.WrapContents = false; nav.Margin = Padding.Empty;
            taskNav = ButtonOf(I18n.T("翻译任务"), false); settingsNav = ButtonOf(I18n.T("⚙  设置"), false);
            termsNav = ButtonOf(I18n.T("学术词库"), false); termsNav.Width = 130; termsNav.Height = 36;
            termsNav.Click += delegate { using (TermsForm form = new TermsForm()) form.ShowDialog(this); };
            taskNav.Width = 135; settingsNav.Width = 110; taskNav.Height = 36; settingsNav.Height = 36;
            taskNav.Click += delegate { ShowPage(false); }; settingsNav.Click += delegate { ShowPage(true); };
            nav.Controls.Add(taskNav); taskNav.BackColor=Theme.AccentPale;topNav=nav;
            settingsNav.Anchor=AnchorStyles.Right|AnchorStyles.Top;
            settingsNav.Location=new Point(brand.Width-134,22);brand.Controls.Add(settingsNav);
             nav.Controls.Add(termsNav); root.Controls.Add(nav, 0, 1);
            Panel pages = new Panel(); pages.Dock = DockStyle.Fill; pages.Margin = Padding.Empty; root.Controls.Add(pages, 0, 2);
            taskPage = new Panel(); taskPage.Dock = DockStyle.Fill; taskPage.Padding = new Padding(18); BuildTask(); pages.Controls.Add(taskPage);
            settingsPage = new Panel(); settingsPage.Dock = DockStyle.Fill; settingsPage.Padding = Padding.Empty; BuildSettings(); pages.Controls.Add(settingsPage);
            string warning; config = Settings.Load(out warning);
            LoadOptions();
            Shown+=delegate{if(prefs.Updates)CheckUpdates(false);};
            FormClosed+=delegate{InstallPending();};
            ShowPage(false);
            if (warning.Length > 0) Append(warning);
            FormClosing += OnClosing;
            AutoScaleDimensions = new SizeF(96f, 96f);
            ResumeLayout(true);
        }

        internal static Button ButtonOf(string text, bool primary)
        {
            Button b = new RoseButton(); b.Text = text; b.Height = 36; b.Width = 100;
            b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = primary ? 0 : 1;
            b.FlatAppearance.BorderColor = Theme.Border;
            b.BackColor = primary ? Theme.Honey : Theme.White; b.ForeColor = Theme.Ink;
            b.Cursor = Cursors.Hand; b.Margin = new Padding(0, 0, 8, 0);
            return b;
        }
        static Label LabelOf(string text, float size, bool bold, Color color)
        {
            Label l = new Label(); l.Text = text; l.AutoSize = true; l.ForeColor = color;
            l.Font = Theme.Font(size, bold ? FontStyle.Bold : FontStyle.Regular);
            l.Margin = new Padding(0, 0, 0, 6); return l;
        }
        static TableLayoutPanel Stack()
        {
            TableLayoutPanel t = new TableLayoutPanel(); t.Dock = DockStyle.Top; t.AutoSize = true;
            t.BackColor = Theme.White;
            t.AutoSizeMode = AutoSizeMode.GrowAndShrink; t.ColumnCount = 1;
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.Margin = Padding.Empty; t.Padding = Padding.Empty; return t;
        }
        static void Add(TableLayoutPanel t, Control c)
        {
            int row = t.RowCount; t.RowCount = row + 1; t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.Controls.Add(c, 0, row);
        }
        static void Gap(TableLayoutPanel t, int height)
        {
            Panel p = new Panel(); p.Height = height; p.Dock = DockStyle.Fill; p.Margin = Padding.Empty; Add(t, p);
        }
        static TextBox Input(string value)
        {
            TextBox b = new TextBox(); b.Text = value; b.Dock = DockStyle.Fill; b.BorderStyle = BorderStyle.FixedSingle;
            b.Margin = new Padding(0, 0, 0, 2); return b;
        }
        static void Field(TableLayoutPanel t, string label, Control control)
        {
            Add(t, LabelOf(label, 10, true, Theme.Ink)); Add(t, control); Gap(t, 8);
        }
        static TableLayoutPanel BrowseRow(TextBox box, Button browse)
        {
            TableLayoutPanel r = new TableLayoutPanel(); r.Dock = DockStyle.Fill; r.AutoSize = true; r.ColumnCount = 2;
            r.BackColor = Theme.White; r.AutoSize=false; r.Height=38;
            r.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); r.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 102));
            r.Margin = Padding.Empty; browse.Width = 96; browse.Height = 30; browse.Margin = new Padding(6, 0, 0, 0);
            browse.Height=38;browse.Dock=DockStyle.Fill;var input=new HoneyField(null,box);input.Dock=DockStyle.Fill;r.Controls.Add(input, 0, 0); r.Controls.Add(browse, 1, 0); return r;
        }
        void BuildTask()
        {
            TableLayoutPanel grid = new TableLayoutPanel(); grid.Dock = DockStyle.Fill; grid.ColumnCount = 2; grid.RowCount = 1;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56)); grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); grid.Margin = Padding.Empty; taskPage.Controls.Add(grid);
            Panel left = new Panel(); left.Dock = DockStyle.Fill; left.AutoScroll = true; left.Margin = new Padding(0, 0, 10, 0); grid.Controls.Add(left, 0, 0);
            Card task = new Card(); task.Padding=new Padding(16); task.Dock = DockStyle.Top; task.AutoSize = true; task.AutoSizeMode = AutoSizeMode.GrowAndShrink; left.Controls.Add(task);
            TableLayoutPanel t = Stack(); task.Controls.Add(t);
            string autoFolder = "";
            fileBox = new PdfDrop(delegate(string path) {
                ReadPages(path);
                if (String.IsNullOrWhiteSpace(outputBox.Text) || String.Equals(outputBox.Text,autoFolder,StringComparison.OrdinalIgnoreCase))
                {
                    autoFolder=Path.Combine(Path.GetDirectoryName(path),I18n.T("奶蛙文献翻译_译文"));
                    outputBox.Text=autoFolder;
                }
            });
            Add(t,fileBox);
            outputBox = Input(""); Button folder = ButtonOf(I18n.T("浏览…"), false);
            folder.Click += delegate { using (FolderBrowserDialog d = new FolderBrowserDialog()) { d.Description = I18n.T("选择输出文件夹"); if (Directory.Exists(outputBox.Text)) d.SelectedPath = outputBox.Text; if (d.ShowDialog(this) == DialogResult.OK) outputBox.Text = d.SelectedPath; } };
            Field(t, I18n.T("输出文件夹"), BrowseRow(outputBox, folder));
            toBox = Language(0);
            Field(t,I18n.T("目标语言 · 自动识别原文"),SelectField(toBox));
            TableLayoutPanel options = new TableLayoutPanel { Dock=DockStyle.Fill, AutoSize=true, ColumnCount=2, Margin=Padding.Empty, BackColor=Theme.White };
            options.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50)); options.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            TableLayoutPanel range=Stack(), format=Stack(); range.Margin=new Padding(0,0,8,0); format.Margin=new Padding(8,0,0,0);
            pageField=new HoneyField(PageSummary);
            pageField.Click+=delegate{PickPages();};
            Add(range,LabelOf(I18n.T("翻译页数"),10,true,Theme.Ink)); Add(range,pageField);
            Add(format, LabelOf(I18n.T("输出模式"), 10, true, Theme.Ink)); modeBox = new ComboBox(); modeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            StyleCombo(modeBox);
            modeBox.Dock = DockStyle.Fill; modeBox.Items.AddRange(new object[] { I18n.T("双语和纯译文"), I18n.T("仅纯译文"), I18n.T("仅双语") }); modeBox.SelectedIndex = 0; Add(format, SelectField(modeBox));
            options.Controls.Add(range,0,0); options.Controls.Add(format,1,0); Add(t,options);

            Gap(t, 12); FlowLayoutPanel actions = new FlowLayoutPanel(); actions.AutoSize = true; actions.Dock = DockStyle.Fill; actions.WrapContents = true; actions.Margin = Padding.Empty;
            actions.BackColor = Theme.White;
            start = ButtonOf(I18n.T("开始翻译"), true); cancel = ButtonOf(I18n.T("取消"), false); open = ButtonOf(I18n.T("打开结果目录"), false); start.Width=128;open.Width = 132; cancel.Enabled = false;
            start.Click += delegate { StartWork(false); }; cancel.Click += delegate { CancelWork(); }; open.Click += delegate { OpenResults(); };
            actions.Controls.Add(start); actions.Controls.Add(cancel); actions.Controls.Add(open); Add(t, actions);

            Card right = new Card(); right.Dock = DockStyle.Fill; right.Margin = Padding.Empty; grid.Controls.Add(right, 1, 0);
            TableLayoutPanel monitor = new TableLayoutPanel(); monitor.Dock = DockStyle.Fill; monitor.ColumnCount = 1; monitor.RowCount = 6;
            monitor.BackColor = Theme.White;
            monitor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            monitor.RowStyles.Add(new RowStyle(SizeType.AutoSize)); monitor.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            monitor.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
            monitor.RowStyles.Add(new RowStyle(SizeType.Absolute, 12)); monitor.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); monitor.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            right.Controls.Add(monitor); monitor.Controls.Add(LabelOf(I18n.T("运行日志"), 15, true, Theme.Ink), 0, 0);
            progressLabel = LabelOf(I18n.T("等待任务"), 9, false, Theme.Muted); monitor.Controls.Add(progressLabel, 0, 1);
            progress = new RoseProgress(); progress.Dock = DockStyle.Fill; progress.Style = ProgressBarStyle.Continuous; progress.Margin = Padding.Empty; monitor.Controls.Add(progress, 0, 3);
            pet = new Companion(); monitor.Controls.Add(pet, 0, 2);
            log = new RichTextBox(); log.ReadOnly = true; log.Dock = DockStyle.Fill; log.BorderStyle = BorderStyle.None; log.BackColor = Theme.Log;
            log.ForeColor = Theme.Ink; log.Font = Theme.Font(9, FontStyle.Regular); log.Margin = new Padding(0, 12, 0, 8); log.WordWrap = true;
            monitor.Controls.Add(log, 0, 4); Button clear = ButtonOf(I18n.T("清空日志"), false); clear.AutoSize = true; clear.MinimumSize = new Size(110,36); clear.Click += delegate { log.Clear(); }; monitor.Controls.Add(clear, 0, 5);
            Append(I18n.T("就绪。选择 PDF 后开始翻译。页码示例 1,3-5。"));
        }

        bool ValidSettings(bool show)
        {
            Uri uri; string url = urlBox.Text.Trim();
            bool valid = Uri.TryCreate(url, UriKind.Absolute, out uri) &&
                (uri.Scheme == "https" || (uri.Scheme == "http" && uri.IsLoopback)) &&
                String.IsNullOrEmpty(uri.UserInfo) && String.IsNullOrEmpty(uri.Query) && String.IsNullOrEmpty(uri.Fragment);
            if (!valid || modelBox.Text.Trim().Length == 0 || keyBox.Text.Trim().Length == 0)
            {
                if (show) { ShowPage(true); SelectPane(1); MessageBox.Show(this, I18n.T("请填写密钥、模型和有效的 Base URL。远程地址须使用 HTTPS，本机可使用 HTTP。"), I18n.T("API 设置"), MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                return false;
            }
            return true;
        }
        void SaveSettings()
        {
            if (!ValidSettings(true)) return;
            try
            {
                Settings s = config; s.Glossary = glossaryBox.Checked; s.UseCodex = false; s.Url = urlBox.Text.Trim(); s.Model = modelBox.Text.Trim(); s.Key = keyBox.Text.Trim(); s.Save();
                Append(I18n.T("服务设置已保存。")); MessageBox.Show(this, I18n.T("设置已保存，API 密钥使用 Windows 当前用户加密。"), I18n.T("服务设置"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, I18n.T("保存失败：") + ex.Message, I18n.T("API 设置"), MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
        void StartWork(bool isTest)
        {
            if (active != null || !ValidSettings(true)) return;
            string file = fileBox.FileName, output = outputBox.Text.Trim(), pages = pageRange;
            string targetName; string target=TargetCode(out targetName);
            if (!isTest)
            {
                if (!File.Exists(file) || !String.Equals(Path.GetExtension(file), ".pdf", StringComparison.OrdinalIgnoreCase)) { Warn(I18n.T("请选择存在的 PDF 文件。")); return; }
                if(output.Length==0 && File.Exists(file)){
                    output=Path.Combine(Path.GetDirectoryName(file),I18n.T("奶蛙文献翻译_译文"));outputBox.Text=output;
                }
                if (output.Length == 0) { Warn(I18n.T("请选择输出文件夹。")); return; }
                if (target=="") { Warn("请选择目标语言"); return; }
                if(totalPages<=0){Warn(PageSummary());return;}
                if (pages.Length > 0 && !Regex.IsMatch(pages, @"^\s*[1-9]\d*(\s*-\s*[1-9]\d*)?(\s*,\s*[1-9]\d*(\s*-\s*[1-9]\d*)?)*\s*$")) { Warn(I18n.T("页码格式示例为 1,3-5，留空表示全部页。")); return; }
                try { Directory.CreateDirectory(output); } catch (Exception ex) { Warn(I18n.T("无法创建输出文件夹：") + ex.Message); return; }
            }
            string home = AppDomain.CurrentDomain.BaseDirectory;
            string python = Path.Combine(home, ".venv", "Scripts", "python.exe");
            if (!File.Exists(python) || !File.Exists(Path.Combine(home, "worker.py"))) { Warn(I18n.T("未找到运行环境或 worker.py，请检查部署目录。")); return; }
            Process p = new Process(); ProcessStartInfo si = new ProcessStartInfo();
            si.FileName = python; si.Arguments = "-u worker.py " + (isTest ? "test" : "translate"); si.WorkingDirectory = home;
            si.UseShellExecute = false; si.CreateNoWindow = true; si.RedirectStandardOutput = true; si.RedirectStandardError = true;
            si.StandardOutputEncoding = Encoding.UTF8; si.StandardErrorEncoding = Encoding.UTF8;
            si.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8"; si.EnvironmentVariables["PYTHONUTF8"] = "1";
            si.EnvironmentVariables["BD_AUTO_MODEL"]="1";
            si.EnvironmentVariables["BD_LOCAL"]=prefs.Local?"1":"0";
            si.EnvironmentVariables["BD_CHECK"]=prefs.Check?"1":"0";
            si.EnvironmentVariables["BD_COMPACT"]=prefs.Compact?"1":"0";
            si.EnvironmentVariables["BD_GLOSSARY"] = glossaryBox.Checked ? "1" : "0"; si.EnvironmentVariables["BD_CODEX"] = "0";
            si.EnvironmentVariables["BD_KEY"] = keyBox.Text.Trim(); si.EnvironmentVariables["BD_URL"] = urlBox.Text.Trim(); si.EnvironmentVariables["BD_MODEL"] = modelBox.Text.Trim();
            si.EnvironmentVariables["BD_FILE"] = file; si.EnvironmentVariables["BD_OUTPUT"] = output;
            si.EnvironmentVariables["BD_TO"] = target;
            si.EnvironmentVariables["BD_NAME"] = targetName;
            si.EnvironmentVariables["BD_PAGES"] = pages.Replace(" ", ""); si.EnvironmentVariables["BD_MODE"] = new string[] { "both", "mono", "dual" }[modeBox.SelectedIndex];
            p.StartInfo = si; currentSecret = keyBox.Text.Trim();
            p.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (e.Data != null) PostLine(e.Data); };
            p.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (e.Data != null) PostLine(e.Data); };
            string taskDir;
            try { taskDir = TaskDirectory.Create(); }
            catch (Exception ex) { p.Dispose(); currentSecret = ""; Warn(I18n.T("无法建立独立临时目录：") + ex.Message); return; }
            bool started = false;
            try
            {
                si.EnvironmentVariables["BD_TASK_DIR"] = taskDir;
                si.EnvironmentVariables["TMP"] = taskDir; si.EnvironmentVariables["TEMP"] = taskDir; si.EnvironmentVariables["TMPDIR"] = taskDir;
                File.WriteAllText(Path.Combine(taskDir,".running"),"");
                bool remove=prefs.Cleanup;
                p.Start(); started = true; active = p; testing = isTest; cancelling = false;
                p.BeginOutputReadLine(); p.BeginErrorReadLine();
                progress.Value = 0; progress.Style = ProgressBarStyle.Marquee; progressLabel.Text = isTest ? I18n.T("正在测试连接…") : I18n.T("正在翻译…");
                if (isTest) testStatus.Text = I18n.T("正在发送测试请求…");
                outputBox.Enabled=pageField.Enabled=modeBox.Enabled=toBox.Enabled=isTest;fileBox.Enabled = isTest; start.Enabled = false; cancel.Enabled = !isTest; save.Enabled = false; test.Text = isTest ? I18n.T("取消测试") : I18n.T("测试连接"); test.Enabled = isTest;
                Append(isTest ? I18n.T("开始测试连接。") : I18n.T("开始翻译。"));
                Thread waiter = new Thread(delegate() {
                    int code = -1;
                    bool exited = false;
                    try { p.WaitForExit(); code = p.ExitCode; exited = true; }
                    catch { try { exited = p.HasExited; } catch { } }
                    if (exited) {try{File.Delete(Path.Combine(taskDir,".running"));}catch{} if(remove)CleanTask(taskDir);} else PostCleanupWarning(taskDir, I18n.T("无法确认进程已退出"));
                    PostFinish(p, code);
                });
                waiter.IsBackground = true; waiter.Start();
                if (!isTest) pet.Run();
            }
            catch (Exception ex)
            {
                active = null; currentSecret = "";
                ThreadPool.QueueUserWorkItem(delegate {
                    try
                    {
                        if (started && !p.HasExited) { p.Kill(); if (!p.WaitForExit(10000)) { PostCleanupWarning(taskDir, I18n.T("进程仍在运行")); return; } }
                        CleanTask(taskDir);
                    }
                    catch (Exception err) { PostCleanupWarning(taskDir, err.Message); }
                    finally { p.Dispose(); }
                });
                if (isTest) testStatus.Text = I18n.T("无法启动连接测试。"); Warn(I18n.T("启动失败：") + ex.Message);
            }
        }
        void CleanTask(string taskDir)
        {
            string error = TaskDirectory.Clean(taskDir);
            if (error != null) PostCleanupWarning(taskDir, error);
        }
        void PostCleanupWarning(string taskDir, string error)
        {
            try
            {
                if (!IsDisposed && IsHandleCreated) BeginInvoke((MethodInvoker)delegate {
                    string message = I18n.T("临时目录清理失败，请手动检查：") + taskDir + "（" + error + "）";
                    Append(message); MessageBox.Show(this, message, I18n.T("临时文件清理"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                });
            }
            catch (InvalidOperationException) { }
        }
        void PostLine(string line)
        {
            try { if (!IsDisposed && IsHandleCreated) BeginInvoke((MethodInvoker)delegate { Append(line); }); } catch (InvalidOperationException) { }
        }
        void PostFinish(Process p, int code)
        {
            try { if (!IsDisposed && IsHandleCreated) BeginInvoke((MethodInvoker)delegate { Finish(p, code); }); } catch (InvalidOperationException) { }
        }
        void Append(string line)
        {
            if (log == null) return;
            if (currentSecret.Length > 0) line = line.Replace(currentSecret, I18n.T("[已隐藏]"));
            line = Regex.Replace(line, @"\x1B\[[0-?]*[ -/]*[@-~]", "");
            line=I18n.Log(line);
            bool usage = Regex.IsMatch(line, @"(?i)(\busage\b|\btokens?\b|用量|输入量|输出量|消耗|计费)");
            int offset = log.TextLength;
            log.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + (usage ? I18n.T("【用量】") : "") + line + Environment.NewLine);
            if (usage)
            {
                log.Select(offset, log.TextLength - offset); log.SelectionColor = Theme.Accent;
                log.Select(log.TextLength, 0); log.SelectionColor = Theme.Ink;
            }
            if (log.TextLength > 160000) { log.Select(0, 30000); log.SelectedText = ""; }
            log.SelectionStart = log.TextLength; log.ScrollToCaret();
            Match m = Regex.Match(line, @"(?<!\d)(\d{1,3}(?:\.\d+)?)\s*%"); double pct;
            if (active != null && !testing && m.Success && Double.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out pct) && pct >= 0 && pct <= 100)
            { progress.Style = ProgressBarStyle.Continuous; progress.Value = (int)pct; pet.Advance((int)pct); progressLabel.Text = I18n.T("翻译进度 ") + ((int)pct).ToString() + "%"; }
        }
        void Finish(Process p, int code)
        {
            if (active != p) return;
            bool wasTest = testing, wasCancelled = cancelling;
            Append(wasCancelled ? I18n.T("任务已取消。") : code == 0 ? (wasTest ? I18n.T("连接测试成功。") : I18n.T("翻译完成。")) : (I18n.T("任务失败，退出码 ") + code + "。"));
            active = null; testing = false; cancelling = false; currentSecret = ""; p.Dispose();
            progress.Style = ProgressBarStyle.Continuous; if (!wasTest) pet.Finish(!wasCancelled && code == 0);
            progress.Value = !wasCancelled && code == 0 ? 100 : 0;
            progressLabel.Text = wasCancelled ? I18n.T("已取消") : code == 0 ? (wasTest ? I18n.T("连接测试成功") : I18n.T("翻译完成")) : I18n.T("运行失败");
            if (wasTest) testStatus.Text = wasCancelled ? I18n.T("连接测试已取消。") : code == 0 ? I18n.T("连接测试成功。") : I18n.T("连接测试失败，请查看翻译任务页的运行日志。");
            outputBox.Enabled=pageField.Enabled=modeBox.Enabled=toBox.Enabled=true;fileBox.Enabled = true; start.Enabled = true; cancel.Enabled = false; save.Enabled = true; test.Enabled = true; test.Text = I18n.T("测试连接");
            if(!closing&&!wasCancelled&&!wasTest&&code==0){
                if(prefs.Notify){
                    System.Media.SystemSounds.Asterisk.Play();
                    if(!ContainsFocus){
                        var tray=new NotifyIcon{Icon=Icon,Text="NaiwaPDF",Visible=true};
                        tray.ShowBalloonTip(4000,"NaiwaPDF",I18n.T("翻译完成。"),ToolTipIcon.Info);
                        var timer=new System.Windows.Forms.Timer{Interval=6000};
                        timer.Tick+=delegate{timer.Dispose();tray.Dispose();};timer.Start();
                    }
                }
                if(prefs.Open)OpenResults();
            }
            if (closing) Close();
        }
        void CancelWork()
        {
            if (active == null || cancelling) return;
            try { if (active.HasExited) { cancel.Enabled = false; test.Enabled = false; progressLabel.Text = I18n.T("正在清理临时文件…"); return; } } catch (InvalidOperationException) { return; }
            cancelling = true; cancel.Enabled = false; test.Enabled = false; progressLabel.Text = I18n.T("正在取消…"); Append(I18n.T("正在取消任务…"));
            try
            {
                ProcessStartInfo si = new ProcessStartInfo("taskkill.exe", "/PID " + active.Id + " /T /F");
                si.UseShellExecute = false; si.CreateNoWindow = true; si.WindowStyle = ProcessWindowStyle.Hidden;
                using (Process kill = Process.Start(si)) { kill.WaitForExit(3000); }
            }
            catch { try { if (active != null && !active.HasExited) active.Kill(); } catch { } }
        }
        void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (active == null) return;
            if (!closing && MessageBox.Show(this, I18n.T("任务仍在运行。取消任务并退出？"), I18n.T("退出奶蛙文献翻译"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            { closing = true; CancelWork(); }
            e.Cancel = true;
        }
        void OpenResults()
        {
            string dir = outputBox.Text.Trim();
            if (!Directory.Exists(dir)) { Warn(I18n.T("输出目录不存在，请先选择有效目录或完成翻译。")); return; }
            try { Process.Start("explorer.exe", "\"" + dir + "\""); } catch (Exception ex) { Warn(I18n.T("打开目录失败：") + ex.Message); }
        }
        void Warn(string text) { MessageBox.Show(this, I18n.T(text), I18n.T("奶蛙PDF文献翻译"), MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}
