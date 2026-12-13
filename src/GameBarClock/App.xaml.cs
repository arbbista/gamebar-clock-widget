using System;
using Microsoft.Gaming.XboxGameBar;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace GameBarClock
{
    sealed partial class App : Application
    {
        private const string ClockWidgetId = "ClockWidget";
        private const string SettingsWidgetId = "ClockWidgetSettings";
        private const string DotWidgetId = "DotWidget";

        // Game Bar requires us to hold on to each XboxGameBarWidget for the life of its window.
        private XboxGameBarWidget clockWidget;
        private XboxGameBarWidget settingsWidget;
        private XboxGameBarWidget dotWidget;
        private ClockWidgetPage clockPage;
        private SettingsPage settingsPage;
        private DotWidgetPage dotPage;

        public App()
        {
            InitializeComponent();
            Suspending += OnSuspending;
            UnhandledException += OnUnhandledException;
            Log.Info("App started, version " + VersionText());
        }

        protected override void OnActivated(IActivatedEventArgs args)
        {
            XboxGameBarWidgetActivatedEventArgs widgetArgs = null;
            if (args.Kind == ActivationKind.Protocol)
            {
                var protocolArgs = args as IProtocolActivatedEventArgs;
                if (protocolArgs != null && protocolArgs.Uri.Scheme.Equals("ms-gamebarwidget"))
                {
                    widgetArgs = args as XboxGameBarWidgetActivatedEventArgs;
                }
            }

            if (widgetArgs == null)
            {
                Log.Info("Ignoring non-widget activation: " + args.Kind);
                return;
            }

            Log.Info("Widget activation: id=" + widgetArgs.AppExtensionId + " launch=" + widgetArgs.IsLaunchActivation);
            if (!widgetArgs.IsLaunchActivation)
            {
                return;
            }

            try
            {
                var rootFrame = new Frame();
                rootFrame.NavigationFailed += OnNavigationFailed;
                Window.Current.Content = rootFrame;

                if (widgetArgs.AppExtensionId == ClockWidgetId)
                {
                    clockWidget = new XboxGameBarWidget(widgetArgs, Window.Current.CoreWindow, rootFrame);
                    rootFrame.Navigate(typeof(ClockWidgetPage), clockWidget);
                    clockPage = rootFrame.Content as ClockWidgetPage;
                    Window.Current.Closed += ClockWindow_Closed;
                }
                else if (widgetArgs.AppExtensionId == SettingsWidgetId)
                {
                    settingsWidget = new XboxGameBarWidget(widgetArgs, Window.Current.CoreWindow, rootFrame);
                    rootFrame.Navigate(typeof(SettingsPage), settingsWidget);
                    settingsPage = rootFrame.Content as SettingsPage;
                    Window.Current.Closed += SettingsWindow_Closed;
                }
                else if (widgetArgs.AppExtensionId == DotWidgetId)
                {
                    dotWidget = new XboxGameBarWidget(widgetArgs, Window.Current.CoreWindow, rootFrame);
                    rootFrame.Navigate(typeof(DotWidgetPage), dotWidget);
                    dotPage = rootFrame.Content as DotWidgetPage;
                    Window.Current.Closed += DotWindow_Closed;
                }
                else
                {
                    Log.Info("Unknown widget id, ignoring");
                    return;
                }

                Window.Current.Activate();
            }
            catch (Exception ex)
            {
                Log.Error("Widget activation failed", ex);
            }
        }

        protected override void OnLaunched(LaunchActivatedEventArgs e)
        {
            // Started from the Start menu: show a short how-to page.
            Log.Info("Launched from Start menu");
            var rootFrame = Window.Current.Content as Frame;
            if (rootFrame == null)
            {
                rootFrame = new Frame();
                rootFrame.NavigationFailed += OnNavigationFailed;
                Window.Current.Content = rootFrame;
            }
            if (!e.PrelaunchActivated)
            {
                if (rootFrame.Content == null)
                {
                    rootFrame.Navigate(typeof(MainPage), e.Arguments);
                }
                Window.Current.Activate();
            }
        }

        private void ClockWindow_Closed(object sender, CoreWindowEventArgs e)
        {
            if (clockPage != null)
            {
                clockPage.Shutdown();
            }
            clockPage = null;
            clockWidget = null;
            Window.Current.Closed -= ClockWindow_Closed;
        }

        private void SettingsWindow_Closed(object sender, CoreWindowEventArgs e)
        {
            Log.Info("Settings window closed");
            if (settingsPage != null)
            {
                settingsPage.Shutdown();
            }
            settingsPage = null;
            settingsWidget = null;
            Window.Current.Closed -= SettingsWindow_Closed;
        }

        private void DotWindow_Closed(object sender, CoreWindowEventArgs e)
        {
            if (dotPage != null)
            {
                dotPage.Shutdown();
            }
            dotPage = null;
            dotWidget = null;
            Window.Current.Closed -= DotWindow_Closed;
        }

        private void OnNavigationFailed(object sender, NavigationFailedEventArgs e)
        {
            Log.Error("Navigation failed: " + e.SourcePageType.FullName, e.Exception);
            throw new Exception("Failed to load Page " + e.SourcePageType.FullName);
        }

        private void OnUnhandledException(object sender, Windows.UI.Xaml.UnhandledExceptionEventArgs e)
        {
            Log.Error("Unhandled exception: " + e.Message, e.Exception);
            // Keep the overlay alive rather than vanishing mid-game; the log has the details.
            e.Handled = true;
        }

        private void OnSuspending(object sender, SuspendingEventArgs e)
        {
            // Game Bar never suspends us while a widget is connected, so this is safe cleanup.
            var deferral = e.SuspendingOperation.GetDeferral();
            Log.Info("Suspending");
            try
            {
                if (clockPage != null)
                {
                    clockPage.Shutdown();
                }
                if (dotPage != null)
                {
                    dotPage.Shutdown();
                }
                if (settingsPage != null)
                {
                    settingsPage.Shutdown();
                }
            }
            catch (Exception ex)
            {
                Log.Error("Cleanup on suspend failed", ex);
            }
            clockPage = null;
            clockWidget = null;
            dotPage = null;
            dotWidget = null;
            settingsPage = null;
            settingsWidget = null;
            deferral.Complete();
        }

        private static string VersionText()
        {
            try
            {
                PackageVersion v = Package.Current.Id.Version;
                return v.Major + "." + v.Minor + "." + v.Build + "." + v.Revision;
            }
            catch
            {
                return "unknown";
            }
        }
    }
}
