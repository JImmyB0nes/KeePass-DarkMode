using System;
using System.Drawing;

namespace KeePassDarkMode.Theme
{
	internal static class ColorUtil
	{
		// WCAG AA for normal text.
		internal const double MinTextContrast = 4.5;

		internal static Color Blend(Color a, Color b, float amount)
		{
			return Color.FromArgb(
				(int) (a.R + (b.R - a.R) * amount),
				(int) (a.G + (b.G - a.G) * amount),
				(int) (a.B + (b.B - a.B) * amount));
		}

		// WCAG 2 contrast ratio, 1 (identical) to 21 (black on white).
		internal static double Contrast(Color a, Color b)
		{
			var first = Luminance(a);
			var second = Luminance(b);
			return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
		}

		// Keeps the preferred text color as long as it is readable.
		internal static Color ReadableText(Color preferred, Color back)
		{
			if (back.IsEmpty || (!preferred.IsEmpty && Contrast(preferred, back) >= MinTextContrast))
				return preferred;
			return Contrast(Color.White, back) >= Contrast(Color.Black, back) ? Color.White : Color.Black;
		}

		// Moves a color towards the target until it has enough contrast.
		internal static Color EnsureContrast(Color color, Color against, Color towards)
		{
			for (var i = 0; i <= 20; i++)
			{
				var candidate = Blend(color, towards, i / 20f);
				if (Contrast(candidate, against) >= MinTextContrast)
					return candidate;
			}
			return towards;
		}

		internal static Color FieldBorder(ITheme theme)
		{
			return Blend(theme.Control.BackColor, theme.Control.ForeColor, 0.35f);
		}

		internal static Color Border(ITheme theme, System.Windows.Forms.Control control)
		{
			return control.Enabled && control.ContainsFocus ? FocusBorder(theme) : FieldBorder(theme);
		}

		internal static Color FocusBorder(ITheme theme)
		{
			return theme.Button.BorderColor.IsEmpty
				? Blend(theme.Control.BackColor, theme.Control.ForeColor, 0.7f)
				: theme.Button.BorderColor;
		}

		private static double Luminance(Color color)
		{
			return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
		}

		private static double Linear(byte channel)
		{
			var value = channel / 255.0;
			return value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
		}
	}
}
