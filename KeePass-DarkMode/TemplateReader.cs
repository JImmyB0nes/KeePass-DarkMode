using System;
using System.Collections.Generic;
using System.IO;
using KeePass;
using KeePass.App;
using KeePassDarkMode.Theme;

namespace KeePassDarkMode
{
	public static class TemplateReader
	{
		public const string DefaultTemplatePath = "KeePassDarkMode.Resources.DarkTheme.ini";

		// Theme resources embedded in the assembly. Kept as an explicit list so the
		// options list does not depend on MSBuild's resource naming (which can
		// change between builds or toolsets).
		private static readonly string[] EmbeddedTemplateResources =
		{
			"KeePassDarkMode.Resources.DarkTheme.ini",
			"KeePassDarkMode.Resources.DarkThemeWin11.ini",
			"KeePassDarkMode.Resources.DarkThemeDracula.ini",
			"KeePassDarkMode.Resources.DarkThemeColorblind.ini",
			"KeePassDarkMode.Resources.DarkThemeHighContrast.ini"
		};

		internal static IniFile GetDefaultTemplate()
		{
			return GetFromResources(DefaultTemplatePath);
		}
		
		internal static List<TemplateFile> GetTemplatesFromResources()
		{
			var result = new List<TemplateFile>();
			foreach (var resourceName in EmbeddedTemplateResources)
			{
				var resourceStream = typeof(TemplateReader).Assembly.GetManifestResourceStream(resourceName);
				if (resourceStream == null)
					continue;

				using (var sr = new StreamReader(resourceStream))
				{
					var templateName = GetTemplateName(sr);
					if (templateName == null)
						continue;

					var template = new TemplateFile();
					template.Name = templateName;
					template.Path = resourceName;
					result.Add(template);
				}
			}

			return result;
		}

		private static string GetTemplateName(StreamReader streamReader)
		{
			try
			{
				var iniFile = new IniFile(streamReader);
				var themeSection = iniFile.GetSection("KeePass-DarkMode");
				return themeSection.ContainsKey("Name") ? themeSection["Name"] : null;
			}
			catch (Exception)
			{
				return null;
			}
		}
		
		internal static List<TemplateFile> GetTemplatesFromPluginsDir()
		{
			var result = new List<TemplateFile>();
			var templateDir = GetTemplatesDir();
			if (!Directory.Exists(templateDir))
				return result;
			
			string[] files;
			try
			{
				files = Directory.GetFiles(templateDir, "*.ini");
			}
			catch (Exception)
			{
				return result;
			}

			// A .ini shipped next to the plgx (or duplicated by an update) must not
			// appear twice in the options list: skip files whose theme name matches
			// an embedded theme, and drop duplicate file entries by name.
			var embeddedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (var resourceName in EmbeddedTemplateResources)
			{
				var embeddedName = GetEmbeddedTemplateName(resourceName);
				if (embeddedName != null)
					embeddedNames.Add(embeddedName);
			}

			var addedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (var file in files)
			{
				// One locked or unreadable .ini (e.g. another plugin's config)
				// must not break the whole options page.
				try
				{
					using (var sr = File.OpenText(file))
					{
						var templateName = GetTemplateName(sr);
						if (templateName == null)
							continue;

						if (embeddedNames.Contains(templateName))
							continue;

						if (!addedNames.Add(templateName))
							continue;

						var template = new TemplateFile();
						template.Name = templateName;
						template.Path = "file:" + Path.GetFileName(file);
						result.Add(template);
					}
				}
				catch (Exception)
				{
					// Skip this file.
				}
			}

			return result;
		}

		private static string GetEmbeddedTemplateName(string resourceName)
		{
			try
			{
				var resourceStream = typeof(TemplateReader).Assembly.GetManifestResourceStream(resourceName);
				if (resourceStream == null)
					return null;

				using (var sr = new StreamReader(resourceStream))
					return GetTemplateName(sr);
			}
			catch (Exception)
			{
				return null;
			}
		}

		public static string GetTemplatesDir()
		{
			var exeLocation = Path.GetDirectoryName(typeof(Program).Assembly.Location);
			return Path.Combine(exeLocation, AppDefs.PluginsDir);
		}
		
		private static IniFile GetFromFile(string fileName)
		{
			var filePath = fileName;
			if (!Path.IsPathRooted(filePath))
			{
				filePath = Path.Combine(GetTemplatesDir(), fileName);
			}
			
			if (!File.Exists(filePath))
				return null;

			try
			{
				using (var sr = File.OpenText(filePath))
					return new IniFile(sr);
			}
			catch (Exception)
			{
				return null;
			}
		}

		private static IniFile GetFromResources(string resourceName)
		{
			try
			{
				var stream = typeof(TemplateReader).Assembly.GetManifestResourceStream(resourceName);
				using (var sr = new StreamReader(stream))
				{
					return new IniFile(sr);
				}
			}
			catch (Exception)
			{
				return null;
			}
		}

		internal static IniFile Get(string templatePath)
		{
			return templatePath.StartsWith("file:")
				? GetFromFile(templatePath.Substring("file:".Length))
				: GetFromResources(templatePath);
		}

		internal static string GetTemplateName(string templatePath)
		{
			var iniFile = Get(templatePath);
			if (iniFile == null)
				return null;
			
			var themeSection = iniFile.GetSection("KeePass-DarkMode");
			return themeSection.ContainsKey("Name") ? themeSection["Name"] : null;
		}
	}
}