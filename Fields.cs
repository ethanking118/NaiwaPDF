using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using System.IO;
using System.Threading.Tasks;

namespace BabelDOC {
    partial class MainForm {
        HoneyField pageField;
        int totalPages,requestId;
        string pageRange="";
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
            var input=new TextBox{Text=pageRange,MaxLength=512,AccessibleName=hint.Text};
            var entry=new HoneyField(null,input){Dock=DockStyle.None,Bounds=new Rectangle(x,h,w-2*x,h)};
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
            panel.Controls.AddRange(new Control[]{hint,entry,example,all,ok});Popup(pageField,panel,input);
        }
    }
}
