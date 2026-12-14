using System;
using Microsoft.Gaming.XboxGameBar;
using Windows.Storage;
using Windows.System;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

namespace GameBarClock
{
    /// <summary>
    /// Settings window opened from the widget's gear. Every change is saved immediately and
    /// pushed to the pinned clock through SettingsStore.Changed.
    /// </summary>
    public sealed partial class SettingsPage : Page
    {
        private static readonly string[] ButtonPlacements = { "Buttons beside the stopwatch", "Buttons below the stopwatch" };
        // True until Load() runs: XAML raises ValueChanged/SelectionChanged while it builds the
        // controls, and those early events must not overwrite saved settings.
        private bool loading = true;
        private bool shutDown;
        // This settings window's own widget; Game Bar needs one to open or close the Center dot.
        private XboxGameBarWidget widget;

        public SettingsPage()
        {
            InitializeComponent();
            FontCombo.ItemsSource = FontCatalog.Names;
            WeightCombo.ItemsSource = FontCatalog.WeightNames;
            ButtonsCombo.ItemsSource = ButtonPlacements;
            BuildSwatches();
            Loaded += SettingsPage_Loaded;
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            widget = e.Parameter as XboxGameBarWidget;
            if (widget != null)
            {
                RequestedTheme = widget.RequestedTheme;
            }
            Load(SettingsStore.Current);
            SettingsNavigation.SectionRequested += SettingsNavigation_SectionRequested;
            Log.Info("Settings window opened");
        }

        /// <summary>Called by App when the settings window closes or the app suspends.</summary>
        public void Shutdown()
        {
            if (shutDown)
            {
                return;
            }
            shutDown = true;
            SettingsNavigation.SectionRequested -= SettingsNavigation_SectionRequested;
        }

        private void SettingsPage_Loaded(object sender, RoutedEventArgs e)
        {
            Loaded -= SettingsPage_Loaded;
            // Low priority so the layout is done and the scroll target has a position.
            var ignored = Dispatcher.RunAsync(CoreDispatcherPriority.Low, ScrollToPendingSection);
        }

        private void SettingsNavigation_SectionRequested(object sender, EventArgs e)
        {
            RunOnUi(ScrollToPendingSection);
        }

        /// <summary>Scrolls to the section of the widget whose gear opened this window.</summary>
        private void ScrollToPendingSection()
        {
            string section = SettingsNavigation.TakePending();
            if (section == null)
            {
                return;
            }
            try
            {
                if (section == SettingsNavigation.Dot)
                {
                    DotHeader.StartBringIntoView(new BringIntoViewOptions { VerticalAlignmentRatio = 0, AnimationDesired = false });
                }
                else
                {
                    RootScroll.ChangeView(null, 0, null, true);
                }
                Log.Info("Settings scrolled to section: " + section);
            }
            catch (Exception ex)
            {
                Log.Error("Scrolling settings to section " + section + " failed", ex);
            }
        }

        private void BuildSwatches()
        {
            foreach (string hex in ColorUtil.Swatches)
            {
                Color color;
                ColorUtil.TryParse(hex, out color);
                var swatch = new Button
                {
                    Style = (Style)Resources["GbSwatchStyle"],
                    Background = new SolidColorBrush(color),
                    BorderBrush = new SolidColorBrush(Color.FromArgb(120, 128, 128, 128)),
                    Tag = hex,
                };
                ToolTipService.SetToolTip(swatch, hex);
                swatch.Click += Swatch_Click;
                SwatchPanel.Children.Add(swatch);
            }
        }

        private void Load(ClockSettings s)
        {
            loading = true;
            try
            {
                FontCombo.SelectedItem = FontCatalog.Contains(s.FontName) ? s.FontName : FontCatalog.Names[0];
                CustomFontBox.Text = s.CustomFont ?? "";
                int weightIndex = Array.IndexOf(FontCatalog.WeightValues, s.Weight);
                WeightCombo.SelectedIndex = weightIndex >= 0 ? weightIndex : 2;
                ClockSizeSlider.Value = s.ClockSize;
                TimerSizeSlider.Value = s.TimerSize;
                ColorBox.Text = s.Color;
                BackgroundSlider.Value = s.BackgroundOpacity;
                Use24hToggle.IsChecked = s.Use24h;
                SecondsToggle.IsChecked = s.ShowSeconds;
                StopwatchToggle.IsChecked = s.StopwatchEnabled;
                TenthsToggle.IsChecked = s.ShowTenths;
                ButtonsCombo.SelectedIndex = s.ButtonsBeside ? 0 : 1;
                HideButtonsToggle.IsChecked = s.HideButtonsWhilePlaying;
                DotToggle.IsChecked = s.DotEnabled;
                DotSizeSlider.Value = s.DotSize;
                DotOutlineToggle.IsChecked = s.DotOutline;
                DotOffsetXSlider.Value = s.DotOffsetX;
                DotOffsetYSlider.Value = s.DotOffsetY;
            }
            finally
            {
                loading = false;
            }
            UpdateLabels(s);
        }

        private ClockSettings Collect()
        {
            ClockSettings s = SettingsStore.Current;
            s.FontName = FontCombo.SelectedItem as string ?? s.FontName;
            s.CustomFont = (CustomFontBox.Text ?? "").Trim();
            if (WeightCombo.SelectedIndex >= 0)
            {
                s.Weight = FontCatalog.WeightValues[WeightCombo.SelectedIndex];
            }
            s.ClockSize = Math.Round(ClockSizeSlider.Value);
            s.TimerSize = Math.Round(TimerSizeSlider.Value);
            Color parsed;
            bool colorOk = ColorUtil.TryParse(ColorBox.Text, out parsed);
            ColorError.Visibility = colorOk ? Visibility.Collapsed : Visibility.Visible;
            if (colorOk)
            {
                s.Color = "#" + ColorBox.Text.Trim().TrimStart('#').ToUpperInvariant();
            }
            s.BackgroundOpacity = (int)Math.Round(BackgroundSlider.Value);
            s.Use24h = IsOn(Use24hToggle);
            s.ShowSeconds = IsOn(SecondsToggle);
            s.StopwatchEnabled = IsOn(StopwatchToggle);
            s.ShowTenths = IsOn(TenthsToggle);
            s.ButtonsBeside = ButtonsCombo.SelectedIndex != 1;
            s.HideButtonsWhilePlaying = IsOn(HideButtonsToggle);
            s.DotEnabled = IsOn(DotToggle);
            s.DotSize = Math.Round(DotSizeSlider.Value);
            s.DotOutline = IsOn(DotOutlineToggle);
            s.DotOffsetX = (int)Math.Round(DotOffsetXSlider.Value);
            s.DotOffsetY = (int)Math.Round(DotOffsetYSlider.Value);
            return s;
        }

        private void SaveFromControls()
        {
            if (loading)
            {
                return;
            }
            try
            {
                ClockSettings s = Collect();
                UpdateLabels(s);
                SettingsStore.Save(s);
            }
            catch (Exception ex)
            {
                Log.Error("Saving from settings window failed", ex);
            }
        }

        private void UpdateLabels(ClockSettings s)
        {
            ClockSizeValue.Text = s.ClockSize + " px";
            TimerSizeValue.Text = s.TimerSize + " px";
            BackgroundValue.Text = s.BackgroundOpacity + "%";
            DotSizeValue.Text = s.DotSize + " px";
            DotOffsetXValue.Text = NudgeText(s.DotOffsetX, "right", "left");
            DotOffsetYValue.Text = NudgeText(s.DotOffsetY, "down", "up");

            // Section options only matter while that part is shown.
            bool stopwatch = s.StopwatchEnabled;
            TimerSizeSlider.IsEnabled = stopwatch;
            TenthsToggle.IsEnabled = stopwatch;
            ButtonsCombo.IsEnabled = stopwatch;
            HideButtonsToggle.IsEnabled = stopwatch;
            StopwatchSection.Opacity = stopwatch ? 1 : 0.5;

            bool dot = s.DotEnabled;
            DotSizeSlider.IsEnabled = dot;
            DotOutlineToggle.IsEnabled = dot;
            DotOffsetXSlider.IsEnabled = dot;
            DotOffsetYSlider.IsEnabled = dot;
            CenterDotButton.IsEnabled = dot;
            ResetNudgeButton.IsEnabled = dot;
            DotSection.Opacity = dot ? 1 : 0.5;
        }

        private static bool IsOn(ToggleButton toggle)
        {
            return toggle.IsChecked == true;
        }

        private static string NudgeText(int value, string positive, string negative)
        {
            if (value == 0)
            {
                return "centered";
            }
            return Math.Abs(value) + " px " + (value > 0 ? positive : negative);
        }

        private void Combo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            SaveFromControls();
        }

        private void Text_TextChanged(object sender, TextChangedEventArgs e)
        {
            SaveFromControls();
        }

        private void Slider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            SaveFromControls();
        }

        private void Toggle_Click(object sender, RoutedEventArgs e)
        {
            var toggle = sender as ToggleButton;
            if (toggle != null)
            {
                Log.Info("Settings: " + toggle.Name + " " + (IsOn(toggle) ? "on" : "off"));
            }
            SaveFromControls();
        }

        private void DotToggle_Click(object sender, RoutedEventArgs e)
        {
            SaveFromControls();
            if (!loading)
            {
                bool on = IsOn(DotToggle);
                var ignored = SyncDotWindowAsync(on, "Center dot switched " + (on ? "on" : "off"));
            }
        }

        /// <summary>Opens or closes the Center dot widget so it matches the Show center dot switch.</summary>
        private async System.Threading.Tasks.Task SyncDotWindowAsync(bool show, string reason)
        {
            DotStatus.Visibility = Visibility.Visible;
            if (show)
            {
                if (DotCommands.IsDotOpen)
                {
                    Log.Info("Center dot: already open (" + reason + ")");
                    DotStatus.Text = "The dot is showing.";
                    return;
                }
                DotStatus.Text = "Opening the dot...";
                bool ok = await DotLauncher.OpenAsync(widget, reason);
                DotStatus.Text = ok
                    ? "The dot is open. Click the pin on it so it stays on screen during games."
                    : "Game Bar didn't open the dot. Try the Center dot button again; the log has details.";
            }
            else
            {
                if (!DotCommands.IsDotOpen)
                {
                    Log.Info("Center dot: already closed (" + reason + ")");
                    DotStatus.Text = "The dot is off.";
                    return;
                }
                bool ok = await DotLauncher.CloseAsync(widget, reason);
                DotStatus.Text = ok ? "The dot is off." : "Game Bar didn't close the dot. It is hidden instead; the log has details.";
            }
        }

        private void Swatch_Click(object sender, RoutedEventArgs e)
        {
            var hex = (sender as FrameworkElement)?.Tag as string;
            if (hex != null)
            {
                ColorBox.Text = hex; // TextChanged saves it
            }
        }

        private void CenterDot_Click(object sender, RoutedEventArgs e)
        {
            DotStatus.Visibility = Visibility.Visible;
            if (!DotCommands.IsDotOpen)
            {
                if (!IsOn(DotToggle))
                {
                    Log.Info("Center dot: center requested while the dot is switched off");
                    DotStatus.Text = "Turn on Center dot at the top first.";
                    return;
                }
                // Switched on but closed (for example with Game Bar's X): opening it also centers it.
                var ignored = SyncDotWindowAsync(true, "Center on screen clicked while closed");
                return;
            }
            DotCommands.RequestCenter();
            DotStatus.Text = "Asked Game Bar to center the dot widget.";
        }

        private void ResetNudge_Click(object sender, RoutedEventArgs e)
        {
            Log.Info("Center dot: nudge reset");
            DotOffsetXSlider.Value = 0; // ValueChanged saves it
            DotOffsetYSlider.Value = 0;
        }

        private async void RunOnUi(DispatchedHandler action)
        {
            if (shutDown)
            {
                return;
            }
            try
            {
                if (Dispatcher.HasThreadAccess)
                {
                    action();
                }
                else
                {
                    await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, action);
                }
            }
            catch (Exception ex)
            {
                Log.Error("Settings UI update failed", ex);
            }
        }

        private void ResetDefaults_Click(object sender, RoutedEventArgs e)
        {
            Log.Info("Settings reset to defaults");
            var defaults = new ClockSettings();
            Load(defaults);
            SettingsStore.Save(defaults);
            var ignored = SyncDotWindowAsync(defaults.DotEnabled, "settings reset to defaults");
        }

        private async void OpenLogs_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Log.Info("Opening log folder");
                await Launcher.LaunchFolderAsync(ApplicationData.Current.LocalFolder);
            }
            catch (Exception ex)
            {
                Log.Error("Opening log folder failed", ex);
            }
        }
    }
}
