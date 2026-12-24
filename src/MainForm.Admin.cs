using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AdMarket {
internal partial class MainForm {
    void MakeManager(){
        management=new Panel{Dock=DockStyle.Fill,BackColor=UI.Cream};body.Controls.Add(management);
        var search=UI.Bar(42,UI.Cream);UI.AddLine(search,"关键字");
        query=new TextBox{Width=168,Margin=new Padding(3,6,2,2),MaxLength=80};
        status=Combo(new[]{"全部状态","投放中","已下架"},85);sortKey=Combo(new[]{"编号","标题","面积"},66);
        desc=new CheckBox{Text="降序",AutoSize=true,Margin=new Padding(4,7,2,2)};
        search.Controls.Add(query);search.Controls.Add(status);search.Controls.Add(UI.Btn("查询",RefreshGrid,UI.Yellow));
        AddSortControls(search);

        query.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){RefreshGrid();e.SuppressKeyPress=true;}};
        status.SelectedIndexChanged+=(s,e)=>{if(manage)RefreshGrid();};
        var acts=UI.Bar(39,Color.Silver);
        acts.Controls.Add(UI.Btn("查看素材",()=>Selected(Details),Color.White));
        acts.Controls.Add(UI.Btn("修改广告",()=>Selected(id=>Edit(id)),Color.White));
        acts.Controls.Add(UI.Btn("上架 / 下架",()=>Selected(id=>Guard(()=>{byte[] b;Ad a=Db.Get(id,true,out b);a.Active=1-a.Active;Db.Change(1,a,b,true);RefreshGrid();Notice("更新成功 · "+a.Title); })),Color.White));
        acts.Controls.Add(UI.Btn("删除",()=>Selected(Delete),Color.MistyRose));
        grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.WhiteSmoke,EnableHeadersVisualStyles=false};
        grid.ColumnHeadersDefaultCellStyle.BackColor=UI.Navy;grid.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;
        grid.AlternatingRowsDefaultCellStyle.BackColor=UI.Cream;
        foreach(string name in new[]{"编号","广告标题","广告主","分类","规格","状态"}){int k=grid.Columns.Add(name,name);grid.Columns[k].SortMode=DataGridViewColumnSortMode.NotSortable;}
        grid.Columns[0].FillWeight=40;grid.Columns[1].FillWeight=160;
        grid.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0)Selected(Details);};
        statsText=new Label{Dock=DockStyle.Top,Height=26,BackColor=UI.Pink,ForeColor=Color.White,Padding=new Padding(6,4,0,0)};
        management.Controls.Add(grid);management.Controls.Add(acts);management.Controls.Add(search);management.Controls.Add(statsText);
    }
    internal static ComboBox Combo(string[] items,int width){var c=new ComboBox{Width=width,DropDownStyle=ComboBoxStyle.DropDownList,Margin=new Padding(2,5,2,1)};c.Items.AddRange(items);c.SelectedIndex=0;return c;}
    internal void Manager(){manage=true;home.Visible=false;management.Visible=true;management.BringToFront();RefreshGrid();}
    internal void RefreshGrid(){
        grid.Rows.Clear();int st=status.SelectedIndex==0?-1:status.SelectedIndex==1?1:0;
        var ids=Db.Query(query.Text.Trim(),st);foreach(int id in ids){
            var a=Db.Meta(id);grid.Rows.Add(id.ToString("0000"),a.Title,a.Owner,a.Category,a.Width+"×"+a.Height,a.Active==1?"投放中":"已下架");
        }statsText.Text="◆  广告库管理  /  "+Path.GetFileName(Db.PathName)+"     共 "+Db.Stats()[0]+" 条 · 当前结果 "+ids.Length+" 条";
        Notice(ids.Length==0?"未找到符合条件的广告":"查询成功 · "+ids.Length+" 条广告");
    }
    void Selected(Action<int> action){if(grid.SelectedRows.Count==0){Notice("请先选择一条广告");return;}action(int.Parse(grid.SelectedRows[0].Cells[0].Value.ToString()));}
    void UpdatePage(){if(manage)RefreshGrid();else Home(category);}
    void Delete(int id){Ad a=Db.Meta(id);Confirm("删除广告","确认删除 #"+id+"「"+a.Title+"」及库内素材？","确认删除",()=>{Db.Change(2,a,null,true);UpdatePage();Notice("删除成功 · "+a.Title);});}
}
}
