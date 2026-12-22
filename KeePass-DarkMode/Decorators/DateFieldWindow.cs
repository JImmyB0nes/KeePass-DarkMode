using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using KeePassDarkMode.Theme;

namespace KeePassDarkMode.Decorators
{
	// DateTimePicker is painted by Windows, ignores BackColor and never raises
	// Paint. Let Windows paint the complete field, then map its colors to the
	// theme: background -> field color, text and glyphs -> text color. Colored
	// pixels (the highlighted day/month/year part) are kept, so editing by
	// keyboard still shows which part is active.
	internal sealed class DateFieldWindow : NativeWindow
	{
		private const int WM_PAINT = 0x000F;
		private const int SRCCOPY = 0x00CC0020;

		[DllImport("user32.dll")]
		private static extern bool InvalidateRect(IntPtr hwnd, IntPtr rect, bool erase);

		[DllImport("user32.dll")]
		private static extern IntPtr GetDC(IntPtr hwnd);

		[DllImport("user32.dll")]
		private static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);

		[DllImport("gdi32.dll")]
		private static extern bool BitBlt(IntPtr target, int x, int y, int width, int height,
			IntPtr source, int sourceX, int sourceY, int operation);

		private readonly DateTimePicker _picker;
		private ITheme _theme;
		private bool _enabled;

		internal DateFieldWindow(DateTimePicker picker)
		{
			_picker = picker;
			_picker.HandleCreated += OnHandleCreated;
			_picker.HandleDestroyed += OnHandleDestroyed;
			_picker.Disposed += OnDisposed;
			if (_picker.IsHandleCreated)
				AssignHandle(_picker.Handle);
		}

		internal void EnableTheme(bool enabled, ITheme theme)
		{
			_enabled = enabled;
			_theme = theme;
			_picker.Invalidate();
		}

		private void OnHandleCreated(object sender, EventArgs e)
		{
			AssignHandle(_picker.Handle);
		}

		private void OnHandleDestroyed(object sender, EventArgs e)
		{
			ReleaseHandle();
		}

		private void OnDisposed(object sender, EventArgs e)
		{
			_picker.HandleCreated -= OnHandleCreated;
			_picker.HandleDestroyed -= OnHandleDestroyed;
			_picker.Disposed -= OnDisposed;
			ReleaseHandle();
		}

		protected override void WndProc(ref Message m)
		{
			if (!_enabled || m.Msg != WM_PAINT)
			{
				base.WndProc(ref m);
				return;
			}

			// The mapping needs untouched native pixels everywhere - a partial
			// repaint would map the already dark rest a second time.
			InvalidateRect(m.HWnd, IntPtr.Zero, false);
			base.WndProc(ref m);
			Recolor(m.HWnd);
		}

		private void Recolor(IntPtr handle)
		{
			var size = _picker.ClientSize;
			if (size.Width < 4 || size.Height < 4)
				return;

			var dc = GetDC(handle);
			if (dc == IntPtr.Zero)
				return;

			try
			{
				using (var bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppRgb))
				{
					using (var g = Graphics.FromImage(bitmap))
					{
						var target = g.GetHdc();
						bool copied;
						try
						{
							copied = BitBlt(target, 0, 0, size.Width, size.Height, dc, 0, 0, SRCCOPY);
						}
						finally
						{
							g.ReleaseHdc(target);
						}
						if (!copied)
							return;
					}

					var back = _theme.Control.BackColor;
					var fore = _theme.Control.ForeColor;
					if (back.IsEmpty || fore.IsEmpty)
						return;
					if (!_picker.Enabled)
						fore = ColorUtil.Blend(fore, back, 0.45f);

					MapColors(bitmap, back, fore);
					// With a non-client border FieldBorderWindow draws the frame.
					if (_picker.Size == size)
					{
						using (var g = Graphics.FromImage(bitmap))
						using (var pen = new Pen(_picker.Focused
							? ColorUtil.FocusBorder(_theme) : ColorUtil.FieldBorder(_theme)))
							g.DrawRectangle(pen, 0, 0, size.Width - 1, size.Height - 1);
					}

					using (var g = Graphics.FromHdc(dc))
						g.DrawImageUnscaled(bitmap, 0, 0);
				}
			}
			finally
			{
				ReleaseDC(handle, dc);
			}
		}

		private static void MapColors(Bitmap bitmap, Color back, Color fore)
		{
			var rect = new Rectangle(Point.Empty, bitmap.Size);
			var data = bitmap.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppRgb);
			try
			{
				var pixels = new int[rect.Width * rect.Height];
				Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);

				var histogram = new int[256];
				foreach (var pixel in pixels)
					histogram[Luminance(pixel)]++;

				// The most frequent brightness is the field background.
				var background = 0;
				for (var i = 1; i < histogram.Length; i++)
					if (histogram[i] > histogram[background])
						background = i;
				var range = Math.Max(1, Math.Max(background, 255 - background));

				for (var i = 0; i < pixels.Length; i++)
				{
					var pixel = pixels[i];
					int r = (pixel >> 16) & 255, g = (pixel >> 8) & 255, b = pixel & 255;
					if (Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b)) > 90)
						continue;

					var amount = Math.Min(1f, Math.Abs(Luminance(pixel) - background) / (float) range);
					pixels[i] = ColorUtil.Blend(back, fore, amount).ToArgb();
				}

				Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
			}
			finally
			{
				bitmap.UnlockBits(data);
			}
		}

		private static int Luminance(int pixel)
		{
			return (((pixel >> 16) & 255) * 299 + ((pixel >> 8) & 255) * 587 + (pixel & 255) * 114) / 1000;
		}
	}
}
