using System;
using System.Globalization;
using Microsoft.Gaming.XboxGameBar;
using Windows.Foundation;
using Windows.Graphics.Display;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace GameBarClock
{
    /// <summary>
    /// The Center dot widget: a small transparent window that Game Bar centers on the screen,
    /// with the dot drawn in its middle plus the user's nudge offsets. Game Bar has no API to
    /// place a widget at exact coordinates, so the offsets cover any leftover misalignment.
    /// </summary>
    public sealed partial class DotWidgetPage : Page
    {
        private readonly DispatcherTimer boundsLogTimer = new DispatcherTimer();
        private XboxGameBarWidget widget;
        private ClockSettings settings = new ClockSettings();
        private bool shutDown;

        public DotWidgetPage()
        {
            InitializeComponent();
            // Dragging the widget raises many bounds changes; only log where it ends up.
            boundsLogTimer.Interval = TimeSpan.FromMilliseconds(600);
            boundsLogTimer.Tick += BoundsLogTimer_Tick;
            Loaded += DotWidgetPage_Loaded;
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            widget = e.Parameter as XboxGameBarWidget;
            Log.Info("Center dot widget opened (widget object " + (widget == null ? "missing" : "present") + ")");
            DotCommands.DotOpened();

            if (widget != null)
            {
                widget.SettingsClicked += Widget_SettingsClicked;
                widget.GameBarDisplayModeChanged += Widget_GameBarDisplayModeChanged;
                widget.PinnedChanged += Widget_PinnedChanged;
                widget.WindowBoundsChanged += Widget_WindowBoundsChanged;
                Log.Info("Center dot: pinned=" + widget.Pinned + " displayMode=" + widget.GameBarDisplayMode + " " + ClickThroughText());
            }

            SettingsStore.Changed += SettingsStore_Changed;
            DotCommands.CenterRequested += DotCommands_CenterRequested;

            ApplySettings(SettingsStore.Current);
            UpdateGuide();
        }

        private void DotWidgetPage_Loaded(object sender, RoutedEventArgs e)
        {
            Loaded -= DotWidgetPage_Loaded;
            // Re-center every time Game Bar opens the widget, which also fixes resolution changes.
            CenterWindow("widget opened");
        }

        /// <summary>Called by App when this widget's window closes or the app suspends (possibly off the UI thread).</summary>
        public void Shutdown()
        {
            if (shutDown)
            {
                return;
            }
            shutDown = true;
            try
            {
                // Same thread rule as the clock: DispatcherTimer must be stopped on its own thread.
                if (Dispatcher.HasThreadAccess)
                {
                    boundsLogTimer.Stop();
                }
                else
                {
                    var ignored = Dispatcher.RunAsync(CoreDispatcherPriority.High, () => boundsLogTimer.Stop());
                }
            }
            catch (Exception ex)
            {
                Log.Info("Center dot: timer not stopped, window already closed (" + ex.Message + ")");
            }
            SettingsStore.Changed -= SettingsStore_Changed;
            DotCommands.CenterRequested -= DotCommands_CenterRequested;
            if (widget != null)
            {
                widget.SettingsClicked -= Widget_SettingsClicked;
                widget.GameBarDisplayModeChanged -= Widget_GameBarDisplayModeChanged;
                widget.PinnedChanged -= Widget_PinnedChanged;
                widget.WindowBoundsChanged -= Widget_WindowBoundsChanged;
            }
            DotCommands.DotClosed();
            Log.Info("Center dot widget closed");
        }

        // ---------- Drawing ----------

        private void ApplySettings(ClockSettings s)
        {
            settings = s;
            try
            {
                double size = Math.Max(1, Math.Min(64, Math.Round(s.DotSize)));
                Dot.Width = size;
                Dot.Height = size;
                // A 1 px ring around the dot keeps it visible on bright scenes.
                DotOutline.Width = size + 2;
                DotOutline.Height = size + 2;
                DotOutline.Visibility = s.DotOutline ? Visibility.Visible : Visibility.Collapsed;
                DotShift.X = s.DotOffsetX;
                DotShift.Y = s.DotOffsetY;
                DotHost.Visibility = s.DotEnabled ? Visibility.Visible : Visibility.Collapsed;
                GuideText.Text = s.DotEnabled ? "Center dot" : "Center dot (off)";
                Log.Info("Center dot: applied size=" + size + " outline=" + s.DotOutline
                    + " offset=" + s.DotOffsetX + "," + s.DotOffsetY + " shown=" + s.DotEnabled);
            }
            catch (Exception ex)
            {
                Log.Error("Center dot: applying settings failed", ex);
            }
        }

        private void UpdateGuide()
        {
            bool playing = widget != null && widget.GameBarDisplayMode == XboxGameBarDisplayMode.PinnedOnly;
            Guide.Visibility = playing ? Visibility.Collapsed : Visibility.Visible;
        }

        // ---------- Placement ----------

        private async void CenterWindow(string reason)
        {
            if (widget == null || shutDown)
            {
                return;
            }
            try
            {
                Log.Info("Center dot: centering window (" + reason + "), before: " + PlacementText());
                await widget.CenterWindowAsync();
                Log.Info("Center dot: centered, after: " + PlacementText());
            }
            catch (Exception ex)
            {
                Log.Error("Center dot: centering window failed", ex);
            }
        }

        /// <summary>
        /// Where the widget sits compared with the screen middle. The SDK doesn't document whether
        /// WindowBounds is in raw or view pixels, so both readings are logged for troubleshooting.
        /// </summary>
        private string PlacementText()
        {
            try
            {
                Rect b = widget.WindowBounds;
                Rect content = Window.Current.Bounds;
                DisplayInformation display = DisplayInformation.GetForCurrentView();
                double scale = display.RawPixelsPerViewPixel;
                double screenW = display.ScreenWidthInRawPixels;
                double screenH = display.ScreenHeightInRawPixels;
                double midX = b.X + b.Width / 2;
                double midY = b.Y + b.Height / 2;
                return string.Format(CultureInfo.InvariantCulture,
                    "bounds={0:0.#},{1:0.#} {2:0.#}x{3:0.#} content={4:0.#}x{5:0.#} screen={6}x{7} scale={8:0.##} "
                    + "offFromCenter raw={9:0.#},{10:0.#} view={11:0.#},{12:0.#}",
                    b.X, b.Y, b.Width, b.Height, content.Width, content.Height, screenW, screenH, scale,
                    midX - screenW / 2, midY - screenH / 2,
                    midX - screenW / scale / 2, midY - screenH / scale / 2);
            }
            catch (Exception ex)
            {
                return "placement unavailable (" + ex.Message + ")";
            }
        }

        private string ClickThroughText()
        {
            try
            {
                return "clickThrough=" + widget.ClickThroughEnabled;
            }
            catch (Exception ex)
            {
                return "clickThrough=unknown (" + ex.Message + ")";
            }
        }

        private void BoundsLogTimer_Tick(object sender, object e)
        {
            boundsLogTimer.Stop();
            Log.Info("Center dot: window moved/resized: " + PlacementText());
        }

        // ---------- Game Bar and cross-window events ----------

        private async void Widget_SettingsClicked(XboxGameBarWidget sender, object args)
        {
            Log.Info("Center dot: settings gear clicked");
            try
            {
                SettingsNavigation.Request(SettingsNavigation.Dot);
                await widget.ActivateSettingsAsync();
            }
            catch (Exception ex)
            {
                Log.Error("Center dot: opening settings failed", ex);
            }
        }

        private void Widget_GameBarDisplayModeChanged(XboxGameBarWidget sender, object args)
        {
            Log.Info("Center dot: display mode " + sender.GameBarDisplayMode + " " + ClickThroughText());
            RunOnUi(UpdateGuide);
        }

        private void Widget_PinnedChanged(XboxGameBarWidget sender, object args)
        {
            Log.Info("Center dot: pinned=" + sender.Pinned);
            RunOnUi(UpdateGuide);
        }

        private void Widget_WindowBoundsChanged(XboxGameBarWidget sender, object args)
        {
            RunOnUi(() =>
            {
                boundsLogTimer.Stop();
                boundsLogTimer.Start();
            });
        }

        private void SettingsStore_Changed(object sender, EventArgs e)
        {
            RunOnUi(() => ApplySettings(SettingsStore.Current));
        }

        private void DotCommands_CenterRequested(object sender, EventArgs e)
        {
            RunOnUi(() => CenterWindow("settings button"));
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
                Log.Error("Center dot: UI update failed", ex);
            }
        }
    }
}
