using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using KeePassDarkMode.Theme;

namespace KeePassDarkMode.Decorators
{
	// Draws the border of text fields in theme colors.
	//
	// Painting over the native border is not enough: themed edit controls redraw
	// it in light system colors whenever the mouse enters or leaves the field,
	// which is visible as a white flash. Single line fields therefore lose their
	// native border style completely while the theme is active. The same space is
	// reserved in WM_NCCALCSIZE and Windows has no border left to draw.
	// Fields with scroll bars and rich text boxes keep the style (scroll bar
	// layout depends on it); there Windows may only paint inside of our border.
	internal sealed class FieldBorderWindow : NativeWindow
	{
		private const int WM_SETFOCUS = 0x0007;
		private const int WM_KILLFOCUS = 0x0008;
		private const int WM_ENABLE = 0x000A;
		private const int WM_STYLECHANGING = 0x007C;
		private const int WM_NCCALCSIZE = 0x0083;
		private const int WM_NCPAINT = 0x0085;

		private const int GWL_STYLE = -16;
		private const int GWL_EXSTYLE = -20;
		private const int WS_BORDER = 0x00800000;
		private const int WS_EX_CLIENTEDGE = 0x00000200;
		private const uint RDW_INVALIDATE_FRAME = 0x0001 | 0x0400;
		// NOSIZE | NOMOVE | NOZORDER | NOACTIVATE | FRAMECHANGED
		private const uint SWP_FRAME_ONLY = 0x0001 | 0x0002 | 0x0004 | 0x0010 | 0x0020;

		[StructLayout(LayoutKind.Sequential)]
		private struct NativeRect
		{
			public int Left, Top, Right, Bottom;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct StyleStruct
		{
			public int Old, New;
		}

		[DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
		private static extern int GetWindowLong(IntPtr hwnd, int index);

		[DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
		private static extern int SetWindowLong(IntPtr hwnd, int index, int value);

		[DllImport("user32.dll")]
		private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after,
			int x, int y, int width, int height, uint flags);

		[DllImport("user32.dll")]
		private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);

		[DllImport("gdi32.dll")]
		private static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);

		[DllImport("gdi32.dll")]
		private static extern int CombineRgn(IntPtr target, IntPtr first, IntPtr second, int mode);

		[DllImport("gdi32.dll")]
		private static extern bool DeleteObject(IntPtr handle);

		[DllImport("user32.dll")]
		private static extern IntPtr GetWindowDC(IntPtr hwnd);

		[DllImport("user32.dll")]
		private static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);

		[DllImport("user32.dll")]
		private static extern bool RedrawWindow(IntPtr hwnd, IntPtr rect, IntPtr region, uint flags);

		private readonly TextBoxBase _control;
		private ITheme _theme;
		private bool _enabled;

		internal FieldBorderWindow(TextBoxBase control)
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
			var frameChanged = _enabled != enabled;
			_enabled = enabled;
			_theme = theme;
			if (!_control.IsHandleCreated)
				return;

			if (frameChanged)
				UpdateFrame();
			RedrawWindow(_control.Handle, IntPtr.Zero, IntPtr.Zero, RDW_INVALIDATE_FRAME);
		}

		private void OnHandleCreated(object sender, EventArgs e)
		{
			AssignHandle(_control.Handle);
			if (_enabled)
				UpdateFrame();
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

		private int Thickness
		{
			get
			{
				switch (_control.BorderStyle)
				{
					case BorderStyle.Fixed3D: return SystemInformation.Border3DSize.Width;
					case BorderStyle.FixedSingle: return 1;
					default: return 0;
				}
			}
		}

		private bool OwnsFrame
		{
			get { return _enabled && !_control.Multiline && !(_control is RichTextBox); }
		}

		// Adds or removes the native border style. Never shows the window.
		private void UpdateFrame()
		{
			var handle = _control.Handle;
			var style = GetWindowLong(handle, GWL_STYLE) & ~WS_BORDER;
			var exStyle = GetWindowLong(handle, GWL_EXSTYLE) & ~WS_EX_CLIENTEDGE;
			if (!OwnsFrame)
			{
				if (_control.BorderStyle == BorderStyle.FixedSingle)
					style |= WS_BORDER;
				else if (_control.BorderStyle == BorderStyle.Fixed3D)
					exStyle |= WS_EX_CLIENTEDGE;
			}

			SetWindowLong(handle, GWL_STYLE, style);
			SetWindowLong(handle, GWL_EXSTYLE, exStyle);
			SetWindowPos(handle, IntPtr.Zero, 0, 0, 0, 0, SWP_FRAME_ONLY);
		}

		protected override void WndProc(ref Message m)
		{
			if (!_enabled || _theme == null)
			{
				base.WndProc(ref m);
				return;
			}

			switch (m.Msg)
			{
				case WM_STYLECHANGING:
					// WinForms restores its own styles on many property changes.
					if (OwnsFrame && m.LParam != IntPtr.Zero)
					{
						var styles = (StyleStruct) Marshal.PtrToStructure(m.LParam, typeof(StyleStruct));
						styles.New &= unchecked((int) m.WParam.ToInt64()) == GWL_EXSTYLE
							? ~WS_EX_CLIENTEDGE : ~WS_BORDER;
						Marshal.StructureToPtr(styles, m.LParam, false);
					}
					base.WndProc(ref m);
					break;

				case WM_NCCALCSIZE:
					// Both variants of the message start with the window rectangle.
					if (OwnsFrame && m.LParam != IntPtr.Zero)
					{
						var thickness = Thickness;
						var rect = (NativeRect) Marshal.PtrToStructure(m.LParam, typeof(NativeRect));
						rect.Left += thickness;
						rect.Top += thickness;
						rect.Right = Math.Max(rect.Left, rect.Right - thickness);
						rect.Bottom = Math.Max(rect.Top, rect.Bottom - thickness);
						Marshal.StructureToPtr(rect, m.LParam, false);
					}
					base.WndProc(ref m);
					break;

				case WM_NCPAINT:
					PaintFrame(ref m);
					break;

				case WM_SETFOCUS:
				case WM_KILLFOCUS:
				case WM_ENABLE:
					base.WndProc(ref m);
					DrawBorder(m.HWnd);
					break;

				default:
					base.WndProc(ref m);
					break;
			}
		}

		private void PaintFrame(ref Message m)
		{
			var thickness = Thickness;
			if (thickness == 0)
			{
				base.WndProc(ref m);
				return;
			}

			if (!OwnsFrame)
			{
				// Scroll bars stay native, but the border is cut out of the
				// update region. Region coordinates are screen coordinates.
				NativeRect window;
				GetWindowRect(m.HWnd, out window);
				var region = CreateRectRgn(window.Left + thickness, window.Top + thickness,
					window.Right - thickness, window.Bottom - thickness);
				try
				{
					var original = m.WParam;
					if (original != IntPtr.Zero && original != new IntPtr(1))
						CombineRgn(region, region, original, 1 /* RGN_AND */);
					m.WParam = region;
					base.WndProc(ref m);
					m.WParam = original;
				}
				finally
				{
					DeleteObject(region);
				}
			}

			DrawBorder(m.HWnd);
			m.Result = IntPtr.Zero;
		}

		private void DrawBorder(IntPtr handle)
		{
			var thickness = Thickness;
			if (thickness <= 0 || _control.Width < 4 || _control.Height < 4)
				return;

			var dc = GetWindowDC(handle);
			if (dc == IntPtr.Zero)
				return;

			try
			{
				using (var graphics = Graphics.FromHdc(dc))
				{
					using (var pen = new Pen(ColorUtil.Border(_theme, _control)))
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
