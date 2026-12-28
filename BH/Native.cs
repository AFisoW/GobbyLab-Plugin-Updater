using System;
using System.Runtime.InteropServices;
using System.Text;

namespace BH;

internal static class Native
{
	internal struct Rect
	{
		public int x;

		public int y;

		public int r;

		public int b;

		public Rect(int x, int y, int w, int h)
		{
			this.x = x;
			this.y = y;
			r = x + w;
			b = y + h;
		}
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	internal class Class
	{
		public uint style = 3u;

		public Handler proc;

		public int extra;

		public int window;

		public IntPtr instance;

		public IntPtr icon;

		public IntPtr cursor;

		public IntPtr background;

		public string menu;

		public string name;
	}

	internal struct Msg
	{
		public IntPtr window;

		public uint id;

		public IntPtr w;

		public IntPtr l;

		public uint time;

		public int x;

		public int y;

		public uint priv;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	internal class Browse
	{
		public IntPtr owner;

		public IntPtr root;

		public IntPtr display;

		public string title;

		public uint flags = 81u;

		public IntPtr callback;

		public IntPtr param;

		public int image;
	}

	internal delegate IntPtr Handler(IntPtr h, uint m, IntPtr w, IntPtr l);

	private const string U = "user32.dll";

	private const string G = "gdi32.dll";

	[DllImport("kernel32.dll")]
	internal static extern ushort SetThreadUILanguage(ushort lang);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	internal static extern IntPtr GetModuleHandle(string name);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	internal static extern ushort RegisterClass(Class c);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	internal static extern IntPtr CreateWindowEx(int ex, string c, string title, uint flags, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr data);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	internal static extern IntPtr DefWindowProc(IntPtr h, uint msg, IntPtr w, IntPtr l);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	internal static extern IntPtr LoadCursor(IntPtr h, IntPtr id);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	internal static extern IntPtr LoadIcon(IntPtr h, IntPtr id);

	[DllImport("user32.dll")]
	internal static extern short GetAsyncKeyState(int key);

	[DllImport("user32.dll")]
	internal static extern bool SetProcessDPIAware();

	[DllImport("user32.dll")]
	internal static extern bool AdjustWindowRect(ref Rect r, uint style, bool menu);

	[DllImport("user32.dll")]
	internal static extern int GetSystemMetrics(int i);

	[DllImport("user32.dll")]
	internal static extern bool ShowWindow(IntPtr h, int cmd);

	[DllImport("user32.dll")]
	internal static extern bool EnableWindow(IntPtr h, bool on);

	[DllImport("user32.dll")]
	internal static extern bool IsWindowEnabled(IntPtr h);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	internal static extern int GetWindowText(IntPtr h, StringBuilder s, int n);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	internal static extern bool SetWindowText(IntPtr h, string text);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	internal static extern int GetMessage(out Msg m, IntPtr h, uint from, uint to);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	internal static extern bool IsDialogMessage(IntPtr h, ref Msg m);

	[DllImport("user32.dll")]
	internal static extern bool TranslateMessage(ref Msg m);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	internal static extern IntPtr DispatchMessage(ref Msg m);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	internal static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	internal static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, IntPtr l);

	[DllImport("user32.dll")]
	internal static extern void PostQuitMessage(int n);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	internal static extern int MessageBox(IntPtr h, string text, string title, uint style);

	[DllImport("user32.dll")]
	internal static extern bool InvalidateRect(IntPtr h, IntPtr rect, bool erase);

	[DllImport("user32.dll")]
	internal static extern IntPtr GetDC(IntPtr h);

	[DllImport("user32.dll")]
	internal static extern int ReleaseDC(IntPtr h, IntPtr dc);

	[DllImport("user32.dll")]
	internal static extern IntPtr BeginPaint(IntPtr h, IntPtr ps);

	[DllImport("user32.dll")]
	internal static extern bool EndPaint(IntPtr h, IntPtr ps);

	[DllImport("user32.dll")]
	internal static extern int FillRect(IntPtr dc, ref Rect rect, IntPtr brush);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	internal static extern int DrawText(IntPtr dc, string text, int len, ref Rect r, uint format);

	[DllImport("gdi32.dll")]
	internal static extern int GetDeviceCaps(IntPtr dc, int index);

	[DllImport("gdi32.dll")]
	internal static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);

	[DllImport("gdi32.dll")]
	internal static extern bool DeleteObject(IntPtr obj);

	[DllImport("gdi32.dll")]
	internal static extern IntPtr CreateSolidBrush(int c);

	[DllImport("gdi32.dll")]
	internal static extern int SetBkMode(IntPtr dc, int mode);

	[DllImport("gdi32.dll")]
	internal static extern int SetTextColor(IntPtr dc, int rgb);

	[DllImport("gdi32.dll")]
	internal static extern int SetBkColor(IntPtr dc, int rgb);

	[DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
	internal static extern IntPtr CreateFont(int h, int w, int e, int o, int weight, uint italic, uint underline, uint strike, uint cs, uint op, uint cp, uint q, uint pitch, string face);

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	internal static extern IntPtr SHBrowseForFolder(Browse b);

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	internal static extern bool SHGetPathFromIDList(IntPtr pidl, StringBuilder path);

	[DllImport("ole32.dll")]
	internal static extern int OleInitialize(IntPtr p);

	[DllImport("ole32.dll")]
	internal static extern void OleUninitialize();
}
