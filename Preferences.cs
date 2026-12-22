using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
namespace BabelDOC {
public class Preferences {
    public int Language, Direction, Format, CodexModel;
    public string Folder="", CustomTarget="";
    public System.Collections.Generic.List<Settings.ApiProfile> ApiProfiles = new System.Collections.Generic.List<Settings.ApiProfile>();
    public int ActiveApi;
    public bool Open, Notify=true, Updates=true, Check=true, Compact=true, Local=true, Cleanup=true;
}
partial class MainForm {
    Settings config;
    Preferences prefs;
    Panel[] panes=new Panel[6];
    Button[] menu=new Button[6];
    Control topNav, api;
    Label countLabel, updateLabel;
    bool loading=true;
    ComboBox language, direction, format;
    TextBox folderDefault, apiNameBox;
    ComboBox apiProfileBox;
    CheckBox autoOpen, notify, updates, check, compact, local, cleanup;
    static Button ActionButton(string text,Action click,bool primary=false) {
        var b=ButtonOf(text,primary);
        b.Width=174;b.Height=38;
        b.Click+=delegate{click();};
        return b;
    }
    static void Actions(TableLayoutPanel t,params Control[] buttons) {
        var line=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,Margin=new Padding(0,4,0,12)};
        foreach(var b in buttons){b.Margin=new Padding(0,0,8,6);line.Controls.Add(b);}
        Add(t,line);
    }
    static void Note(TableLayoutPanel t,string text) {
        var l=LabelOf(text,9,false,Theme.Muted);l.Dock=DockStyle.Fill;Add(t,l);Gap(t,8);
    }
    static void Option(TableLayoutPanel t,string name,Control c) {
        var line=Stack();line.ColumnCount=2;line.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,202));
        var title=LabelOf(name,10,false,Theme.Ink);title.Anchor=AnchorStyles.Left;
        c.Anchor=AnchorStyles.Right;c.AccessibleName=name;
        line.Padding=new Padding(0,11,0,11);
        line.Controls.Add(title,0,0);line.Controls.Add(c,1,0);Add(t,line);
        Add(t,new Panel{Height=1,BackColor=Color.FromArgb(242,234,214),Dock=DockStyle.Top,Margin=Padding.Empty});
    }
    CheckBox Toggle(TableLayoutPanel t,string name) {
        var b=new SwitchButton();
        Option(t,name,b); b.CheckedChanged+=delegate{Persist();};return b;
    }
    ComboBox Choice(TableLayoutPanel t,string name,params string[] choices) {
        var b=new ComboBox{Width=200,DropDownStyle=ComboBoxStyle.DropDownList};
        StyleCombo(b);b.Items.AddRange(choices);
        Field(t,name,SelectField(b));return b;
    }
    void BuildSettings() {
        string[] names={"常规","翻译服务","翻译偏好","学术词库","数据与隐私","关于"};
        string[] icons={"\uE713","\uE774","\uE8C1","\uE82D","\uE72E","\uE946"};
        var side=Stack();side.BackColor=Theme.Background;side.Padding=new Padding(16,20,16,0);
        var sidebar=new Panel{Dock=DockStyle.Left,Width=236,BackColor=Theme.Background,AutoScroll=true};
        sidebar.Controls.Add(side);
        var back=ActionButton("←  返回",delegate{ShowPage(false);});back.Dock=DockStyle.Top;Add(side,back);Gap(side,24);
        Add(side,LabelOf("设置",16,true,Theme.Ink));Gap(side,12);
        for(int i=0;i<6;i++){
            int j=i;
            var b=menu[i]=ActionButton(names[i],delegate{SelectPane(j);});
            b.Tag=icons[i];b.Height=45;b.Dock=DockStyle.Top;b.Margin=new Padding(0,0,0,5);Add(side,b);
            panes[i]=new Panel{Dock=DockStyle.Fill,AutoScroll=true,BackColor=Theme.White,Visible=false,Padding=new Padding(32,26,32,24)};
            settingsPage.Controls.Add(panes[i]);
            var page=Stack();panes[i].Controls.Add(page);
            Add(page,LabelOf(names[i],18,true,Theme.Ink));Gap(page,16);
        }
        settingsPage.Controls.Add(sidebar);settingsPage.Controls.SetChildIndex(sidebar,settingsPage.Controls.Count-1);
        Gap(side,18);Note(side,"NaiwaPDF   ·   v"+Updater.Current);
        var t=(TableLayoutPanel)panes[0].Controls[0];
        language=Choice(t,"界面语言","跟随系统","简体中文","English");
        language.Name="language";language.SelectedIndexChanged+=delegate{
            if(loading)return;
            loading=true;I18n.Set(language.SelectedIndex);
            I18n.Apply(this);Invalidate(true);loading=false;Persist();
        };
        Gap(t,18);folderDefault=Input("");
        var browse=ButtonOf("浏览…",false);
        browse.Click+=delegate{using(var d=new FolderBrowserDialog())if(d.ShowDialog(this)==DialogResult.OK)folderDefault.Text=d.SelectedPath;};
        folderDefault.TextChanged+=delegate{if(!loading){if(active==null)outputBox.Text=folderDefault.Text;Persist();}};
        Field(t,"默认输出目录",BrowseRow(folderDefault,browse));
        Note(t,"留空时，译文保存在原文旁的子文件夹。");
        autoOpen=Toggle(t,"完成后打开结果目录");notify=Toggle(t,"翻译完成通知");
        updates=Toggle(t,"启动时自动检查更新");
        Gap(t,10);Note(t,"发现新版后自动下载，退出软件时安装。");Note(t,"检测新版时将访问 GitHub。");
        t=(TableLayoutPanel)panes[1].Controls[0];
        var a=Stack();api=a;Add(t,a);

        apiProfileBox=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
        StyleCombo(apiProfileBox);
        Field(a,"API 配置",SelectField(apiProfileBox));
        apiNameBox=Input(""); Field(a,"配置名称",new HoneyField(null,apiNameBox));
        apiProfileBox.SelectedIndexChanged+=delegate{if(!loading)LoadApiProfile(apiProfileBox.SelectedIndex);};

        urlBox=Input("");modelBox=Input("");keyBox=Input("");keyBox.UseSystemPasswordChar=true;
        Field(a,"Base URL",new HoneyField(null,urlBox));Field(a,"模型名称",new HoneyField(null,modelBox));Field(a,"API 密钥",new HoneyField(null,keyBox));
        var reveal=new CheckBox{AutoSize=true,Text="显示密钥"};
        reveal.CheckedChanged+=delegate{keyBox.UseSystemPasswordChar=!reveal.Checked;};Add(a,reveal);
        Note(a,"最多保存 20 个配置。密钥在本机加密保存，测试连接可能产生费用。");
        save=ActionButton("保存当前配置",SaveApiProfile,true);
        test=ActionButton("测试连接",delegate{if(active!=null)CancelWork();else StartWork(true);});
        var actions=new TableLayoutPanel{Dock=DockStyle.Top,Height=38,ColumnCount=4,RowCount=1,Margin=new Padding(0,4,0,12)};
        var buttons=new[]{save,test,ActionButton("新建配置",NewApiProfile),ActionButton("删除配置",DeleteApiProfile)};
        for(int i=0;i<buttons.Length;i++){
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25));
            buttons[i].Dock=DockStyle.Fill;
            buttons[i].Margin=new Padding(i==0?0:4,0,i==3?0:4,0);
            actions.Controls.Add(buttons[i],i,0);
        }
        Add(a,actions);
        testStatus=LabelOf("尚未测试连接。",10,false,Theme.Muted);Add(t,testStatus);
        Note(t,"待译文本和命中术语会发送给所选服务。");
        t=(TableLayoutPanel)panes[2].Controls[0];
        direction=Choice(t,"默认目标语言",Targets);
        direction.DropDownWidth=310;
        format=Choice(t,"默认输出模式","双语和纯译文","仅纯译文","仅双语");
        direction.SelectedIndexChanged+=delegate{if(!loading){toBox.SelectedIndex=direction.SelectedIndex;Persist();}};
        format.SelectedIndexChanged+=delegate{if(!loading){modeBox.SelectedIndex=format.SelectedIndex;Persist();}};
        check=Toggle(t,"检查英译中漏译");compact=Toggle(t,"节省 API 用量");
        Gap(t,12);Note(t,"明确识别原文语言后，应用对应语言的术语。");
        t=(TableLayoutPanel)panes[3].Controls[0];
        local=Toggle(t,"使用本地术语库");glossaryBox=Toggle(t,"自动收录新术语");
        Gap(t,12);Note(t,"收录会额外请求模型。已有译法始终保留，已删除的词条不会自动恢复。");
        countLabel=LabelOf("",11,true,Theme.Ink);Add(t,countLabel);
        Actions(t,ActionButton("管理词库",delegate{using(var form=new TermsForm())form.ShowDialog(this);RefreshCount();},true),
            ActionButton("导入词库",delegate{GlossaryFile(true);}),ActionButton("导出词库",delegate{GlossaryFile(false);}));
        Note(t,"CSV 文件使用 UTF-8 编码，前两列为 en 和 zh。");
        t=(TableLayoutPanel)panes[4].Controls[0];
        cleanup=Toggle(t,"任务结束后清理临时文件");
        Gap(t,12);Note(t,"关闭后，临时目录可能保留文献内容。手动清理仅处理超过一天的任务。");
        Actions(t,ActionButton("清理临时文件",delegate{if(active==null)Try(delegate{TaskDirectory.Sweep();Warn("清理完成。");});else Warn("请等待任务完成。");}),
            ActionButton("打开数据目录",delegate{Try(delegate{Directory.CreateDirectory(Settings.Folder);Process.Start("explorer.exe","\""+Settings.Folder+"\"");});}));
        Actions(t,ActionButton("清除密钥",delegate{if(Confirm("清除已保存的 API 密钥？"))Try(delegate{config.Key="";config.Save();keyBox.Clear();});}),
            ActionButton("恢复默认设置",delegate{if(Confirm("重置偏好和服务设置？学术词库将保留。"))Try(delegate{config=new Settings();config.Save();LoadOptions();});}));
        Actions(t,ActionButton("清空学术词库",delegate{if(active!=null){Warn("请等待任务完成。");return;}if(Confirm("永久清空所有术语？建议先导出备份。")&&Confirm("再次确认清空词库？"))GlossaryAction("clear","");}));
        t=(TableLayoutPanel)panes[5].Controls[0];
        using(var icon=new Icon(Icon,64,64))Add(t,new PictureBox{Image=icon.ToBitmap(),Width=72,Height=72,SizeMode=PictureBoxSizeMode.CenterImage});
        Add(t,LabelOf("奶蛙PDF文献翻译",17,true,Theme.Ink));Note(t,"NaiwaPDF   ·   v"+Updater.Current+"   ·   Windows x64");
        Actions(t,ActionButton("检查更新",delegate{CheckUpdates(true);},true),ActionButton("GitHub",delegate{Visit(Updater.Site);}));
        updateLabel=LabelOf("",10,false,Theme.Muted);updateLabel.Dock=DockStyle.Fill;Add(t,updateLabel);
        Gap(t,18);Note(t,"基于 BabelDOC 构建，感谢开源社区的贡献。");
        Actions(t,ActionButton("BabelDOC ↗",delegate{Visit("https://github.com/funstory-ai/BabelDOC");}),ActionButton("AGPL-3.0 ↗",delegate{Visit(Updater.Site+"/blob/main/LICENSE");}));
        SelectPane(0);
    }
    void Visit(string url){Try(delegate{Process.Start(url);});}
    bool Confirm(string text){return MessageBox.Show(this,I18n.T(text),"NaiwaPDF",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes;}
    void Try(Action a){try{a();}catch(Exception ex){Warn(I18n.T(ex.Message));}}
    async void GlossaryAction(string action,string path) {
        try{
            var result=await Task.Run(()=>TermsForm.CallBackend(new {action=action,path=path}));
            if(IsDisposed)return;
            if(!String.IsNullOrEmpty(result.error)){Warn(I18n.T(result.error));return;}
            countLabel.Text=I18n.T("术语数量 · ")+result.rows.Length;
            if(action!="list")Warn("操作完成。");
        }catch(Exception ex){if(!IsDisposed)Warn(ex.Message);}
    }
    void RefreshCount(){GlossaryAction("list","");}
    void GlossaryFile(bool input){
        using(FileDialog d=input?(FileDialog)new OpenFileDialog():new SaveFileDialog{FileName="NaiwaPDF.csv"}){
            d.Filter="CSV (*.csv)|*.csv";if(d.ShowDialog(this)==DialogResult.OK)GlossaryAction(input?"import":"export",d.FileName);
        }
    }
    void SelectPane(int n){
        for(int i=0;i<6;i++){panes[i].Visible=i==n;menu[i].BackColor=i==n?Theme.Honey:Theme.Background;}
        if(n==3)RefreshCount();
    }
    void ShowPage(bool settings){
        taskPage.Visible=!settings;settingsPage.Visible=settings;
        var host=(TableLayoutPanel)topNav.Parent;
        if(!settings&&topNav.Visible==false)host.RowStyles[1].Height=host.RowStyles[0].Height*0.6f;
        if(settings&&topNav.Visible)host.RowStyles[1].Height=0;
        topNav.Visible=!settings;settingsNav.Visible=!settings;
        if(settings)settingsPage.BringToFront();else taskPage.BringToFront();
    }
    void UpdateServiceMode(){ api.Visible=true; testStatus.Text=I18n.T("尚未测试连接。"); }
    void RefreshApiProfiles(){
        config.EnsureProfiles(); apiProfileBox.Items.Clear();
        foreach(var p in config.Profiles) apiProfileBox.Items.Add(String.IsNullOrWhiteSpace(p.Name)?"未命名 API":p.Name);
        apiProfileBox.SelectedIndex=config.ActiveProfile;
    }
    void LoadApiProfile(int index){
        if(index<0||index>=config.Profiles.Count)return;
        config.ActiveProfile=index; var p=config.Profiles[index];
        apiNameBox.Text=p.Name??""; urlBox.Text=p.Url??""; modelBox.Text=p.Model??""; keyBox.Text=Settings.UnprotectKey(p.KeyProtected);
        UpdateServiceMode();
    }
    void NewApiProfile(){
        if(config.Profiles.Count>=20){Warn("最多保存 20 个 API 配置。");return;}
        config.Profiles.Add(new Settings.ApiProfile{Name="新 API "+(config.Profiles.Count+1),Url="https://api.openai.com/v1",Model="gpt-5-nano"});
        config.ActiveProfile=config.Profiles.Count-1; RefreshApiProfiles(); LoadApiProfile(config.ActiveProfile);
    }
    void SaveApiProfile(){
        if(!ValidSettings(true))return;
        int n=apiProfileBox.SelectedIndex; if(n<0||n>=config.Profiles.Count){NewApiProfile();n=config.ActiveProfile;}
        var p=config.Profiles[n]; p.Name=String.IsNullOrWhiteSpace(apiNameBox.Text)?"未命名 API":apiNameBox.Text.Trim();
        p.Url=urlBox.Text.Trim();p.Model=modelBox.Text.Trim();p.KeyProtected=Settings.ProtectKey(keyBox.Text.Trim());
        config.ActiveProfile=n;config.Url=p.Url;config.Model=p.Model;config.Key=keyBox.Text.Trim();config.UseCodex=false;config.Save();RefreshApiProfiles();
        Append(I18n.T("服务设置已保存。"));
    }
    void DeleteApiProfile(){
        int n=apiProfileBox.SelectedIndex;if(n<0||n>=config.Profiles.Count)return;
        if(config.Profiles.Count<=1){Warn("至少保留一个 API 配置。");return;}
        if(!Confirm("确定删除当前 API 配置？"))return;
        config.Profiles.RemoveAt(n);config.ActiveProfile=Math.Max(0,Math.Min(n,config.Profiles.Count-1));config.Save();RefreshApiProfiles();LoadApiProfile(config.ActiveProfile);
    }
    void LoadOptions(){
        loading=true;prefs=config.Options;
        config.EnsureProfiles(); RefreshApiProfiles(); LoadApiProfile(config.ActiveProfile); UpdateServiceMode();
        glossaryBox.Checked=config.Glossary;local.Checked=prefs.Local;
        language.SelectedIndex=prefs.Language;direction.SelectedIndex=toBox.SelectedIndex=prefs.Direction;
        format.SelectedIndex=modeBox.SelectedIndex=prefs.Format;
        folderDefault.Text=outputBox.Text=prefs.Folder;
        autoOpen.Checked=prefs.Open;notify.Checked=prefs.Notify;updates.Checked=prefs.Updates;
        check.Checked=prefs.Check;compact.Checked=prefs.Compact;cleanup.Checked=prefs.Cleanup;
        I18n.Set(prefs.Language);I18n.Apply(this);Invalidate(true);loading=false;
    }
    void Persist(){
        if(loading)return;
        prefs.CustomTarget="";prefs.Language=language.SelectedIndex;prefs.Direction=direction.SelectedIndex;prefs.Format=format.SelectedIndex;
        prefs.Folder=folderDefault.Text;prefs.Open=autoOpen.Checked;prefs.Notify=notify.Checked;
        prefs.Updates=updates.Checked;prefs.Check=check.Checked;prefs.Compact=compact.Checked;
        prefs.Local=local.Checked;prefs.Cleanup=cleanup.Checked;config.Glossary=glossaryBox.Checked;
        Try(config.Save);
    }
}
class SwitchButton:CheckBox {
    public SwitchButton(){Size=new Size(48,26);Cursor=Cursors.Hand;Margin=Padding.Empty;}
    protected override void OnPaint(PaintEventArgs e){
        e.Graphics.Clear(Parent.BackColor);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        Theme.Rounded(e.Graphics,new Rectangle(1,1,Width-3,Height-3),(Height-3)/2,Checked?Theme.Honey:Color.Gainsboro,Focused?Theme.Ink:Theme.Border);
        using(var b=new SolidBrush(Checked?Theme.Ink:Color.White))e.Graphics.FillEllipse(b,Checked?Width-Height+4:4,4,Height-8,Height-8);
    }
}
}
