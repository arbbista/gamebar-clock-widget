using System;
using Microsoft.Gaming.XboxGameBar;
using Windows.Storage;
using Windows.System;
using Windows.UI;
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
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            var widget = e.Parameter as XboxGameBarWidget;
            if (widget != null)
            {
                RequestedTheme = widget.RequestedTheme;
            }
            Load(SettingsStore.Current);
            Log.Info("Settings window opened");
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
                TenthsToggle.IsOn = s.ShowTenths;
                ButtonsCombo.SelectedIndex = s.ButtonsBeside ? 0 : 1;
                HideButtonsToggle.IsOn = s.HideButtonsWhilePlaying;
                HotkeysToggle.IsOn = s.HotkeysEnabled;
                ModifiersCombo.SelectedItem = Array.IndexOf(HotkeyUtil.ModifierSets, s.HotkeyModifiers) >= 0 ? s.HotkeyModifiers : HotkeyUtil.ModifierSets[0];
                StartKeyCombo.SelectedItem = Array.IndexOf(HotkeyUtil.KeyNames, s.StartPauseKey) >= 0 ? s.StartPauseKey : "S";
                ResetKeyCombo.SelectedItem = Array.IndexOf(HotkeyUtil.KeyNames, s.ResetKey) >= 0 ? s.ResetKey : "R";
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
            s.ShowTenths = TenthsToggle.IsOn;
            s.ButtonsBeside = ButtonsCombo.SelectedIndex != 1;
            s.HideButtonsWhilePlaying = HideButtonsToggle.IsOn;
            s.HotkeysEnabled = HotkeysToggle.IsOn;
            s.HotkeyModifiers = ModifiersCombo.SelectedItem as string ?? s.HotkeyModifiers;
            s.StartPauseKey = StartKeyCombo.SelectedItem as string ?? s.StartPauseKey;
            s.ResetKey = ResetKeyCombo.SelectedItem as string ?? s.ResetKey;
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

            bool on = s.HotkeysEnabled;
            ModifiersCombo.IsEnabled = on;
            StartKeyCombo.IsEnabled = on;
            ResetKeyCombo.IsEnabled = on;
            if (!on)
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

        private void Swatch_Click(object sender, RoutedEventArgs e)
        {
            var hex = (sender as FrameworkElement)?.Tag as string;
            if (hex != null)
            {
                ColorBox.Text = hex; // TextChanged saves it
            }
        }

        private void ResetDefaults_Click(object sender, RoutedEventArgs e)
        {
            Log.Info("Settings reset to defaults");
            var defaults = new ClockSettings();
            Load(defaults);
            SettingsStore.Save(defaults);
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
