using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AdMarket {
internal static class UI {
    internal static Color Navy=Color.FromArgb(12,36,117), Cream=Color.FromArgb(255,249,214), Yellow=Color.FromArgb(255,217,36),Pink=Color.FromArgb(166,0,68);
    internal static Font Font(float size,bool bold){return new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Point);}
    internal static Button Btn(string label,Action action,Color color){
        var b=new Button{Text=label,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(5,1,5,1),Margin=new Padding(2),BackColor=color,ForeColor=Navy,UseVisualStyleBackColor=false,Cursor=Cursors.Hand};
        b.Click+=(s,e)=>action();return b;
    }
    internal static Label Label(string text){return new Label{Text=text,AutoSize=true,TextAlign=ContentAlignment.MiddleLeft,Margin=new Padding(5,7,3,2)};}
    internal static FlowLayoutPanel Bar(int height,Color color){
        return new FlowLayoutPanel{Dock=DockStyle.Top,Height=height,BackColor=color,Padding=new Padding(4,1,2,1),WrapContents=false,AutoScroll=true};
    }
    internal static void AddLine(FlowLayoutPanel bar,string t){bar.Controls.Add(Label(t));}
}
internal sealed class Masthead:Control {
    internal Masthead(){Height=77;Dock=DockStyle.Top;DoubleBuffered=true;}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;int w=Width,h=Height;g.Clear(UI.Cream);
        using(var pen=new Pen(Color.FromArgb(239,231,179)))for(int x=0;x<w;x+=6)g.DrawLine(pen,x,0,x-h,h);
        var blue=UI.Navy;
        using(var b=new SolidBrush(blue))g.FillRectangle(b,10,8,62,58);
        using(var p=new Pen(Color.Aqua,2)){
            g.DrawEllipse(p,16,13,49,46);g.DrawEllipse(p,28,13,24,46);g.DrawEllipse(p,16,25,49,20);g.DrawLine(p,16,36,65,36);
        }
        using(var f=UI.Font(25,true))TextRenderer.DrawText(g,"千禧广告大集市",f,new Point(76,1),blue);
        using(var f=new Font("Courier New",10,FontStyle.Bold))TextRenderer.DrawText(g,"BANNER EXCHANGE  //  EST. 2003",f,new Point(83,49),UI.Pink);
        if(w>680){
            int x=w-249;
            g.FillRectangle(Brushes.Navy,x,10,234,50);g.FillRectangle(Brushes.Gold,x+3,13,228,44);
            using(var f=UI.Font(14,true))TextRenderer.DrawText(g,"★ 广告位火热招租 ★",f,new Rectangle(x+3,13,228,28),Color.Maroon,TextFormatFlags.HorizontalCenter);
            using(var small=new Font("Courier New",9,FontStyle.Bold))TextRenderer.DrawText(g,"468×60  /  234×60  /  GIF",small,new Rectangle(x+3,39,228,15),blue,TextFormatFlags.HorizontalCenter);
        }
        g.FillRectangle(Brushes.Navy,0,h-4,w,4);
    }
}
internal partial class MainForm:Form {
    internal Database Db;FileStream lease;internal Wall wall=new Wall();Panel body=new Panel();
    DataGridView grid;TextBox query;ComboBox status,sortKey;CheckBox desc;
    Label footer,section,statsText;FlowLayoutPanel guide;Button escape;string category="";
    bool manage;Random rng=new Random();PointF pos=new PointF(500,170);
    float vx=295,vy=140;long lastTurn,lastTick;Stopwatch clock=Stopwatch.StartNew();
    internal Timer pulse=new Timer{Interval=25};Stack<Panel> layers=new Stack<Panel>();
    internal string LastStatus="";internal bool ExitRequested;
    internal MainForm(Database db,bool test,FileStream locked=null){
        Db=db;if(!test)lease=locked??LockFile(db.PathName);
        Text="千禧广告大集市 2003";Font=UI.Font(9,false);AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.None;MinimizeBox=false;MaximizeBox=false;ControlBox=false;KeyPreview=true;
        StartPosition=FormStartPosition.Manual;Bounds=test?new Rectangle(-16000,-16000,1200,760):Screen.FromPoint(Cursor.Position).Bounds;
        var root=new Panel{Dock=DockStyle.Fill,BackColor=UI.Cream};Controls.Add(root);
        footer=new Label{Dock=DockStyle.Bottom,Height=26,BackColor=UI.Navy,ForeColor=Color.White,Padding=new Padding(7,3,0,0),AutoEllipsis=true};
        var nav=UI.Bar(41,Color.Silver);
        nav.Controls.Add(UI.Btn("◀ 广告大厅",()=>Home(""),Color.White));
        nav.Controls.Add(UI.Btn("▤ 广告库管理",Manager,Color.White));
        nav.Controls.Add(UI.Btn("＋ 发布广告",()=>Edit(null),UI.Yellow));
        nav.Controls.Add(UI.Btn("统计",Stats,Color.White));
        nav.Controls.Add(UI.Btn("打开库",()=>Pick(PickKind.OpenDb,SwitchDb),Color.White));
        nav.Controls.Add(UI.Btn("新建库",()=>Pick(PickKind.NewDb,p=>CreateOrCopy(p,false)),Color.White));
        nav.Controls.Add(UI.Btn("保存",()=>Guard(()=>{Db.Save(Db.PathName);Notice("保存成功 · "+Db.PathName);}),Color.White));
        nav.Controls.Add(UI.Btn("另存为",()=>Pick(PickKind.NewDb,p=>CreateOrCopy(p,true)),Color.White));
        var line=new Label{Text="  WWW.2003  ／  本地广告交换站",Dock=DockStyle.Top,Height=21,BackColor=UI.Navy,ForeColor=Color.White,TextAlign=ContentAlignment.MiddleLeft};
        body.Dock=DockStyle.Fill;root.Controls.Add(body);root.Controls.Add(nav);root.Controls.Add(new Masthead());root.Controls.Add(line);root.Controls.Add(footer);
        escape=new Button{Text="× 关闭",Size=new Size(80,31),BackColor=Color.FromArgb(220,0,48),ForeColor=Color.White,Font=UI.Font(10,true),Cursor=Cursors.Hand,TabStop=false,UseVisualStyleBackColor=false};
        escape.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left)LeaveApp();};escape.Click+=(s,e)=>LeaveApp();Controls.Add(escape);escape.BringToFront();
        wall.Inspect=Details;MakeManager();Home("");
        Notice("已加载 "+Path.GetFileName(Db.PathName)+" ｜ 可选择「打开库」加载自己的初始数据");
        pulse.Tick+=(s,e)=>Tick();pulse.Start();
    }
    internal void LeaveApp(){if(ExitRequested)return;ExitRequested=true;Close();}
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(key==Keys.F12){LeaveApp();return true;}if(key==(Keys.Alt|Keys.F4))return true;
        if(key==Keys.Escape&&layers.Count>0){Pop();return true;}
        if(key==(Keys.Control|Keys.F)&&layers.Count==0){Manager();query.Focus();return true;}
        if(key==(Keys.Control|Keys.N)&&layers.Count==0){Edit(null);return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x319){
            long command=(m.LParam.ToInt64()>>16)&0xfff;
            if(command==1||command==2){m.Result=(IntPtr)1;return;}
        }
        if(m.Msg==0x112){long command=m.WParam.ToInt64()&0xfff0;
            if(command==0xf020||command==0xf060)return;
        }base.WndProc(ref m);
    }
    void Tick(){
        long now=clock.ElapsedMilliseconds;float dt=Math.Min(0.085f,(now-lastTick)/1000f);lastTick=now;
        if(now-lastTurn>1450+rng.Next(500)){
            double angle=rng.NextDouble()*Math.PI*2;float speed=rng.Next(270,440);
            vx=(float)Math.Cos(angle)*speed;vy=(float)Math.Sin(angle)*speed;lastTurn=now;
        }
        pos.X+=vx*dt;pos.Y+=vy*dt;int x=Math.Max(0,ClientSize.Width-escape.Width),y=Math.Max(0,ClientSize.Height-escape.Height);
        if(pos.X<=0||pos.X>=x)vx=-vx;if(pos.Y<=0||pos.Y>=y)vy=-vy;
        pos.X=Math.Max(0,Math.Min(x,pos.X));pos.Y=Math.Max(0,Math.Min(y,pos.Y));
        escape.Location=Point.Round(pos);wall.Tick();if(cropView!=null&&!cropView.IsDisposed)cropView.Tick(now);
        if(detailPreview!=null&&!detailPreview.IsDisposed)detailPreview.Tick(now);
    }
    internal void Notice(string text){LastStatus=text;footer.Text=" F12 退出  ｜  "+text;}
    internal void Guard(Action fn){try{fn();}catch(Exception ex){Notice("失败 · "+ex.Message);MessageCard("操作失败",ex.Message);}}
    internal static FileStream LockFile(string path){return new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None,8,FileOptions.DeleteOnClose);}
    void SwitchDb(string p){
        if(string.Equals(Path.GetFullPath(p),Path.GetFullPath(Db.PathName),StringComparison.OrdinalIgnoreCase)){Notice("当前已打开此广告库");return;}
        Database next=null;FileStream nextLease=null;
        try{nextLease=LockFile(p);next=new Database(p,true);ValidateMedia(next);Install(next,nextLease);next=null;nextLease=null;}
        finally{if(next!=null)next.Dispose();if(nextLease!=null)nextLease.Dispose();}
    }
    static void ValidateMedia(Database db){
        foreach(int id in db.Query("",-1)){byte[] b;var a=db.Get(id,true,out b);using(var m=new Media(b))
            if(m.Picture.Width!=a.Width||m.Picture.Height!=a.Height)throw new InvalidDataException("广告尺寸和素材不一致，编号 "+id);}
    }
    void CreateOrCopy(string p,bool copy){
        if(File.Exists(p))throw new IOException("目标文件已存在，请使用新名称。");
        using(var empty=new Database(null,false)){(copy?Db:empty).Save(p);}SwitchDb(p);
    }
    void Install(Database next,FileStream nextLease){
        var old=Db;var oldLease=lease;Db=next;lease=nextLease;
        Home("");old.Dispose();if(oldLease!=null)oldLease.Dispose();Notice("已加载 · "+Db.PathName);
    }
    Panel home,management;
    void Home(string cat){
        manage=false;category=cat;
        if(home==null){
            home=new Panel{Dock=DockStyle.Fill};section=new Label{Dock=DockStyle.Top,Height=28,Padding=new Padding(7,3,0,0),Font=UI.Font(10,true),BackColor=UI.Pink,ForeColor=Color.White};
            guide=UI.Bar(36,UI.Cream);wall.Dock=DockStyle.Fill;
            home.Controls.Add(wall);home.Controls.Add(guide);home.Controls.Add(section);body.Controls.Add(home);
        }
        int[] ids=Db.Query("",1);var all=ids.Select(Db.Meta).ToList();var cats=all.Select(a=>a.Category).Distinct().ToArray();
        if(!cats.Contains(category))category="";
        foreach(Control c in guide.Controls.Cast<Control>().ToArray())c.Dispose();
        UI.AddLine(guide,"分类索引");
        foreach(string s in new[]{""}.Concat(cats)){string chosen=s;guide.Controls.Add(UI.Btn(s==""?"全部广告":s,()=>Home(chosen),s==category?UI.Yellow:Color.White));}
        int[] shown=all.Where(a=>category==""||a.Category==category).Select(a=>a.Id).ToArray();
        section.Text="◆  广告大厅  /  "+(category==""?"全部频道":category)+"     [ "+shown.Length.ToString("00")+" 条正在投放 ]";
        wall.LoadAds(Db,shown);management.Visible=false;home.Visible=true;home.BringToFront();
    }
    protected override void Dispose(bool disposing){if(disposing){pulse.Stop();pulse.Dispose();if(lease!=null)lease.Dispose();if(Db!=null)Db.Dispose();}base.Dispose(disposing);}
}
}
