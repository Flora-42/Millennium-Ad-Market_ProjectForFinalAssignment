using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace AdMarket {
internal partial class MainForm {
    internal int LayerCount{get{return layers.Count;}}
    Control MainContent(){return body.Parent;}
    void Pop(){
        if(layers.Count==0)return;
        Panel p=layers.Pop();Controls.Remove(p);p.Dispose();
        (layers.Count==0?MainContent():layers.Peek()).Enabled=true;
        escape.BringToFront();
    }
    Panel Card(string title,int width,int height){
        (layers.Count==0?MainContent():layers.Peek()).Enabled=false;
        var layer=new Panel{Dock=DockStyle.Fill,BackColor=Color.FromArgb(23,86,95)};
        var frame=new Panel{BorderStyle=BorderStyle.Fixed3D,BackColor=Color.Silver};
        var canvas=new Panel{Dock=DockStyle.Fill,AutoScroll=true,BackColor=Color.FromArgb(235,233,219)};
        var head=new Label{Dock=DockStyle.Top,Height=30,Padding=new Padding(7,4,0,0),Text="▣  "+title+"     /     F12 退出",BackColor=UI.Navy,ForeColor=Color.White,Font=UI.Font(10,true)};
        frame.Controls.Add(canvas);frame.Controls.Add(head);layer.Controls.Add(frame);
        Action layout=()=>{frame.Size=new Size(Math.Max(150,Math.Min(width,layer.Width-12)),Math.Max(100,Math.Min(height,layer.Height-12)));frame.Location=new Point((layer.Width-frame.Width)/2,(layer.Height-frame.Height)/2);};
        layer.Resize+=(s,e)=>layout();Controls.Add(layer);layer.BringToFront();layers.Push(layer);layout();escape.BringToFront();return canvas;
    }
    static T Place<T>(Control parent,T c,int x,int y,int w,int h) where T:Control{c.AutoSize=false;c.SetBounds(x,y,w,h);parent.Controls.Add(c);return c;}
    static Label Caption(Control p,string t,int x,int y,int w,int h){return Place(p,new Label{Text=t,TextAlign=ContentAlignment.MiddleLeft},x,y,w,h);}
    static Button ActionAt(Control p,string t,Action f,int x,int y,int w,Color color){return Place(p,UI.Btn(t,f,color),x,y,w,31);}
    void MessageCard(string title,string text){
        var c=Card(title,600,310);var box=Place(c,new TextBox{Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=c.BackColor,ScrollBars=ScrollBars.Vertical,Text=text},18,23,550,166);
        box.Select(0,0);ActionAt(c,"返回",Pop,445,195,122,Color.White);
    }
    void Confirm(string title,string text,string label,Action yes){
        var c=Card(title,490,230);Caption(c,text,18,12,445,83);
        ActionAt(c,"取消",Pop,192,115,85,Color.White);
        ActionAt(c,label,()=>{Pop();Guard(yes);},282,115,180,UI.Yellow);
    }
}
}
