using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Media.Imaging;

namespace FileFinder.Helpers
{
	public static class FileIconHelper
	{
		[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
		private static extern IntPtr SHGetFileInfo(
			string pszPath, uint dwFileAttributes,
			ref SHFILEINFO psfi, uint cbSizeFileInfo, uint uFlags);

		[DllImport("user32.dll")]
		private static extern bool DestroyIcon(IntPtr hIcon);

		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		private struct SHFILEINFO
		{
			public IntPtr hIcon;
			public int iIcon;
			public uint dwAttributes;
			[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
			public string szDisplayName;
			[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
			public string szTypeName;
		}

		private const uint SHGFI_ICON = 0x100;
		private const uint SHGFI_SMALLICON = 0x001;
		private const uint SHGFI_USEFILEATTRIBUTES = 0x010;
		private const uint FILE_ATTRIBUTE_NORMAL = 0x080;

		public static async Task<BitmapImage?> GetFileIconAsync(string filePath)
		{
			try
			{
				byte[]? pngBytes = await Task.Run(() =>
				{
					var shfi = new SHFILEINFO();
					uint flags = SHGFI_ICON | SHGFI_SMALLICON;
					if (!File.Exists(filePath))
						flags |= SHGFI_USEFILEATTRIBUTES;

					var result = SHGetFileInfo(filePath, FILE_ATTRIBUTE_NORMAL,
						ref shfi, (uint)Marshal.SizeOf(shfi), flags);

					if (result == IntPtr.Zero || shfi.hIcon == IntPtr.Zero)
						return null;

					try
					{
						using var icon = System.Drawing.Icon.FromHandle(shfi.hIcon);
						using var bitmap = icon.ToBitmap();
						using var ms = new MemoryStream();
						bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
						return ms.ToArray();
					}
					finally
					{
						DestroyIcon(shfi.hIcon);
					}
				});

				if (pngBytes == null) return null;

				var tcs = new TaskCompletionSource<BitmapImage?>();

				App.MainDispatcher?.TryEnqueue(async () =>
				{
					try
					{
						var stream = new Windows.Storage.Streams.InMemoryRandomAccessStream();

						// Schrijf bytes zonder AsBuffer()
						using (var writer = new Windows.Storage.Streams.DataWriter(stream))
						{
							writer.WriteBytes(pngBytes);
							await writer.StoreAsync();
							writer.DetachStream();
						}

						stream.Seek(0);
						var bmp = new BitmapImage();
						await bmp.SetSourceAsync(stream);
						tcs.SetResult(bmp);
					}
					catch
					{
						tcs.SetResult(null);
					}
				});

				return await tcs.Task;
			}
			catch
			{
				return null;
			}
		}

		public static string GetFallbackGlyph(string extension) =>
			extension.ToLower() switch
			{
				".jpg" or ".jpeg" or ".png" or ".gif" or
				".bmp" or ".webp" or ".svg" or ".tiff" or
				".ico" or ".heic" or ".raw" => "\uEB9F",
				".mp4" or ".mkv" or ".avi" or ".mov" or
				".wmv" or ".flv" or ".webm" or ".m4v" or
				".mpeg" or ".3gp" => "\uE8B2",
				".mp3" or ".wav" or ".flac" or ".aac" or
				".ogg" or ".wma" or ".m4a" or ".opus" => "\uE8D6",
				".pdf" => "\uEA90",
				".docx" or ".doc" or ".odt" or ".rtf" => "\uE8A5",
				".xlsx" or ".xls" or ".csv" => "\uE9F9",
				".pptx" or ".ppt" => "\uE8A5",
				".txt" => "\uE8A5",
				".zip" or ".rar" or ".7z" or ".tar" or
				".gz" or ".bz2" or ".iso" => "\uED25",
				".exe" or ".msi" => "\uE756",
				".bat" or ".cmd" or ".ps1" or ".sh" => "\uE756",
				".cs" or ".cpp" or ".py" or ".js" or
				".ts" or ".html" or ".css" or ".json" or
				".xml" or ".sql" or ".php" or ".java" => "\uE943",
				".dll" => "\uE9F5",
				_ => "\uE8A5"
			};
	}
}