using Microsoft.Win32;
using System.Collections.Immutable;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Shapes;
using Jump_Bruteforcer.Properties;

namespace Jump_Bruteforcer
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private Search s;
        private uint heatMapIndex = 1;
        private bool _updatingLanguage;
        private string? _currentMapPath;
        private Map? _currentMap;
        private Task _collisionReady = Task.CompletedTask;
        private bool _paramsDirty;
        private bool _wrapDirty;
        private int _rebuildGeneration;
        private CancellationTokenSource? _searchCts;
        private bool _isSearching;
        private bool _hasHeatmap;
        private CancellationTokenSource? _heatmapCts;

        public MainWindow()
        {
            InitializeComponent();

            // used to force initialize hitboxes, a bit hacky for now but it's fine
            Map _ = new([]);

            s = new Search((200, 200), (300, 300), new CollisionMap(new Dictionary<(int, int), CollisionType>(), null));
            DataContext = s;

            AppSettings.Load();
            LoadLanguage();
            LoadPhysicsToUI();
            ChkWaterOffset.IsChecked = Player.UseWaterGravityOffset;
            AppSettings.Load();
            ChkAutoUpdateHeatmap.IsChecked = AppSettings.AutoUpdateHeatmap;
            ChkWrapH.IsChecked = AppSettings.WrapHorizontal;
            ChkWrapV.IsChecked = AppSettings.WrapVertical;
            MapWrap.Horizontal = AppSettings.WrapHorizontal;
            MapWrap.Vertical = AppSettings.WrapVertical;
        }

        private void LoadLanguage()
        {
            string lang = AppSettings.Language ?? "en";
            if (lang != "en" && lang != "zh") lang = "en";

            _updatingLanguage = true;
            foreach (ComboBoxItem item in ComboLanguage.Items)
            {
                if ((string)item.Tag == lang)
                {
                    ComboLanguage.SelectedItem = item;
                    break;
                }
            }
            _updatingLanguage = false;

            Localization.SetLanguage(lang);
            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            BtnImportMap.Content = Localization.Get("ImportMap");
            BtnStartSearch.Content = _isSearching ? Localization.Get("CancelSearch") : Localization.Get("StartSearch");
            BtnToggleHeatmap.Content = Localization.Get("ToggleHeatmap");
            ChkAutoUpdateHeatmap.Content = Localization.Get("AutoUpdateHeatmap");
            CopyMacroButton.Content = Localization.Get("CopyMacro");
            LblNodesVisited.Content = Localization.Get("NodesVisited");
            LblTimeTaken.Content = Localization.Get("TimeTaken");
            LblStartX.Content = Localization.Get("StartX");
            LblStartY.Content = Localization.Get("StartY");
            LblGoalX.Content = Localization.Get("GoalX");
            LblGoalY.Content = Localization.Get("GoalY");
            LblStartVSpeed.Content = Localization.Get("StartVSpeed");
            TabStartParams.Header = Localization.Get("TabStart");
            TabResults.Header = Localization.Get("TabResults");
            BtnEditHitboxes.Content = Localization.Get("EditHitboxes");
            ChkWaterOffset.Content = Localization.Get("WaterOffset");
            ChkGoalOverSpike.Content = Localization.Get("GoalOverSpike");
            ChkSnapSpike.Content = Localization.Get("SnapSpike");
            ChkWrapH.Content = Localization.Get("WrapH");
            ChkWrapV.Content = Localization.Get("WrapV");
            LblInitialGravity.Content = Localization.Get("InitialGravity");
            LblWalkSpeed.Content = Localization.Get("WalkSpeed");
            LblFirstJump.Content = Localization.Get("FirstJump");
            LblSecondJump.Content = Localization.Get("SecondJump");
            LblGravity.Content = Localization.Get("Gravity");
            LblMaxFall.Content = Localization.Get("MaxFall");
            LblMaxJumps.Content = Localization.Get("MaxJumps");
            BtnResetPhysics.Content = Localization.Get("ResetPhysics");
            RbGravityNormal.Content = Localization.Get("GravityNormal");
            RbGravityInverted.Content = Localization.Get("GravityInverted");
            s.RefreshLocalizedResult();
            UpdateButtonStates();
        }

        private void BoundParam_LostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is not TextBox box) return;
            var binding = box.GetBindingExpression(TextBox.TextProperty);
            if (binding == null) return;

            bool valid = box.Name switch
            {
                "TxtStartX" or "TxtGoalX" or "TxtGoalY" => int.TryParse(box.Text, out _),
                "TxtStartY" or "TxtStartVSpeed" => double.TryParse(box.Text, out _),
                _ => true
            };

            if (valid)
                binding.UpdateSource();
            binding.UpdateTarget();
        }

        private void LoadPhysicsToUI()
        {
            TxtWalkSpeed.Text = PhysicsParams.WalkSpeed.ToString();
            TxtFirstJump.Text = PhysicsParams.FirstJump.ToString();
            TxtSecondJump.Text = PhysicsParams.SecondJump.ToString();
            TxtGravity.Text = PhysicsParams.Gravity.ToString();
            TxtMaxFall.Text = PhysicsParams.MaxVSpeed.ToString();
            TxtMaxJumps.Text = PhysicsParams.MaxJumps.ToString();
        }

        private void PhysicsParam_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_isSearching)
            {
                _paramsDirty = true;
                return;
            }
            ApplyPhysicsFromUi();
        }

        private void ApplyPhysicsFromUi()
        {
            if (int.TryParse(TxtWalkSpeed.Text, out int walk) && walk > 0)
                PhysicsParams.WalkSpeed = walk;
            if (double.TryParse(TxtFirstJump.Text, out double fj) && fj > 0)
                PhysicsParams.FirstJump = fj;
            if (double.TryParse(TxtSecondJump.Text, out double sj) && sj > 0)
                PhysicsParams.SecondJump = sj;
            if (double.TryParse(TxtGravity.Text, out double g) && g > 0)
                PhysicsParams.Gravity = g;
            if (double.TryParse(TxtMaxFall.Text, out double mf) && mf > 0)
                PhysicsParams.MaxVSpeed = mf;
            if (int.TryParse(TxtMaxJumps.Text, out int mj))
                PhysicsParams.MaxJumps = mj;
            LoadPhysicsToUI();
        }

        private void BtnResetPhysics_Click(object sender, RoutedEventArgs e)
        {
            if (_isSearching)
            {
                _paramsDirty = true;
                TxtWalkSpeed.Text = PhysicsParams.DefaultWalkSpeed.ToString();
                TxtFirstJump.Text = PhysicsParams.DefaultFirstJump.ToString();
                TxtSecondJump.Text = PhysicsParams.DefaultSecondJump.ToString();
                TxtGravity.Text = PhysicsParams.DefaultGravity.ToString();
                TxtMaxFall.Text = PhysicsParams.DefaultMaxVSpeed.ToString();
                TxtMaxJumps.Text = PhysicsParams.DefaultMaxJumps.ToString();
                return;
            }
            PhysicsParams.ResetDefaults();
            LoadPhysicsToUI();
        }

        private void UpdateButtonStates()
        {
            CopyMacroButton.IsEnabled = !string.IsNullOrEmpty(s.Macro);
            BtnToggleHeatmap.IsEnabled = _hasHeatmap;
            ChkAutoUpdateHeatmap.IsEnabled = _isSearching;
        }

        private void ComboLanguage_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_updatingLanguage || ComboLanguage.SelectedItem is not ComboBoxItem item) return;

            string lang = (string)item.Tag;
            AppSettings.Language = lang;
            AppSettings.Save();
            Localization.SetLanguage(lang);
            ApplyLanguage();
        }

        private void ButtonSelectJMap_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog o = new()
            {
                DefaultExt = ".jmap",
                Filter = "map files|*.jmap;*.cmap;*.txt",
            };

            bool? result = o.ShowDialog();

            if (result == true)
            {
                string FileName = o.FileName;
                LabelFileName.Content = o.SafeFileName;
                _currentMapPath = FileName;

                LoadMapFromFile(FileName);
            }


        }

        private void LoadMapFromFile(string FileName)
        {
            // Importing a map cancels any in-progress search and resets UI state
            if (_isSearching)
            {
                _searchCts?.Cancel();
                _isSearching = false;
                StopAutoHeatmap();
                BtnStartSearch.Content = Localization.Get("StartSearch");
            }

            string Text = File.ReadAllText(FileName);
            string Extension = System.IO.Path.GetExtension(FileName);
            Map Map;
            try
            {
                Map = Parser.Parse(Extension, Text);
                _currentMap = Map;

                ImageJMap.Source = null;
                ImageJMap.Source = Map.Bmp;
                s.CollisionMap = Map.CollisionMap;

                // Clear heatmap data but keep the user's selection
                var blank = new WriteableBitmap(Map.WIDTH, Map.HEIGHT, 96, 96, PixelFormats.Bgra32, null);
                VisualizeSearch.stateMap = blank;
                VisualizeSearch.heuristicMap = new WriteableBitmap(Map.WIDTH, Map.HEIGHT, 96, 96, PixelFormats.Bgra32, null);
                ImageHeatMap.Source = blank;
                _hasHeatmap = false;

                s.PlayerPath = new();
                PathCanvas.Children.Clear();
                s.Strat = "";
                s.Macro = "";
                s.NodesVisited = "0";
                s.TimeTaken = "00:00:00.00";

                if (Map.hasPlayerStart)
                {
                    (s.StartX, s.StartY) = Map.PlayerStart;
                }

                if (Map.hasWarp)
                {
                    (s.GoalX, s.GoalY) = Map.Warp;
                }

                UpdateButtonStates();
                MainTabControl.SelectedItem = TabStartParams;
            }
            catch (Exception ex)
            {
                MessageBox.Show(Localization.Format("ImportFailed", ex.Message), Localization.Get("ErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnEditHitboxes_Click(object sender, RoutedEventArgs e)
        {
            var editor = new HitboxEditorWindow { Owner = this };
            editor.HitboxesChanged += () =>
            {
                if (!string.IsNullOrEmpty(_currentMapPath) && File.Exists(_currentMapPath))
                {
                    LoadMapFromFile(_currentMapPath);
                }
            };
            editor.ShowDialog();
        }

        private async void ButtonStartSearch_Click(object sender, RoutedEventArgs e)
        {
            if (_isSearching)
            {
                _searchCts?.Cancel();
                return;
            }

            _isSearching = true;
            _searchCts = new CancellationTokenSource();
            BtnStartSearch.Content = Localization.Get("CancelSearch");
            UpdateButtonStates();
            StartAutoHeatmapIfEnabled();
            MainTabControl.SelectedItem = TabResults;
            s.NodesVisited = "0";
            s.TimeTaken = "00:00:00.00";
            s.Strat = "";
            s.PlayerPath = new();
            SearchOutput.ClearSegments();
            PathCanvas.Children.Clear();
            s.Macro = "";

            var progress = new Progress<(int nodes, TimeSpan elapsed)>(p =>
            {
                s.NodesVisited = p.nodes.ToString();
                s.TimeTaken = p.elapsed.ToString(@"hh\:mm\:ss\.ff");
            });

            try
            {
                var token = _searchCts.Token;
                await WaitForLatestCollision(token);
                s.FreezeInputs();
                // Generate distance heatmap on UI thread before background search
                s.FloodFill();
                VisualizeSearch.HeuristicMap(s.GoalDistance);
                _hasHeatmap = true;
                UpdateButtonStates();
                ApplyHeatmapSelection();

                SearchResult sr = await Task.Run(() =>
                {
                    return s.RunAStar(token, (nodes, elapsed) =>
                    {
                        ((IProgress<(int, TimeSpan)>)progress).Report((nodes, elapsed));
                    });
                }, token);

                s.ApplyResultsOnUiThread();
                if (sr.Success)
                    DrawPathSegments();
                else
                    ClearPath();
                try
                {
                    ApplyHeatmapSelection();
                }
                catch { }
                Topmost = true;
                Topmost = false;
                MainTabControl.SelectedItem = TabResults;
                UpdateButtonStates();
            }
            catch (OperationCanceledException)
            {
                s.Strat = Localization.Get("SearchCancelled");
                ClearPath();
            }
            finally
            {
                _isSearching = false;
                StopAutoHeatmap();
                ApplyDeferredParams();
                BtnStartSearch.Content = Localization.Get("StartSearch");
                UpdateButtonStates();
                _searchCts?.Dispose();
                _searchCts = null;
            }
        }

        private void ChkAutoUpdateHeatmap_Changed(object sender, RoutedEventArgs e)
        {
            if (ChkAutoUpdateHeatmap.IsChecked == null) return;
            AppSettings.AutoUpdateHeatmap = ChkAutoUpdateHeatmap.IsChecked == true;
            AppSettings.Save();
            if (ChkAutoUpdateHeatmap.IsChecked == true && _isSearching)
                StartAutoHeatmapIfEnabled();
            else
                StopAutoHeatmap();
        }

        private void StartAutoHeatmapIfEnabled()
        {
            if (ChkAutoUpdateHeatmap.IsChecked != true || !_isSearching) return;
            StopAutoHeatmap();
            _heatmapCts = new CancellationTokenSource();
            var token = _heatmapCts.Token;
            Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        var (closed, open) = s.TakeSnapshot();
                        if (closed != null && open != null)
                        {
                            byte[]? buffer = VisualizeSearch.BuildStateMapBuffer(closed, open);
                            if (buffer != null)
                            {
                                Dispatcher.Invoke(() =>
                                {
                                    if (heatMapIndex != 1) return;
                                    if (VisualizeSearch.stateMap == null ||
                                        VisualizeSearch.stateMap.PixelWidth != Map.WIDTH)
                                    {
                                        VisualizeSearch.stateMap = new WriteableBitmap(Map.WIDTH, Map.HEIGHT, 96, 96, PixelFormats.Bgra32, null);
                                    }
                                    VisualizeSearch.stateMap.WritePixels(new Int32Rect(0, 0, Map.WIDTH, Map.HEIGHT), buffer, Map.WIDTH * 4, 0);
                                    ImageHeatMap.Source = VisualizeSearch.stateMap;
                                });
                            }
                        }
                    }
                    catch { }
                    try { await Task.Delay(400, token); } catch { break; }
                }
            }, token);
        }

        private void StopAutoHeatmap()
        {
            _heatmapCts?.Cancel();
            _heatmapCts?.Dispose();
            _heatmapCts = null;
        }

        private void ApplyHeatmapSelection()
        {
            switch (heatMapIndex)
            {
                case 0:
                    ImageHeatMap.Visibility = Visibility.Hidden;
                    break;
                case 1:
                    ImageHeatMap.Visibility = Visibility.Visible;
                    ImageHeatMap.Source = VisualizeSearch.stateMap;
                    break;
                case 2:
                    ImageHeatMap.Visibility = Visibility.Visible;
                    ImageHeatMap.Source = VisualizeSearch.heuristicMap;
                    break;
            }
        }

        private void ButtonToggleHeatmap_Click(object sender, RoutedEventArgs e)
        {
            heatMapIndex = (heatMapIndex + 1) % 3;
            ApplyHeatmapSelection();
        }


        private void ImageJMap_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var pos = e.GetPosition(ImageJMap);
            int x = (int)pos.X;
            double y = pos.Y;
            // Displayed marker is the equivalent collision point.
            // Under inverted gravity the display is logicalY+3, so store logicalY = clickY-3.
            if (s.StartInvertedGravity)
                y -= 3;
            (s.StartX, s.StartY) = (x, y);
        }

        private void ImageJMap_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            (s.GoalX, s.GoalY) = ((int)e.GetPosition(ImageJMap).X, (int)e.GetPosition(ImageJMap).Y);
        }

        private void RbGravity_Changed(object sender, RoutedEventArgs e)
        {
            if (RbGravityInverted == null) return;
            s.StartInvertedGravity = RbGravityInverted.IsChecked == true;
        }

        private void ChkWaterOffset_Changed(object sender, RoutedEventArgs e)
        {
            if (_isSearching) { _paramsDirty = true; return; }
            Player.UseWaterGravityOffset = ChkWaterOffset.IsChecked == true;
        }

        private void ChkGoalOverSpike_Changed(object sender, RoutedEventArgs e)
        {
            if (_isSearching) { _paramsDirty = true; return; }
            Player.GoalPriorityOverSpike = ChkGoalOverSpike.IsChecked == true;
        }

        private void ChkWrap_Changed(object sender, RoutedEventArgs e)
        {
            if (_isSearching)
            {
                _wrapDirty = true;
                AppSettings.WrapHorizontal = ChkWrapH.IsChecked == true;
                AppSettings.WrapVertical = ChkWrapV.IsChecked == true;
                AppSettings.Save();
                return;
            }
            ApplyWrapFromUi();
        }


        private void ApplyDeferredParams()
        {
            if (_paramsDirty)
            {
                _paramsDirty = false;
                ApplyPhysicsFromUi();
                Player.UseWaterGravityOffset = ChkWaterOffset.IsChecked == true;
                Player.GoalPriorityOverSpike = ChkGoalOverSpike.IsChecked == true;
                Player.KillOnPlatformSnapIntoSpike = ChkSnapSpike.IsChecked == true;
            }
            if (_wrapDirty)
            {
                _wrapDirty = false;
                ApplyWrapFromUi();
            }
        }

        private void ApplyWrapFromUi()
        {
            MapWrap.Horizontal = ChkWrapH.IsChecked == true;
            MapWrap.Vertical = ChkWrapV.IsChecked == true;
            AppSettings.WrapHorizontal = MapWrap.Horizontal;
            AppSettings.WrapVertical = MapWrap.Vertical;
            AppSettings.Save();
            if (_currentMap != null)
                _collisionReady = RebuildCollisionAsync(_currentMap);
        }

        private async Task WaitForLatestCollision(CancellationToken token)
        {
            while (true)
            {
                token.ThrowIfCancellationRequested();
                var pending = _collisionReady;
                await pending.WaitAsync(token);
                if (ReferenceEquals(pending, _collisionReady))
                    return;
            }
        }

        private async Task RebuildCollisionAsync(Map map)
        {
            int generation = Interlocked.Increment(ref _rebuildGeneration);
            Map.CollisionBuild build;
            try
            {
                build = await Task.Run(map.BuildCollisionOffThread);
            }
            catch
            {
                return;
            }
            if (generation != Volatile.Read(ref _rebuildGeneration))
                return;
            await Dispatcher.InvokeAsync(() =>
            {
                if (generation != Volatile.Read(ref _rebuildGeneration))
                    return;
                map.ApplyCollisionBuild(build);
                if (!ReferenceEquals(_currentMap, map))
                    return;
                s.CollisionMap = map.CollisionMap;
                ImageJMap.Source = null;
                ImageJMap.Source = map.Bmp;
            });
        }

        private void ChkSnapSpike_Changed(object sender, RoutedEventArgs e)
        {
            if (_isSearching) { _paramsDirty = true; return; }
            Player.KillOnPlatformSnapIntoSpike = ChkSnapSpike.IsChecked == true;
        }

        private void ClearPath()
        {
            s.PlayerPath = new();
            SearchOutput.ClearSegments();
            PathCanvas.Children.Clear();
        }

        private void DrawPathSegments()
        {
            PathCanvas.Children.Clear();
            foreach (var seg in SearchOutput.LastSegments)
            {
                if (seg.Count == 0) continue;
                PathCanvas.Children.Add(new Polyline
                {
                    Points = seg,
                    Stroke = System.Windows.Media.Brushes.Lime,
                    StrokeThickness = 2,
                    StrokeLineJoin = PenLineJoin.Round,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                });
            }
        }

        private void CopyMacroButton_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetDataObject(s.Macro);
        }


    }
}