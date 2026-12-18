using System;
using System.IO;
using System.Web.Script.Serialization;

sealed class Preferences {
    public int FocusMinutes {get;set;}
    public int BreakMinutes {get;set;}
    public string TaskLabel {get;set;}
    public bool Notify {get;set;}
    public string AnimationStyle {get;set;}
    public int X {get;set;}
    public int Y {get;set;}
    public bool HasPosition {get;set;}
    public Preferences(){FocusMinutes=25;BreakMinutes=5;TaskLabel="";AnimationStyle="Off";}
    public static string FilePath {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Useful Quiet","Tend","preferences.json");}}
    public static Preferences Load(string path){
        try {
            if(!File.Exists(path))return new Preferences();
            var p=new JavaScriptSerializer().Deserialize<Preferences>(File.ReadAllText(path));
            if(p==null)return new Preferences();
            if(!TimerEngine.Valid(p.FocusMinutes))p.FocusMinutes=25;
            if(!TimerEngine.Valid(p.BreakMinutes))p.BreakMinutes=5;
            p.TaskLabel=p.TaskLabel??"";
            p.AnimationStyle=FocusArtwork.Normalize(p.AnimationStyle);
            if(p.TaskLabel.Length>240)p.TaskLabel=p.TaskLabel.Substring(0,240);
            return p;
        } catch {return new Preferences();}
    }
    public void Save(string path){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(this));
            if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
}
