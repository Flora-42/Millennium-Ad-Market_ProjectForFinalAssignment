using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AdMarket {
internal partial class MainForm {
    internal void Stats(){MessageCard("基础统计","广告总数 "+Db.Stats()[0]);}
}
}
