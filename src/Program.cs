using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace AdMarket {
internal static class Program {
    [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
    [STAThread] static int Main(string[] args){
        SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        string root=AppDomain.CurrentDomain.BaseDirectory;
        try{
            if(args.Length>0 && args[0]=="--samples"){Samples.Generate(Path.Combine(root,"samples"));return 0;}
            if(args.Length>1 && args[0]=="--test"){Checks.Run(root,Path.Combine(Path.GetFullPath(args[1]),"run-"+Guid.NewGuid().ToString("N")));return 0;}
            string file;
            if(args.Length>0)file=Path.GetFullPath(args[0]);else{
                string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MillenniumAdMarket");
                Directory.CreateDirectory(dir);file=Path.Combine(dir,"我的广告库.adb");
                if(!File.Exists(file))File.Copy(Path.Combine(root,"samples","千禧广告集市.adb"),file);
            }
            using(var locked=MainForm.LockFile(file))
            using(var db=new Database(file,true))using(var app=new MainForm(db,false,locked)){
                var input=new LocalInput(app);Application.AddMessageFilter(input);
                try{Application.Run(app);}finally{Application.RemoveMessageFilter(input);}
            }
            return 0;
        }catch(Exception e){
            if(args.Length>1 && args[0]=="--test")File.WriteAllText(Path.Combine(Path.GetFullPath(args[1]),"failure.txt"),e.ToString());
            else MessageBox.Show(e.Message,"启动失败 · 千禧广告大集市",MessageBoxButtons.OK,MessageBoxIcon.Error);
            return 1;
        }
    }
}
}
