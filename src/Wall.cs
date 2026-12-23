using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
namespace AdMarket {
internal sealed class Tile {internal Ad Ad;internal Rectangle Box;}
internal static class Packing {
    // Fill the lowest open span with the earliest pending ad that fits.
    // Raise unusably narrow gaps to their nearest neighbour, then try again.
    internal static List<Tile> Arrange(IEnumerable<Ad> ads,int width){
        var pending=new List<Ad>(ads);
        var tiles=new List<Tile>();width=Math.Max(1,width);
        int[] skyline=new int[width];
        while(pending.Count>0){
            int y=skyline.Min(),left=Array.IndexOf(skyline,y),end=left+1;
            while(end<width && skyline[end]==y)end++;
            int space=end-left;
            int index=pending.FindIndex(a=>Math.Min(width,a.Width)+(end==width?0:2)<=space);
            if(index<0){
                int leftHeight=left==0?int.MaxValue:skyline[left-1];
                int rightHeight=end==width?int.MaxValue:skyline[end];
                for(int x=left;x<end;x++)skyline[x]=Math.Min(leftHeight,rightHeight);
                continue;
            }
            Ad ad=pending[index];pending.RemoveAt(index);
            int w=Math.Min(width,ad.Width),h=Math.Max(1,(int)Math.Round(ad.Height*w/(double)ad.Width));
            tiles.Add(new Tile{Ad=ad,Box=new Rectangle(left,y,w,h)});
            for(int x=left;x<Math.Min(end,left+w+2);x++)skyline[x]=y+h+2;
        }
        return tiles;
    }
}
internal sealed class Wall:ScrollableControl {
    Database db;internal List<Tile> Tiles=new List<Tile>();Dictionary<int,Media> cache=new Dictionary<int,Media>();
    HashSet<int> bad=new HashSet<int>();Ad[] ads=new Ad[0];internal Action<int> Inspect;
    Stopwatch clock=Stopwatch.StartNew();ToolTip tip=new ToolTip();int hover=-1;bool arranging;
    internal Wall(){
        DoubleBuffered=true;AutoScroll=true;BackColor=Color.FromArgb(212,207,192);Cursor=Cursors.Hand;
        SetStyle(ControlStyles.ResizeRedraw,true);
    }
    internal void LoadAds(Database data,int[] ids){
        ClearMedia();db=data;ads=ids.Select(data.Meta).ToArray();AutoScrollPosition=Point.Empty;Arrange();
    }
    void ClearMedia(){foreach(var m in cache.Values)m.Dispose();cache.Clear();bad.Clear();hover=-1;}
    void Arrange(){
        if(arranging)return;arranging=true;
        try{int width=Math.Max(1,ClientSize.Width-SystemInformation.VerticalScrollBarWidth-4);
            Tiles=Packing.Arrange(ads,width);
            int bottom=Tiles.Count==0?0:Tiles.Max(t=>t.Box.Bottom)+4;
            AutoScrollMinSize=new Size(0,bottom);
        }finally{arranging=false;}Invalidate();
    }
    protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);if(ads!=null)Arrange();}
    internal void Tick(){
        if(!Visible)return;
        foreach(var tile in Tiles){
            Media media;
            if(!cache.TryGetValue(tile.Ad.Id,out media)||!media.At(clock.ElapsedMilliseconds))continue;
            Rectangle region=tile.Box;region.Offset(2,AutoScrollPosition.Y+2);Invalidate(region);
        }
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);if(db==null)return;
        var shown=new HashSet<int>();Point sc=AutoScrollPosition;e.Graphics.TranslateTransform(2,sc.Y+2);
        foreach(var t in Tiles){
            if(t.Box.Bottom+sc.Y<0 || t.Box.Top+sc.Y>ClientSize.Height)continue;
            int id=t.Ad.Id;shown.Add(id);
            try{
                Media m;
                if(bad.Contains(id))throw new InvalidOperationException();
                if(!cache.TryGetValue(id,out m)){byte[] bytes;db.Get(id,true,out bytes);m=new Media(bytes);cache[id]=m;}
                m.At(clock.ElapsedMilliseconds);e.Graphics.DrawImage(m.Picture,t.Box);
            }catch{bad.Add(id);e.Graphics.FillRectangle(Brushes.White,t.Box);TextRenderer.DrawText(e.Graphics,"素材无法显示 · "+t.Ad.Title,Font,t.Box,Color.Maroon);}
        }
        foreach(int id in cache.Keys.Where(k=>!shown.Contains(k)).ToArray()){cache[id].Dispose();cache.Remove(id);}
        if(Tiles.Count==0)TextRenderer.DrawText(e.Graphics,"没有符合条件的在投广告",Font,new Point(14,22),Color.Navy);
    }
    Tile Hit(Point p){p.Offset(-2,-AutoScrollPosition.Y-2);return Tiles.FirstOrDefault(t=>t.Box.Contains(p));}
    protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);var t=Hit(e.Location);int id=t==null?-1:t.Ad.Id;if(id!=hover){hover=id;tip.SetToolTip(this,t==null?"":t.Ad.Title+" ｜ "+t.Ad.Owner+" ｜ "+t.Ad.Category);}}
    protected override void OnMouseClick(MouseEventArgs e){base.OnMouseClick(e);var t=Hit(e.Location);if(t!=null&&Inspect!=null)Inspect(t.Ad.Id);}
    protected override void Dispose(bool disposing){if(disposing){ClearMedia();tip.Dispose();}base.Dispose(disposing);}
}
}
