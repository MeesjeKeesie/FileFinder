using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Imaging;

namespace FileFinder.Models
{
	public class FileCategory
	{
		public string Name { get; set; } = "";
		public List<FileExtension> Extensions { get; set; } = new();
		public bool IsExpanded { get; set; } = true;
		public bool IsAllChecked { get; set; } = false;
	}

	public class FileExtension
	{
		public string Extension { get; set; } = "";
		public string DisplayName { get; set; } = "";
		public bool IsChecked { get; set; } = false;
	}

	public class FileResult
	{
		public string FileName { get; set; } = "";
		public string FileType { get; set; } = "";
		public string FileSize { get; set; } = "";
		public string FilePath { get; set; } = "";
		public string FullPath { get; set; } = "";
		public long FileSizeBytes { get; set; } = 0;
		public string FallbackGlyph { get; set; } = "\uE8A5";

		private BitmapImage? _iconImage;
		public BitmapImage? IconImage
		{
			get => _iconImage;
			set
			{
				_iconImage = value;
				// Herbereken visibility wanneer icoon wordt gezet
				IconVisibility = value != null ? Visibility.Visible : Visibility.Collapsed;
				FallbackVisibility = value == null ? Visibility.Visible : Visibility.Collapsed;
			}
		}

		// Direct bruikbaar in XAML zonder converter
		public Visibility IconVisibility { get; private set; } = Visibility.Collapsed;
		public Visibility FallbackVisibility { get; private set; } = Visibility.Visible;
	}
}