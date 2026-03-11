using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using FileFinder.Models;
using FileFinder.Helpers;

namespace FileFinder.ViewModels
{
	public class MainViewModel : INotifyPropertyChanged
	{
		private int _totalFileCount = 0;
		public int TotalFileCount
		{
			get => _totalFileCount;
			set { _totalFileCount = value; OnPropertyChanged(); }
		}

		private string _statusText = "Klaar om te zoeken";
		public string StatusText
		{
			get => _statusText;
			set { _statusText = value; OnPropertyChanged(); }
		}

		private string _totalSizeText = "";
		public string TotalSizeText
		{
			get => _totalSizeText;
			set { _totalSizeText = value; OnPropertyChanged(); }
		}

		private bool _isSearching = false;
		public bool IsSearching
		{
			get => _isSearching;
			set { _isSearching = value; OnPropertyChanged(); }
		}

		public ObservableCollection<FileResult> FileResults { get; set; } = new();

		public async Task SearchFilesAsync(List<string> extensions,
										   string nameFilter,
										   List<string> searchLocations)
		{
			IsSearching = true;
			FileResults.Clear();
			TotalFileCount = 0;
			TotalSizeText = "";
			StatusText = "Bezig met zoeken...";

			int found = 0;

			await Task.Run(() =>
			{
				foreach (var location in searchLocations)
					SearchDirectory(location, extensions, nameFilter, ref found);
			});

			TotalFileCount = found;
			StatusText = $"{found} bestanden weergegeven";

			long totalBytes = FileResults.Sum(f => f.FileSizeBytes);
			TotalSizeText = "Totale grootte: " + FormatSize(totalBytes);

			IsSearching = false;

			// Laad Shell-icoontjes in batches na het zoeken
			StatusText = "Icoontjes laden...";
			var results = FileResults.ToList();
			const int batchSize = 30;

			for (int i = 0; i < results.Count; i += batchSize)
			{
				var batch = results.Skip(i).Take(batchSize);
				await Task.WhenAll(batch.Select(async fileResult =>
				{
					var icon = await FileIconHelper.GetFileIconAsync(fileResult.FullPath);
					if (icon != null)
						fileResult.IconImage = icon;
				}));
				StatusText = $"Icoontjes laden... {Math.Min(i + batchSize, results.Count)}/{results.Count}";
			}

			StatusText = $"{found} bestanden weergegeven";
		}

		private void SearchDirectory(string path, List<string> extensions,
									 string nameFilter, ref int found)
		{
			try
			{
				var skipFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
				{
					"Windows", "System Volume Information", "$Recycle.Bin",
					"ProgramData", "Recovery", "Config.Msi"
				};

				var dirInfo = new DirectoryInfo(path);

				if (path != dirInfo.Root.FullName)
				{
					var attrs = dirInfo.Attributes;
					if (attrs.HasFlag(FileAttributes.System)) return;
					if (skipFolders.Contains(dirInfo.Name)) return;
				}

				foreach (var ext in extensions)
				{
					IEnumerable<FileInfo> files;
					try
					{
						files = dirInfo.EnumerateFiles($"*{ext}",
									SearchOption.TopDirectoryOnly);
					}
					catch { continue; }

					foreach (var file in files)
					{
						try
						{
							if (!string.IsNullOrWhiteSpace(nameFilter) &&
								!file.Name.Contains(nameFilter,
									StringComparison.OrdinalIgnoreCase))
								continue;

							var result = new FileResult
							{
								FileName = file.Name,
								FileType = GetFileType(file.Extension),
								FileSize = FormatSize(file.Length),
								FileSizeBytes = file.Length,
								FilePath = file.DirectoryName ?? "",
								FullPath = file.FullName,
								FallbackGlyph = FileIconHelper.GetFallbackGlyph(file.Extension)
							};

							App.MainDispatcher?.TryEnqueue(() =>
							{
								FileResults.Add(result);
							});

							found++;
						}
						catch { }
					}
				}

				IEnumerable<string> subDirs;
				try { subDirs = Directory.EnumerateDirectories(path); }
				catch { return; }

				foreach (var subDir in subDirs)
					SearchDirectory(subDir, extensions, nameFilter, ref found);
			}
			catch { }
		}

		private static string GetFileType(string extension) => extension.ToUpper() switch
		{
			".JPG" or ".JPEG" => "JPG Afbeelding",
			".PNG" => "PNG Afbeelding",
			".GIF" => "GIF Afbeelding",
			".BMP" => "BMP Afbeelding",
			".WEBP" => "WEBP Afbeelding",
			".SVG" => "SVG Afbeelding",
			".TIFF" => "TIFF Afbeelding",
			".ICO" => "ICO Afbeelding",
			".HEIC" => "HEIC Afbeelding",
			".RAW" => "RAW Afbeelding",
			".MP4" => "MP4 Video",
			".MKV" => "MKV Video",
			".AVI" => "AVI Video",
			".MOV" => "MOV Video",
			".WMV" => "WMV Video",
			".FLV" => "FLV Video",
			".WEBM" => "WEBM Video",
			".M4V" => "M4V Video",
			".MPEG" => "MPEG Video",
			".3GP" => "3GP Video",
			".MP3" => "MP3 Audio",
			".WAV" => "WAV Audio",
			".FLAC" => "FLAC Audio",
			".AAC" => "AAC Audio",
			".OGG" => "OGG Audio",
			".WMA" => "WMA Audio",
			".M4A" => "M4A Audio",
			".OPUS" => "OPUS Audio",
			".PDF" => "PDF Document",
			".DOCX" => "Word Document",
			".DOC" => "Word Document",
			".XLSX" => "Excel Bestand",
			".XLS" => "Excel Bestand",
			".PPTX" => "PowerPoint",
			".PPT" => "PowerPoint",
			".TXT" => "Tekstbestand",
			".CSV" => "CSV Bestand",
			".ODT" => "ODT Document",
			".RTF" => "RTF Document",
			".ZIP" => "ZIP Archief",
			".RAR" => "RAR Archief",
			".7Z" => "7Z Archief",
			".TAR" => "TAR Archief",
			".GZ" => "GZ Archief",
			".ISO" => "ISO Schijfimage",
			".EXE" => "Uitvoerbaar",
			".MSI" => "Installatiepakket",
			".BAT" => "Batchbestand",
			".CMD" => "Opdrachtbestand",
			".PS1" => "PowerShell Script",
			".DLL" => "DLL Bibliotheek",
			_ => extension.ToUpper() + " Bestand"
		};

		private static string FormatSize(long bytes)
		{
			if (bytes >= 1_073_741_824)
				return $"{bytes / 1_073_741_824.0:F1} GB";
			if (bytes >= 1_048_576)
				return $"{bytes / 1_048_576.0:F1} MB";
			if (bytes >= 1_024)
				return $"{bytes / 1_024.0:F0} KB";
			return $"{bytes} B";
		}

		public event PropertyChangedEventHandler? PropertyChanged;
		protected void OnPropertyChanged([CallerMemberName] string? name = null)
			=> PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}
}