using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace AdMarket {
internal enum PickKind{Media,OpenDb,NewDb}
internal partial class MainForm {
    internal void Pick(PickKind kind,Action<string> accept){
        var c=Card(kind==PickKind.Media?"导入图片或 GIF":kind==PickKind.OpenDb?"选择初始广告库":"选择新广告库位置",690,500);
        string dir=kind==PickKind.Media?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"samples"):Path.GetDirectoryName(Db.PathName);
        if(!Directory.Exists(dir))dir=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        Caption(c,"目录",12,5,45,30);var addr=Place(c,new TextBox(),59,9,410,26);
        var list=Place(c,new ListBox{IntegralHeight=false,HorizontalScrollbar=true},12,49,645,254);
        var drives=Place(c,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},534,9,120,26);
        foreach(var d in DriveInfo.GetDrives())drives.Items.Add(d.Name);
        var name=Place(c,new TextBox(),91,320,565,27);Caption(c,kind==PickKind.NewDb?"新文件名":"文件名",12,316,76,30);
        var err=Caption(c,"",12,354,644,32);err.ForeColor=Color.Maroon;
        Action<string> browse=path=>{
            try{string full=Path.GetFullPath(path);var entries=new DirectoryInfo(full);
                var dirs=entries.GetDirectories().OrderBy(f=>f.Name).ToArray();
                var files=entries.GetFiles().Where(f=>kind==PickKind.Media?new[]{".jpg",".jpeg",".png",".bmp",".gif"}.Contains(f.Extension.ToLowerInvariant()):f.Extension.Equals(".adb",StringComparison.OrdinalIgnoreCase)).OrderBy(f=>f.Name).ToArray();
                list.Items.Clear();list.Items.Add("..");foreach(var d in dirs)list.Items.Add("["+d.Name+"]");foreach(var f in files)list.Items.Add(new PickFile(f.Name));dir=full;addr.Text=dir;ResetPickedName(name,err);
            }catch(Exception e){err.Text=e.Message;}
        };
        Action choose=()=>{
            try{
                string input=name.Text.Trim().Trim('"');
                if(input.Length==0){err.Text="请选择文件，或输入完整路径。";return;}
                string p=Path.GetFullPath(Path.Combine(dir,input));
                if(Directory.Exists(p)){browse(p);return;}
                if(kind==PickKind.NewDb){if(!p.EndsWith(".adb",StringComparison.OrdinalIgnoreCase))p+=".adb";if(File.Exists(p)){err.Text="此名称已存在，请换一个新名称。";return;}}
                else if(!File.Exists(p)){err.Text="文件不存在。";return;}
                accept(p);Pop();
            }catch(Exception ex){err.Text="操作失败 · "+ex.Message;Notice(err.Text);}
        };
        Action enter=()=>{
            object selected=list.SelectedItem;if(selected==null)return;
            if(selected is PickFile){name.Text=selected.ToString();if(kind!=PickKind.NewDb)choose();return;}
            string s=selected.ToString();browse(s==".."?Path.Combine(dir,".."):Path.Combine(dir,s.Substring(1,s.Length-2)));
        };
        list.SelectedIndexChanged+=(s,e)=>{if(list.SelectedItem is PickFile)name.Text=list.SelectedItem.ToString();};
        list.DoubleClick+=(s,e)=>enter();list.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){enter();e.SuppressKeyPress=true;}};
        drives.SelectedIndexChanged+=(s,e)=>browse(drives.Text);
        ActionAt(c,"转到",()=>browse(addr.Text),472,6,59,Color.White);
        addr.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){browse(addr.Text);e.SuppressKeyPress=true;}};
        name.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){choose();e.SuppressKeyPress=true;}};
        ActionAt(c,"取消",Pop,421,392,98,Color.White);ActionAt(c,kind==PickKind.NewDb?"创建文件":"打开文件",choose,526,392,130,UI.Yellow);
        browse(dir);
    }
    static void ResetPickedName(TextBox name,Label error){name.Clear();error.Text="";}
    sealed class PickFile{string name;internal PickFile(string n){name=n;}public override string ToString(){return name;}}
}
}
