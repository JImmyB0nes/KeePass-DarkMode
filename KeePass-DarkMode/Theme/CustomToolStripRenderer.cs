using System;
using System.Drawing;
using System.Windows.Forms;
using KeePass.UI.ToolStripRendering;

namespace KeePassDarkMode.Theme
{
	class CustomToolStripRenderer : ProExtTsr
	{
		private readonly CustomTheme _customTheme;

		protected override bool EnsureTextContrast
		{
			get { return false; }
		}

		public CustomToolStripRenderer(CustomTheme customTheme, ProfessionalColorTable ct) : base(ct)
		{
			_customTheme = customTheme;
		}

		// True when the item is painted with the highlight background. Items in
		// a drop-down are only highlighted while selected, top level items also
		// while their menu is open; disabled items never get the background.
		private static bool IsHighlighted(ToolStripItem item)
		{
			if (!item.Enabled)
				return false;
			return item.Selected || (item.Pressed && !item.IsOnDropDown);
		}

		private Color GetItemColor(ToolStripItem item)
		{
			var fore = _customTheme.MenuItem.ForeColor;
			if (IsHighlighted(item))
			{
				var highlight = _customTheme.MenuItem.HighlightColor;
				return ColorUtil.ReadableText(highlight.IsEmpty ? fore : highlight,
					ColorTable.MenuItemSelected);
			}

			return item.Enabled || fore.IsEmpty
				? fore
				: ColorUtil.Blend(fore, _customTheme.MenuItem.BackColor, 0.5f);
		}

		protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
		{
			if (IsHighlighted(e.Item))
			{
				e.TextColor = GetItemColor(e.Item);
			}
			else if (e.Item.Enabled)
			{
				// Items that KeePass creates on the fly (entry views, "Open with
				// browser", templates) keep the default dark gray ForeColor and
				// sink into the dark menu. Any dark text on our dark background
				// becomes the theme's menu text color.
				if (e.TextColor.GetBrightness() < 0.45)
					e.TextColor = _customTheme.MenuItem.ForeColor;
			}

			base.OnRenderItemText(e);
		}

		protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
		{
			var color = e.Item != null ? GetItemColor(e.Item) : Color.Empty;
			if (!color.IsEmpty)
				e.ArrowColor = color;
			base.OnRenderArrow(e);
		}

		protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
		{
			var menuItem = e.Item as ToolStripMenuItem;
			var back = IsHighlighted(e.Item) ? ColorTable.CheckSelectedBackground : ColorTable.CheckBackground;
			if (menuItem == null || menuItem.Image != null || menuItem.CheckState != CheckState.Checked || back.IsEmpty)
			{
				base.OnRenderItemCheck(e);
				return;
			}

			// KeePass uses a fixed dark blue check mark - draw one that is
			// readable on the check background of the theme.
			var r = e.ImageRectangle;
			var state = e.Graphics.Save();
			using (var brush = new SolidBrush(back))
				e.Graphics.FillRectangle(brush, r);
			e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
			using (var pen = new Pen(ColorUtil.ReadableText(_customTheme.MenuItem.ForeColor, back),
				Math.Max(1.5f, r.Width / 9f)))
			{
				e.Graphics.DrawLines(pen, new[]
				{
					new PointF(r.X + r.Width * 0.24f, r.Y + r.Height * 0.52f),
					new PointF(r.X + r.Width * 0.43f, r.Y + r.Height * 0.71f),
					new PointF(r.X + r.Width * 0.77f, r.Y + r.Height * 0.29f)
				});
			}
			e.Graphics.Restore(state);
		}

		protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
		{
			if (_customTheme.MenuItem.ModernIcons && e.Item != null && e.Image != null &&
			    ModernToolbarIcons.Draw(e.Graphics, e.ImageRectangle, e.Item.Name, GetItemColor(e.Item)))
				return;

			base.OnRenderItemImage(e);
		}

		protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
		{
			var ms = e.ToolStrip as MenuStrip;
			if (ms != null) 
			{
				using (var menuBackgroundBrush = new SolidBrush(_customTheme.MenuItem.BackColor))
				{
					e.Graphics.FillRectangle(menuBackgroundBrush, e.AffectedBounds);
				}
			} 
			else 
			{
				base.OnRenderToolStripBackground(e);
			}
		}
	}
}
