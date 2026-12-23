using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
namespace AdMarket {
internal static class Checks {
    static List<string> rows=new List<string>();
    static void Check(bool ok,string what){if(!ok)throw new Exception("FAILED: "+what);rows.Add("PASS  "+what);}
    static IEnumerable<Control> All(Control p){foreach(Control c in p.Controls){yield return c;foreach(Control d in All(c))yield return d;}}
    static void Press(Form form,string name){var b=All(form).OfType<Button>().First(x=>x.Visible&&x.Text==name);b.PerformClick();Application.DoEvents();}
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
    static bool Key(MainForm form,Keys key){
        var method=typeof(MainForm).GetMethod("ProcessCmdKey",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        return (bool)method.Invoke(form,new object[]{new Message(),key});
    }
    static void Snapshot(MainForm f,string path){
        using(var image=new Bitmap(f.Width,f.Height)){
            f.DrawToBitmap(image,f.ClientRectangle);
            // DrawToBitmap composites sibling windows in a different order from the desktop.
            // Repaint the front dialog, then the floating exit control, at their actual bounds.
            var front=f.Controls.Cast<Control>().OfType<Panel>().First();
            front.DrawToBitmap(image,front.Bounds);
            var button=f.Controls.Cast<Control>().OfType<Button>().Single();button.DrawToBitmap(image,button.Bounds);
            image.Save(path,ImageFormat.Png);
        }
    }
    internal static void Run(string root,string dir){
        Directory.CreateDirectory(dir);
        string sample=Path.Combine(root,"samples","千禧广告集市.adb"),file=Path.Combine(dir,"测试.adb");
        File.Copy(sample,file,true);string record=Path.Combine(dir,"checks.txt");
        using(var db=new Database(file,true)){
            int[] original=db.Query("",-1);Check(original.Length==48 && db.Stats()[1]==47,"载入 48 条样例，其中 47 条在投");
            Check(db.Query("不存在的广告",-1).Length==0 && db.Query("汽水",-1).Length>0,"模糊查询、未命中查询");
            byte[] b;var a=db.Get(1,true,out b);Check(db.Query("1",1).Contains(1)&&db.Query("0001",1).Contains(1),"编号与状态查询，支持表格中的补零编号");
            using(var media=new Media(b)){
                var z=Formats.Sizes[2];byte[] crop=media.Crop(z,media.Region(z,1.45f,.9f,.1f));
                using(var m=new Media(crop)){Check(m.Count==2 && m.Picture.Size==z && m.Delays.SequenceEqual(media.Delays)&&m.Loop==media.Loop,"GIF 裁剪后尺寸、帧数、延时、循环属性保留");}
                File.WriteAllBytes(Path.Combine(dir,"cropped.gif"),crop);
            }
            var n=a;n.Id=100;n.Title="测试 广告";db.Change(0,n,b,true);Check(db.Query("测试",-1).SequenceEqual(new[]{100}),"增加并按标题查询");
            bool duplicate=false;try{db.Change(0,n,b,true);}catch(IOException){duplicate=true;}Check(duplicate,"拦截重复编号");
            n.Active=0;n.Title="已改名";db.Change(1,n,b,true);Check(db.Query("已改名",0).Length==1,"修改并下架");
            string prev=db.PathName;db.PathName=Path.Combine(dir,"missing","failure.adb");
            bool failed=false;try{db.Change(2,n,null,true);}catch(IOException){failed=true;}db.PathName=prev;
            Check(failed&&db.Meta(100).Title=="已改名","保存失败时回滚链表");
            db.Change(2,n,null,true);Check(db.Stats()[0]==48,"删除并自动保存");
            foreach(int width in new[]{230,640,980,1200,1920}){
                var t=Packing.Arrange(original.Select(db.Meta),width);
                Check(t.All(x=>x.Box.Left>=0&&x.Box.Right<=width)&&!t.Where((x,i)=>t.Skip(i+1).Any(y=>x.Box.IntersectsWith(y.Box))).Any(),"无重叠、无横向越界排版 "+width+"px");
            }
        }
        using(var db=new Database(file,true))Check(db.Stats()[0]==48 && !db.Query("",-1).Contains(100),"重新打开后保存内容一致");
        byte[] corrupt=File.ReadAllBytes(file);corrupt[corrupt.Length-1]^=1;string corruptFile=Path.Combine(dir,"corrupt.adb");File.WriteAllBytes(corruptFile,corrupt);
        Check(Native.store_load(corruptFile)==IntPtr.Zero,"拒绝损坏文件");
        File.WriteAllLines(record,rows,new UTF8Encoding(true));
    }
}
}
