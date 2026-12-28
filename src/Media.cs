﻿using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;

namespace AdMarket {
// GDI+ composites GIF subframes. Preserve per-frame delays and the loop extension.
internal sealed class Media:IDisposable {
    MemoryStream stream; internal Image Picture;
    internal int Count,Loop=-1; internal int[] Delays;
    int current=-1; long period, start=-1;
    internal bool IsGif;
    internal Media(byte[] bytes){
        if(bytes==null||bytes.Length<8)throw new InvalidDataException("素材为空或文件不完整，请重新选择。");
        if(bytes.Length>16*1024*1024)throw new InvalidDataException("素材文件须在 16 MB 以内。");
        stream=new MemoryStream(bytes,false);
        try {
            Picture=Image.FromStream(stream,true,true);
            IsGif=Picture.RawFormat.Guid==ImageFormat.Gif.Guid;
            if(!IsGif && Picture.RawFormat.Guid!=ImageFormat.Png.Guid && Picture.RawFormat.Guid!=ImageFormat.Jpeg.Guid && Picture.RawFormat.Guid!=ImageFormat.Bmp.Guid)
                throw new InvalidDataException("支持 PNG、JPG、BMP 或 GIF 图片。");
            Count=IsGif?Picture.GetFrameCount(FrameDimension.Time):1;
            if(Count>240 || (long)Picture.Width*Picture.Height>24000000 || (long)Picture.Width*Picture.Height*Count>180000000)
                throw new InvalidDataException("素材过大，请缩小尺寸或减少帧数（最多 240 帧）。");
            Delays=Enumerable.Repeat(10,Count).ToArray();
            if(Count>1 && Picture.PropertyIdList.Contains(0x5100)){
                byte[] d=Picture.GetPropertyItem(0x5100).Value;
                for(int i=0;i<Count && i*4+4<=d.Length;i++)Delays[i]=Math.Max(0,Math.Min(65535,BitConverter.ToInt32(d,4*i)));
            }
            if(IsGif)Loop=Gif.LoopCount(bytes);
            foreach(int d in Delays)period+=Math.Max(2,d)*10L;
        }catch{Dispose();throw;}
    }
    internal void Frame(int n){if(Count>1&&n!=current){Picture.SelectActiveFrame(FrameDimension.Time,n);current=n;}}
    internal bool At(long ms){
        if(Count<=1)return false;
        int was=current;
        ms=ElapsedSinceFirstDisplay(ms);
        if(Loop!=0 && ms>=period*(Loop<0?1:Loop+1)){Frame(Count-1);return was!=current;}
        long t=ms%period;int i=0;
        while(i<Count-1 && t>=Math.Max(2,Delays[i])*10L){t-=Math.Max(2,Delays[i])*10L;i++;}
        Frame(i);return was!=current;
    }
    long ElapsedSinceFirstDisplay(long ms){if(start<0)start=ms;return Math.Max(0,ms-start);}
    internal RectangleF Region(Size target,float zoom,float x,float y){
        float scale=Math.Min((float)Picture.Width/target.Width,(float)Picture.Height/target.Height)/zoom;
        float w=scale*target.Width,h=scale*target.Height;
        return new RectangleF((Picture.Width-w)*x,(Picture.Height-h)*y,w,h);
    }
    internal void Draw(Graphics g,Rectangle box,RectangleF crop){
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.Half;
        using(var wrap=new ImageAttributes()){
            wrap.SetWrapMode(WrapMode.TileFlipXY);
            g.DrawImage(Picture,box,crop.X,crop.Y,crop.Width,crop.Height,GraphicsUnit.Pixel,wrap);
        }
    }
    internal byte[] Crop(Size target,RectangleF crop){
        using(var output=new MemoryStream()){
            using(var frame=new Bitmap(target.Width,target.Height,PixelFormat.Format24bppRgb)){
                for(int i=0;i<Count;i++){
                    Frame(i);using(var g=Graphics.FromImage(frame)){g.Clear(Color.White);Draw(g,new Rectangle(Point.Empty,target),crop);}
                    if(!IsGif){frame.Save(output,ImageFormat.Png);break;}
                    using(var tmp=new MemoryStream()){
                        frame.Save(tmp,ImageFormat.Gif);
                        Gif.Append(output,tmp.ToArray(),i==0,Delays[i],Loop);
                    }
                }
            }
            if(IsGif)output.WriteByte(0x3b);
            return output.ToArray();
        }
    }
    public void Dispose(){if(Picture!=null)Picture.Dispose();if(stream!=null)stream.Dispose();}
}
// Assemble GDI+-encoded static GIF image blocks with local palettes. No external codec.
internal static class Gif {
    static int Palette(byte flags){return (flags&128)==0?0:3*(1<<((flags&7)+1));}
    static int Skip(byte[] b,int p){while(b[p]!=0)p+=b[p]+1;return p+1;}
    internal static int LoopCount(byte[] b){
        int p=13+Palette(b[10]);while(p<b.Length){
            int marker=b[p++];
            if(marker==0x3b)break;
            if(marker==0x2c){p+=9+Palette(b[p+8]);p=Skip(b,p+1);continue;}
            if(marker!=0x21)break;
            int label=b[p++];
            if(label==255 && b[p]==11 && (Encoding.ASCII.GetString(b,p+1,11)=="NETSCAPE2.0" || Encoding.ASCII.GetString(b,p+1,11)=="ANIMEXTS1.0") && b[p+12]==3)
                return b[p+14]|(b[p+15]<<8);
            p=Skip(b,p);
        }return -1;
    }
    internal static void Append(Stream o,byte[] b,bool first,int delay,int loop){
        int global=Palette(b[10]),p=13+global;
        if(first){
            byte[] h=Encoding.ASCII.GetBytes("GIF89a");o.Write(h,0,6);o.Write(b,6,4);
            o.WriteByte(0x70);o.WriteByte(0);o.WriteByte(0);
            if(loop>=0){byte[] ext={33,255,11};o.Write(ext,0,3);byte[] name=Encoding.ASCII.GetBytes("NETSCAPE2.0");o.Write(name,0,11);
                byte[] cnt={3,1,(byte)loop,(byte)(loop>>8),0};o.Write(cnt,0,cnt.Length);}
        }
        while(b[p]==0x21)p=Skip(b,p+2);
        if(b[p]!=0x2c)throw new InvalidDataException("GIF 编码失败。");
        byte flags=b[p+9];int local=Palette(flags);
        byte[] control={33,249,4,4,(byte)delay,(byte)(delay>>8),0,0};o.Write(control,0,8);
        o.Write(b,p,9);o.WriteByte((byte)(128|(flags&64)|((local>0?flags:b[10])&7)));
        o.Write(b,local>0?p+10:13,local>0?local:global);
        int data=p+10+local;o.Write(b,data,Skip(b,data+1)-data);
    }
}
}
