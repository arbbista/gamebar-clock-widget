using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.Gaming.XboxGameBar;
using Microsoft.Gaming.XboxGameBar.Input;
using Windows.Foundation;
using Windows.System;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Text;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

namespace GameBarClock
{
    public sealed partial class ClockWidgetPage : Page
    {
        private const string PlayGlyph = "";
        private const string PauseGlyph = "";

        private readonly DispatcherTimer tickTimer = new DispatcherTimer();
        private readonly DispatcherTimer resizeTimer = new DispatcherTimer();
        private XboxGameBarWidget widget;
        private XboxGameBarHotkeyWatcher startPauseWatcher;
        private XboxGameBarHotkeyWatcher resetWatcher;
        private string hotkeySignature;
        private ClockSettings settings = new ClockSettings();
        private string lastClock;
        private string lastTimer;
        private bool? lastRunning;
        // The Center dot is hidden from the Widgets menu, so the clock brings it back when it opens
        // (for example after an update closed both). Done once, and only while Game Bar is on screen.
        private bool dotRestorePending;
        private bool closed;

        public ClockWidgetPage()
        {
            InitializeComponent();
            tickTimer.Tick += TickTimer_Tick;
            resizeTimer.Interval = TimeSpan.FromMilliseconds(200);
            resizeTimer.Tick += ResizeTimer_Tick;
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            widget = e.Parameter as XboxGameBarWidget;
            Log.Info("Clock widget opened (widget object " + (widget == null ? "missing" : "present") + ")");

            if (widget != null)
            {
                widget.SettingsClicked += Widget_SettingsClicked;
                widget.RequestedOpacityChanged += Widget_RequestedOpacityChanged;
                widget.GameBarDisplayModeChanged += Widget_GameBarDisplayModeChanged;
                widget.PinnedChanged += Widget_PinnedChanged;
                Log.Info("Pinned=" + widget.Pinned + " displayMode=" + widget.GameBarDisplayMode + " requestedOpacity=" + widget.RequestedOpacity);
            }

            SettingsStore.Changed += SettingsStore_Changed;
            StopwatchState.Changed += StopwatchState_Changed;

            ApplySettings(SettingsStore.Current);
            tickTimer.Start();

            dotRestorePending = true;
            RestoreDotAfterDelay();
        }

        /// <summary>Called by App when this widget's window closes or the app suspends (possibly off the UI thread).</summary>
        public void Shutdown()
        {
            closed = true;
            StopTimers();
            StopHotkeys();
            SettingsStore.Changed -= SettingsStore_Changed;
            StopwatchState.Changed -= StopwatchState_Changed;
            if (widget != null)
            {
                widget.SettingsClicked -= Widget_SettingsClicked;
                widget.RequestedOpacityChanged -= Widget_RequestedOpacityChanged;
                widget.GameBarDisplayModeChanged -= Widget_GameBarDisplayModeChanged;
                widget.PinnedChanged -= Widget_PinnedChanged;
            }
            Log.Info("Clock widget closed");
        }

        /// <summary>
        /// DispatcherTimers can only be stopped on this window's thread. On suspend App calls
        /// Shutdown from another thread, so hop over; if the window is already gone, so are the timers.
        /// </summary>
        private void StopTimers()
        {
            try
            {
                if (Dispatcher.HasThreadAccess)
                {
                    tickTimer.Stop();
                    resizeTimer.Stop();
                }
                else
                {
                    var ignored = Dispatcher.RunAsync(CoreDispatcherPriority.High, () =>
                    {
                        tickTimer.Stop();
                        resizeTimer.Stop();
                    });
                }
            }
            catch (Exception ex)
            {
                Log.Info("Clock timers not stopped, window already closed (" + ex.Message + ")");
            }
        }

        // ---------- Settings ----------

        private void ApplySettings(ClockSettings s)
        {
            settings = s;
            try
            {
                FontStretch stretch;
                FontFamily family = FontCatalog.Resolve(s, out stretch);
                var weight = new FontWeight { Weight = (ushort)s.Weight };
                Color color;
                if (!ColorUtil.TryParse(s.Color, out color))
                {
                    color = Colors.White;
                }
                var brush = new SolidColorBrush(color);

                foreach (TextBlock text in new[] { ClockText, TimerText })
                {
                    text.FontFamily = family;
                    text.FontWeight = weight;
                    text.FontStretch = stretch;
                    text.Foreground = brush;
                }
                ClockText.FontSize = s.ClockSize;
                TimerText.FontSize = s.TimerSize;

                double iconSize = Math.Max(12, Math.Round(s.TimerSize * 0.6));
                PlayPauseIcon.FontSize = iconSize;
                ResetIcon.FontSize = iconSize;
                PlayPauseIcon.Foreground = brush;
                ResetIcon.Foreground = brush;

                TimerRow.Orientation = s.ButtonsBeside ? Orientation.Horizontal : Orientation.Vertical;
                // Hidden stopwatch: the widget shrinks to the clock alone (the resize below measures it).
                TimerRow.Visibility = s.StopwatchEnabled ? Visibility.Visible : Visibility.Collapsed;
                tickTimer.Interval = TimeSpan.FromMilliseconds(s.StopwatchEnabled && s.ShowTenths ? 50 : 250);

                ApplyBackground();
                UpdateButtonsVisibility();
                SetupHotkeys();

                lastClock = null;
                lastTimer = null;
                lastRunning = null;
                UpdateTexts();
                Log.Info("Applied settings: " + s.Describe());
            }
            catch (Exception ex)
            {
                Log.Error("Applying settings failed", ex);
            }

            // Debounced, so dragging a size slider doesn't resize the window on every tick.
            resizeTimer.Stop();
            resizeTimer.Start();
        }

        private void ApplyBackground()
        {
            double gameBarOpacity = widget != null ? widget.RequestedOpacity : 1.0;
            double alpha = Math.Max(0, Math.Min(1, settings.BackgroundOpacity / 100.0 * gameBarOpacity));
            Card.Background = new SolidColorBrush(Color.FromArgb((byte)Math.Round(alpha * 255), 0, 0, 0));
        }

        private void UpdateButtonsVisibility()
        {
            bool pinnedOnly = widget != null && widget.GameBarDisplayMode == XboxGameBarDisplayMode.PinnedOnly;
            bool hide = settings.HideButtonsWhilePlaying && pinnedOnly;
            // Opacity instead of Collapsed so the widget doesn't change size when Game Bar opens/closes.
            ButtonsPanel.Opacity = hide ? 0 : 1;
            ButtonsPanel.IsHitTestVisible = !hide;
        }

        // ---------- Clock and stopwatch text ----------

        private void TickTimer_Tick(object sender, object e)
        {
            UpdateTexts();
        }

        private void UpdateTexts()
        {
            string clock = FormatClock(DateTime.Now);
            if (clock != lastClock)
            {
                ClockText.Text = clock;
                lastClock = clock;
            }

            string timer = FormatElapsed(StopwatchState.Elapsed);
            if (timer != lastTimer)
            {
                TimerText.Text = timer;
                lastTimer = timer;
            }

            bool running = StopwatchState.IsRunning;
            if (running != lastRunning)
            {
                PlayPauseIcon.Glyph = running ? PauseGlyph : PlayGlyph;
                lastRunning = running;
            }
        }

        private string FormatClock(DateTime now)
        {
            string format = settings.Use24h
                ? (settings.ShowSeconds ? "HH:mm:ss" : "HH:mm")
                : (settings.ShowSeconds ? "h:mm:ss tt" : "h:mm tt");
            return now.ToString(format, CultureInfo.InvariantCulture);
        }

        private string FormatElapsed(TimeSpan t)
        {
            string text = string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds);
            if (settings.ShowTenths)
            {
                text += "." + (t.Milliseconds / 100);
            }
            return text;
        }

        // ---------- Window size ----------

        private async void ResizeTimer_Tick(object sender, object e)
        {
            resizeTimer.Stop();
            if (widget == null)
            {
                return;
            }
            try
            {
                // Measure with the widest text this format can show, then put the real text back.
                string realClock = ClockText.Text;
                string realTimer = TimerText.Text;
                ClockText.Text = settings.Use24h
                    ? (settings.ShowSeconds ? "00:00:00" : "00:00")
                    : (settings.ShowSeconds ? "00:00:00 PM" : "00:00 PM");
                TimerText.Text = settings.ShowTenths ? "00:00:00.0" : "00:00:00";
                Card.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Size desired = Card.DesiredSize;
                ClockText.Text = realClock;
                TimerText.Text = realTimer;

                var target = new Size(Math.Ceiling(desired.Width) + 4, Math.Ceiling(desired.Height) + 4);
                Log.Info("Resizing widget window to " + target.Width + "x" + target.Height);
                await widget.TryResizeWindowAsync(target);
            }
            catch (Exception ex)
            {
                Log.Error("Resizing widget window failed", ex);
            }
        }

        // ---------- Hotkeys ----------

        private void SetupHotkeys()
        {
            // The hotkeys only drive the stopwatch, so they are released while it's hidden and
            // the key combinations go back to the game.
            bool wanted = settings.HotkeysEnabled && settings.StopwatchEnabled;
            string signature = wanted
                ? settings.HotkeyModifiers + "|" + settings.StartPauseKey + "|" + settings.ResetKey
                : "off";
            if (signature == hotkeySignature)
            {
                return;
            }
            hotkeySignature = signature;
            StopHotkeys();

            if (widget == null || !wanted)
            {
                Log.Info(settings.StopwatchEnabled ? "Hotkeys disabled" : "Hotkeys off because the stopwatch is hidden");
                return;
            }

            try
            {
                List<VirtualKey> modifiers = HotkeyUtil.ParseModifiers(settings.HotkeyModifiers);
                VirtualKey key;

                if (HotkeyUtil.TryParseKey(settings.StartPauseKey, out key))
                {
                    var keys = new List<VirtualKey>(modifiers) { key };
                    startPauseWatcher = XboxGameBarHotkeyWatcher.CreateWatcher(widget, keys);
                    startPauseWatcher.HotkeySetStateChanged += StartPauseWatcher_HotkeySetStateChanged;
                    startPauseWatcher.Start();
                }

                if (settings.ResetKey != settings.StartPauseKey && HotkeyUtil.TryParseKey(settings.ResetKey, out key))
                {
                    var keys = new List<VirtualKey>(modifiers) { key };
                    resetWatcher = XboxGameBarHotkeyWatcher.CreateWatcher(widget, keys);
                    resetWatcher.HotkeySetStateChanged += ResetWatcher_HotkeySetStateChanged;
                    resetWatcher.Start();
                }

                Log.Info("Hotkeys on: start/pause=" + settings.HotkeyModifiers + "+" + settings.StartPauseKey
                    + " reset=" + settings.HotkeyModifiers + "+" + settings.ResetKey);
            }
            catch (Exception ex)
            {
                Log.Error("Setting up hotkeys failed", ex);
            }
        }

        private void StopHotkeys()
        {
            if (startPauseWatcher != null)
            {
                try
                {
                    startPauseWatcher.HotkeySetStateChanged -= StartPauseWatcher_HotkeySetStateChanged;
                    startPauseWatcher.Stop();
                }
                catch (Exception ex)
                {
                    Log.Error("Stopping start/pause hotkey failed", ex);
                }
                startPauseWatcher = null;
            }
            if (resetWatcher != null)
            {
                try
                {
                    resetWatcher.HotkeySetStateChanged -= ResetWatcher_HotkeySetStateChanged;
                    resetWatcher.Stop();
                }
                catch (Exception ex)
                {
                    Log.Error("Stopping reset hotkey failed", ex);
                }
                resetWatcher = null;
            }
        }

        private void StartPauseWatcher_HotkeySetStateChanged(XboxGameBarHotkeyWatcher sender, HotkeySetStateChangedArgs args)
        {
            if (args.HotkeySetDown)
            {
                Log.Info("Hotkey pressed: start/pause");
                StopwatchState.Toggle();
            }
        }

        private void ResetWatcher_HotkeySetStateChanged(XboxGameBarHotkeyWatcher sender, HotkeySetStateChangedArgs args)
        {
            if (args.HotkeySetDown)
            {
                Log.Info("Hotkey pressed: reset");
                StopwatchState.Reset();
            }
        }

        // ---------- Buttons ----------

        private void PlayPauseButton_Click(object sender, RoutedEventArgs e)
        {
            StopwatchState.Toggle();
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            StopwatchState.Reset();
        }

        // ---------- Game Bar and cross-window events ----------

        private async void Widget_SettingsClicked(XboxGameBarWidget sender, object args)
        {
            Log.Info("Settings gear clicked");
            try
            {
                SettingsNavigation.Request(SettingsNavigation.Clock);
                await widget.ActivateSettingsAsync();
            }
            catch (Exception ex)
            {
                Log.Error("Opening settings failed", ex);
            }
        }

        private void Widget_RequestedOpacityChanged(XboxGameBarWidget sender, object args)
        {
            Log.Info("Game Bar requested opacity: " + sender.RequestedOpacity);
            RunOnUi(ApplyBackground);
        }

        private void Widget_GameBarDisplayModeChanged(XboxGameBarWidget sender, object args)
        {
            Log.Info("Game Bar display mode: " + sender.GameBarDisplayMode);
            RunOnUi(UpdateButtonsVisibility);
            RunOnUi(() => { var ignored = TryRestoreDotAsync("Game Bar opened"); });
        }

        // ---------- Center dot ----------

        /// <summary>
        /// Gives a pinned Center dot time to come back by itself (Game Bar restores pinned widgets)
        /// before the clock opens it.
        /// </summary>
        private async void RestoreDotAfterDelay()
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(3));
                await TryRestoreDotAsync("clock opened");
            }
            catch (Exception ex)
            {
                Log.Error("Center dot: restore check failed", ex);
            }
        }

        private async Task TryRestoreDotAsync(string reason)
        {
            if (!dotRestorePending || closed || widget == null)
            {
                return;
            }
            if (!settings.DotEnabled || DotCommands.IsDotOpen)
            {
                dotRestorePending = false;
                Log.Info("Center dot: no restore needed (" + reason + "), enabled=" + settings.DotEnabled + " open=" + DotCommands.IsDotOpen);
                return;
            }
            // Opening a widget while only pinned widgets show could pop Game Bar up over the game.
            if (widget.GameBarDisplayMode != XboxGameBarDisplayMode.Foreground)
            {
                Log.Info("Center dot: restore waits until Game Bar is open (" + reason + ")");
                return;
            }
            dotRestorePending = false;
            await DotLauncher.OpenAsync(widget, "restore, " + reason);
        }

        private void Widget_PinnedChanged(XboxGameBarWidget sender, object args)
        {
            Log.Info("Pinned: " + sender.Pinned);
            RunOnUi(UpdateButtonsVisibility);
        }

        private void SettingsStore_Changed(object sender, EventArgs e)
        {
            RunOnUi(() => ApplySettings(SettingsStore.Current));
        }

        private void StopwatchState_Changed(object sender, EventArgs e)
        {
            RunOnUi(UpdateTexts);
        }

        private async void RunOnUi(DispatchedHandler action)
        {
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
                Log.Error("UI update failed", ex);
            }
        }
    }
}
