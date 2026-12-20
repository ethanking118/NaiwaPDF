using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("奶蛙文献翻译 · 在线安装")]
[assembly: AssemblyProduct("奶蛙文献翻译")]
[assembly: AssemblyVersion("2.0.0.0")]
class Setup : Form {
    const string App="奶蛙文献翻译";
    const string Wheel="https://files.pythonhosted.org/packages/a4/2b/b29510efa1e6f409db105dbdafbd942ca3a2b638bef682ff2e5b9f6e4021/uv-0.10.8-py3-none-win_amd64.whl";
    const string Hash="1e63015284ed28c2112717256c328513215fb966a57c5870788eac2e8f949f28";
    readonly string root;
    readonly bool verify;
    bool running,ready;
    readonly Button start=new Button();
    readonly Label status=new Label();
    readonly CheckBox assets=new CheckBox();
    readonly ProgressBar bar=new ProgressBar();
    [STAThread] static int Main(string[] args) {
        Application.EnableVisualStyles();
        bool test=args.Length==1 && args[0]=="--verify";
        using(var f=new Setup(test)) {
            if(test) {
                Console.WriteLine(f.root);
                try { f.Install(true);return 0; } catch(Exception ex){Console.WriteLine(ex);return 1;}
            }
            Application.Run(f);return f.ready?0:1;
        }
    }
    Setup(bool test) {
        verify=test;
        root=test?Path.Combine(Path.GetTempPath(),"NaiwaTest-"+Guid.NewGuid().ToString("N")):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","NaiwaPDF");
        SuspendLayout(); Text=App+" · 安装"; Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor=Color.FromArgb(255,249,228); ForeColor=Color.FromArgb(67,46,24); Font=new Font("Microsoft YaHei UI",10);
        AutoScaleMode=AutoScaleMode.Dpi; AutoScaleDimensions=new SizeF(96,96);
        FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
        ClientSize=new Size(540,342);
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("NaiwaPDF.ico"))
        using(var i=new Icon(s,128,128)) Controls.Add(new PictureBox{Image=i.ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom,Bounds=new Rectangle(23,15,66,66)});
        Controls.Add(new Label{Text=App,Font=new Font(Font.FontFamily,18,FontStyle.Bold),Bounds=new Rectangle(100,26,405,42)});
        Controls.Add(new Label{Text="Windows x64   ·   v2.0.0   ·   仅安装到当前账户\n将联网下载 Python 和翻译组件，并创建桌面及开始菜单快捷方式。",Bounds=new Rectangle(26,88,496,55)});
        assets.Text="同时下载版面模型和字体（推荐，约 350 MB）";assets.Checked=true;
        assets.Bounds=new Rectangle(26,146,492,32);Controls.Add(assets);
        status.Text="请先关闭旧版软件，并预留约 3 GB 空间。";status.Bounds=new Rectangle(26,188,492,46);Controls.Add(status);
        bar.Bounds=new Rectangle(26,238,488,10);Controls.Add(bar);
        start.Text="开始安装";start.Bounds=new Rectangle(356,271,158,43);start.FlatStyle=FlatStyle.Flat;start.FlatAppearance.BorderSize=0;
        start.BackColor=Color.FromArgb(255,207,69);Controls.Add(start);
        start.Click+=delegate {
            if(ready){Process.Start(Path.Combine(root,App+".exe"));Close();return;}
            bool warm=assets.Checked;running=true;start.Enabled=assets.Enabled=false;bar.Style=ProgressBarStyle.Marquee;
            ThreadPool.QueueUserWorkItem(delegate {
                string error=null;try{Install(warm);}catch(Exception ex){error=ex.Message;}
                Invoke((MethodInvoker)delegate{
                    running=false;ready=error==null;start.Enabled=true;assets.Enabled=!ready;
                    bar.Style=ProgressBarStyle.Continuous;bar.Value=ready?100:0;start.Text=ready?"启动软件":"重试";
                    status.Text=ready?"安装完成。首次使用请在「服务设置」选择翻译服务。":"安装未完成，请检查网络或关闭正在运行的旧版后重试。";
                    if(!ready)MessageBox.Show(this,error,"安装未完成",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                });
            });
        };
        FormClosing+=delegate(object sender,FormClosingEventArgs e){if(running){e.Cancel=true;MessageBox.Show("正在安装，请等待当前任务结束。");}};
        ResumeLayout(true);
    }
    void Stage(string s){if(verify)Console.WriteLine(s);else Invoke((MethodInvoker)delegate{status.Text=s;});}
    void Run(string file,string args,int minutes) {
        var si=new ProcessStartInfo(Path.Combine(root,file),args){WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true,StandardErrorEncoding=Encoding.UTF8};
        foreach(string k in new[]{"PYTHONHOME","PYTHONPATH","OPENAI_API_KEY","BD_KEY","UV_PROJECT_ENVIRONMENT","VIRTUAL_ENV","UV_INDEX_URL","UV_EXTRA_INDEX_URL","UV_INDEX","UV_DEFAULT_INDEX","UV_PYTHON"})si.EnvironmentVariables.Remove(k);
        si.EnvironmentVariables["UV_PYTHON_INSTALL_DIR"]=Path.Combine(root,"runtime");
        si.EnvironmentVariables["UV_HTTP_TIMEOUT"]="90";si.EnvironmentVariables["PYTHONUTF8"]="1";
        using(var p=Process.Start(si)){
            var err=p.StandardError.ReadToEndAsync();var output=p.StandardOutput.ReadToEndAsync();
            if(!p.WaitForExit(minutes*60000)){p.Kill();throw new IOException("下载或安装超时，请检查网络后重试。");}
            if(p.ExitCode!=0){string t=err.Result.Trim();throw new IOException(file+" 退出码 "+p.ExitCode+"\n"+t.Substring(Math.Max(0,t.Length-750)));}
            output.Wait();
        }
    }
    void Install(bool warm) {
        if(!Environment.Is64BitOperatingSystem || !Environment.Is64BitProcess)throw new Exception("需要 64 位 Windows。");
        Directory.CreateDirectory(root);
        if((File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)throw new IOException("安装目录不能是链接。");
        string marker=Path.Combine(root,".naiwa-install");
        if(!File.Exists(marker)&&Directory.GetFileSystemEntries(root).Length>0)throw new IOException("目标目录非空，请先检查 "+root);
        File.WriteAllText(marker,"2.0.0");
        Stage("1 / 5   正在解包并校验安装工具…");
        var asm=Assembly.GetExecutingAssembly();
        foreach(string name in asm.GetManifestResourceNames()){
            if(name!=Path.GetFileName(name))throw new IOException("资源名称无效");
            using(var input=asm.GetManifestResourceStream(name))
            using(var dest=File.Create(Path.Combine(root,name)))input.CopyTo(dest);
        }
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        byte[] wheel;
        using(var web=new WebClient())wheel=web.DownloadData(Wheel);
        using(var sha=SHA256.Create())if(BitConverter.ToString(sha.ComputeHash(wheel)).Replace("-","").ToLowerInvariant()!=Hash)throw new IOException("uv 校验失败，请检查网络。");
        using(var z=new ZipArchive(new MemoryStream(wheel),ZipArchiveMode.Read)){
            var uv=z.GetEntry("uv-0.10.8.data/scripts/uv.exe");
            if(uv==null)throw new IOException("找不到 uv.exe");
            uv.ExtractToFile(Path.Combine(root,"uv.exe"),true);
        }
        Stage("2 / 5   正在准备独立的 Python 3.12 运行环境…");
        Run("uv.exe","python install 3.12.13 --no-config --no-bin --no-registry",10);
        if(!File.Exists(Path.Combine(root,@".venv\Scripts\python.exe")))
            Run("uv.exe","venv .venv --python 3.12.13 --managed-python --no-config",3);
        Stage("3 / 5   正在安装翻译引擎和依赖，首次下载可能需要几分钟…");
        Run("uv.exe",@"pip install --no-config --only-binary :all: --python .venv\Scripts\python.exe -r requirements.lock",30);
        Run("uv.exe",@"pip check --no-config --python .venv\Scripts\python.exe",3);
        Stage("4 / 5   正在验证引擎"+(warm?"并准备版面模型与字体…":"…"));
        Run(@".venv\Scripts\python.exe","-B -c \"import worker,terms,literature,babeldoc.main,babeldoc._rust_il,onnxruntime\"",3);
        if(warm)Run(@".venv\Scripts\babeldoc.exe","--warmup",30);
        if(verify){Stage("verified");return;}
        Stage("5 / 5   正在创建快捷方式…");
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        foreach(var folder in new[]{Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.Programs}){
            var dir=Environment.GetFolderPath(folder);Directory.CreateDirectory(dir);
            dynamic link=shell.CreateShortcut(Path.Combine(dir,App+".lnk"));
            link.TargetPath=Path.Combine(root,App+".exe");link.IconLocation=Path.Combine(root,App+".exe")+",0";
            link.WorkingDirectory=root;link.Description=App;link.Save();
        }
    }
}
