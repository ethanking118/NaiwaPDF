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
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
        protected override void OnKeyDown(KeyEventArgs e){
            if(e.KeyCode==Keys.Space||e.KeyCode==Keys.Enter||e.KeyCode==Keys.Down){e.SuppressKeyPress=true;OnClick(EventArgs.Empty);}
            else base.OnKeyDown(e);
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

    partial class MainForm {
        HoneyField pageField;
        int totalPages,requestId;
        string pageRange="";
        ToolStripDropDown flyout;
        void Popup(Control anchor,Control body,Control focus){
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
        HoneyField SelectField(ComboBox box){
            var field=new HoneyField(delegate{return box.GetItemText(box.SelectedItem);});
            // Keep the ComboBox as a data model only.  Embedding a hidden native
            // ComboBox inside the painted field caused it to capture mouse input
            // on some DPI/layout combinations, making the language and output
            // mode fields appear unclickable.  The list below is the sole editor.
            var sourceItems=new System.Collections.Generic.List<string>();
            foreach(var item in box.Items) sourceItems.Add(item==null?"":item.ToString());
            field.Tag=sourceItems;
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
                list.MouseClick+=delegate(object o,MouseEventArgs e){if(list.IndexFromPoint(e.Location)>=0)choose();};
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
            field.KeyDown+=delegate(object sender,KeyEventArgs e){
                if(e.KeyCode==Keys.Enter||e.KeyCode==Keys.Space||e.KeyCode==Keys.Down){e.SuppressKeyPress=true;open();}
            };
            return field;
        }
        async void ReadPages(string path){
            if(flyout!=null)flyout.Close();
            int id=++requestId;pageRange="";totalPages=-1;pageField.Invalidate();
            int count=await Task.Run(delegate{
                try{
                    var startInfo=new ProcessStartInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".venv","Scripts","python.exe"),
                        "-I -c \"import os,pymupdf;print(pymupdf.open(os.environ['NAIWA_PDF']).page_count)\""){
                            UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
                    startInfo.EnvironmentVariables["NAIWA_PDF"]=path;
                    using(var p=Process.Start(startInfo)){
                        if(!p.WaitForExit(15000)){p.Kill();return 0;}
                        int n;return int.TryParse(p.StandardOutput.ReadToEnd(),out n)?n:0;
                    }
                }catch{return 0;}
            });
            if(id!=requestId||IsDisposed)return;
            totalPages=count;pageField.Invalidate();
        }
        static int PageCount(string range,int total){
            if(range=="")return total;
            var used=new System.Collections.Generic.HashSet<int>();
            foreach(string part in range.Split(',')){
                var pair=part.Split('-');int a,b;
                if(pair.Length>2||!int.TryParse(pair[0],out a)||!int.TryParse(pair[pair.Length-1],out b)||a<1||b<a||b>total)return -1;
                for(int i=a;i<=b;i++)used.Add(i);
            }
            return used.Count;
        }
        string PageSummary(){
            if(totalPages<0)return I18n.T("正在读取…");
            if(totalPages==0)return fileBox.FileName==""?I18n.T("选择 PDF 查看页数"):I18n.T("无法读取页数 · 点击重试");
            return PageCount(pageRange,totalPages)+" of "+totalPages+(pageRange==""?"":"    "+pageRange);
        }
        void PickPages(){
            if(fileBox.FileName==""){fileBox.Browse();return;}
            if(totalPages<0){Warn(I18n.T("正在读取 PDF 页数，请稍候。"));return;}
            if(totalPages==0){
                var action=MessageBox.Show(this,I18n.T("无法读取页数。要重试当前 PDF 吗？选择「否」可打开其他 PDF。"),
                    I18n.T("翻译页数"),MessageBoxButtons.YesNoCancel,MessageBoxIcon.Warning);
                if(action==DialogResult.Yes)ReadPages(fileBox.FileName);
                if(action==DialogResult.No)fileBox.Browse();
                return;
            }
            int h=pageField.Height,w=Math.Max(h*7,pageField.Width),x=h/3;
            var panel=new Panel{Size=new Size(w,h*4),BackColor=Theme.Log,Font=Font};
            var hint=new Label{Text=I18n.T("指定页面范围"),Bounds=new Rectangle(x,0,w-2*x,h),TextAlign=ContentAlignment.MiddleLeft};
            var input=new TextBox{Text=pageRange,Bounds=new Rectangle(x,h,w-2*x,h),MaxLength=512};
            var example=new Label{Text=I18n.T("示例  1,3,8-15"),Bounds=new Rectangle(x,h*2,w-2*x,h*2/3)};
            var all=ButtonOf(I18n.T("全部页面"),false);var ok=ButtonOf(I18n.T("应用"),true);
            all.AutoSize=ok.AutoSize=false;
            all.Bounds=new Rectangle(x,h*3,h*3,h*4/5);ok.Bounds=new Rectangle(w-x-h*3,h*3,h*3,h*4/5);
            Action apply=delegate{
                string s=Regex.Replace(input.Text.Trim().Replace('，',',').Replace('–','-'),@"\s*([,-])\s*","$1");
                if(!Regex.IsMatch(s,@"^[0-9,-]*$")||PageCount(s,totalPages)<1){
                    example.Text=I18n.T("请检查页码范围");example.ForeColor=Color.Firebrick;return;
                }
                pageRange=s;pageField.Invalidate();if(flyout!=null)flyout.Close();
            };
            all.Click+=delegate{input.Clear();apply();};ok.Click+=delegate{apply();};
            input.KeyDown+=delegate(object o,KeyEventArgs e){if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;apply();}};
            panel.Controls.AddRange(new Control[]{hint,input,example,all,ok});Popup(pageField,panel,input);
        }
    }
}
