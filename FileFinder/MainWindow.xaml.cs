using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FileFinder.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace FileFinder
{
	public sealed partial class MainWindow : Window
	{
		private readonly MainViewModel _viewModel = new();

		public MainWindow()
		{
			this.InitializeComponent();

			this.ExtendsContentIntoTitleBar = true;
			this.SetTitleBar(AppTitleBar);

			var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
			var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd);
			var appWindow = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(windowId);
			appWindow.Resize(new Windows.Graphics.SizeInt32(1200, 800));

			FileListView.ItemsSource = _viewModel.FileResults;

			// Laad schijven dynamisch
			LoadDrives();

			// Luister naar statusupdates
			_viewModel.PropertyChanged += ViewModel_PropertyChanged;
		}

		// ── Schijven laden ──────────────────────────────────────────
		private void LoadDrives()
		{
			foreach (var drive in DriveInfo.GetDrives()
						 .Where(d => d.IsReady && d.DriveType == DriveType.Fixed))
			{
				var label = string.IsNullOrWhiteSpace(drive.VolumeLabel)
					? drive.Name
					: $"{drive.VolumeLabel} ({drive.Name})";

				var cb = new CheckBox
				{
					Content = $"💾  {label}",
					Tag = drive.RootDirectory.FullName,
					IsChecked = true
				};
				DrivesPanel.Children.Add(cb);
			}
		}

		// ── Alle locaties checkbox ──────────────────────────────────
		private void AlleLocaties_Click(object sender, RoutedEventArgs e)
		{
			bool isChecked = ChkAlleLocaties.IsChecked == true;
			ChkDesktop.IsChecked = isChecked;
			ChkDocuments.IsChecked = isChecked;
			ChkDownloads.IsChecked = isChecked;
			ChkPictures.IsChecked = isChecked;
			ChkMusic.IsChecked = isChecked;
			ChkVideos.IsChecked = isChecked;

			foreach (var child in DrivesPanel.Children)
				if (child is CheckBox cb) cb.IsChecked = isChecked;
		}

		// ── Zoekknop ───────────────────────────────────────────────
		private async void SearchButton_Click(object sender, RoutedEventArgs e)
		{
			var extensions = GetCheckedExtensions();
			if (extensions.Count == 0)
			{
				var dialog = new ContentDialog
				{
					Title = "Geen filters geselecteerd",
					Content = "Selecteer minimaal één bestandstype in het filtermenu.",
					CloseButtonText = "OK",
					XamlRoot = this.Content.XamlRoot
				};
				await dialog.ShowAsync();
				return;
			}

			var locations = GetCheckedLocations();
			if (locations.Count == 0)
			{
				var dialog = new ContentDialog
				{
					Title = "Geen locaties geselecteerd",
					Content = "Selecteer minimaal één zoeklocatie.",
					CloseButtonText = "OK",
					XamlRoot = this.Content.XamlRoot
				};
				await dialog.ShowAsync();
				return;
			}

			SearchButton.IsEnabled = false;
			SearchProgressBar.Visibility = Visibility.Visible;
			CountBadge.Text = "...";

			await _viewModel.SearchFilesAsync(extensions, SearchBox.Text, locations);

			SearchProgressBar.Visibility = Visibility.Collapsed;
			CountBadge.Text = _viewModel.TotalFileCount.ToString("N0");
			SearchButton.IsEnabled = true;
		}

		// ── Locaties ophalen ───────────────────────────────────────
		private List<string> GetCheckedLocations()
		{
			var result = new List<string>();

			void AddIfExists(string? path)
			{
				if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
					result.Add(path);
			}

			if (ChkDesktop.IsChecked == true) AddIfExists(Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
			if (ChkDocuments.IsChecked == true) AddIfExists(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
			if (ChkDownloads.IsChecked == true) AddIfExists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
			if (ChkPictures.IsChecked == true) AddIfExists(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures));
			if (ChkMusic.IsChecked == true) AddIfExists(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic));
			if (ChkVideos.IsChecked == true) AddIfExists(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos));

			foreach (var child in DrivesPanel.Children)
			{
				if (child is CheckBox cb && cb.IsChecked == true && cb.Tag is string path)
					AddIfExists(path);
			}

			// Dedupliceer: verwijder schijfroots als een submap al geselecteerd is
			// (voorkom dubbelzoeken — de ViewModel zoekt toch recursief)
			return result.Distinct().ToList();
		}

		// ── Extensies ophalen ──────────────────────────────────────
		private List<string> GetCheckedExtensions()
		{
			var result = new List<string>();
			foreach (var item in CategoriePanel.Children)
			{
				if (item is not Expander expander) continue;
				if (expander.Content is not StackPanel subPanel) continue;
				foreach (var child in subPanel.Children)
					if (child is CheckBox cb && cb.IsChecked == true && cb.Content is string ext)
						result.Add(ext.ToLower());
			}
			return result;
		}

		// ── Categorie alles-selecteren ─────────────────────────────
		private void CategoryCheckBox_Click(object sender, RoutedEventArgs e)
		{
			if (sender is not CheckBox categoryCheckBox) return;
			var expander = FindParentExpander(categoryCheckBox);
			if (expander?.Content is not StackPanel panel) return;
			bool isChecked = categoryCheckBox.IsChecked == true;
			foreach (var child in panel.Children)
				if (child is CheckBox cb) cb.IsChecked = isChecked;
		}

		// ── Filters wissen ─────────────────────────────────────────
		private void ClearFilters_Click(object sender, RoutedEventArgs e)
		{
			foreach (var item in CategoriePanel.Children)
			{
				if (item is not Expander expander) continue;

				// Categorie-checkbox (zit in de header)
				if (expander.Header is Grid headerGrid)
					foreach (var hChild in headerGrid.Children)
						if (hChild is CheckBox hCb) hCb.IsChecked = false;

				// Child-checkboxen
				if (expander.Content is StackPanel panel)
					foreach (var child in panel.Children)
						if (child is CheckBox cb) cb.IsChecked = false;
			}
		}

		// ── ViewModel property updates → UI ───────────────────────
		private void ViewModel_PropertyChanged(object? sender,
			System.ComponentModel.PropertyChangedEventArgs e)
		{
			if (e.PropertyName == nameof(_viewModel.StatusText))
			{
				StatusBar.Text = _viewModel.StatusText;
				StatusLabel.Text = _viewModel.StatusText;
			}

			if (e.PropertyName == nameof(_viewModel.TotalSizeText))
			{
				TotalSizeLabel.Text = _viewModel.TotalSizeText;
			}
		}

		private static Expander? FindParentExpander(DependencyObject child)
		{
			var parent = VisualTreeHelper.GetParent(child);
			while (parent != null)
			{
				if (parent is Expander exp) return exp;
				parent = VisualTreeHelper.GetParent(parent);
			}
			return null;
		}

		private async void FileListView_DoubleTapped(object sender,
			Microsoft.UI.Xaml.Input.DoubleTappedRoutedEventArgs e)
		{
			if (FileListView.SelectedItem is not FileFinder.Models.FileResult file) return;

			try
			{
				// Open het bestand met het standaard programma
				var startInfo = new System.Diagnostics.ProcessStartInfo
				{
					FileName = file.FullPath,
					UseShellExecute = true
				};
				System.Diagnostics.Process.Start(startInfo);
			}
			catch (Exception ex)
			{
				var dialog = new ContentDialog
				{
					Title = "Kan bestand niet openen",
					Content = $"Het bestand kon niet worden geopend:\n{ex.Message}",
					CloseButtonText = "OK",
					XamlRoot = this.Content.XamlRoot
				};
				await dialog.ShowAsync();
			}
		}

		private async void InfoButton_Click(object sender, RoutedEventArgs e)
		{
			var dialog = new ContentDialog
			{
				Title = "Over FileFinder",
				Content = new StackPanel
				{
					Spacing = 4,
					Children =
			{
				new TextBlock
				{
					Text = "Deze app is gemaakt door Mees Hendriks",
					TextWrapping = Microsoft.UI.Xaml.TextWrapping.Wrap
				},
				new TextBlock
				{
					Text = "© 2026 Rechten voorbehouden",
					Foreground = (Microsoft.UI.Xaml.Media.Brush)
						App.Current.Resources["TextFillColorSecondaryBrush"],
					Style = (Microsoft.UI.Xaml.Style)
						App.Current.Resources["CaptionTextBlockStyle"]
				}
			}
				},
				CloseButtonText = "Sluiten",
				XamlRoot = this.Content.XamlRoot
			};

			await dialog.ShowAsync();
		}
	}
}