using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using KeePassDarkMode.Editor;

namespace KeePassDarkMode.Theme
{
	internal class CustomThemeTemplate
	{
		[Category("Theme")]
		public string Name { get; set; }
		[Browsable(false)]
		public Palette Palette { get; private set; }

		[Category("Appearance")]
		[TypeConverter(typeof(PaletteTypeConverter))]
		public Palette PaletteView { get { return Palette; } }

		[Category("Appearance")]
		public OtherLook Other { get; private set; }
		[Category("Appearance")]
		public ControlLook Control { get; private set; }
		[Category("Appearance")]
		public ControlLook Form { get; private set; }
		[Category("Appearance")]
		public ButtonLook Button { get; private set; }
		[Category("Appearance")]
		public TreeViewLook TreeView { get; private set; }
		[Category("Appearance")]
		public RichTextBoxLook RichTextBox { get; private set; }
		[Category("Appearance")]
		public LinkLabelLook LinkLabel { get; private set; }
		[Category("Appearance")]
		public ListViewLook ListView { get; private set; }
		[Category("Appearance")]
		public TabControlLook TabControl { get; private set; }
		[Category("Appearance")]
		public ControlLook SecureTextBox { get; private set; }
		[Category("Appearance")]
		public CheckBoxLook CheckBox { get; private set; }
		[Category("Appearance")]
		public CheckBoxButtonLook CheckBoxButton { get; private set; }
		[Category("Appearance")]
		public MenuLook MenuItem { get; private set; }
		[Category("Appearance")]
		public ToolStripLook ToolStrip { get; private set; }
		[Category("Appearance")]
		public PropertyGridLook PropertyGrid { get; private set; }
		[Category("Appearance")]
		public ScrollBarLook ScrollBar { get; private set; }
		

		private sealed class PaletteLink
		{
			public object Look;
			public PropertyInfo Property;
			public string Name;
		}

		// Look properties that were loaded from a palette name. They follow
		// palette changes in the editor and are saved as that name again.
		private readonly List<PaletteLink> _paletteLinks = new List<PaletteLink>();

		private CustomThemeTemplate()
		{
			Name = "Dark Theme";
			Palette = new Palette();
			Other = new OtherLook();
			Control = new ControlLook();
			Form = new ControlLook();
			Button = new ButtonLook();
			TreeView = new TreeViewLook();
			RichTextBox = new RichTextBoxLook();
			LinkLabel = new LinkLabelLook();
			ListView = new ListViewLook();
			TabControl = new TabControlLook();
			SecureTextBox = new ControlLook();
			CheckBox = new CheckBoxLook();
			CheckBoxButton = new CheckBoxButtonLook();
			MenuItem = new MenuLook();
			ToolStrip = new ToolStripLook();
			PropertyGrid = new PropertyGridLook();
			ScrollBar = new ScrollBarLook();
		}

		public CustomThemeTemplate(IniFile iniFile) : this(iniFile, Color.Empty)
		{
		}

		// systemAccent: the Windows accent color, or Color.Empty for the
		// theme's own colors.
		public CustomThemeTemplate(IniFile iniFile, Color systemAccent) : this()
		{
			var themeSection = iniFile.GetSection("KeePass-DarkMode");
			if (themeSection.ContainsKey("Name"))
				Name = themeSection["Name"];

			var paletteSection = iniFile.GetSection("Palette");
			Palette = new Palette(paletteSection);
			// Themes without an explicit "Accent" key stay untouched (see
			// ApplyAccent) - the shipped Okabe-Ito/high-contrast palettes rely
			// on that to keep their deliberate Link/selection colors.
			if (!systemAccent.IsEmpty)
				Palette.SetColor("Accent", systemAccent);
			ApplyAccent(Palette);
			Palette.ColorChanged += HandlePaletteColorChanged;

			var otherSection = iniFile.GetSection("Other");
			LoadLook(otherSection, Palette, Other);

			var controlSection = iniFile.GetSection("Control");
			LoadLook(controlSection, Palette, Control);

			var formSection = iniFile.GetSection("Form");
			LoadLook(formSection, Palette, Form);

			var buttonSection = iniFile.GetSection("Button");
			LoadLook(buttonSection, Palette, Button);

			var treeViewSection = iniFile.GetSection("TreeView");
			LoadLook(treeViewSection, Palette, TreeView);

			var richTextBoxSection = iniFile.GetSection("RichTextBox");
			LoadLook(richTextBoxSection, Palette, RichTextBox);

			var linkLabelSection = iniFile.GetSection("LinkLabel");
			LoadLook(linkLabelSection, Palette, LinkLabel);

			var listViewSection = iniFile.GetSection("ListView");
			LoadLook(listViewSection, Palette, ListView);
			
			var tabControlSection = iniFile.GetSection("TabControl");
			LoadLook(tabControlSection, Palette, TabControl);

			var secureTextBoxSection = iniFile.GetSection("SecureTextBox");
			LoadLook(secureTextBoxSection, Palette, SecureTextBox);

			var checkBoxSection = iniFile.GetSection("CheckBox");
			LoadLook(checkBoxSection, Palette, CheckBox);

			var checkBoxButtonSection = iniFile.GetSection("CheckBoxButton");
			LoadLook(checkBoxButtonSection, Palette, CheckBoxButton);

			var menuItemSection = iniFile.GetSection("MenuItem");
			LoadLook(menuItemSection, Palette, MenuItem);
			
			var toolStripSection = iniFile.GetSection("ToolStrip");
			LoadLook(toolStripSection, Palette, ToolStrip);		

			var propertyGridSection = iniFile.GetSection("PropertyGrid");
			LoadLook(propertyGridSection, Palette, PropertyGrid);		

			var scrollBarSection = iniFile.GetSection("ScrollBar");
			LoadLook(scrollBarSection, Palette, ScrollBar);		
		}

		// Optional [Palette] key "Accent": one color that drives the interactive
		// highlights. Themes without it are untouched (backward compatible).
		public static void ApplyAccent(Palette palette)
		{
			if (!palette.HasColor("Accent"))
				return;

			var accent = palette.GetColor("Accent");
			var text = palette.HasColor("ControlText") ? palette.GetColor("ControlText") : Color.White;
			var back = palette.HasColor("Control") ? palette.GetColor("Control") : Color.Black;

			// Very dark or very bright accents are shifted until links and
			// selected text are readable. Menu text adapts in the renderer.
			palette.SetColor("Link", ColorUtil.EnsureContrast(accent, back, text));
			palette.SetColor("ToolStripHighlight", accent);

			// Selection backgrounds need to keep white text readable - darken a bit.
			palette.SetColor("TreeViewHighlight", ColorUtil.EnsureContrast(
				Color.FromArgb(accent.R * 3 / 4, accent.G * 3 / 4, accent.B * 3 / 4), text, back));
		}

		private void HandlePaletteColorChanged(string name, Color oldColor, Color newColor)
		{
			foreach (var link in _paletteLinks)
			{
				// A property the user changed individually keeps its own color.
				if (link.Name == name &&
				    ((Color) link.Property.GetValue(link.Look, null)).ToArgb() == oldColor.ToArgb())
					link.Property.SetValue(link.Look, newColor, null);
			}

			if (name == "Accent")
				ApplyAccent(Palette);
		}

		private void LoadLook<T>(Dictionary<string, string> controlSection, Palette palette, T look)
		{
			var properties = look.GetType().GetProperties();
			foreach (var property in properties)
			{
				string value;
				if (!controlSection.TryGetValue(property.Name, out value))
					continue;

				if (string.IsNullOrEmpty(value))
					continue;

				if (property.PropertyType == typeof(bool))
					property.SetValue(look, bool.Parse(value), null);
				
				if (property.PropertyType == typeof(Color))
				{
					property.SetValue(look, palette.GetColor(value), null);
					if (palette.HasColor(value))
						_paletteLinks.Add(new PaletteLink { Look = look, Property = property, Name = value });
				}

				if (property.PropertyType == typeof(FlatStyle))
					property.SetValue(look, Enum.Parse(typeof(FlatStyle), value, true), null);

				if (property.PropertyType == typeof(BorderStyle))
					property.SetValue(look, Enum.Parse(typeof(BorderStyle), value, true), null);

				if (property.PropertyType == typeof(ContentAlignment))
					property.SetValue(look, Enum.Parse(typeof(ContentAlignment), value, true), null);

				if (property.PropertyType == typeof(string))
					property.SetValue(look, value, null);
			}
		}
		
		public IniFile GetIniFile()
		{
			var iniFile = new IniFile();
			
			var section = iniFile.AddSection("KeePass-DarkMode");
			section.Add("Name", Name);

			SavePalette(iniFile, Palette);
			SaveLook(iniFile, "Other", Other);
			SaveLook(iniFile, "Control", Control);
			SaveLook(iniFile, "Form", Form);
			SaveLook(iniFile, "Button", Button);
			SaveLook(iniFile, "TreeView", TreeView);
			SaveLook(iniFile, "RichTextBox", RichTextBox);
			SaveLook(iniFile, "LinkLabel", LinkLabel);
			SaveLook(iniFile, "ListView", ListView);
			SaveLook(iniFile, "TabControl", TabControl);
			SaveLook(iniFile, "SecureTextBox", SecureTextBox);
			SaveLook(iniFile, "CheckBox", CheckBox);
			SaveLook(iniFile, "CheckBoxButton", CheckBoxButton);
			SaveLook(iniFile, "MenuItem", MenuItem);
			SaveLook(iniFile, "ToolStrip", ToolStrip);
			SaveLook(iniFile, "PropertyGrid", PropertyGrid);
			SaveLook(iniFile, "ScrollBar", ScrollBar);

			return iniFile;
		}

		private void SavePalette(IniFile iniFile, Palette palette)
		{
			var section = iniFile.AddSection("Palette");
			foreach (var pair in palette.GetColorsByName())
			{
				section.Add(pair.Key, GetColorTextValue(pair.Value));
			}
		}

		private void SaveLook<T>(IniFile iniFile, string sectionName, T look)
		{
			var properties = look.GetType().GetProperties();
			var section = iniFile.AddSection(sectionName);
			foreach (var property in properties)
			{
				var value = property.GetValue(look, null) ?? string.Empty;
				var textValue = value.ToString();
				if (property.PropertyType == typeof(Color))
					textValue = GetLinkedName(look, property, (Color) value) ?? GetColorTextValue((Color) value);
					
				section.Add(property.Name, textValue);
			}
		}

		private string GetLinkedName(object look, PropertyInfo property, Color value)
		{
			foreach (var link in _paletteLinks)
			{
				if (ReferenceEquals(link.Look, look) && link.Property.Name == property.Name)
					return Palette.GetColor(link.Name).ToArgb() == value.ToArgb() ? link.Name : null;
			}
			return null;
		}

		private string GetColorTextValue(Color value)
		{
			return value == Color.Empty ? "" : string.Format("({0}, {1}, {2})", value.R, value.G, value.B);
		}
	}
}