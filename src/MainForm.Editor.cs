﻿using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace AdMarket {
internal sealed class Preview:Control {
    internal Media Source;internal Size Output=new Size(468,60);internal float Zoom=1,X=.5f,Y=.5f;
    internal bool CanPan;
    Point anchor;float oldX,oldY;
    internal Preview(){DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.FromArgb(32,34,48);TabStop=false;}
    Rectangle FrameBox(){
        float k=Math.Min((Width-12f)/Output.Width,(Height-12f)/Output.Height);
        int w=Math.Max(1,(int)(Output.Width*k)),h=Math.Max(1,(int)(Output.Height*k));
        return new Rectangle((Width-w)/2,(Height-h)/2,w,h);
    }
    internal RectangleF CropRegion(){return Source.Region(Output,Zoom,X,Y);}
    internal void Replace(Media media){if(Source!=null)Source.Dispose();Source=media;ResetView();}
    internal void ResetView(){Zoom=1;X=Y=.5f;Invalidate();}
    internal void Tick(long ms){if(Visible&&Source!=null&&Source.At(ms))Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);if(Source==null){TextRenderer.DrawText(e.Graphics,"请选择本地图片或 GIF",Font,ClientRectangle,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);return;}
        Rectangle box=FrameBox();e.Graphics.FillRectangle(Brushes.White,box);Source.Draw(e.Graphics,box,CropRegion());e.Graphics.DrawRectangle(Pens.Gold,box);
    }
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(CanPan&&Source!=null&&e.Button==MouseButtons.Left){Capture=true;anchor=e.Location;oldX=X;oldY=Y;}}
    protected override void OnMouseUp(MouseEventArgs e){Capture=false;base.OnMouseUp(e);}
    protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(!CanPan||!Capture||Source==null)return;
        var r=CropRegion();var b=FrameBox();float dx=Source.Picture.Width-r.Width,dy=Source.Picture.Height-r.Height;
        if(dx>.01f)X=Math.Max(0,Math.Min(1,oldX-(e.X-anchor.X)*r.Width/b.Width/dx));
        if(dy>.01f)Y=Math.Max(0,Math.Min(1,oldY-(e.Y-anchor.Y)*r.Height/b.Height/dy));Invalidate();
    }
    protected override void Dispose(bool disposing){if(disposing&&Source!=null){Source.Dispose();Source=null;}base.Dispose(disposing);}
}
internal partial class MainForm {
    Preview cropView,detailPreview;
    internal void Details(int id){
        Guard(()=>{byte[] data;var a=Db.Get(id,true,out data);var m=new Media(data);
            var c=Card("广告详情  #"+id,650,400);
            Caption(c,a.Title+"  ｜  "+a.Owner+"  ｜  "+a.Category,15,4,610,36).Font=UI.Font(13,true);
            var p=Place(c,new Preview{Output=new Size(a.Width,a.Height)},15,49,612,168);p.Replace(m);detailPreview=p;
            Caption(c,"规格 "+Formats.Label(p.Output)+"     "+(m.Count>1?"GIF · "+m.Count+" 帧":"静态素材")+"     "+(a.Active==1?"投放中":"已下架"),15,225,600,28);
            ActionAt(c,"修改本条",()=>{Pop();Edit(id);},360,276,125,UI.Yellow);ActionAt(c,"返回",Pop,492,276,135,Color.White);
        });
    }
    internal void Edit(int? id){
        Guard(()=>{byte[] original=null;Ad a=id.HasValue?Db.Get(id.Value,true,out original):new Ad{Id=Db.NextId(),Active=1,Width=468,Height=60};
            var c=Card(id.HasValue?"修改广告  #"+id:"发布广告 · 素材工作台",680,555);
            Caption(c,"广告标题",16,8,78,28);var title=Place(c,new TextBox{MaxLength=80,Text=a.Title},96,11,267,27);
            Caption(c,"分类",375,8,47,28);var cat=Place(c,new TextBox{MaxLength=40,Text=a.Category??"综合"},423,11,212,27);
            Caption(c,"广告主",16,43,78,28);var owner=Place(c,new TextBox{MaxLength=64,Text=a.Owner},96,46,267,27);
            var active=Place(c,new CheckBox{Text="在大厅投放",Checked=a.Active==1},423,43,160,28);
            Caption(c,"版位尺寸",16,83,78,28);
            var sizes=Place(c,Combo(Formats.Sizes.Select(Formats.Label).ToArray(),150),96,84,150,28);
            int index=Array.IndexOf(Formats.Sizes,new Size(a.Width,a.Height));sizes.SelectedIndex=Math.Max(0,index);
            var p=Place(c,new Preview{CanPan=true,Cursor=Cursors.SizeAll,Output=Formats.Sizes[sizes.SelectedIndex]},16,130,625,178);cropView=p;
            if(original!=null)p.Replace(new Media(original));
            bool changed=false;
            var error=Caption(c,"",16,390,625,25);error.ForeColor=Color.Maroon;
            EventHandler clearError=(sender,args)=>error.Text="";
            title.TextChanged+=clearError;owner.TextChanged+=clearError;cat.TextChanged+=clearError;
            var zoom=Place(c,new TrackBar{Minimum=100,Maximum=400,Value=100,TickFrequency=50},91,322,260,41);
            var zoomVal=Caption(c,"100%",355,323,66,27);Caption(c,"放大",16,322,62,28);
            zoom.ValueChanged+=(s,e)=>{p.Zoom=zoom.Value/100f;p.Invalidate();zoomVal.Text=zoom.Value+"%";};
            sizes.SelectedIndexChanged+=(s,e)=>{p.Output=Formats.Sizes[sizes.SelectedIndex];p.ResetView();zoom.Value=100;};
            ActionAt(c,"选择图片 / GIF…",()=>Pick(PickKind.Media,file=>{
                if(new FileInfo(file).Length>16*1024*1024)throw new InvalidDataException("素材文件须在 16 MB 以内。");
                var m=new Media(File.ReadAllBytes(file));p.Replace(m);zoom.Value=100;changed=true;error.Text="";
                if(title.Text.Trim()=="")title.Text=Path.GetFileNameWithoutExtension(file).Substring(0,Math.Min(80,Path.GetFileNameWithoutExtension(file).Length));
                Notice("素材读取成功 · "+m.Picture.Width+"×"+m.Picture.Height+" · "+m.Count+" 帧");
            }),263,81,178,UI.Yellow);
            ActionAt(c,"裁剪居中",()=>{p.ResetView();zoom.Value=100;},444,320,125,Color.White);
            Caption(c,"预览框就是最终裁剪范围。拖动图片调整位置，滑杆可放大。",16,365,625,26);
            Action commit=()=>{
                a.Title=title.Text.Trim();a.Owner=owner.Text.Trim();a.Category=cat.Text.Trim();a.Active=active.Checked?1:0;
                if(a.Title.Length==0||a.Owner.Length==0||a.Category.Length==0||p.Source==null){error.Text="请填写广告标题、广告主、分类，并选择素材。";return;}
                Size size=p.Output;bool recrop=changed||original==null||size.Width!=a.Width||size.Height!=a.Height||p.Zoom!=1;
                Action save=()=>{byte[] b=recrop?p.Source.Crop(size,p.CropRegion()):original;
                    if(b==null || b.Length==0 || b.Length>16*1024*1024)
                        throw new InvalidDataException("裁剪结果为空或超过 16 MB，请缩小版位或减少动画帧数。");
                    a.Width=size.Width;a.Height=size.Height;Db.Change(id.HasValue?1:0,a,b,true);Pop();UpdatePage();Notice((id.HasValue?"修改成功":"模拟充值成功，广告已添加")+" · #"+a.Id+" "+a.Title);
                };
                if(id.HasValue)Guard(save);else Confirm("广告位模拟充值","「"+a.Title+"」将以 "+Formats.Label(size)+" 发布。点击充值确认添加，本次演示金额为 0 元。","充值并添加（模拟）",save);
            };
            ActionAt(c,"取消",Pop,362,434,84,Color.White);
            ActionAt(c,id.HasValue?"保存修改":"下一步 · 模拟充值",commit,454,434,187,UI.Yellow);
            title.Focus();
        });
    }
}
}
