using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using System.IO;
using System.Threading.Tasks;

namespace BabelDOC {
    interface I18nRefreshable { void RefreshI18n(); }
    sealed class HoneyField : Control, I18nRefreshable {
        readonly Func<string> caption;
        readonly TextBox editor;
        internal Action RefreshItems;
        bool hover;
        public HoneyField(Func<string> caption,TextBox editor=null) {
            this.caption=caption; this.editor=editor;
            Dock=DockStyle.Top; Height=38; Margin=Padding.Empty;
            Cursor=editor==null?Cursors.Hand:Cursors.IBeam;
            DoubleBuffered=true; ResizeRedraw=true;
            // Control does not raise Click for mouse messages unless the
            // standard click styles are enabled.  Without this, keyboard
            // activation worked while real mouse clicks on language, output
            // mode, and page fields were silently ignored.
            SetStyle(ControlStyles.StandardClick|ControlStyles.StandardDoubleClick,true);
            if(editor!=null){
                TabStop=false; editor.Dock=DockStyle.None;editor.BorderStyle=BorderStyle.None;
                editor.BackColor=Theme.Log;editor.ForeColor=Theme.Ink;
                editor.GotFocus+=delegate{Invalidate();};editor.LostFocus+=delegate{Invalidate();};
                Controls.Add(editor); Click+=delegate{editor.Focus();};
            }
        }
        protected override void OnLayout(LayoutEventArgs e) {
            base.OnLayout(e);
            if(editor!=null && editor.Parent==this)
                editor.SetBounds(Height/3,(Height-editor.PreferredHeight)/2,Math.Max(1,Width-Height*2/3),editor.PreferredHeight);
        }
        protected override void OnVisibleChanged(EventArgs e) {
            base.OnVisibleChanged(e);
            if(Visible && editor!=null) PerformLayout();
        }
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
        internal Action OpenList;
        protected override void OnKeyDown(KeyEventArgs e){
            if(e.KeyCode==Keys.Space||e.KeyCode==Keys.Enter||e.KeyCode==Keys.Down){e.SuppressKeyPress=true;if(OpenList!=null)OpenList();else OnClick(EventArgs.Empty);return;}
            base.OnKeyDown(e);
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            int h=Height;
            Theme.Rounded(g,new Rectangle(0,0,Width-1,h-1),h/4,Theme.Log,ContainsFocus||hover?Theme.Accent:Theme.Border);
            if(editor!=null)return;
            TextRenderer.DrawText(g,caption(),Font,new Rectangle(h/3,0,Math.Max(1,Width-h*4/3),h),Enabled?Theme.Ink:Theme.Muted,
                TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding);
            int x=Width-h/2,y=h/2,r=h/8;
            using(var pen=new Pen(Theme.Accent,Math.Max(1,h/23f)))
                g.DrawLines(pen,new[]{new Point(x-r,y-r/2),new Point(x,y+r/2),new Point(x+r,y-r/2)});
        }
        public void RefreshI18n() { if(RefreshItems!=null) RefreshItems(); Invalidate(); }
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

    abstract class FieldForm : Form {
        protected ToolStripDropDown flyout;
        protected void Popup(Control anchor,Control body,Control focus){
            if(flyout!=null)flyout.Close();
            var menu=new ToolStripDropDown{Padding=Padding.Empty,AutoClose=true};
            flyout=menu;
            var host=new ToolStripControlHost(body){Margin=Padding.Empty,Padding=Padding.Empty,AutoSize=false,Size=body.Size};
            menu.Items.Add(host);
            menu.Closed+=delegate{
                if(flyout==menu)flyout=null;
                if(IsHandleCreated&&!IsDisposed)BeginInvoke((MethodInvoker)delegate{menu.Dispose();});
                else menu.Dispose();
            };
            Point below = anchor.PointToScreen(new Point(0,anchor.Height+3));
            Rectangle area = Screen.FromControl(anchor).WorkingArea;
            int left = Math.Max(area.Left, Math.Min(below.X, area.Right - body.Width));
            int top = below.Y + body.Height <= area.Bottom
                ? below.Y : Math.Max(area.Top, below.Y - anchor.Height - body.Height - 6);
            menu.Show(new Point(left,top));
            focus.Focus();
        }
        protected HoneyField SelectField(ComboBox box){
            var field=new HoneyField(delegate{return box.GetItemText(box.SelectedItem);});
            // Keep the ComboBox as a data model only.  Embedding a hidden native
            // ComboBox inside the painted field caused it to capture mouse input
            // on some DPI/layout combinations, making the language and output
            // mode fields appear unclickable.  The list below is the sole editor.
            var sourceItems=new System.Collections.Generic.List<string>();
            foreach(var item in box.Items) sourceItems.Add(item==null?"":item.ToString());
            field.AccessibleName=box.AccessibleName;
            field.AccessibleRole=AccessibleRole.ComboBox;
            field.Disposed+=delegate{box.Dispose();};
            field.RefreshItems=delegate {
                int selected=box.SelectedIndex;
                box.BeginUpdate();
                for(int i=0;i<sourceItems.Count;i++) box.Items[i]=I18n.TranslateControlText(sourceItems[i]);
                if(selected>=0&&selected<box.Items.Count) box.SelectedIndex=selected;
                box.EndUpdate();
            };
            box.SelectedIndexChanged+=delegate{field.Invalidate();};
            box.EnabledChanged+=delegate{field.Enabled=box.Enabled;};
            Action open=delegate{
                var list=new ListBox{Font=Font,BorderStyle=BorderStyle.None,BackColor=Theme.Log,
                    ForeColor=Theme.Ink,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=field.Height*4/5,
                    Width=field.Width,IntegralHeight=false,Height=Math.Min(9,box.Items.Count)*(field.Height*4/5)};
                foreach(var item in box.Items)list.Items.Add(item);
                list.SelectedIndex=box.SelectedIndex;
                list.DrawItem+=delegate(object o,DrawItemEventArgs e){
                    if(e.Index<0)return;
                    using(var b=new SolidBrush((e.State&DrawItemState.Selected)!=0?Theme.AccentPale:Theme.Log))e.Graphics.FillRectangle(b,e.Bounds);
                    TextRenderer.DrawText(e.Graphics,list.Items[e.Index].ToString(),Font,Rectangle.Inflate(e.Bounds,-field.Height/4,0),Theme.Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
                };
                Action choose=delegate{
                    int n=list.SelectedIndex;if(n<0)return;
                    var current=flyout; if(current!=null)current.Close();box.SelectedIndex=n;field.Invalidate();
                };
                list.MouseDown+=delegate(object o,MouseEventArgs e){
                    if(e.Button==MouseButtons.Left){int i=list.IndexFromPoint(e.Location);if(i>=0)list.SelectedIndex=i;}
                };
                list.MouseUp+=delegate(object o,MouseEventArgs e){if(e.Button==MouseButtons.Left&&list.IndexFromPoint(e.Location)>=0)choose();};
                list.KeyDown+=delegate(object o,KeyEventArgs e){if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;choose();}};
                Popup(field,list,list);
            };
            // A plain Control receives MouseDown/MouseUp but does not reliably
            // synthesize Click on every WinForms/DPI combination.  Open from
            // MouseUp and explicitly support keyboard activation.
            field.MouseUp+=delegate(object sender,MouseEventArgs e){
                if(e.Button!=MouseButtons.Left)return;
                open();
            };
            field.OpenList=open;
            return field;
        }
    }
}
