using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;
using KeePass.UI;
using KeePassDarkMode.Theme;

namespace KeePassDarkMode.Decorators
{
	// Complete painting of controls whose native look is always light. Used with
	// PaintOverrideWindow, so no light pixel ever reaches the screen.
	internal static class DarkFieldPainter
	{
		internal static void PaintDatePicker(DateTimePicker picker, Graphics g, ITheme theme)
		{
			var rect = picker.ClientRectangle;
			var fore = Fore(theme, picker);
			FillField(g, rect, theme, picker);

			var pad = DpiUtil.ScaleIntX(3);
			var text = Rectangle.FromLTRB(rect.Left + pad, rect.Top, ButtonLeft(rect), rect.Bottom);
			if (picker.ShowCheckBox)
			{
				var size = Math.Min(DpiUtil.ScaleIntX(13), rect.Height - 4);
				var box = new Rectangle(text.X, rect.Y + (rect.Height - size) / 2, size, size);
				DrawCheckBox(g, box, picker.Checked, fore);
				text = Rectangle.FromLTRB(box.Right + pad, text.Top, text.Right, text.Bottom);
				if (!picker.Checked)
					fore = ColorUtil.Blend(theme.Control.ForeColor, theme.Control.BackColor, 0.45f);
			}

			TextRenderer.DrawText(g, picker.Text, picker.Font, text, fore,
				TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
				TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

			if (picker.ShowUpDown)
				DrawSpinArrows(g, Rectangle.FromLTRB(ButtonLeft(rect), rect.Top, rect.Right, rect.Bottom), fore);
			else
				DrawChevron(g, Rectangle.FromLTRB(ButtonLeft(rect), rect.Top, rect.Right, rect.Bottom), fore, true);
		}

		// Editable combo box: only frame and button, the text is a child window.
		internal static void PaintComboFrame(ComboBox combo, Graphics g, ITheme theme)
		{
			var rect = combo.ClientRectangle;
			FillField(g, rect, theme, combo);
			DrawChevron(g, Rectangle.FromLTRB(ButtonLeft(rect), rect.Top, rect.Right, rect.Bottom),
				Fore(theme, combo), true);
		}

		// Combo box without edit field: the selected item is drawn here, too.
		internal static void PaintComboList(ComboBox combo, Graphics g, ITheme theme)
		{
			PaintComboFrame(combo, g, theme);
			if (combo.SelectedIndex < 0)
				return;

			var rect = combo.ClientRectangle;
			var bounds = Rectangle.FromLTRB(rect.Left + 3, rect.Top + 3, ButtonLeft(rect), rect.Bottom - 3);
			if (bounds.Width <= 0 || bounds.Height <= 0)
				return;

			if (combo.DrawMode != DrawMode.Normal && DrawItemMethod != null)
			{
				// Items with icons: let the control draw its own item.
				var state = g.Save();
				g.SetClip(bounds);
				DrawItemMethod.Invoke(combo, new object[]
				{
					new DrawItemEventArgs(g, combo.Font, bounds, combo.SelectedIndex,
						DrawItemState.ComboBoxEdit, Fore(theme, combo), theme.Control.BackColor)
				});
				g.Restore(state);
				return;
			}

			TextRenderer.DrawText(g, combo.GetItemText(combo.SelectedItem), combo.Font, bounds, Fore(theme, combo),
				TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
				TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
		}

		private static readonly MethodInfo DrawItemMethod = typeof(ComboBox).GetMethod("OnDrawItem",
			BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(DrawItemEventArgs) }, null);

		internal static void PaintSpinButtons(Control buttons, Graphics g, ITheme theme)
		{
			var rect = buttons.ClientRectangle;
			using (var brush = new SolidBrush(theme.Control.BackColor))
				g.FillRectangle(brush, rect);

			using (var pen = new Pen(ColorUtil.FieldBorder(theme)))
			{
				g.DrawLine(pen, rect.Left, rect.Top, rect.Left, rect.Bottom);
				g.DrawLine(pen, rect.Left, rect.Top + rect.Height / 2, rect.Right, rect.Top + rect.Height / 2);
			}
			DrawSpinArrows(g, rect, Fore(theme, buttons));
		}

		private static Color Fore(ITheme theme, Control control)
		{
			return control.Enabled
				? theme.Control.ForeColor
				: ColorUtil.Blend(theme.Control.ForeColor, theme.Control.BackColor, 0.55f);
		}

		private static int ButtonLeft(Rectangle rect)
		{
			return Math.Max(rect.Left, rect.Right - SystemInformation.VerticalScrollBarWidth - 1);
		}

		private static void FillField(Graphics g, Rectangle rect, ITheme theme, Control control)
		{
			using (var brush = new SolidBrush(theme.Control.BackColor))
				g.FillRectangle(brush, rect);
			using (var pen = new Pen(ColorUtil.Border(theme, control)))
				g.DrawRectangle(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
		}

		private static void DrawSpinArrows(Graphics g, Rectangle rect, Color color)
		{
			var half = rect.Height / 2;
			DrawChevron(g, new Rectangle(rect.X, rect.Y, rect.Width, half), color, false);
			DrawChevron(g, new Rectangle(rect.X, rect.Y + half, rect.Width, rect.Height - half), color, true);
		}

		private static void DrawChevron(Graphics g, Rectangle rect, Color color, bool down)
		{
			var width = Math.Min(DpiUtil.ScaleIntX(8), rect.Width * 0.55f);
			var height = Math.Min(width / 2, rect.Height * 0.4f);
			width = height * 2;
			var x = rect.X + (rect.Width - width) / 2f;
			var y = rect.Y + (rect.Height - height) / 2f;
			var outer = down ? y : y + height;
			var tip = down ? y + height : y;

			var state = g.Save();
			g.SmoothingMode = SmoothingMode.AntiAlias;
			using (var pen = new Pen(color, Math.Max(1.2f, width / 7f)))
				g.DrawLines(pen, new[]
				{
					new PointF(x, outer), new PointF(x + width / 2, tip), new PointF(x + width, outer)
				});
			g.Restore(state);
		}

		private static void DrawCheckBox(Graphics g, Rectangle box, bool isChecked, Color color)
		{
			var state = g.Save();
			using (var pen = new Pen(color))
				g.DrawRectangle(pen, box);
			if (isChecked)
			{
				g.SmoothingMode = SmoothingMode.AntiAlias;
				using (var pen = new Pen(color, Math.Max(1.5f, box.Width / 8f)))
					g.DrawLines(pen, new[]
					{
						new PointF(box.X + box.Width * 0.22f, box.Y + box.Height * 0.52f),
						new PointF(box.X + box.Width * 0.43f, box.Y + box.Height * 0.73f),
						new PointF(box.X + box.Width * 0.80f, box.Y + box.Height * 0.28f)
					});
			}
			g.Restore(state);
		}
	}
}
