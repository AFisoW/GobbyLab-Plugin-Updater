using System;
using System.Runtime.InteropServices;
namespace BH;
internal static class Tips
{
    [StructLayout(LayoutKind.Sequential)]
    struct Info{
        public int size,flags;
        public IntPtr owner,id;
        public Native.Rect rect;
        public IntPtr instance,text,param,reserved;
    }
    static IntPtr tip;
    [DllImport("comctl32.dll")] static extern void InitCommonControls();
    [DllImport("user32.dll",EntryPoint="SendMessageW")] static extern IntPtr Register(IntPtr h,uint m,IntPtr w,ref Info i);
    internal static void Add(IntPtr owner,IntPtr control,string help,bool update=false){
        if(tip==IntPtr.Zero){
            InitCommonControls();
            tip=Native.CreateWindowEx(8,"tooltips_class32","",0x80000003u,0,0,0,0,owner,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
        }
        if(tip==IntPtr.Zero)return;
        var info=new Info{size=Marshal.SizeOf(typeof(Info)),flags=0x11,owner=owner,id=control,text=Marshal.StringToHGlobalUni(help)};
        try{Register(tip,update ? 0x439u : 0x432u,IntPtr.Zero,ref info);}
        finally{Marshal.FreeHGlobal(info.text);}
    }
}
