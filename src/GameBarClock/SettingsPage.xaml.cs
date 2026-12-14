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
        private static readonly string[] ButtonPlacements = { "Beside the stopwatch", "Below the stopwatch" };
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
            ModifiersCombo.ItemsSource = HotkeyUtil.ModifierSets;
            StartKeyCombo.ItemsSource = HotkeyUtil.KeyNames;
            ResetKeyCombo.ItemsSource = HotkeyUtil.KeyNames;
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
                    Width = 28,
                    Height = 28,
                    MinWidth = 0,
                    MinHeight = 0,
                    Padding = new Thickness(0),
                    CornerRadius = new CornerRadius(14),
                    Background = new SolidColorBrush(color),
                    BorderBrush = new SolidColorBrush(Color.FromArgb(120, 128, 128, 128)),
                    BorderThickness = new Thickness(1),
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
                Use24hToggle.IsOn = s.Use24h;
                SecondsToggle.IsOn = s.ShowSeconds;
                StopwatchToggle.IsOn = s.StopwatchEnabled;
                TenthsToggle.IsOn = s.ShowTenths;
                ButtonsCombo.SelectedIndex = s.ButtonsBeside ? 0 : 1;
                HideButtonsToggle.IsOn = s.HideButtonsWhilePlaying;
                HotkeysToggle.IsOn = s.HotkeysEnabled;
                ModifiersCombo.SelectedItem = Array.IndexOf(HotkeyUtil.ModifierSets, s.HotkeyModifiers) >= 0 ? s.HotkeyModifiers : HotkeyUtil.ModifierSets[0];
                StartKeyCombo.SelectedItem = Array.IndexOf(HotkeyUtil.KeyNames, s.StartPauseKey) >= 0 ? s.StartPauseKey : "S";
                ResetKeyCombo.SelectedItem = Array.IndexOf(HotkeyUtil.KeyNames, s.ResetKey) >= 0 ? s.ResetKey : "R";
                DotToggle.IsOn = s.DotEnabled;
                DotSizeSlider.Value = s.DotSize;
                DotOutlineToggle.IsOn = s.DotOutline;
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
            s.Use24h = Use24hToggle.IsOn;
            s.ShowSeconds = SecondsToggle.IsOn;
            s.StopwatchEnabled = StopwatchToggle.IsOn;
            s.ShowTenths = TenthsToggle.IsOn;
            s.ButtonsBeside = ButtonsCombo.SelectedIndex != 1;
            s.HideButtonsWhilePlaying = HideButtonsToggle.IsOn;
            s.HotkeysEnabled = HotkeysToggle.IsOn;
            s.HotkeyModifiers = ModifiersCombo.SelectedItem as string ?? s.HotkeyModifiers;
            s.StartPauseKey = StartKeyCombo.SelectedItem as string ?? s.StartPauseKey;
            s.ResetKey = ResetKeyCombo.SelectedItem as string ?? s.ResetKey;
            s.DotEnabled = DotToggle.IsOn;
            s.DotSize = Math.Round(DotSizeSlider.Value);
            s.DotOutline = DotOutlineToggle.IsOn;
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
            ClockSizeSlider.Header = "Clock size: " + s.ClockSize + " px";
            TimerSizeSlider.Header = "Stopwatch size: " + s.TimerSize + " px";
            BackgroundSlider.Header = "Background opacity: " + s.BackgroundOpacity + "%";
            DotSizeSlider.Header = "Dot size: " + s.DotSize + " px";
            DotOffsetXSlider.Header = "Nudge left or right: " + NudgeText(s.DotOffsetX, "right", "left");
            DotOffsetYSlider.Header = "Nudge up or down: " + NudgeText(s.DotOffsetY, "down", "up");
            DotSizeSlider.IsEnabled = s.DotEnabled;
            DotOutlineToggle.IsEnabled = s.DotEnabled;
            DotOffsetXSlider.IsEnabled = s.DotEnabled;
            DotOffsetYSlider.IsEnabled = s.DotEnabled;

            // Stopwatch options (and its hotkeys) only matter while the stopwatch is shown.
            bool stopwatch = s.StopwatchEnabled;
            TimerSizeSlider.IsEnabled = stopwatch;
            TenthsToggle.IsEnabled = stopwatch;
            ButtonsCombo.IsEnabled = stopwatch;
            HideButtonsToggle.IsEnabled = stopwatch;
            HotkeysToggle.IsEnabled = stopwatch;

            bool on = s.HotkeysEnabled && stopwatch;
            ModifiersCombo.IsEnabled = on;
            StartKeyCombo.IsEnabled = on;
            ResetKeyCombo.IsEnabled = on;
            if (!stopwatch)
            {
                HotkeyHint.Text = "The stopwatch is hidden, so its hotkeys are off and the keys go to your game.";
            }
            else if (!on)
            {
                HotkeyHint.Text = "Hotkeys are off. Open Game Bar (Win+G) to use the buttons.";
            }
            else if (s.StartPauseKey == s.ResetKey)
            {
                HotkeyHint.Text = "Pick two different keys. Reset is off until you do.";
            }
            else
            {
                HotkeyHint.Text = "Start or pause: " + s.HotkeyModifiers + "+" + s.StartPauseKey
                    + "\nReset: " + s.HotkeyModifiers + "+" + s.ResetKey;
            }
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

        private void Toggle_Toggled(object sender, RoutedEventArgs e)
        {
            SaveFromControls();
        }

        private void DotToggle_Toggled(object sender, RoutedEventArgs e)
        {
            SaveFromControls();
            if (!loading)
            {
                var ignored = SyncDotWindowAsync(DotToggle.IsOn, "Show center dot switched " + (DotToggle.IsOn ? "on" : "off"));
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
                    : "Game Bar didn't open the dot. Try the switch again; the log has details.";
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
                if (!DotToggle.IsOn)
                {
                    Log.Info("Center dot: center requested while the dot is switched off");
                    DotStatus.Text = "Turn on Show center dot first.";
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
