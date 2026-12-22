using System;
using System.Drawing;
using System.Windows.Forms;
using KeePassDarkMode.Theme;

namespace KeePassDarkMode.Options
{
	// Miniature KeePass window in the colors of the selected theme. It is drawn
	// by hand: real child controls would be themed by the ACTIVE theme again and
	// show a mix of both.
	internal class ThemePreviewControl : Control
	{
		private CustomThemeTemplate _template;

		public ThemePreviewControl()
		{
			SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
			         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
			SetStyle(ControlStyles.Selectable, false);
			TabStop = false;
		}

		public void ApplyTheme(CustomThemeTemplate template)
		{
			_template = template;
			Invalidate();
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			var g = e.Graphics;
			if (_template == null)
			{
				g.Clear(BackColor);
				return;
			}

			var t = _template;
			var back = Pick(t.Form.BackColor, SystemColors.Control);
			var fore = Pick(t.Form.ForeColor, SystemColors.ControlText);
			var menuBack = Pick(t.MenuItem.BackColor, back);
			var menuFore = Pick(t.MenuItem.ForeColor, fore);
			var line = ColorUtil.Blend(back, fore, 0.35f);

			var row = Font.Height + 5;
			var pad = Math.Max(4, row / 4);
			var width = ClientSize.Width;
			var height = ClientSize.Height;
			g.Clear(back);

			// Title bar and menu with a highlighted item.
			DrawLabel(g, "Database.kdbx - KeePass", new Rectangle(pad, 0, width - pad, row), fore);
			Fill(g, menuBack, new Rectangle(0, row, width, row));
			var hover = Pick(t.ToolStrip.MenuItemSelected, menuBack);
			var x = 0;
			foreach (var item in new[] { "File", "Entry", "Tools", "Help" })
			{
				var itemWidth = Measure(g, item) + 2 * pad;
				var bounds = new Rectangle(x, row, itemWidth, row);
				var selected = item == "Tools";
				if (selected)
					Fill(g, hover, bounds);
				DrawLabel(g, item, new Rectangle(x + pad, row, itemWidth, row), selected
					? ColorUtil.ReadableText(Pick(t.MenuItem.HighlightColor, menuFore), hover)
					: menuFore);
				x += itemWidth;
			}

			var top = 2 * row;
			var bottom = height - row * 2 - 3 * pad;
			var split = width * 34 / 100;

			// Group tree.
			var treeBack = Pick(t.TreeView.BackColor, back);
			var treeFore = Pick(t.TreeView.ForeColor, fore);
			var tree = new Rectangle(0, top, split, bottom - top);
			Fill(g, treeBack, tree);
			var selection = Pick(t.TreeView.SelectionBackColor, SystemColors.Highlight);
			Fill(g, selection, new Rectangle(pad, top + 1, Measure(g, "Database") + pad, row));
			DrawLabel(g, "Database", new Rectangle(pad + 2, top + 1, split - pad, row),
				Pick(t.TreeView.SelectionColor, treeFore));
			DrawLabel(g, "General", new Rectangle(pad * 4, top + row + 1, split - pad * 4, row), treeFore);
			DrawLabel(g, "eMail", new Rectangle(pad * 4, top + 2 * row + 1, split - pad * 4, row), treeFore);
			Frame(g, line, tree);

			// Entry list: header, two rows and a selected row.
			var listBack = Pick(t.ListView.BackColor, back);
			var listFore = Pick(t.ListView.ForeColor, fore);
			var list = new Rectangle(split + 2, top, width - split - 2, bottom - top);
			Fill(g, listBack, list);
			var header = new Rectangle(list.X, list.Y, list.Width, row);
			Fill(g, Pick(t.ListView.HeaderBackColor, listBack), header);
			var column = list.X + list.Width * 58 / 100;
			var headerFore = Pick(t.ListView.HeaderForeColor, listFore);
			Cells(g, list, column, header.Y, row, pad, "Title", "User", headerFore);

			var rows = new[] { "Sample 1", "Sample 2", "Sample 3" };
			var listSelection = Pick(t.ListView.SelectionBackColor, selection);
			for (var i = 0; i < rows.Length; i++)
			{
				var y = header.Bottom + i * row;
				var rowBack = i == 1 ? listSelection
					: Pick(i % 2 == 0 ? t.ListView.EvenRowColor : t.ListView.OddRowColor, listBack);
				Fill(g, rowBack, new Rectangle(list.X, y, list.Width, row));
				Cells(g, list, column, y, row, pad, rows[i], "user" + (i + 1),
					i == 1 ? ColorUtil.ReadableText(Pick(t.TreeView.SelectionColor, listFore), rowBack) : listFore);
			}
			using (var pen = new Pen(Pick(t.ListView.ColumnBorderColor, line)))
				g.DrawLine(pen, column, list.Y, column, list.Bottom - 1);
			Frame(g, line, list);

			// Text field, link and button.
			var controlBack = Pick(t.Control.BackColor, back);
			var field = new Rectangle(pad, bottom + pad, width * 38 / 100, row);
			Fill(g, controlBack, field);
			Frame(g, line, field);
			DrawLabel(g, "Text", new Rectangle(field.X + 3, field.Y, field.Width, row),
				Pick(t.Control.ForeColor, fore));
			DrawLabel(g, "Link", new Rectangle(field.Right + 2 * pad, field.Y, width / 4, row),
				Pick(t.LinkLabel.LinkColor, fore));

			var button = new Rectangle(width - pad - width / 4, bottom + pad, width / 4, row);
			Fill(g, Pick(t.Button.BackColor, controlBack), button);
			Frame(g, Pick(t.Button.BorderColor, line), button);
			TextRenderer.DrawText(g, "OK", Font, button, Pick(t.Button.ForeColor, fore),
				TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

			// Status bar.
			var status = new Rectangle(0, height - row, width, row);
			Fill(g, menuBack, status);
			DrawLabel(g, "Ready.", new Rectangle(pad, status.Y, width, row), menuFore);

			Frame(g, line, ClientRectangle);
		}

		private void Cells(Graphics g, Rectangle list, int column, int y, int row, int pad,
			string first, string second, Color color)
		{
			DrawLabel(g, first, new Rectangle(list.X + pad, y, column - list.X - pad, row), color);
			DrawLabel(g, second, new Rectangle(column + pad, y, list.Right - column - pad, row), color);
		}

		private void DrawLabel(Graphics g, string text, Rectangle bounds, Color color)
		{
			TextRenderer.DrawText(g, text, Font, bounds, color, TextFormatFlags.Left |
				TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
		}

		private int Measure(Graphics g, string text)
		{
			return TextRenderer.MeasureText(g, text, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
		}

		private static Color Pick(Color color, Color fallback)
		{
			return color.IsEmpty ? fallback : color;
		}

		private static void Fill(Graphics g, Color color, Rectangle bounds)
		{
			using (var brush = new SolidBrush(color))
				g.FillRectangle(brush, bounds);
		}

		private static void Frame(Graphics g, Color color, Rectangle bounds)
		{
			using (var pen = new Pen(color))
				g.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
		}
	}
}
