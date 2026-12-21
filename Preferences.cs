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
    public bool Open, Notify=true, Updates=true, Check=true, Compact=true, Local=true, Cleanup=true;
}
partial class MainForm {
    Settings config;
    Preferences prefs;
    Panel[] panes=new Panel[6];
    Button[] menu=new Button[6];
    Control topNav, api, codex;
    Label countLabel, updateLabel;
    bool loading=true;
    ComboBox language, direction, format, codexModel;
    Button serviceApi,serviceCodex;
    TextBox folderDefault, customTarget;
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
        var field=SelectField(b);field.Dock=DockStyle.None;field.Size=new Size(250,38);
        Option(t,name,field);return b;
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
        codexBox=new CheckBox();
        serviceApi=ActionButton("兼容 API",delegate{codexBox.Checked=false;});
        serviceCodex=ActionButton("Codex",delegate{codexBox.Checked=true;});
        Actions(t,serviceApi,serviceCodex);
        var a=Stack();api=a;Add(t,a);

        urlBox=Input("");modelBox=Input("");keyBox=Input("");keyBox.UseSystemPasswordChar=true;
        Field(a,"Base URL",urlBox);Field(a,"模型名称",modelBox);Field(a,"API 密钥",keyBox);
        var reveal=new CheckBox{AutoSize=true,Text="显示密钥"};
        reveal.CheckedChanged+=delegate{keyBox.UseSystemPasswordChar=!reveal.Checked;};Add(a,reveal);
        Note(a,"密钥在本机加密保存。翻译和连接测试可能产生费用。");
        var c=Stack();codex=c;Add(t,c);Add(c,LabelOf("Codex CLI",13,true,Theme.Ink));
        codexModel=Choice(c,"订阅模型","gpt-6-luna","自动选择");Gap(c,12);
        Note(c,"使用本机登录的账号和订阅额度。测试连接以确认服务可用。");
        codexBox.CheckedChanged+=delegate{reveal.Checked=false;UpdateServiceMode();};
        save=ActionButton("保存设置",SaveSettings,true);
        test=ActionButton("测试连接",delegate{if(active!=null)CancelWork();else StartWork(true);});
        Actions(t,save,test);
        testStatus=LabelOf("尚未测试连接。",10,false,Theme.Muted);Add(t,testStatus);
        Note(t,"待译文本和命中术语会发送给所选服务。");
        t=(TableLayoutPanel)panes[2].Controls[0];
        direction=Choice(t,"默认目标语言",Targets);
        direction.DropDownWidth=310;
        customTarget=Input("");customTarget.MaxLength=5;
        Field(t,"自定义语言代码",new HoneyField(null,customTarget));
        customTarget.TextChanged+=delegate{if(!loading)Persist();};
        Note(t,"例如 is（冰岛语）、ga（爱尔兰语）或 es-MX（墨西哥西班牙语）。");
        Note(t,"暂不支持阿拉伯语、希伯来语、波斯语、乌尔都语、印地语、孟加拉语、泰米尔语和泰语等复杂排版。");
        format=Choice(t,"默认输出模式","双语和纯译文","仅纯译文","仅双语");
        direction.SelectedIndexChanged+=delegate{if(!loading){toBox.SelectedIndex=direction.SelectedIndex;Persist();}};
        format.SelectedIndexChanged+=delegate{if(!loading){modeBox.SelectedIndex=format.SelectedIndex;Persist();}};
        check=Toggle(t,"检查英译中漏译");compact=Toggle(t,"节省 API 用量");
        Gap(t,12);Note(t,"自动识别原文。中英词库仅在识别到英语与简体中文互译时启用。");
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
    void UpdateServiceMode(){serviceApi.BackColor=codexBox.Checked?Theme.White:Theme.Honey;
        serviceCodex.BackColor=codexBox.Checked?Theme.Honey:Theme.White;
        api.Visible=!codexBox.Checked;codex.Visible=codexBox.Checked;testStatus.Text=I18n.T("尚未测试连接。");}
    void LoadOptions(){
        loading=true;prefs=config.Options;
        urlBox.Text=config.Url;modelBox.Text=config.Model;keyBox.Text=config.Key;
        codexModel.SelectedIndex=prefs.CodexModel;codexBox.Checked=config.UseCodex;UpdateServiceMode();
        glossaryBox.Checked=config.Glossary;local.Checked=prefs.Local;
        customTarget.Text=prefs.CustomTarget;language.SelectedIndex=prefs.Language;direction.SelectedIndex=toBox.SelectedIndex=prefs.Direction;
        format.SelectedIndex=modeBox.SelectedIndex=prefs.Format;
        folderDefault.Text=outputBox.Text=prefs.Folder;
        autoOpen.Checked=prefs.Open;notify.Checked=prefs.Notify;updates.Checked=prefs.Updates;
        check.Checked=prefs.Check;compact.Checked=prefs.Compact;cleanup.Checked=prefs.Cleanup;
        I18n.Set(prefs.Language);I18n.Apply(this);Invalidate(true);loading=false;
    }
    void Persist(){
        if(loading)return;
        prefs.CustomTarget=customTarget.Text.Trim();prefs.Language=language.SelectedIndex;prefs.Direction=direction.SelectedIndex;prefs.Format=format.SelectedIndex;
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
