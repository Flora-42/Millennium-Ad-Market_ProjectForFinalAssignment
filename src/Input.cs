using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace AdMarket {
// Only filters messages dispatched on this application's UI thread.
internal sealed class LocalInput:IMessageFilter {
    readonly MainForm form;
    internal LocalInput(MainForm window){form=window;}
    [DllImport("user32.dll")]static extern bool CloseGestureInfoHandle(IntPtr handle);
    public bool PreFilterMessage(ref Message m){
        if(m.Msg==0x100 || m.Msg==0x104){
            var key=(Keys)m.WParam.ToInt32();
            if(key==Keys.F12){form.LeaveApp();return true;}
            if(key==Keys.F4 && (Control.ModifierKeys&Keys.Alt)!=0)return true;
        }
        if(m.Msg==0x119){CloseGestureInfoHandle(m.LParam);return true;}
        if(m.Msg==0x319){
            long cmd=(m.LParam.ToInt64()>>16)&0xfff;
            if(cmd==1||cmd==2)return true;
        }
        return false;
    }
}
}
