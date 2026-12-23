using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KeePassDarkMode.Decorators
{
	// Takes over WM_PAINT and lets the callback draw the whole client area
	// (double buffered). For controls that are painted by Windows or never raise
	// their Paint event: painting over them afterwards would flicker.
	internal sealed class PaintOverrideWindow : NativeWindow
	{
		private const int WM_SETFOCUS = 0x0007;
		private const int WM_KILLFOCUS = 0x0008;
		private const int WM_ENABLE = 0x000A;
		private const int WM_PAINT = 0x000F;
		private const uint GW_HWNDNEXT = 2;
		private const uint GW_CHILD = 5;
		private const int WM_ERASEBKGND = 0x0014;

		[StructLayout(LayoutKind.Sequential)]
		private struct PaintStruct
		{
			public IntPtr Hdc;
			public int Erase;
			public int Left, Top, Right, Bottom;
			public int Restore, IncUpdate;
			[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
			public byte[] Reserved;
		}

		[DllImport("user32.dll")]
		private static extern IntPtr BeginPaint(IntPtr hwnd, out PaintStruct paint);

		[DllImport("user32.dll")]
		private static extern bool EndPaint(IntPtr hwnd, ref PaintStruct paint);

		[StructLayout(LayoutKind.Sequential)]
		private struct NativeRect
		{
			public int Left, Top, Right, Bottom;
		}

		[DllImport("user32.dll")]
		private static extern IntPtr GetWindow(IntPtr hwnd, uint command);

		[DllImport("user32.dll")]
		private static extern bool IsWindowVisible(IntPtr hwnd);

		[DllImport("user32.dll")]
		private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);

		[DllImport("gdi32.dll")]
		private static extern int ExcludeClipRect(IntPtr dc, int left, int top, int right, int bottom);

		private readonly Control _control;
		private readonly Action<Graphics> _paint;

		internal bool Enabled { get; set; }

		internal PaintOverrideWindow(Control control, Action<Graphics> paint)
		{
			_control = control;
			_paint = paint;
			_control.HandleCreated += OnHandleCreated;
			_control.HandleDestroyed += OnHandleDestroyed;
			_control.Disposed += OnDisposed;
			// The edit field inside a combo box takes the focus, not the box.
			_control.GotFocus += OnFocusChanged;
			_control.LostFocus += OnFocusChanged;
			if (_control.IsHandleCreated)
				AssignHandle(_control.Handle);
		}

		private void OnHandleCreated(object sender, EventArgs e)
		{
			AssignHandle(_control.Handle);
		}

		private void OnHandleDestroyed(object sender, EventArgs e)
		{
			ReleaseHandle();
		}

		private void OnFocusChanged(object sender, EventArgs e)
		{
			if (Enabled)
				_control.Invalidate();
		}

		private void OnDisposed(object sender, EventArgs e)
		{
			_control.HandleCreated -= OnHandleCreated;
			_control.HandleDestroyed -= OnHandleDestroyed;
			_control.Disposed -= OnDisposed;
			_control.GotFocus -= OnFocusChanged;
			_control.LostFocus -= OnFocusChanged;
			ReleaseHandle();
		}

		protected override void WndProc(ref Message m)
		{
			if (Enabled && m.Msg == WM_ERASEBKGND)
			{
				m.Result = new IntPtr(1);
				return;
			}

			// Focus and enabled state change the border color, but not every
			// native control repaints itself completely then.
			if (Enabled && (m.Msg == WM_SETFOCUS || m.Msg == WM_KILLFOCUS || m.Msg == WM_ENABLE))
			{
				base.WndProc(ref m);
				_control.Invalidate();
				return;
			}

			if (Enabled && m.Msg == WM_PAINT && m.WParam == IntPtr.Zero)
			{
				PaintClient(m.HWnd);
				m.Result = IntPtr.Zero;
				return;
			}

			base.WndProc(ref m);
		}

		private void PaintClient(IntPtr handle)
		{
			PaintStruct paint;
			var dc = BeginPaint(handle, out paint);
			try
			{
				var rect = _control.ClientRectangle;
				if (dc == IntPtr.Zero || rect.Width <= 0 || rect.Height <= 0)
					return;

				ExcludeChildren(handle, dc);
				using (var graphics = Graphics.FromHdc(dc))
				using (var buffer = BufferedGraphicsManager.Current.Allocate(graphics, rect))
				{
					_paint(buffer.Graphics);
					buffer.Render(graphics);
				}
			}
			finally
			{
				EndPaint(handle, ref paint);
			}
		}

		// Child windows (the edit field of a combo box) paint themselves.
		private static void ExcludeChildren(IntPtr handle, IntPtr dc)
		{
			NativeRect parent;
			if (!GetWindowRect(handle, out parent))
				return;

			for (var child = GetWindow(handle, GW_CHILD); child != IntPtr.Zero;
			     child = GetWindow(child, GW_HWNDNEXT))
			{
				NativeRect rect;
				if (IsWindowVisible(child) && GetWindowRect(child, out rect))
					ExcludeClipRect(dc, rect.Left - parent.Left, rect.Top - parent.Top,
						rect.Right - parent.Left, rect.Bottom - parent.Top);
			}
		}
	}
}
