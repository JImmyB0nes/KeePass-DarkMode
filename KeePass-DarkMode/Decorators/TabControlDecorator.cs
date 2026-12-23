using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using KeePassDarkMode.Theme;

namespace KeePassDarkMode.Decorators
{
	class TabControlDecorator : Control
	{
		private readonly TabControl _tabControl;
		private readonly TabControlPainter _painter;
		private readonly TabDrawMode _originalDrawMode;

		private ITheme _theme;
		private bool _enabled;

		internal TabControl Target
		{
			get { return _tabControl; }
		}

		public TabControlDecorator(TabControl tabControl, ITheme theme)
		{
			_tabControl = tabControl;
			_theme = theme;
			_originalDrawMode = tabControl.DrawMode;

			_painter = new TabControlPainter(_tabControl);
			_painter.Paint += HandlePaint;

			_tabControl.Selected += HandleSelected;
			_tabControl.SelectedIndexChanged += HandleSelectedIndexChanged;

			if (_tabControl.Parent != null)
				_tabControl.Parent.Controls.Add(this);
		}

		private const int WM_SETREDRAW = 0x000B;

		[DllImport("user32.dll")]
		private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

		[DllImport("user32.dll")]
		private static extern bool IsWindowVisible(IntPtr window);

		[DllImport("user32.dll")]
		private static extern bool RedrawWindow(IntPtr window, IntPtr rectangle, IntPtr region, uint flags);

		private bool _frozen;

		// WinForms shows the new page before it hides the old one, so both are
		// visible mixed for a moment. Hold painting until the switch is done.
		// Order: Selected -> pages are swapped -> SelectedIndexChanged.
		private void HandleSelected(object sender, TabControlEventArgs e)
		{
			if (!_enabled || _frozen || !_tabControl.IsHandleCreated || !IsWindowVisible(_tabControl.Handle))
				return;

			_frozen = true;
			SendMessage(_tabControl.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
			// Safety net in case SelectedIndexChanged is not raised.
			_tabControl.BeginInvoke(new MethodInvoker(Thaw));
		}

		private void HandleSelectedIndexChanged(object sender, EventArgs e)
		{
			Thaw();
		}

		private void Thaw()
		{
			if (!_frozen)
				return;

			_frozen = false;
			if (_tabControl.IsDisposed || !_tabControl.IsHandleCreated)
				return;
			SendMessage(_tabControl.Handle, WM_SETREDRAW, new IntPtr(1), IntPtr.Zero);
			// INVALIDATE | ERASE | ALLCHILDREN | UPDATENOW | FRAME
			RedrawWindow(_tabControl.Handle, IntPtr.Zero, IntPtr.Zero, 0x0585);
		}

		private void HandlePaint(object sender, PaintEventArgs e)
		{
			if (!_enabled)
				return;

			using (var buffer = BufferedGraphicsManager.Current.Allocate(e.Graphics, e.ClipRectangle))
			{
				using (var brush = new SolidBrush(_theme.Control.BackColor))
				{
					buffer.Graphics.FillRectangle(brush, e.ClipRectangle);
					DrawTabs(buffer.Graphics);
					DrawContentFrame(buffer.Graphics);
				}
				buffer.Render(e.Graphics);
			}
		}

		private void DrawTabs(Graphics g)
		{
			for (int i = 0; i < _tabControl.TabPages.Count; i++)
			{
				var tabPage = _tabControl.TabPages[i];
				var tabBounds = _tabControl.GetTabRect(i);
				var isSelected = _tabControl.SelectedIndex == i;

				var backColor = isSelected
					? _theme.TabControl.SelectedTabColor
					: _theme.TabControl.UnselectedTabColor;
				var foreColor = _theme.TabControl.ForeColor;
				if (foreColor.IsEmpty) foreColor = _theme.Control.ForeColor;

			
				using (var backBrush = new SolidBrush(backColor))
				{
					g.FillRectangle(backBrush, tabBounds);
				}

				var borderColor = isSelected
					? _theme.TabControl.SelectedTabBorderColor
					: _theme.TabControl.UnselectedTabBorderColor;
				
				// Draw tab frame
				using (var pen = new Pen(borderColor))
				{
					// Top line
					g.DrawLine(pen, tabBounds.Left, tabBounds.Top, tabBounds.Right, tabBounds.Top);
					// Left line
					g.DrawLine(pen, tabBounds.Left, tabBounds.Top, tabBounds.Left, tabBounds.Bottom);
					// Right line
					g.DrawLine(pen, tabBounds.Right, tabBounds.Top, tabBounds.Right, tabBounds.Bottom);
            
					// Bottom line only for non-selected tabs
					if (!isSelected)
					{
						g.DrawLine(pen, tabBounds.Left, tabBounds.Bottom, tabBounds.Right, tabBounds.Bottom);
					}
				}
				
				var textBounds = tabBounds;
  
				var images = _tabControl.ImageList;
				var imageIndex = tabPage.ImageIndex;
				if (images != null && imageIndex < 0 && !string.IsNullOrEmpty(tabPage.ImageKey))
					imageIndex = images.Images.IndexOfKey(tabPage.ImageKey);

				if (images != null && imageIndex >= 0 && imageIndex < images.Images.Count)
				{
					// ImageList.Images[i] would create a new bitmap on every paint.
					var imageSize = images.ImageSize;
					images.Draw(g, tabBounds.Left + 4,
						tabBounds.Top + (tabBounds.Height - imageSize.Height) / 2, imageIndex);

					textBounds.X += imageSize.Width + 8;
					textBounds.Width -= imageSize.Width + 8;
				}

				TextRenderer.DrawText(
					g,
					tabPage.Text,
					_tabControl.Font,
					textBounds,
					foreColor,
					TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
				);
			}
		}

		private void DrawContentFrame(Graphics g)
		{
			// Guard against an empty tab control (SelectedIndex == -1) or missing tabs,
			// where GetTabRect would throw.
			if (_tabControl.SelectedIndex < 0 || _tabControl.SelectedIndex >= _tabControl.TabPages.Count)
				return;

			var displayRect = _tabControl.DisplayRectangle;
			var activeTabBounds = _tabControl.GetTabRect(_tabControl.SelectedIndex);
    
			using (var pen = new Pen(_theme.TabControl.SelectedTabBorderColor))
			{
				// Adjust the display rectangle to account for the frame
				var frameRect = new Rectangle(
					displayRect.X - 2,
					displayRect.Y - 2,
					displayRect.Width + 3,
					displayRect.Height + 3
				);

				// Draw the frame, but skip the line segment that connects to the active tab
				if (_tabControl.Alignment == TabAlignment.Top)
				{
					// Top line (with gap for active tab)
					g.DrawLine(pen, frameRect.Left, frameRect.Top, activeTabBounds.Left, frameRect.Top);
					g.DrawLine(pen, activeTabBounds.Right, frameRect.Top, frameRect.Right, frameRect.Top);
            
					// Right, bottom, and left lines
					g.DrawLine(pen, frameRect.Right, frameRect.Top, frameRect.Right, frameRect.Bottom);
					g.DrawLine(pen, frameRect.Right, frameRect.Bottom, frameRect.Left, frameRect.Bottom);
					g.DrawLine(pen, frameRect.Left, frameRect.Bottom, frameRect.Left, frameRect.Top);
				}
			}
		}

		public void EnableTheme(bool enabled, ITheme theme)
		{
			_enabled = enabled;
			_theme = theme;
			_painter.Enabled = enabled;
			
			_tabControl.DrawMode = _enabled ? TabDrawMode.OwnerDrawFixed : _originalDrawMode;
			_tabControl.Invalidate();
		}
	}
}
