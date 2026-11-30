using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Jump_Bruteforcer
{
    public partial class HitboxEditorWindow : Window
    {
        private const string HitboxDir = "hitboxes";
        private const string DefaultDir = "hitboxes_default";

        public event Action? HitboxesChanged;

        public HitboxEditorWindow()
        {
            InitializeComponent();
            ApplyLanguage();
            EnsureDefaults();
            RefreshList();
        }

        private void ApplyLanguage()
        {
            Title = Localization.Get("HitboxEditorTitle");
            BtnChange.Content = Localization.Get("Change");
            BtnRestoreOne.Content = Localization.Get("RestoreDefault");
            BtnRestoreAll.Content = Localization.Get("RestoreAll");
            BtnClose.Content = Localization.Get("Close");
            ApplyZoom();
        }

        private void EnsureDefaults()
        {
            if (!Directory.Exists(HitboxDir)) return;
            if (Directory.Exists(DefaultDir)) return;
            Directory.CreateDirectory(DefaultDir);
            foreach (var file in Directory.GetFiles(HitboxDir, "*.png"))
            {
                File.Copy(file, Path.Combine(DefaultDir, Path.GetFileName(file)), true);
            }
        }

        private void RefreshList()
        {
            string? selected = HitboxList.SelectedItem as string;
            HitboxList.Items.Clear();
            foreach (var name in Map.GetHitboxFileNames())
            {
                HitboxList.Items.Add(name);
            }
            if (selected != null && HitboxList.Items.Contains(selected))
                HitboxList.SelectedItem = selected;
            else if (HitboxList.Items.Count > 0)
                HitboxList.SelectedIndex = 0;
        }

        private void HitboxList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (HitboxList.SelectedItem is not string name) 
            {
                PreviewImage.Source = null;
                return;
            }
            string path = Path.Combine(HitboxDir, name + ".png");
            if (!File.Exists(path)) return;

            // Load via stream so the file is not locked and cache is bypassed
            try
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.StreamSource = fs;
                bmp.EndInit();
                bmp.Freeze();
                PreviewImage.Source = bmp;
                ApplyZoom();
            }
            catch
            {
                PreviewImage.Source = null;
            }
        }

        private void BtnChange_Click(object sender, RoutedEventArgs e)
        {
            if (HitboxList.SelectedItem is not string name)
            {
                MessageBox.Show(Localization.Get("SelectHitboxFirst"), Localization.Get("HitboxEditorTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dlg = new OpenFileDialog
            {
                Filter = "PNG images|*.png|All images|*.png;*.jpg;*.jpeg;*.bmp",
                Title = Localization.Format("SelectNewImageTitle", name)
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                string dest = Path.Combine(HitboxDir, name + ".png");
                File.Copy(dlg.FileName, dest, true);
                Map.ReloadHitboxes();
                RefreshPreview();
                HitboxesChanged?.Invoke();
            }
            catch (Exception ex)
            {
                MessageBox.Show(Localization.Format("ReplaceFailed", ex.Message), Localization.Get("ErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshPreview()
        {
            PreviewImage.Source = null;
            HitboxList_SelectionChanged(null!, null!);
        }

        private void BtnRestoreOne_Click(object sender, RoutedEventArgs e)
        {
            if (HitboxList.SelectedItem is not string name)
            {
                MessageBox.Show(Localization.Get("SelectHitboxFirst"), Localization.Get("HitboxEditorTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            string src = Path.Combine(DefaultDir, name + ".png");
            if (!File.Exists(src))
            {
                MessageBox.Show(Localization.Get("NoDefaults"), Localization.Get("WarningTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (MessageBox.Show(Localization.Format("ConfirmRestoreOne", name), Localization.Get("ConfirmTitle"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            try
            {
                File.Copy(src, Path.Combine(HitboxDir, name + ".png"), true);
                Map.ReloadHitboxes();
                RefreshPreview();
                HitboxesChanged?.Invoke();
            }
            catch (Exception ex)
            {
                MessageBox.Show(Localization.Format("RestoreFailed", ex.Message), Localization.Get("ErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnRestoreAll_Click(object sender, RoutedEventArgs e)
        {
            if (!Directory.Exists(DefaultDir))
            {
                MessageBox.Show(Localization.Get("NoDefaults"), Localization.Get("WarningTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (MessageBox.Show(Localization.Get("ConfirmRestore"), Localization.Get("ConfirmTitle"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                foreach (var file in Directory.GetFiles(DefaultDir, "*.png"))
                {
                    string dest = Path.Combine(HitboxDir, Path.GetFileName(file));
                    File.Copy(file, dest, true);
                }
                Map.ReloadHitboxes();
                RefreshPreview();
                HitboxesChanged?.Invoke();
            }
            catch (Exception ex)
            {
                MessageBox.Show(Localization.Format("RestoreFailed", ex.Message), Localization.Get("ErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private int _zoomLevel = 1;
        private static readonly int[] ZoomSteps = { 1, 2, 4, 8, 12 };

        private void ApplyZoom()
        {
            PreviewScale.ScaleX = _zoomLevel;
            PreviewScale.ScaleY = _zoomLevel;
            LblZoom.Text = _zoomLevel + "×";
            RenderOptions.SetBitmapScalingMode(PreviewImage, BitmapScalingMode.NearestNeighbor);
            int idx = Array.IndexOf(ZoomSteps, _zoomLevel);
            BtnZoomOut.IsEnabled = idx > 0;
            BtnZoomIn.IsEnabled = idx >= 0 && idx < ZoomSteps.Length - 1;
        }

        private void BtnZoomIn_Click(object sender, RoutedEventArgs e)
        {
            int idx = Array.IndexOf(ZoomSteps, _zoomLevel);
            if (idx >= 0 && idx < ZoomSteps.Length - 1)
            {
                _zoomLevel = ZoomSteps[idx + 1];
                ApplyZoom();
            }
        }

        private void BtnZoomOut_Click(object sender, RoutedEventArgs e)
        {
            int idx = Array.IndexOf(ZoomSteps, _zoomLevel);
            if (idx > 0)
            {
                _zoomLevel = ZoomSteps[idx - 1];
                ApplyZoom();
            }
        }

        private void PreviewImage_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.Delta > 0) BtnZoomIn_Click(sender, e);
            else BtnZoomOut_Click(sender, e);
            e.Handled = true;
        }

    }
}
