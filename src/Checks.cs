using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
namespace AdMarket {
internal static class Checks {
    static List<string> rows=new List<string>();
    static void Check(bool ok,string what){if(!ok)throw new Exception("FAILED: "+what);rows.Add("PASS  "+what);}
    static IEnumerable<Control> All(Control p){foreach(Control c in p.Controls){yield return c;foreach(Control d in All(c))yield return d;}}
    static void Press(Form form,string name){var b=All(form).OfType<Button>().First(x=>x.Visible&&x.Text==name);b.PerformClick();Application.DoEvents();}
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
    static bool Key(MainForm form,Keys key){
        var method=typeof(MainForm).GetMethod("ProcessCmdKey",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        return (bool)method.Invoke(form,new object[]{new Message(),key});
    }
    static void Observe(MainForm f,string page){
        if(Environment.GetEnvironmentVariable("ADMARKET_EXTENDED")!="1")return;
        var b=All(f).OfType<Button>().First(x=>x.Text=="× 关闭");
        var watch=System.Diagnostics.Stopwatch.StartNew();
        var points=new HashSet<Point>();int turns=0;Point prev=b.Location;int dx=0,dy=0;
        f.pulse.Start();
        while(watch.ElapsedMilliseconds<10000){
            Application.DoEvents();System.Threading.Thread.Sleep(30);
            Point q=b.Location;points.Add(q);
            int x=Math.Sign(q.X-prev.X),y=Math.Sign(q.Y-prev.Y);
            if(x*dx<0||y*dy<0)turns++;
            if(x!=0)dx=x;if(y!=0)dy=y;prev=q;
        }
        f.pulse.Stop();
        Check(b.Visible&&points.Count>30&&turns>0,page+" 10秒，位置数 "+points.Count+"，方向分量反转 "+turns);
    }
    static void Snapshot(MainForm f,string path){
        using(var image=new Bitmap(f.Width,f.Height)){
            f.DrawToBitmap(image,f.ClientRectangle);
            // DrawToBitmap composites sibling windows in a different order from the desktop.
            // Repaint the front dialog, then the floating exit control, at their actual bounds.
            var front=f.Controls.Cast<Control>().OfType<Panel>().First();
            front.DrawToBitmap(image,front.Bounds);
            var button=f.Controls.Cast<Control>().OfType<Button>().Single();button.DrawToBitmap(image,button.Bounds);
            image.Save(path,ImageFormat.Png);
        }
    }
    internal static void Run(string root,string dir){
        Directory.CreateDirectory(dir);
        string sample=Path.Combine(root,"samples","千禧广告集市.adb"),file=Path.Combine(dir,"测试.adb");
        File.Copy(sample,file,true);string record=Path.Combine(dir,"checks.txt");
        using(var db=new Database(file,true)){
            int[] original=db.Query("",-1);Check(original.Length==48 && db.Stats()[1]==47,"载入 48 条样例，其中 47 条在投");
            Check(db.Query("不存在的广告",-1).Length==0 && db.Query("汽水",-1).Length>0,"模糊查询、未命中查询");
            byte[] b;var a=db.Get(1,true,out b);Check(db.Query("1",1).Contains(1)&&db.Query("0001",1).Contains(1),"编号与状态查询，支持表格中的补零编号");
            using(var media=new Media(b)){
                var z=Formats.Sizes[2];byte[] crop=media.Crop(z,media.Region(z,1.45f,.9f,.1f));
                using(var m=new Media(crop)){Check(m.Count==2 && m.Picture.Size==z && m.Delays.SequenceEqual(media.Delays)&&m.Loop==media.Loop,"GIF 裁剪后尺寸、帧数、延时、循环属性保留");}
                File.WriteAllBytes(Path.Combine(dir,"cropped.gif"),crop);
            }
            var n=a;n.Id=100;n.Title="测试 广告";db.Change(0,n,b,true);Check(db.Query("测试",-1).SequenceEqual(new[]{100}),"增加并按标题查询");
            bool duplicate=false;try{db.Change(0,n,b,true);}catch(IOException){duplicate=true;}Check(duplicate,"拦截重复编号");
            n.Active=0;n.Title="已改名";db.Change(1,n,b,true);Check(db.Query("已改名",0).Length==1,"修改并下架");
            Native.store_sort(db.Handle,0,1);Check(db.Query("",-1)[0]==100,"按编号降序");
            Native.store_sort(db.Handle,2,0);int[] areas=db.Query("",-1).Select(id=>db.Meta(id).Width*db.Meta(id).Height).ToArray();Check(areas.SequenceEqual(areas.OrderBy(k=>k)),"按版位面积升序");
            string prev=db.PathName;db.PathName=Path.Combine(dir,"missing","failure.adb");
            bool failed=false;try{db.Change(2,n,null,true);}catch(IOException){failed=true;}db.PathName=prev;
            Check(failed&&db.Meta(100).Title=="已改名","保存失败时回滚链表");
            db.Change(2,n,null,true);Check(db.Stats()[0]==48,"删除并自动保存");
            foreach(int width in new[]{230,640,980,1200,1920}){
                var t=Packing.Arrange(original.Select(db.Meta),width);
                Check(t.All(x=>x.Box.Left>=0&&x.Box.Right<=width)&&!t.Where((x,i)=>t.Skip(i+1).Any(y=>x.Box.IntersectsWith(y.Box))).Any(),"无重叠、无横向越界排版 "+width+"px");
            }
        }
        using(var db=new Database(file,true))Check(db.Stats()[0]==48 && !db.Query("",-1).Contains(100),"重新打开后保存内容一致");
        byte[] corrupt=File.ReadAllBytes(file);corrupt[corrupt.Length-1]^=1;string corruptFile=Path.Combine(dir,"corrupt.adb");File.WriteAllBytes(corruptFile,corrupt);
        Check(Native.store_load(corruptFile)==IntPtr.Zero,"拒绝损坏文件");
        File.Copy(sample,file,true);
        using(var db=new Database(file,true))using(var form=new MainForm(db,true)){
            form.Show();Application.DoEvents();form.pulse.Stop();
            Snapshot(form,Path.Combine(dir,"广告大厅.png"));
            Observe(form,"大厅");
            var cat=db.Meta(db.Query("",1)[0]).Category;
            Press(form,cat);
            int count=db.Query("",1).Count(id=>db.Meta(id).Category==cat);
            Check(All(form).Any(c=>c.Text.Contains(count.ToString("00")+" 条正在投放")),cat+" 分类在投 "+count);
            Press(form,"全部广告");
            Check(form.FormBorderStyle==FormBorderStyle.None && !form.MinimizeBox && !form.ControlBox,"无边框、无系统标题栏");
            SendMessage(form.Handle,0x112,(IntPtr)0xf020,IntPtr.Zero);Check(form.WindowState!=FormWindowState.Minimized,"忽略本窗口最小化请求");
            SendMessage(form.Handle,0x112,(IntPtr)0xf060,IntPtr.Zero);Check(Key(form,Keys.Alt|Keys.F4)&&!form.ExitRequested,"忽略普通关闭命令和 Alt+F4");
            Press(form,"▤ 广告库管理");Check(All(form).OfType<DataGridView>().Single().Rows.Count==48,"管理页真实加载 48 行");
            form.Stats();
            Snapshot(form,Path.Combine(dir,"统计.png"));Check(form.LayerCount==1,"打开统计面板");Key(form,Keys.Escape);
            var query=All(form).OfType<TextBox>().First(x=>x.Visible&&x.MaxLength==80);
            query.Text="汽水";Press(form,"查询");Snapshot(form,Path.Combine(dir,"查询.png"));
            query.Text="不存在的广告";Press(form,"查询");
            Check(form.LastStatus.Contains("未找到"),"未命中时显示未找到");
            query.Clear();Press(form,"查询");Press(form,"排序");Snapshot(form,Path.Combine(dir,"排序.png"));
            form.Edit(null);Press(form,"下一步 · 模拟充值");Check(form.LayerCount==1&&db.Stats()[0]==48,"必填验证及未充值不发布");
            var text=All(form).OfType<TextBox>().Where(c=>c.Visible).ToList();text.First(x=>x.MaxLength==80).Text="端到端发布";
            Press(form,"下一步 · 模拟充值");Check(form.LayerCount==1&&db.Stats()[0]==48,"仅标题不发布");text.First(x=>x.MaxLength==64).Text="演示商户";
            Press(form,"下一步 · 模拟充值");Check(form.LayerCount==1&&db.Stats()[0]==48,"未选素材不发布");
            Press(form,"选择图片 / GIF…");
            Check(form.LayerCount==2,"内置文件选择器可叠加在编辑器上");
            var pick=All(form).OfType<TextBox>().First(c=>c.Visible&&c.Top==320);
            var address=All(form).OfType<TextBox>().First(c=>c.Visible&&c.Top==9);
            string other=Directory.CreateDirectory(Path.Combine(dir,"other")).FullName;
            foreach(string d in new[]{other,dir})File.Copy(Path.Combine(root,"samples","横幅动画.gif"),Path.Combine(d,"横幅动画.gif"));
            address.Text=other;Press(form,"转到");
            pick.Text="横幅动画.gif";address.Text=dir;Press(form,"转到");
            Check(pick.Text=="","切换文件夹后清空之前的文件名");
            address.Text=Path.Combine(root,"samples");Press(form,"转到");
            Snapshot(form,Path.Combine(dir,"文件选择.png"));
            Press(form,"取消");Check(form.LayerCount==1,"选择文件取消返回编辑器");
            Press(form,"选择图片 / GIF…");pick=All(form).OfType<TextBox>().First(c=>c.Visible&&c.Top==320);
            pick.Text=Path.Combine(root,"samples","横幅动画.gif");Press(form,"打开文件");
            Check(form.LayerCount==1,"选择 GIF 并返回编辑器");
            var selector=All(form).OfType<ComboBox>().First(c=>c.Visible&&c.Items.Count==4);
            selector.SelectedIndex=2;var zoom=All(form).OfType<TrackBar>().First(c=>c.Visible);zoom.Value=165;
            Snapshot(form,Path.Combine(dir,"裁剪工作台.png"));
            Press(form,"下一步 · 模拟充值");Check(form.LayerCount==2,"发布前弹出模拟充值");
            Snapshot(form,Path.Combine(dir,"充值.png"));Observe(form,"充值页");
            Press(form,"取消");Check(db.Stats()[0]==48 && form.LayerCount==1,"取消充值不新增条目");
            Press(form,"下一步 · 模拟充值");Press(form,"充值并添加（模拟）");
            Check(db.Stats()[0]==49 && form.LayerCount==0,"确认充值后恰好新增一条");
            Snapshot(form,Path.Combine(dir,"新增.png"));
            using(var db2=new Database(file,true))Check(db2.Stats()[0]==49,"发布后重新读取49条");
            int created=db.Query("端到端发布",-1).Single();byte[] exported;var item=db.Get(created,true,out exported);
            using(var m=new Media(exported))Check(item.Width==120&&item.Height==90&&m.Count==2,"界面发布的 GIF 为实际 120×90 像素");
            form.Edit(created);All(form).OfType<TextBox>().First(c=>c.Visible&&c.MaxLength==80).Text="更新后的广告";Press(form,"保存修改");
            Check(db.Stats()[0]==49,"修改后仍为49条");
            Check(db.Query("更新后的广告",-1).SequenceEqual(new[]{created}),"界面修改并保存");
            Press(form,"▤ 广告库管理");
            var grid=All(form).OfType<DataGridView>().Single();
            var row=grid.Rows.Cast<DataGridViewRow>().Single(r=>int.Parse(r.Cells[0].Value.ToString())==created);
            grid.CurrentCell=row.Cells[0];Press(form,"删除");Press(form,"取消");Check(db.Query("更新后的广告",-1).Length==1,"取消删除保留记录");
            Press(form,"删除");Press(form,"确认删除");Check(db.Query("更新后的广告",-1).Length==0,"确认删除后列表及文件同步更新");
            Press(form,"另存为");var saveName=All(form).OfType<TextBox>().First(c=>c.Visible&&c.Top==320);
            string copy=Path.Combine(dir,"copy-"+Guid.NewGuid().ToString("N")+".adb");
            saveName.Text=file;Press(form,"创建文件");Check(form.LayerCount==1,"另存拒绝同名覆盖");saveName.Text=copy;Press(form,"创建文件");
            Check(form.Db.PathName==copy&&form.Db.Stats()[0]==48,"另存为自包含广告库并切换");
            Press(form,"新建库");var newName=All(form).OfType<TextBox>().First(c=>c.Visible&&c.Top==320);
            string empty=Path.Combine(dir,"empty-"+Guid.NewGuid().ToString("N")+".adb");newName.Text=empty;Press(form,"创建文件");
            Check(form.Db.PathName==empty&&form.Db.Stats()[0]==0,"新建空库与空广告墙");
            Press(form,"打开库");var openName=All(form).OfType<TextBox>().First(c=>c.Visible&&c.Top==320);openName.Text=corruptFile;Press(form,"打开文件");
            Check(form.LayerCount==1&&form.Db.PathName==empty,"打开损坏库时原库保持可用");
            Snapshot(form,Path.Combine(dir,"损坏库.png"));
            openName.Text=copy;Press(form,"打开文件");Check(form.LayerCount==0&&form.Db.Stats()[0]==48,"键盘输入路径加载选定文件");
            form.Details(1);Check(form.LayerCount==1,"从广告库查看素材详情");Key(form,Keys.F12);Check(form.ExitRequested,"在详情层按 F12 退出");
        }
        using(var db=new Database(file,true))using(var form=new MainForm(db,true)){form.Show();Application.DoEvents();Press(form,"× 关闭");Check(form.ExitRequested,"移动关闭按钮可退出");}
        using(var db=new Database(file,true))using(var form=new MainForm(db,false)){
            Check(form.Bounds==Screen.FromPoint(Cursor.Position).Bounds,"正常入口覆盖当前显示器完整边界");
            var input=new LocalInput(form);
            Message back=Message.Create(form.Handle,0x319,IntPtr.Zero,(IntPtr)(1<<16));
            Check(input.PreFilterMessage(ref back),"应用内后退手势命令已屏蔽");
        }
        using(var original=new Bitmap(80,40)){
            using(var g=Graphics.FromImage(original)){g.Clear(Color.Red);g.FillRectangle(Brushes.Blue,40,0,40,40);}
            using(var bytes=new MemoryStream()){original.Save(bytes,ImageFormat.Png);
                using(var source=new Media(bytes.ToArray())){
                    Size target=new Size(120,90);
                    foreach(int side in new[]{0,1}){
                        byte[] cropped=source.Crop(target,source.Region(target,2,side,.5f));
                        using(var image=new Media(cropped))using(var bmp=new Bitmap(image.Picture)){
                            Color px=bmp.GetPixel(60,45);Check(bmp.Size==target&&(side==0?px.R>240&&px.B<10:px.B>240&&px.R<10),"PNG 裁剪像素与选区一致 "+side);
                        }
                    }
                }
            }
        }
        using(var frames=new MemoryStream()){
            foreach(bool first in new[]{true,false})using(var bitmap=new Bitmap(60,30))using(var temp=new MemoryStream()){
                using(var g=Graphics.FromImage(bitmap))g.Clear(first?Color.Red:Color.Blue);
                bitmap.Save(temp,ImageFormat.Gif);Gif.Append(frames,temp.ToArray(),first,first?17:31,3);
            }
            frames.WriteByte(59);
            using(var src=new Media(frames.ToArray())){
                var size=new Size(234,60);var data=src.Crop(size,src.Region(size,1.3f,.75f,.3f));
                using(var m=new Media(data)){
                    m.At(20000);
                    Color opening;using(var bmp=new Bitmap(m.Picture))opening=bmp.GetPixel(0,0);
                    Check(opening.R>220,"有限循环 GIF 在打开预览时从首帧开始");
                    m.Frame(0);Color first;using(var bmp=new Bitmap(m.Picture))first=bmp.GetPixel(0,0);
                    m.Frame(1);Color second;using(var bmp=new Bitmap(m.Picture))second=bmp.GetPixel(0,0);
                    Check(m.Loop==3&&m.Delays.SequenceEqual(new[]{17,31})&&first.R>220&&second.B>220,"有限循环 GIF 保留不同帧像素、独立延时与循环次数");
                }
            }
        }
        foreach(string page in new[]{"首页","文件选择","充值"})
        using(var db=new Database(file,true))using(var f=new MainForm(db,true)){
            f.Show();Application.DoEvents();
            if(page!="首页"){
                f.Edit(null);
                var boxes=All(f).OfType<TextBox>().Where(x=>x.Visible).ToList();
                boxes.First(x=>x.MaxLength==80).Text="退出验证";
                boxes.First(x=>x.MaxLength==64).Text="测试";
                Press(f,"选择图片 / GIF…");
                if(page=="充值"){
                    All(f).OfType<TextBox>().First(x=>x.Visible&&x.Top==320).Text=Path.Combine(root,"samples","横幅动画.gif");
                    Press(f,"打开文件");Press(f,"下一步 · 模拟充值");
                    Check(f.LayerCount==2,"退出前进入充值确认");
                }
            }
            Key(f,Keys.F12);
            using(var again=new Database(file,true))
                Check(f.ExitRequested&&again.Query("退出验证",-1).Length==0,page+" F12 退出且未写入草稿");
        }
        foreach(int n in new[]{0,7,16777217}){
            bool rejected=false;
            try{using(var media=new Media(new byte[n])){}}
            catch(InvalidDataException){rejected=true;}
            Check(rejected,"拒绝异常素材 字节数 "+n);
        }
        foreach(string name in new[]{"电脑城素材.png","横幅动画.gif"})
        using(var media=new Media(File.ReadAllBytes(Path.Combine(root,"samples",name))))
            foreach(var sz in Formats.Sizes)
                using(var result=new Media(media.Crop(sz,media.Region(sz,1,.5f,.5f))))
                    Check(result.Picture.Size==sz&&result.Count==media.Count,name+" 尺寸与帧数 "+sz);
        File.WriteAllLines(record,rows,new UTF8Encoding(true));
    }
}
}
