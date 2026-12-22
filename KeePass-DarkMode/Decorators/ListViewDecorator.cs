using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using KeePass;
using KeePass.UI;
using KeePassDarkMode.Theme;
using CheckBoxState = System.Windows.Forms.VisualStyles.CheckBoxState;

namespace KeePassDarkMode.Decorators
{
	class ListViewDecorator : Control
	{
		private readonly ListView _listView;
		private readonly ListViewHeaderPainter _headerPainter;
		private readonly ListViewGroupsPainter _groupsPainter;

		private ITheme _theme;
		private bool _enabled;
		// The background image we assigned ourselves - so we can remove it again
		// when the theme is switched off, without touching user-supplied images.
		private Image _assignedBackground;
		// Background bitmap rendered by HandleListViewResize - the only image
		// this decorator owns and therefore may dispose.
		private Image _ownedBackground;

		public ListViewDecorator(ListView listView, ITheme theme)
		{
			_listView = listView;
			_theme = theme;

			_headerPainter = new ListViewHeaderPainter(_listView);
			_headerPainter.Paint += HandleHeaderPaint;

			_groupsPainter = new ListViewGroupsPainter(_listView);
			_groupsPainter.Paint += HandleGroupsPaint;

			_listView.Controls.Add(this);
		}

		private void HandleHeaderPaint(object sender, PaintEventArgs e)
		{
			if (!_enabled)
				return;

			using (var brush = new SolidBrush(_theme.ListView.HeaderBackColor))
			{
				e.Graphics.FillRectangle(brush, e.ClipRectangle);
				using (var pen = new Pen(_theme.ListView.HeaderColumnBorderColor))
				{
					e.Graphics.DrawLine(pen, 
						e.ClipRectangle.X, e.ClipRectangle.Y, e.ClipRectangle.Right, e.ClipRectangle.Y);
				}
			}
		}

		private void HandleGroupsPaint(object sender, GroupPaintEventArgs e)
		{
			if (!_enabled || !GroupColorsAreDefined())
				return;

			// We have to redraw whole background. BufferedGraphicsContext is created to prevent flickering.
			using (var context = new BufferedGraphicsContext())
			using (var g = context.Allocate(e.Graphics, e.ClipRectangle))
			using (var highlightBrush = new SolidBrush(_theme.ListView.GroupHighlightColor))
			using (var backBrush = new SolidBrush(_theme.ListView.GroupBackColor))
			using (var foreBrush = new SolidBrush(_theme.ListView.GroupForeColor))
			using (var forePen = new Pen(_theme.ListView.GroupForeColor))
			using (var columnPen = new Pen(_theme.ListView.ColumnBorderColor))

			{
				var isMouseOver = e.ClipRectangle.Contains(_listView.PointToClient(MousePosition));
				g.Graphics.FillRectangle(isMouseOver ? highlightBrush : backBrush, e.ClipRectangle);

				SizeF textSize;
				using (var font = new Font(_listView.Font, FontStyle.Bold))
				{
					textSize = e.Graphics.MeasureString(" " + _listView.Groups[e.GroupId].Header + " ", font);
				}
				
				var textRect = new Rectangle(
					e.ClipRectangle.X + 8, e.ClipRectangle.Y, (int)textSize.Width, e.ClipRectangle.Height - 1);

				using (var sf = new StringFormat())
				{
					sf.Alignment = StringAlignment.Center;
					sf.LineAlignment = StringAlignment.Center;
					g.Graphics.DrawString(_listView.Groups[e.GroupId].Header, _listView.Font, foreBrush, textRect, sf);
				}

				var columnOffset = -2; // Initial padding
				foreach (ColumnHeader column in _listView.Columns)
				{
					columnOffset += column.Width;
					g.Graphics.DrawLine(columnPen, e.ClipRectangle.X + columnOffset, e.ClipRectangle.Y,
						e.ClipRectangle.X + columnOffset, e.ClipRectangle.Bottom);
				}

				var lineY = e.ClipRectangle.Y + e.ClipRectangle.Height / 2;
				g.Graphics.DrawLine(forePen, textRect.Right, lineY, e.ClipRectangle.Right, lineY);

				g.Render(e.Graphics);
			}

		}

		private bool GroupColorsAreDefined()
		{
			return _theme.ListView.GroupForeColor != Color.Empty
				&& _theme.ListView.GroupBackColor != Color.Empty
				&& _theme.ListView.GroupHighlightColor != Color.Empty;
		}

		private void Apply(Control control)
		{
			var listView = (ListView)control;

			if (!listView.OwnerDraw && listView.View == View.Details)
			{
				listView.OwnerDraw = true;

				listView.Resize += HandleListViewResize;
				listView.DrawColumnHeader += HandleListViewDrawColumnHeader;
				listView.DrawItem += HandleListViewDrawItem;
				listView.DrawSubItem += HandleListViewDrawSubItem;
				if (listView.Parent != null)
				{
					// -= first: every theme reload visits the list again and the
					// parent reference can change; += alone stacks handlers.
					listView.Parent.EnabledChanged -= ListViewParentEnabledChanged;
					listView.Parent.EnabledChanged += ListViewParentEnabledChanged;
				}
			}

			listView.BorderStyle = _theme.ListView.BorderStyle;

			listView.BackColor = _theme.ListView.BackColor;

			if (_theme.ListViewBackgroundTiled)
			{
				listView.BackgroundImage = _theme.ListViewBackground;
				listView.BackgroundImageTiled = _theme.ListViewBackgroundTiled;
				_assignedBackground = _theme.ListViewBackground;
			}
			else if (_assignedBackground != null &&
			         ReferenceEquals(listView.BackgroundImage, _assignedBackground))
			{
				// Theme switched off (or to one without a tiled background): drop
				// the stale dark tile, otherwise the list stays tinted.
				listView.BackgroundImage = null;
				_assignedBackground = null;
			}
			else if (!_enabled)
			{
				RemoveOwnedBackground(listView);
			}
		}

		private void RemoveOwnedBackground(ListView listView)
		{
			if (_ownedBackground == null)
				return;

			if (ReferenceEquals(listView.BackgroundImage, _ownedBackground))
				listView.BackgroundImage = null;
			_ownedBackground.Dispose();
			_ownedBackground = null;
		}

		private void ListViewParentEnabledChanged(object sender, EventArgs e)
		{
			if (_enabled)
				ControlSnapshot.Make(_listView);
		}

		private void HandleListViewResize(object sender, EventArgs e)
		{
			var listView = (ListView)sender;
			if (!_enabled)
				return;

			if (string.IsNullOrEmpty(_theme.ListView.BackgroundImage))
			{
				if (!_theme.ListViewBackgroundTiled)
				{
					// Only drop images we set ourselves - never dispose the
					// shared theme image or a background set by someone else.
					RemoveOwnedBackground(listView);
					if (_assignedBackground != null &&
					    ReferenceEquals(listView.BackgroundImage, _assignedBackground))
						listView.BackgroundImage = null;
					_assignedBackground = null;
				}

				return;
			}

			if (_theme.ListViewBackground == null)
				return;

			var alignment = _theme.ListView.BackgroundImageAlignment > 0
				? _theme.ListView.BackgroundImageAlignment
				: ContentAlignment.TopLeft;

			var bgSize = new Size(listView.ClientSize.Width, listView.ClientSize.Height - _headerPainter.HeaderHeight);
			if (bgSize.Width <= 0 || bgSize.Height <= 0)
				return; // minimized or collapsed - new Bitmap(0, x) would throw

			var image = new Bitmap(bgSize.Width, bgSize.Height, PixelFormat.Format32bppArgb);

			using (var g = Graphics.FromImage(image))
			using (var brush = new SolidBrush(_theme.ListView.BackColor))
			using (var pen = new Pen(_theme.ListView.ColumnBorderColor))
			{
				g.FillRectangle(brush, 0, 0, bgSize.Width, bgSize.Height);

				var location = GetImageLocation(alignment, bgSize, _theme.ListViewBackground.Size);
				g.DrawImage(_theme.ListViewBackground, location.X, location.Y);

				var offset = 0;
				foreach (ColumnHeader column in listView.Columns)
				{
					g.DrawLine(pen, offset + column.Width - 2, 0, offset + column.Width - 2, bgSize.Height);
					offset += column.Width;
				}
			}

			var prevImage = _ownedBackground;
			listView.BackgroundImage = image;
			_ownedBackground = image;
			if (prevImage != null)
				prevImage.Dispose();
		}

		private Point GetImageLocation(ContentAlignment alignment, Size bgSize, Size imageSize)
		{
			switch (alignment)
			{
				case ContentAlignment.TopLeft: return new Point(0, 0);
				case ContentAlignment.TopCenter: return new Point((bgSize.Width - imageSize.Width) / 2, 0);
				case ContentAlignment.TopRight: return new Point(bgSize.Width - imageSize.Width, 0);
				case ContentAlignment.MiddleLeft:
					return new Point(0, (bgSize.Height - imageSize.Height) / 2);
				case ContentAlignment.MiddleCenter:
					return new Point((bgSize.Width - imageSize.Width) / 2, (bgSize.Height - imageSize.Height) / 2);
				case ContentAlignment.MiddleRight:
					return new Point(bgSize.Width - imageSize.Width, (bgSize.Height - imageSize.Height) / 2);
				case ContentAlignment.BottomLeft:
					return new Point(0, bgSize.Height - imageSize.Height);
				case ContentAlignment.BottomCenter:
					return new Point((bgSize.Width - imageSize.Width) / 2, bgSize.Height - imageSize.Height);
				case ContentAlignment.BottomRight:
					return new Point(bgSize.Width - imageSize.Width, bgSize.Height - imageSize.Height);
				default:
					return new Point(0, 0);
			}
		}
		private void HandleListViewDrawItem(object sender, DrawListViewItemEventArgs e)
		{
			if (!_enabled)
			{
				e.DrawDefault = true;
				return;
			}

			if (e.State == 0)
			{
				e.DrawFocusRectangle();
				return;
			}

			// Selected items (including multi-selection via Ctrl/Shift/Ctrl+A/
			// rubber-band) must show a highlight - issue #150.
			if (e.Item.Selected)
			{
				using (var brush = new SolidBrush(GetSelectionBackColor()))
				{
					e.Graphics.FillRectangle(brush, e.Bounds);
				}
				e.DrawFocusRectangle();
				return;
			}

			var backColor = GetAlternatingBackColor(e.Item.Index);
			
			var listItem = e.Item.Tag as PwListItem;
			if (listItem != null && !listItem.Entry.BackgroundColor.IsEmpty)
			{
				backColor = listItem.Entry.BackgroundColor;
			}
			
			if (_theme.ListViewBackground != null)
				backColor = Color.FromArgb(191, backColor);

			if (IsHighlighted(backColor, e.Item.BackColor))
			{
				backColor = e.Item.BackColor;
			}
			
			using (var brush = new SolidBrush(backColor))
			{
				e.Graphics.FillRectangle(brush, e.Bounds);
			}

			e.DrawFocusRectangle();
		}

		// Rectangle.Inflate would take the icon width from both sides and cut
		// the text off too early.
		private static void ReserveLeft(ref Rectangle bounds, int width)
		{
			bounds.X += width;
			bounds.Width = Math.Max(0, bounds.Width - width);
		}

		private Color GetSelectionBackColor()
		{
			if (!_theme.ListView.SelectionBackColor.IsEmpty)
				return _theme.ListView.SelectionBackColor;
			return _theme.TreeView.SelectionBackColor.IsEmpty
				? SystemColors.Highlight
				: _theme.TreeView.SelectionBackColor;
		}

		private Color GetSelectionForeColor(Color background)
		{
			var preferred = _theme.ListView.SelectionForeColor;
			if (preferred.IsEmpty)
				preferred = _theme.TreeView.SelectionColor;
			return ColorUtil.ReadableText(preferred, background);
		}

		private bool IsHighlighted(Color background, Color item)
		{
			var highlightColor =!UIUtil.IsDarkColor(background) 
				? Color.FromArgb(byte.MaxValue, byte.MaxValue, 0) 
				: Color.FromArgb(160 , 160 , 0);
			
			return item.ToArgb() == highlightColor.ToArgb();
		}

		private Color GetAlternatingBackColor(int itemIndex)
		{
			if (!Program.Config.MainWindow.EntryListAlternatingBgColors) 
				return _theme.ListView.OddRowColor;

			if ((itemIndex & 1) == 0) 
				return _theme.ListView.EvenRowColor;

			var customAlternatingBgColor = Program.Config.MainWindow.EntryListAlternatingBgColor;
			return _listView.Name == "m_lvEntries" && customAlternatingBgColor != 0
				? Color.FromArgb(customAlternatingBgColor)
				: _theme.ListView.OddRowColor;
		}

		private void HandleListViewDrawSubItem(object sender, DrawListViewSubItemEventArgs e)
		{
			if (!_enabled)
			{
				e.DrawDefault = true;
				return;
			}

			var bounds = e.Bounds;
			if (e.ColumnIndex == 0 && e.Header.DisplayIndex > 0)
			{
				// Fixes ListView internal error VSWhidbey #163674
				bounds.Offset(e.Item.Position.X - 4, 0);
			}

			var flags = GetTextFormatFlags(e.Header.TextAlign);
			var text = e.ItemIndex == -1 ? e.Item.Text : e.SubItem.Text;
			var font = e.ItemIndex == -1 ? e.Item.Font : e.SubItem.Font;
			var color = e.ItemIndex == -1 ? e.Item.ForeColor : e.SubItem.ForeColor;

			var textBounds = new Rectangle(bounds.Location, bounds.Size);

			var listItem = e.Item.Tag as PwListItem;
			if (listItem != null && !listItem.Entry.ForegroundColor.IsEmpty)
			{
				color = listItem.Entry.ForegroundColor;
			}

			// Selected text must stay readable on the selection background
			// (issue #112) - also for entries with their own text color.
			if (e.Item.Selected)
			{
				var selectionBack = GetSelectionBackColor();
				var isCustom = listItem != null && !listItem.Entry.ForegroundColor.IsEmpty;
				if (!isCustom || ColorUtil.Contrast(color, selectionBack) < ColorUtil.MinTextContrast)
					color = GetSelectionForeColor(selectionBack);
			}

			text = " " + text + " ";
			if (e.ColumnIndex == 0 && e.Item.ImageIndex > -1)
			{
				// ImageList.Images[i] would create a new bitmap on every paint.
				var imageSize = e.Item.ImageList.ImageSize;
				e.Item.ImageList.Draw(e.Graphics, bounds.X + 4, bounds.Y + 1, imageSize.Width, imageSize.Height,
					e.Item.ImageIndex);

				ReserveLeft(ref textBounds, imageSize.Width + 4 + 2);
				text = text.Remove(0, 1);
			}

			var listView = (ListView)sender;
			if (listView.CheckBoxes && e.ColumnIndex == 0)
			{
				var state = e.Item.Checked ? CheckBoxState.CheckedNormal : CheckBoxState.UncheckedNormal;
				CheckBoxRenderer.DrawCheckBox(e.Graphics, new Point(e.Bounds.X + 4, e.Bounds.Y + 1), state);

				ReserveLeft(ref textBounds, CheckBoxRenderer.GetGlyphSize(e.Graphics, state).Width + 4 + 2);
				text = text.Remove(0, 1);
			}

			TextRenderer.DrawText(e.Graphics, text, font, textBounds, color, flags | TextFormatFlags.NoPrefix);

			using (var pen = new Pen(_theme.ListView.ColumnBorderColor))
				e.Graphics.DrawLine(pen, bounds.Right - 2, bounds.Y, bounds.Right - 2, bounds.Bottom);
		}

		private void HandleListViewDrawColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e)
		{
			if (!_enabled)
			{
				e.DrawDefault = true;
				return;
			}

			var listView = (ListView)sender;
			if (_theme.ListViewBackgroundTiled)
			{
				listView.BackgroundImage = listView.Items.Count == 0 ? _theme.ListViewBackground : null;
			}

			var graphics = e.Graphics;
			var r = e.Bounds;

			using (Brush backBrush = new SolidBrush(_theme.ListView.HeaderBackColor))
			{
				graphics.FillRectangle(backBrush, r);
			}

			using (var pen = new Pen(_theme.ListView.HeaderColumnBorderColor))
			{
				graphics.DrawLine(pen, r.X, r.Y, r.Right, r.Y);
				graphics.DrawLine(pen, r.Right - 2, r.Y, r.Right - 2, r.Bottom);
			}

			var flags = GetTextFormatFlags(e.Header.TextAlign);
			TextRenderer.DrawText(graphics, " " + e.Header.Text + " ", e.Font, r,
				_theme.ListView.HeaderForeColor, flags);
		}

		private static TextFormatFlags GetTextFormatFlags(HorizontalAlignment textAlign)
		{
			var flags = textAlign == HorizontalAlignment.Left
				? TextFormatFlags.Left
				: textAlign == HorizontalAlignment.Center
					? TextFormatFlags.HorizontalCenter
					: TextFormatFlags.Right;

			return flags | TextFormatFlags.WordEllipsis | TextFormatFlags.VerticalCenter;
		}

		public void EnableTheme(bool enabled, ITheme theme)
		{
			_enabled = enabled;
			_theme = theme;

			Apply(_listView);
		}
	}
}
