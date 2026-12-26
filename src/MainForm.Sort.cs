using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AdMarket {
internal partial class MainForm {
    void AddSortControls(FlowLayoutPanel search){
        search.Controls.Add(UI.Label("按"));search.Controls.Add(sortKey);search.Controls.Add(desc);
        search.Controls.Add(UI.Btn("排序",()=>{Native.store_sort(Db.Handle,sortKey.SelectedIndex,desc.Checked?1:0);RefreshGrid();Notice("排序成功 · "+sortKey.Text+(desc.Checked?"降序":"升序"));},Color.White));
    }
}
}
