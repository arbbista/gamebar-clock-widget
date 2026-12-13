using System;
using Windows.Storage;
using Windows.System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace GameBarClock
{
    public sealed partial class MainPage : Page
    {
        public MainPage()
        {
            InitializeComponent();
        }

        private async void OpenLogs_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Log.Info("Opening log folder from main page");
                await Launcher.LaunchFolderAsync(ApplicationData.Current.LocalFolder);
            }
            catch (Exception ex)
            {
                Log.Error("Opening log folder failed", ex);
            }
        }
    }
}
