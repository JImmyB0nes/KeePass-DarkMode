using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using KeePassDarkMode.Theme;

namespace KeePassDarkMode.Decorators
{
	// The sunken 3D border of text boxes is drawn by Windows in light system
	// colors and glares on a dark dialog. Only the border pixels are replaced;
	// text, caret, scroll bars and IME handling stay native.
	internal sealed class FieldBorderWindow : NativeWindow
	{
		private const int WM_SETFOCUS = 0x0007;
		private const int WM_KILLFOCUS = 0x0008;
		private const int WM_ENABLE = 0x000A;
		private const int WM_PAINT = 0x000F;
		private const int WM_NCPAINT = 0x0085;
		private const int WM_MOUSEMOVE = 0x0200;
		private const int WM_MOUSELEAVE = 0x02A3;

		private const int GWL_STYLE = -16;
		private const int GWL_EXSTYLE = -20;
		private const int WS_BORDER = 0x00800000;
		private const int WS_EX_CLIENTEDGE = 0x00000200;
		private const uint RDW_INVALIDATE_FRAME = 0x0001 | 0x0400;

		[DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
		private static extern int GetWindowLong(IntPtr hwnd, int index);

		[DllImport("user32.dll")]
		private static extern IntPtr GetWindowDC(IntPtr hwnd);

		[DllImport("user32.dll")]
		private static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);

		[DllImport("user32.dll")]
		private static extern bool RedrawWindow(IntPtr hwnd, IntPtr rect, IntPtr region, uint flags);

		private readonly Control _control;
		private ITheme _theme;
		private bool _enabled;

		internal FieldBorderWindow(Control control)
		{
			_control = control;
			_control.HandleCreated += OnHandleCreated;
			_control.HandleDestroyed += OnHandleDestroyed;
			_control.Disposed += OnDisposed;
			if (_control.IsHandleCreated)
				AssignHandle(_control.Handle);
		}

		internal void EnableTheme(bool enabled, ITheme theme)
		{
			if (_enabled == enabled && _theme == theme)
				return;

			_enabled = enabled;
			_theme = theme;
			if (_control.IsHandleCreated)
				RedrawWindow(_control.Handle, IntPtr.Zero, IntPtr.Zero, RDW_INVALIDATE_FRAME);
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
			base.WndProc(ref m);

			if (!_enabled || _theme == null)
				return;

			switch (m.Msg)
			{
				case WM_NCPAINT:
				case WM_SETFOCUS:
				case WM_KILLFOCUS:
				case WM_ENABLE:
					DrawBorder(m.HWnd);
					break;

				// These draw or refresh their frame together with the client area.
				case WM_PAINT:
				case WM_MOUSEMOVE:
				case WM_MOUSELEAVE:
					if (_control is ComboBox || (m.Msg == WM_PAINT && _control is DateTimePicker))
						DrawBorder(m.HWnd);
					break;
			}
		}

		private int GetThickness(IntPtr handle)
		{
			if (_control is ComboBox)
				return 1;
			if ((GetWindowLong(handle, GWL_EXSTYLE) & WS_EX_CLIENTEDGE) != 0)
				return SystemInformation.Border3DSize.Width;
			return (GetWindowLong(handle, GWL_STYLE) & WS_BORDER) != 0 ? 1 : 0;
		}

		private void DrawBorder(IntPtr handle)
		{
			var thickness = GetThickness(handle);
			if (thickness <= 0 || _control.Width < 4 || _control.Height < 4)
				return;

			var dc = GetWindowDC(handle);
			if (dc == IntPtr.Zero)
				return;

			try
			{
				using (var graphics = Graphics.FromHdc(dc))
				{
					var color = _control.ContainsFocus && _control.Enabled
						? ColorUtil.FocusBorder(_theme)
						: ColorUtil.FieldBorder(_theme);
					using (var pen = new Pen(color))
						graphics.DrawRectangle(pen, 0, 0, _control.Width - 1, _control.Height - 1);

					using (var pen = new Pen(_control.BackColor))
					{
						for (var i = 1; i < thickness; i++)
							graphics.DrawRectangle(pen, i, i,
								_control.Width - 1 - 2 * i, _control.Height - 1 - 2 * i);
					}
				}
			}
			finally
			{
				ReleaseDC(handle, dc);
			}
		}
	}
}
