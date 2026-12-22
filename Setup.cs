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
[assembly: AssemblyVersion("2.0.5.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
class Setup : BabelDOC.FieldForm {
    const string App="奶蛙文献翻译";
    const string Wheel="https://files.pythonhosted.org/packages/a4/2b/b29510efa1e6f409db105dbdafbd942ca3a2b638bef682ff2e5b9f6e4021/uv-0.10.8-py3-none-win_amd64.whl";
    const string Hash="1e63015284ed28c2112717256c328513215fb966a57c5870788eac2e8f949f28";
    string root;
    readonly bool verify;
    bool running,ready;
    readonly Button start=new Button();
    readonly Label status=new Label();
    readonly CheckBox assets=new CheckBox();
    readonly ProgressBar bar=new ProgressBar();
    [STAThread] static int Main(string[] args) {
        Application.EnableVisualStyles();
        bool test=args.Length==1 && args[0]=="--verify";
        int pid;
        if(args.Length==2&&args[0]=="--update"&&int.TryParse(args[1],out pid)){
            using(var update=new Setup(false,true))return update.Upgrade(pid);
        }
        using(var f=new Setup(test)) {
            if(test) {
                Console.WriteLine(f.root);
                try { f.Install(true);return 0; } catch(Exception ex){Console.WriteLine(ex);return 1;}
            }
            Application.Run(f);return f.ready?0:1;
        }
    }
    Setup(bool test,bool upgrade=false) {
        verify=test;
        root=upgrade?Environment.CurrentDirectory:test?Path.Combine(Path.GetTempPath(),"NaiwaTest-"+Guid.NewGuid().ToString("N")):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","NaiwaPDF");
        SuspendLayout();
        Text="奶蛙PDF文献翻译 · 安装"; Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor=Color.FromArgb(255,249,228); ForeColor=Color.FromArgb(67,46,24); Font=new Font("Microsoft YaHei UI",10);

        FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; StartPosition=FormStartPosition.CenterScreen;
        ClientSize=new Size(600,410);
        var logo=new PictureBox{SizeMode=PictureBoxSizeMode.Zoom,Bounds=new Rectangle(28,20,68,68)};
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Naiwa-logo.png"))
        using(var image=Image.FromStream(stream)) logo.Image=new Bitmap(image);
        Controls.Add(logo);
        var heading=new Label{Font=new Font(Font.FontFamily,17,FontStyle.Bold),Bounds=new Rectangle(112,26,450,38)};Controls.Add(heading);
        var info=new Label{Bounds=new Rectangle(30,100,540,45)};Controls.Add(info);
        var language=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(30,158,300,32)};
        language.Items.AddRange(new object[]{"简体中文","English"});language.SelectedIndex=I18n.English?1:0;var languageField=SelectField(language);
        languageField.Dock=DockStyle.None;languageField.Bounds=new Rectangle(30,154,535,38);Controls.Add(languageField);
        var path=new TextBox{Text=root};
        var pathField=new BabelDOC.HoneyField(null,path){Dock=DockStyle.None,Bounds=new Rectangle(30,154,410,38),Visible=false};Controls.Add(pathField);
        var browse=new Button{Bounds=new Rectangle(450,154,115,38),Visible=false};Controls.Add(browse);
        browse.Click+=delegate{using(var d=new FolderBrowserDialog{SelectedPath=path.Text})if(d.ShowDialog(this)==DialogResult.OK)path.Text=d.SelectedPath;};
        assets.Checked=true;assets.Bounds=new Rectangle(30,210,530,32);assets.Visible=false;Controls.Add(assets);
        status.Bounds=new Rectangle(30,253,530,55);Controls.Add(status);
        bar.Bounds=new Rectangle(30,315,530,12);Controls.Add(bar);
        var back=new Button{Bounds=new Rectangle(286,350,125,42),Visible=false};Controls.Add(back);
        start.Bounds=new Rectangle(423,350,140,42);start.FlatStyle=FlatStyle.Flat;start.FlatAppearance.BorderSize=0;start.BackColor=Color.FromArgb(255,207,69);Controls.Add(start);
        int step=0;
        Action refresh=delegate{
            bool en=language.SelectedIndex==1;I18n.Set(en?2:1);
            Text=en?"NaiwaPDF Setup":"奶蛙PDF文献翻译 · 安装";
            bar.Visible=step==1;
            heading.Text=en?"NaiwaPDF Setup":"奶蛙PDF文献翻译";
            info.Text=step==0?(en?"Choose the installer language.":"请选择安装语言。"):en?"Choose an installation folder and optional resources.":"请选择安装位置和所需资源。";
            languageField.Visible=step==0;pathField.Visible=browse.Visible=assets.Visible=back.Visible=step==1;
            if(step==1)pathField.PerformLayout();
            browse.Text=en?"Browse…":"浏览…";back.Text=en?"Back":"上一步";
            assets.Text=en?"Download layout models and fonts (recommended, about 350 MB)":"下载版面模型和字体（推荐，约 350 MB）";
            status.Text=step==0?"":en?"Requires approximately 3 GB of free space.":"请预留约 3 GB 可用空间。";
            start.Text=step==0?(en?"Next":"下一步"):(en?"Install":"开始安装");
        };
        language.SelectedIndexChanged+=delegate{refresh();};back.Click+=delegate{step=0;refresh();};refresh();
        start.Click+=delegate {
            if(ready){Process.Start(Path.Combine(root,App+".exe"));Close();return;}
            if(step==0){step=1;refresh();return;}
            try {
                string entered=path.Text.Trim();
                if(entered.Length<3 || !Char.IsLetter(entered[0]) || entered[1]!=':' ||
                   (entered[2]!='\\' && entered[2]!='/'))throw new IOException();
                root=Path.GetFullPath(entered).TrimEnd(Path.DirectorySeparatorChar);
                if(root.Length<=2)throw new IOException();
            }
            catch {MessageBox.Show(I18n.English?"Enter a valid installation folder.":"请输入有效的安装位置。");return;}
            bool warm=assets.Checked;running=true;start.Enabled=assets.Enabled=back.Enabled=path.Enabled=browse.Enabled=false;bar.Style=ProgressBarStyle.Marquee;
            ThreadPool.QueueUserWorkItem(delegate {
                string error=null;try{Install(warm);}catch(Exception ex){error=ex.Message;}
                Invoke((MethodInvoker)delegate{
                    running=false;ready=error==null;start.Enabled=true;assets.Enabled=back.Enabled=path.Enabled=browse.Enabled=!ready;
                    bar.Style=ProgressBarStyle.Continuous;bar.Value=ready?100:0;start.Text=ready?I18n.T("启动软件"):I18n.T("重试");
                    status.Text=ready?I18n.T("安装完成。首次使用请在「设置 → 翻译服务」选择翻译服务。"):I18n.T("安装未完成，请检查网络或关闭正在运行的旧版后重试。");
                    if(!ready)MessageBox.Show(this,error,I18n.T("安装未完成"),MessageBoxButtons.OK,MessageBoxIcon.Warning);
                });
            });
        };
        FormClosing+=delegate(object sender,FormClosingEventArgs e){if(running){e.Cancel=true;MessageBox.Show(I18n.T("正在安装，请等待当前任务结束。"));}};
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ResumeLayout(true);
        var work = Screen.FromPoint(Cursor.Position).WorkingArea;
        if (Width > work.Width || Height > work.Height) {
            AutoScroll = true;
            Size = new Size(Math.Min(Width, work.Width), Math.Min(Height, work.Height));
        }
    }
    void Stage(string s){if(verify)Console.WriteLine(s);else Invoke((MethodInvoker)delegate{status.Text=s;});}
    void Run(string file,string args,int minutes) {
        var si=new ProcessStartInfo(Path.Combine(root,file),args){WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true,StandardErrorEncoding=Encoding.UTF8};
        foreach(string k in new[]{"PYTHONHOME","PYTHONPATH","OPENAI_API_KEY","BD_KEY","UV_PROJECT_ENVIRONMENT","VIRTUAL_ENV","UV_INDEX_URL","UV_EXTRA_INDEX_URL","UV_INDEX","UV_DEFAULT_INDEX","UV_PYTHON"})si.EnvironmentVariables.Remove(k);
        si.EnvironmentVariables["UV_PYTHON_INSTALL_DIR"]=Path.Combine(root,"runtime");
        si.EnvironmentVariables["UV_HTTP_TIMEOUT"]="90";si.EnvironmentVariables["PYTHONUTF8"]="1";
        using(var p=Process.Start(si)){
            var err=p.StandardError.ReadToEndAsync();var output=p.StandardOutput.ReadToEndAsync();
            if(!p.WaitForExit(minutes*60000)){p.Kill();throw new IOException(I18n.T("下载或安装超时，请检查网络后重试。"));}
            if(p.ExitCode!=0){string t=err.Result.Trim();throw new IOException(file+I18n.T(" 退出码 ")+p.ExitCode+"\n"+t.Substring(Math.Max(0,t.Length-750)));}
            output.Wait();
        }
    }
    // The caller is exiting. Replace only resources owned by this application.
    int Upgrade(int pid,bool interactive=false){
        try{
            try{if(pid>0)using(var parent=Process.GetProcessById(pid))if(!parent.WaitForExit(30000))return 1;}
            catch(ArgumentException){}
            var exe=Path.Combine(root,App+".exe");
            var asm=Assembly.GetExecutingAssembly();
            if(!File.Exists(exe)||!File.Exists(Path.Combine(root,"worker.py"))||
               !File.Exists(Path.Combine(root,".naiwa-install"))||
               (File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)return 1;
            if(AssemblyName.GetAssemblyName(exe).Version>=asm.GetName().Version)return 0;
            var backup=Path.Combine(root,".previous-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(backup);
            var files=new System.Collections.Generic.List<string>();
            string env=Path.Combine(root,".venv");
            bool changed=false;
            try{
                foreach(string name in asm.GetManifestResourceNames()){
                    if(name=="strings.json"||name=="Naiwa-logo.png"||name!=Path.GetFileName(name))continue;
                    var path=Path.Combine(root,name);
                    if(File.Exists(path))File.Move(path,Path.Combine(backup,name));
                    files.Add(name);
                    using(var src=asm.GetManifestResourceStream(name))
                    using(var dst=File.Open(path,FileMode.CreateNew,FileAccess.Write))src.CopyTo(dst);
                }
                var old=Path.Combine(backup,"requirements.lock");
                if(!File.Exists(old)||File.ReadAllText(old)!=File.ReadAllText(Path.Combine(root,"requirements.lock"))){
                    Directory.Move(env,Path.Combine(backup,".venv"));changed=true;
                    Run("uv.exe","venv .venv --python 3.12.13 --managed-python --no-config",5);
                    Run("uv.exe",@"pip install --no-config --only-binary :all: --python .venv\Scripts\python.exe -r requirements.lock",30);
                }
                Run(@".venv\Scripts\python.exe","-B -c \"import worker,terms,literature,babeldoc.main,babeldoc._rust_il,onnxruntime\"",3);
                File.WriteAllText(Path.Combine(root,".naiwa-install"),asm.GetName().Version.ToString(3));
            }catch{
                foreach(var name in files){
                    string original=Path.Combine(backup,name),path=Path.Combine(root,name);
                    File.Delete(path);if(File.Exists(original))File.Move(original,path);
                }
                if(changed){
                    if(Directory.Exists(env))Directory.Move(env,Path.Combine(backup,"failed-env"));
                    Directory.Move(Path.Combine(backup,".venv"),env);
                }
                throw;
            }
            return 0;
        }catch{
            if(interactive)throw;
            MessageBox.Show(I18n.T("更新失败，请检查网络或版本附件。"),"NaiwaPDF");
            return 1;
        }
    }
    void Install(bool warm) {
        if(!Environment.Is64BitOperatingSystem || !Environment.Is64BitProcess)throw new Exception(I18n.T("需要 64 位 Windows。"));
        Directory.CreateDirectory(root);
        if((File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)throw new IOException(I18n.T("安装目录不能是链接。"));
        string marker=Path.Combine(root,".naiwa-install");
        if(File.Exists(marker)){
            if((File.GetAttributes(marker)&FileAttributes.ReparsePoint)!=0)throw new IOException(I18n.T("安装目录不能是链接。"));
            if(File.ReadAllText(marker).Trim()!="pending"){
                if(Upgrade(0,true)!=0)throw new IOException(I18n.T("更新失败，请检查网络或版本附件。"));
                CompleteInstall();
                return;
            }
        }else{
            if(Directory.GetFileSystemEntries(root).Length>0)throw new IOException(I18n.T("目标目录非空，请先检查 ")+root);
            File.WriteAllText(marker,"pending");
        }
        Stage(I18n.T("1 / 5   正在解包并校验安装工具…"));
        var asm=Assembly.GetExecutingAssembly();
        foreach(string name in asm.GetManifestResourceNames()){
            if(name=="strings.json"||name=="Naiwa-logo.png")continue;
            if(name!=Path.GetFileName(name))throw new IOException(I18n.T("资源名称无效"));
            using(var input=asm.GetManifestResourceStream(name))
            using(var dest=File.Create(Path.Combine(root,name)))input.CopyTo(dest);
        }
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        byte[] wheel;
        using(var web=new WebClient())wheel=web.DownloadData(Wheel);
        using(var sha=SHA256.Create())if(BitConverter.ToString(sha.ComputeHash(wheel)).Replace("-","").ToLowerInvariant()!=Hash)throw new IOException(I18n.T("uv 校验失败，请检查网络。"));
        using(var z=new ZipArchive(new MemoryStream(wheel),ZipArchiveMode.Read)){
            var uv=z.GetEntry("uv-0.10.8.data/scripts/uv.exe");
            if(uv==null)throw new IOException(I18n.T("找不到 uv.exe"));
            uv.ExtractToFile(Path.Combine(root,"uv.exe"),true);
        }
        Stage(I18n.T("2 / 5   正在准备独立的 Python 3.12 运行环境…"));
        Run("uv.exe","python install 3.12.13 --no-config --no-bin --no-registry",10);
        if(!File.Exists(Path.Combine(root,@".venv\Scripts\python.exe")))
            Run("uv.exe","venv .venv --python 3.12.13 --managed-python --no-config",3);
        Stage(I18n.T("3 / 5   正在安装翻译引擎和依赖，首次下载可能需要几分钟…"));
        Run("uv.exe",@"pip install --no-config --only-binary :all: --python .venv\Scripts\python.exe -r requirements.lock",30);
        Run("uv.exe",@"pip check --no-config --python .venv\Scripts\python.exe",3);
        Stage(I18n.T("4 / 5   正在验证引擎")+(warm?I18n.T("并准备版面模型与字体…"):"…"));
        Run(@".venv\Scripts\python.exe","-B -c \"import worker,terms,literature,babeldoc.main,babeldoc._rust_il,onnxruntime\"",3);
        if(warm)Run(@".venv\Scripts\babeldoc.exe","--warmup",30);
        File.WriteAllText(marker,asm.GetName().Version.ToString(3));
        CompleteInstall();
    }
    void CompleteInstall() {
        if(verify){Stage("verified");return;}
        try { string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BabelDOC"); if(!File.Exists(Path.Combine(dir,"settings.txt"))){Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"first-run-language.txt"),I18n.English?"2":"1");} } catch {}
        Stage(I18n.T("5 / 5   正在创建快捷方式…"));
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        foreach(var folder in new[]{Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.Programs}){
            var dir=Environment.GetFolderPath(folder);Directory.CreateDirectory(dir);
            dynamic link=shell.CreateShortcut(Path.Combine(dir,App+".lnk"));
            link.TargetPath=Path.Combine(root,App+".exe");link.IconLocation=Path.Combine(root,App+".exe")+",0";
            link.WorkingDirectory=root;link.Description=App;link.Save();
        }
    }
}
