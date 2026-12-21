using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

internal static class I18n {
    static readonly Dictionary<string,string> table;
    static readonly Dictionary<string,string> reverse=new Dictionary<string,string>();
    static readonly List<KeyValuePair<Regex,string>> patterns=new List<KeyValuePair<Regex,string>>();
    public static bool English=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="zh";
    static I18n(){
        using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("strings.json")))
            table=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(reader.ReadToEnd());
        foreach(var row in table){
            if(row.Key.Contains("{")){
                var pieces=Regex.Split(row.Key,@"\{[^}]+\}");
                patterns.Add(new KeyValuePair<Regex,string>(new Regex("^"+String.Join(@"(\d+)",Array.ConvertAll(pieces,Regex.Escape))+"$"),row.Value));
            }else reverse[row.Value]=row.Key;
        }
        reverse["NaiwaPDF"]="奶蛙PDF文献翻译";
    }
    public static void Set(int i){English=i==2||(i==0&&CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="zh");}
    public static string T(string s){
        string value;
        return English&&s!=null&&table.TryGetValue(s,out value)?value:s;
    }
    internal static string TranslateControlText(string s){ return Swap(s); }
    static string Swap(string s){
        string v;
        if(English)return T(s);
        return s!=null&&reverse.TryGetValue(s,out v)?v:s;
    }
    public static void Apply(Control c){
        if(c is Label||c is ButtonBase||c is Form)c.Text=Swap(c.Text);
        if(c is CheckBox)c.AccessibleName=Swap(c.AccessibleName);
        var box=c as ComboBox;
        if(box!=null){
            int n=box.SelectedIndex;
            box.BeginUpdate();
            for(int i=0;i<box.Items.Count;i++){
                if(box.Name=="language"&&i>0)continue;
                string old=box.Items[i].ToString(),v=Swap(old);
                if(v!=old)box.Items[i]=v;
            }
            if(box.SelectedIndex!=n)box.SelectedIndex=n;
            box.EndUpdate();
        }
        var refresh=c.GetType().GetMethod("RefreshI18n", System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);
        if(refresh!=null)refresh.Invoke(c,null);
        foreach(Control x in c.Controls)Apply(x);
        c.Invalidate();
    }
    public static string Log(string s){
        if(!English)return s;
        foreach(string prefix in new[]{"错误：","翻译完成：","注意：以下页检测到较长英文，请检查正文和表注："})
            if(s.StartsWith(prefix,StringComparison.Ordinal))return T(prefix)+Log(s.Substring(prefix.Length));
        foreach(var row in patterns){
            var m=row.Key.Match(s);if(!m.Success)continue;
            object[] values=new object[m.Groups.Count-1];
            for(int i=0;i<values.Length;i++)values[i]=m.Groups[i+1].Value;
            return String.Format(row.Value,values);
        }
        return T(s);
    }
}
