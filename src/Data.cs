using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;

namespace AdMarket {
[StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
public struct Ad {
    public int Id, Width, Height, Active;
    [MarshalAs(UnmanagedType.ByValTStr,SizeConst=81)] public string Title;
    [MarshalAs(UnmanagedType.ByValTStr,SizeConst=65)] public string Owner;
    [MarshalAs(UnmanagedType.ByValTStr,SizeConst=41)] public string Category;
}
internal static class Native {
    const string Dll="adstore.dll";
    [DllImport(Dll)] internal static extern IntPtr store_new();
    [DllImport(Dll)] internal static extern void store_free(IntPtr s);
    [DllImport(Dll,CharSet=CharSet.Unicode,ExactSpelling=true)] internal static extern IntPtr store_load(string file);
    [DllImport(Dll,CharSet=CharSet.Unicode,ExactSpelling=true)] internal static extern int store_save(IntPtr s,string file);
    [DllImport(Dll,CharSet=CharSet.Unicode,ExactSpelling=true)] internal static extern int store_change(IntPtr s,int op,ref Ad ad,byte[] bytes,int size,string file);
    [DllImport(Dll)] internal static extern int store_get(IntPtr s,int id,out Ad ad,out IntPtr bytes,out int size);
    [DllImport(Dll,CharSet=CharSet.Unicode,ExactSpelling=true)] internal static extern int store_query(IntPtr s,string q,int state,[Out]int[] ids,int cap);
    [DllImport(Dll)] internal static extern void store_stats(IntPtr s,[Out]int[] stats);
    [DllImport(Dll)] internal static extern void store_sort(IntPtr s,int key,int reverse);
}
internal sealed class Database:IDisposable {
    internal IntPtr Handle; internal string PathName;
    internal Database(string file,bool load){
        Handle=load?Native.store_load(file):Native.store_new();
        if(Handle==IntPtr.Zero)throw new IOException("无法读取广告库。请检查文件格式、完整性和访问权限。");
        PathName=file;
    }
    internal int[] Query(string q,int state){
        int[] ids=new int[4096];int n=Native.store_query(Handle,q,state,ids,ids.Length);
        Array.Resize(ref ids,n);return ids;
    }
    internal Ad Get(int id,bool copy,out byte[] data){
        Ad ad;IntPtr p;int n;
        if(Native.store_get(Handle,id,out ad,out p,out n)==0)throw new IOException("未找到这条广告。");
        data=null;if(copy){data=new byte[n];Marshal.Copy(p,data,0,n);}return ad;
    }
    internal Ad Meta(int id){byte[] unused;return Get(id,false,out unused);}
    internal int NextId(){int max=0;foreach(int id in Query("",-1))max=Math.Max(max,id);return checked(max+1);}
    internal int[] Stats(){int[] v=new int[6];Native.store_stats(Handle,v);return v;}
    internal void Change(int op,Ad ad,byte[] data,bool save){
        if(Native.store_change(Handle,op,ref ad,data,data==null?0:data.Length,save?PathName:null)==0)
            throw new IOException("操作失败，原记录已保留。请检查编号、磁盘写权限或广告库容量。");
    }
    internal void Save(string path){if(Native.store_save(Handle,path)==0)throw new IOException("保存失败。请检查目录写权限及剩余空间。");}
    public void Dispose(){if(Handle!=IntPtr.Zero){Native.store_free(Handle);Handle=IntPtr.Zero;}}
}
internal static class Formats {
    internal static readonly Size[] Sizes={new Size(468,60),new Size(234,60),new Size(120,90),new Size(300,120)};
    internal static string Label(Size s){return s.Width+" × "+s.Height;}
}
}
