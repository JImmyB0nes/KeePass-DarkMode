using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.IO;
using System.Windows.Forms;
using KeePass.Util;
using KeePassLib.Utility;
using KeePassDarkMode.Options;
using KeePassDarkMode.Theme;

namespace KeePassDarkMode.Editor
{
	public partial class TemplateEditorForm : Form
	{
		private static TemplateEditorForm _instance;
		
		public static TemplateEditorForm Instance
		{
			get { return _instance; }
		}
		
		public event EventHandler PreviewButtonClick
		{
			add { previewButton.Click += value; }
			remove { previewButton.Click -= value; }
		}	
		
		private readonly DarkModeOptions _options;
		private readonly string _template;
		private readonly string _tempFileName;

		private CustomThemeTemplate _customTheme;
		private bool _previewMode;

		static TemplateEditorForm()
		{
			TypeDescriptor.AddAttributes(typeof(Color), new TypeConverterAttribute(typeof(ColorConverter)));
			TypeDescriptor.AddAttributes(typeof(Color), new EditorAttribute(typeof(ColorEditor), typeof(UITypeEditor)));
			TypeDescriptor.AddAttributes(typeof(Color), new DefaultValueAttribute(typeof(Color), "Empty"));
			TypeDescriptor.AddAttributes(typeof(FlatStyle), new DefaultValueAttribute(FlatStyle.Flat));
			TypeDescriptor.AddAttributes(typeof(BorderStyle), new DefaultValueAttribute(BorderStyle.None));
		}
		
		private TemplateEditorForm(CustomThemeTemplate customTheme, DarkModeOptions options)
		{
			_customTheme = customTheme;
			_options = options;
			_template = options.Template;
			_tempFileName = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

			InitializeComponent();

			propertyGrid.SelectedObject = _customTheme;
			// A palette change also updates every property that uses the color.
			propertyGrid.PropertyValueChanged += (s, e) => propertyGrid.Refresh();

			Closed += HandleClosed;
		}

		private void HandleClosed(object sender, EventArgs e)
		{
			if (_previewMode)
			{
				_options.Template = _template;
			}

			// Preview writes a temp ini that nobody else cleans up.
			try
			{
				if (File.Exists(_tempFileName))
					File.Delete(_tempFileName);
			}
			catch (Exception)
			{
				// Locked or already gone - leave it for the OS temp cleanup.
			}

			_instance = null;
		}

		private void HandleLoadButtonClick(object sender, EventArgs e)
		{
			using (var fileDialog = new OpenFileDialog())
			{
				fileDialog.DefaultExt = "ini";
				fileDialog.Filter = @"KeePass-DarkMode template (*.ini)|*.ini";
				fileDialog.InitialDirectory = TemplateReader.GetTemplatesDir();
				if (fileDialog.ShowDialog() == DialogResult.OK)
				{
					var templatePath = "file:" + fileDialog.FileName;
					var template = TemplateReader.Get(templatePath);
					CustomThemeTemplate loaded = null;
					if (template != null && TemplateReader.GetTemplateName(templatePath) != null)
					{
						try
						{
							loaded = new CustomThemeTemplate(template);
						}
						catch (Exception)
						{
							loaded = null;
						}
					}

					if (loaded == null)
					{
						MessageService.ShowWarning("Unable to load template from file:", fileDialog.FileName);
						return;
					}
					
					_customTheme = loaded;
					propertyGrid.SelectedObject = _customTheme;
					_previewMode = false;
				}
			}		
		}

		private void HandleSaveButtonClick(object sender, EventArgs e)
		{
			using (var fileDialog = new SaveFileDialog())
			{
				fileDialog.DefaultExt = "ini";
				fileDialog.Filter = @"KeePass-DarkMode template (*.ini)|*.ini";
				fileDialog.InitialDirectory = TemplateReader.GetTemplatesDir();
				if (fileDialog.ShowDialog() == DialogResult.OK)
				{
					var iniFile = _customTheme.GetIniFile();
					if (!TrySave(iniFile, fileDialog.FileName))
						return;
					_options.Template = _template;
					_options.Template = "file:" + fileDialog.FileName;
					_previewMode = false;
					Close();
				}
			}
		}

		private void HandlePreviewButtonClick(object sender, EventArgs e)
		{
			const string previewSuffix = "(preview)";
			var name = _customTheme.Name;
			if (!_customTheme.Name.EndsWith(previewSuffix))
				_customTheme.Name += " " + previewSuffix;
			
			var iniFile = _customTheme.GetIniFile();
			_customTheme.Name = name;
			if (!TrySave(iniFile, _tempFileName))
				return;
			_options.Template = _template;
			_options.Template = "file:" + _tempFileName;
			
			_previewMode = true;
		}

		// The plugins folder below Program Files is usually not writable
		// without admin rights - report it instead of crashing the dialog.
		private static bool TrySave(Theme.IniFile iniFile, string path)
		{
			try
			{
				iniFile.SaveFile(path);
				return true;
			}
			catch (Exception ex)
			{
				MessageService.ShowWarning("Unable to save template:", path, ex.Message);
				return false;
			}
		}

		public static TemplateEditorForm Create(DarkModeOptions options)
		{
			if (_instance != null)
				return _instance;
			
			var iniFile = TemplateReader.Get(options.Template);
			CustomThemeTemplate theme = null;
			if (iniFile != null)
			{
				try
				{
					theme = new CustomThemeTemplate(iniFile);
				}
				catch (Exception)
				{
					theme = null;
				}
			}

			if (theme == null)
			{
				MessageService.ShowWarning("Unable to load template:", options.Template);
				return null;
			}

			_instance = new TemplateEditorForm(theme, options);
			return _instance;
		}
	}
}