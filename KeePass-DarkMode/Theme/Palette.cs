using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;

namespace KeePassDarkMode.Theme
{
	class Palette
	{
		private readonly Dictionary<string, Color> _colorsByName = new Dictionary<string, Color>();

		// Raised with name, old and new color after an entry was changed.
		public event Action<string, Color, Color> ColorChanged;

		public Palette()
		{
		}
		
		public Palette(Dictionary<string, string> colors)
		{
			foreach (var colorName in colors.Keys)
			{
				_colorsByName[colorName] = ParseColor(colors[colorName]);
			}
		}

		public Color[] GetColors()
		{
			return _colorsByName.Values.ToArray();
		}

		public string[] GetNames()
		{
			return _colorsByName.Keys.ToArray();
		}

		public Dictionary<string, Color> GetColorsByName()
		{
			return new Dictionary<string, Color>(_colorsByName);
		}

		public Color GetColor(string color)
		{
			return _colorsByName.ContainsKey(color) ? _colorsByName[color] : ParseColor(color);
		}

		public bool HasColor(string color)
		{
			return _colorsByName.ContainsKey(color);
		}

		public void SetColor(string name, Color color)
		{
			Color old;
			_colorsByName.TryGetValue(name, out old);
			_colorsByName[name] = color;
			if (ColorChanged != null)
				ColorChanged(name, old, color);
		}

		public static Color ParseColor(string color)
		{
			if (string.IsNullOrEmpty(color))
				return Color.Empty;

			// Format: #aabbcc
			if (color.StartsWith("#") && color.Length == 7)
				return Color.FromArgb(int.Parse("FF" + color.Substring(1), NumberStyles.AllowHexSpecifier));

			// Format: #abc
			if (color.StartsWith("#") && color.Length == 4)
				return Color.FromArgb(int.Parse("FF" + color[1] + color[1] + color[2] + color[2] + color[3] + color[3],
					NumberStyles.AllowHexSpecifier));

			// Format: (64,64,64)
			if (color.StartsWith("(") && color.EndsWith(")"))
			{
				var rgb = color.Substring(1, color.Length - 2).Split(',');
				return Color.FromArgb(int.Parse(rgb[0]), int.Parse(rgb[1]), int.Parse(rgb[2]));
			}

			throw new InvalidDataException("Unknown color '" + color + "'!");
		}

		// Called by the ColorEditor with the 16 custom color slots of the dialog.
		// The slots are prefilled with palette colors, so only colors that are
		// really new are added (as ColorN). Existing names are never touched:
		// they are referenced by the look sections.
		public void FromBgrArray(int[] colors)
		{
			var known = new HashSet<int>(ToBgrArray());
			known.Add(0);
			known.Add(0xFFFFFF); // unused slots are black or white

			var index = 0;
			foreach (var bgr in colors)
			{
				if (!known.Add(bgr & 0xFFFFFF))
					continue;

				while (_colorsByName.ContainsKey("Color" + index))
					index++;
				_colorsByName["Color" + index] =
					Color.FromArgb(bgr & 255, (bgr >> 8) & 255, (bgr >> 16) & 255);
			}
		}

		public int[] ToBgrArray()
		{
			var colors = new List<int>();
			foreach (var color in _colorsByName.Values)
			{
				var bgrColor = (color.B << 16) + (color.G << 8) + color.R; 
				colors.Add(bgrColor);
			}

			return colors.ToArray();
		}
	}
}
