using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KeePassDarkMode.Decorators
{
	// QualityProgressBar overrides OnPaint without calling the base method, so
	// its Paint event never fires. This takes over WM_PAINT instead and lets
	// the callback draw the whole client area (double buffered).
	internal sealed class PaintOverrideWindow : NativeWindow
	{
		private const int WM_PAINT = 0x000F;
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

		private void OnDisposed(object sender, EventArgs e)
		{
			_control.HandleCreated -= OnHandleCreated;
			_control.HandleDestroyed -= OnHandleDestroyed;
			_control.Disposed -= OnDisposed;
			ReleaseHandle();
		}

		protected override void WndProc(ref Message m)
		{
			if (Enabled && m.Msg == WM_ERASEBKGND)
			{
				m.Result = new IntPtr(1);
				return;
			}

			if (Enabled && m.Msg == WM_PAINT)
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
	}
}
