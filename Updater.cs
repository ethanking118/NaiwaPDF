using System;
using System.IO;
using System.Net;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace BabelDOC {
static class Updater {
    public const string Site="https://github.com/ethanking118/NaiwaPDF";
    public static readonly Version Current=new Version(Assembly.GetExecutingAssembly().GetName().Version.ToString(3));
    public class Asset {
        public string name{get;set;} public string digest{get;set;}
        public string browser_download_url{get;set;} public long size{get;set;}
    }
    public class Release {
        public string tag_name{get;set;} public bool draft{get;set;}
        public bool prerelease{get;set;} public Asset[] assets{get;set;}
    }
    public static Asset Select(Release release){
        if(release==null||release.draft||release.prerelease)return null;
        string tag=release.tag_name??"";
        if(!Regex.IsMatch(tag,@"^v(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)\z"))throw new InvalidDataException();
        Version version=Version.Parse(tag.Substring(1));
        if(version<=Current)return null;
        string name="NaiwaPDF-Setup-"+version+"-win-x64.exe";
        foreach(var asset in release.assets??new Asset[0]){
            if(asset.name!=name)continue;
            if(asset.browser_download_url!=Site+"/releases/download/"+tag+"/"+name ||
                asset.size<1||asset.size>104857600||!Regex.IsMatch(asset.digest??"",@"^sha256:[a-f0-9]{64}\z"))break;
            return asset;
        }
        throw new InvalidDataException();
    }
    static byte[] Read(string url,long max){
        for(int n=0;n<5;n++){
            var uri=new Uri(url);
            if(uri.Scheme!="https"||!uri.IsDefaultPort||!(uri.Host=="github.com"||uri.Host=="api.github.com"||uri.Host=="release-assets.githubusercontent.com"||uri.Host=="objects.githubusercontent.com"))throw new InvalidDataException();
            var req=(HttpWebRequest)WebRequest.Create(uri);
            req.UserAgent="NaiwaPDF/"+Current;req.AllowAutoRedirect=false;req.Timeout=20000;req.ReadWriteTimeout=30000;
            using(var response=(HttpWebResponse)req.GetResponse()){
                if((int)response.StatusCode>=300){url=new Uri(uri,response.Headers["Location"]).AbsoluteUri;continue;}
                using(var input=response.GetResponseStream())
                using(var data=new MemoryStream()){
                    var buf=new byte[32768];int k;
                    while((k=input.Read(buf,0,buf.Length))>0){if(data.Length+k>max)throw new InvalidDataException();data.Write(buf,0,k);}
                    return data.ToArray();
                }
            }
        }
        throw new InvalidDataException();
    }
    public static Asset Latest(){
        var data=Read("https://api.github.com/repos/ethanking118/NaiwaPDF/releases/latest",2097152);
        return Select(new JavaScriptSerializer().Deserialize<Release>(System.Text.Encoding.UTF8.GetString(data)));
    }
    public static bool Valid(Asset asset,byte[] data){
        using(var sha=SHA256.Create())return data.Length==asset.size&&"sha256:"+BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant()==asset.digest;
    }
    public static string Download(Asset asset){
        byte[] data=Read(asset.browser_download_url,asset.size);
        if(!Valid(asset,data))throw new InvalidDataException();
        string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NaiwaPDF","Updates",Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string file=Path.Combine(dir,asset.name);
        using(var stream=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None))stream.Write(data,0,data.Length);
        if(AssemblyName.GetAssemblyName(file).Version.ToString(3)!=asset.name.Split('-')[2]){File.Delete(file);throw new InvalidDataException();}
        return file;
    }
}
partial class MainForm {
    bool checking;
    string pendingFile;
    Updater.Asset pending;
    async void CheckUpdates(bool manual){
        if(checking||pendingFile!=null)return;
        checking=true;updateLabel.Text=I18n.T("检查更新中…");
        try{
            var a=await Task.Run(()=>Updater.Latest());
            if(IsDisposed||(!manual&&!prefs.Updates))return;
            if(a==null){updateLabel.Text=I18n.T("已是最新版本。");return;}
            if(!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".naiwa-install"))){
                updateLabel.Text=I18n.English?"Source build: update via Git.":"源码运行环境，请通过 Git 更新。";return;
            }
            updateLabel.Text=I18n.T("下载并校验新版…");
            string file=await Task.Run(()=>Updater.Download(a));
            if(IsDisposed||(!manual&&!prefs.Updates)){File.Delete(file);return;}
            pending=a;pendingFile=file;updateLabel.Text=I18n.T("新版将在退出时安装。");Append(updateLabel.Text);
        }catch(Exception ex){
            var web=ex as WebException;
            var response=web==null?null:web.Response as HttpWebResponse;
            if(!IsDisposed)updateLabel.Text=I18n.T(response!=null&&response.StatusCode==HttpStatusCode.NotFound?"暂无可访问的正式版本。":"更新失败，请检查网络或版本附件。");
            if(response!=null)response.Close();
        }finally{checking=false;}
    }
    void InstallPending(){
        if(pendingFile==null)return;
        try{
            using(var locked=new FileStream(pendingFile,FileMode.Open,FileAccess.Read,FileShare.Read)){
                if(locked.Length!=pending.size||!Updater.Valid(pending,File.ReadAllBytes(pendingFile)))throw new InvalidDataException();
                Process.Start(new ProcessStartInfo(pendingFile,"--update "+Process.GetCurrentProcess().Id){
                    UseShellExecute=false,WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory
                });
            }
        }catch{MessageBox.Show(I18n.T("更新失败，请检查网络或版本附件。"),"NaiwaPDF");}
    }
}
}
