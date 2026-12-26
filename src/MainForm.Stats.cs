using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AdMarket {
internal partial class MainForm {
    internal void Stats(){
        int[] s=Db.Stats();var parts=Db.Query("",-1).Select(Db.Meta).GroupBy(a=>a.Category).OrderByDescending(g=>g.Count()).Select(g=>g.Key+" "+g.Count());
        MessageCard("投放统计","广告总数 "+s[0]+"      投放中 "+s[1]+"      已下架 "+(s[0]-s[1])+"\r\n\r\n按版位尺寸\r\n"+string.Join("     ",Formats.Sizes.Select((z,i)=>Formats.Label(z)+"："+s[i+2]).ToArray())+"\r\n\r\n按广告分类\r\n"+string.Join("  /  ",parts.ToArray()));
    }
}
}
