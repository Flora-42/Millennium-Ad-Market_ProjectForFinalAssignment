using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

namespace AdMarket {
internal static class Samples {
    // Original fictional advertisements. Drawn locally, with no network or font downloads.
    const string Copy=@"深夜唱片行|黑胶试听会|音乐
宝山电脑城|机箱大换新|数码
海岸汽水厂|冰镇橘子水|饮食
银河游戏室|街机挑战赛|游戏
旧书交换社|一元淘旧书|文化
长风照相馆|冲洗胶卷|生活
星际通讯社|呼机留言台|数码
南门面包房|菠萝包出炉|饮食
海鸥旅行社|周末去看海|旅行
飞鱼球鞋仓|球鞋清仓|运动
午夜电台|点播你的歌|音乐
大象修理铺|上门修电脑|数码
南方影碟屋|周五放映厅|文化
汽水研究所|青柠苏打|饮食
好运街机厅|投币续关|游戏
校园布告栏|社团招新|生活
老码头照相|海风照相簿|旅行
磁带小卖部|空白磁带|音乐
闪电装机店|内存升级|数码
橙子邮购|鲜橙直送|饮食
蓝鲸潜水社|体验潜水|运动
白夜书摊|推理小说周|文化
月球网吧|包夜专区|游戏
青春旅舍|海景空房|旅行
宝山乐器行|吉他试弹|音乐
东区打字社|彩色打印|生活
南门甜品屋|焦糖布丁|饮食
电波维修站|收音机检修|数码
风帆体育|轮滑集合|运动
老街画廊|版画小展|文化
琥珀茶馆|桂花乌龙|饮食
海星客栈|双人特惠|旅行
滚石排练房|夜间排练|音乐
银盐影像社|胶片交换|生活
河马玩具仓|发条机器人|游戏
存档电脑铺|软盘特卖|数码
春分咖啡室|手冲拼配|饮食
电光滑板社|周末街滑|运动
彩虹邮局|交换明信片|文化
飞船俱乐部|太空竞速|游戏
落日巴士|海岸环线|旅行
浪花冰室|红豆刨冰|饮食
百灵鸟乐团|车库现场|音乐
松果杂货铺|旅行手账|生活
五号放映室|露天电影|文化
蓝色机房|键盘清洁|数码
珊瑚夜市|夏日凉粉|饮食
飞行棋社|周日开桌|游戏";
    static readonly string[] Icons={
        "00011111000/00122222100/01223332210/12231413221/12314441321/12314141321/12314441321/12231413221/01223332210/00122222100/00011111000",
        "111111111111/122222222221/123333333321/123443333321/123333344321/123333333321/122222222221/111111111111/000011110000/001111111100",
        "00001111000/00012442100/00012222100/00122222210/00133333310/00134444310/00133333310/00122222210/00122222210/00011111100",
        "00111111100/01122222110/12232224221/12333242221/12232222421/12221112221/12210001221/01100000110",
        "01111111110/01222222221/01244444221/01222222221/01234443221/01222222221/01222222221/01111111110/01333333331/00111111110",
        "000011110000/011122221110/122222222221/123311112221/122134431221/122134431221/122211112221/011111111110",
        "00011000000/00012000000/00111111100/00122222100/00133332100/00134432100/00122222100/00132323100/00123232100/00111111100",
        "00011111000/00122222100/01233323210/12233322221/12223223321/12222233321/01222222210/00111111100"};
    static readonly string[] Palettes={"001347 FFE032 FF503F FFFFF0","FEDE14 111111 0F43D4 FFFFFF","BA1248 FFF0A5 FF6C2A FFFFFF","352370 81FFD0 FF6AA1 FFFFFF","006057 FFEFAB F95D46 FFFFFF","F6CBC8 47173C D73864 FFFFFF","0445A7 FFFFFF 12BEC4 FFF76B","FF7526 171335 FFD738 FFFFFF"};
    static Color C(string s){return ColorTranslator.FromHtml("#"+s);}
    static void Text(Graphics g,string s,string family,float px,Color c,Rectangle r,FontStyle style){
        using(var font=new Font(family,Math.Max(8,px),style,GraphicsUnit.Pixel))
        using(var brush=new SolidBrush(c))
        using(var fmt=new StringFormat(StringFormat.GenericTypographic)){fmt.LineAlignment=StringAlignment.Center;fmt.FormatFlags=StringFormatFlags.NoWrap;g.DrawString(s,font,brush,r,fmt);}
    }
    internal static Bitmap Art(Size sz,int index,string title,string owner,int phase){
        var img=new Bitmap(sz.Width,sz.Height);int w=sz.Width,h=sz.Height;
        var p=Palettes[index%8].Split(' ');Color bg=C(p[0]),fg=C(p[1]),accent=C(p[2]),light=C(p[3]);
        using(var g=Graphics.FromImage(img)){
            g.Clear(bg);g.TextRenderingHint=TextRenderingHint.SingleBitPerPixelGridFit;
            using(var pattern=new Pen(Color.FromArgb(72,accent))){
                if(index%3==0)for(int x=-h;x<w;x+=10)g.DrawLine(pattern,x,0,x+h,h);
                if(index%3==1)for(int y=0;y<h;y+=5)g.DrawLine(pattern,0,y,w,y);
                if(index%3==2)for(int x=2;x<w;x+=9)for(int y=2;y<h;y+=9)g.DrawRectangle(pattern,x,y,1,1);
            }
            int unit=w==120?3:(h<=60?4:7),left=w==120?(w-11*unit)/2:8;
            int top=w==120?3:(h-10*unit)/2;
            int icon=Array.IndexOf(new[]{"音乐","数码","饮食","游戏","文化","生活","旅行","运动"},Copy.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)[index].Split('|')[2]);
            string[] rows=Icons[Math.Max(0,icon)].Split('/');
            if(index%2==1 && w>120)left=w-12*unit-7;
            for(int y=0;y<rows.Length;y++)for(int x=0;x<rows[y].Length;x++){
                int n=rows[y][x]-'0';if(n==0)continue;
                using(var b=new SolidBrush(n==1?Color.FromArgb(25,20,48):n==2?accent:n==3?fg:light))
                    g.FillRectangle(b,left+x*unit,top+y*unit+(phase%2),unit,unit);
            }
            int tx=w==120?4:(index%2==1?8:13+unit*12);
            int avail=w==120?w-8:w-12*unit-24;
            if(w==120){
                Text(g,title,"SimHei",Math.Min(21,avail/title.Length),fg,new Rectangle(tx,38,avail,29),FontStyle.Bold);
                Text(g,owner,"SimSun",13,light,new Rectangle(tx,68,avail,18),FontStyle.Bold);
            }else{
                Text(g,(index%2==0?"★ ":"◆ ")+owner+"  /  NO."+(index+1).ToString("00"),"SimSun",h>60?16:11,fg,new Rectangle(tx,2,avail,h>60?25:16),FontStyle.Bold);
                int fs=Math.Min(h>60?36:32,avail/(title.Length+1));
                Text(g,title,index%3==0?"SimSun":"SimHei",fs,fg,new Rectangle(tx,h>60?26:15,avail,h>60?56:42),FontStyle.Bold);
                if(h>60){
                    using(var b=new SolidBrush(accent))g.FillRectangle(b,tx,h-26,avail-3,20);
                    Text(g,"ENTER >>  进入专区","SimSun",13,light,new Rectangle(tx+3,h-26,avail-8,20),FontStyle.Bold);
                }
                if(w>=468 && index%2==0)Text(g,phase==0?" >>>":"  >>","Impact",28,accent,new Rectangle(w-78,12,74,40),FontStyle.Bold);
            }
            using(var edge=new Pen(fg))g.DrawRectangle(edge,1,1,w-3,h-3);
        }return img;
    }
    internal static void Generate(string dir){
        Directory.CreateDirectory(dir);string file=Path.Combine(dir,"千禧广告集市.adb");
        using(var db=new Database(file,false)){
            int[] mix={0,3,1,2,0,1,3,1,2,0,3,1,0};
            int i=0;
            foreach(string line in Copy.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
                string[] s=line.Split('|');Size z=Formats.Sizes[mix[i%mix.Length]];
                var ad=new Ad{Id=i+1,Width=z.Width,Height=z.Height,Active=i==47?0:1,Owner=s[0],Title=s[1],Category=s[2]};
                using(var stream=new MemoryStream()){
                    if(i%11==0){
                        for(int k=0;k<2;k++)using(var a=Art(z,i,s[1],s[0],k))using(var t=new MemoryStream()){
                            a.Save(t,ImageFormat.Gif);Gif.Append(stream,t.ToArray(),k==0,k==0?45:28,0);
                        }stream.WriteByte(59);
                    }else using(var a=Art(z,i,s[1],s[0],0))a.Save(stream,ImageFormat.Png);
                    byte[] bytes=stream.ToArray();db.Change(0,ad,bytes,false);
                    if(i==0||i==1)File.WriteAllBytes(Path.Combine(dir,i==0?"横幅动画.gif":"电脑城素材.png"),bytes);
                }i++;
            }db.Save(file);
        }
    }
}
}
