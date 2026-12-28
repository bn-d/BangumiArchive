using BangumiArchive.UIModule;
using System;
using System.Linq;
using System.Threading.Tasks;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Storage;
using Windows.UI.Core.Preview;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace BangumiArchive
{
    /// <summary>
    /// Provides application-specific behavior to supplement the default Application class.
    /// </summary>
    sealed partial class App : Application
    {
        // Message to show once started, or null
        private Task<string> startup;

        /// <summary>
        /// Initializes the singleton application object.  This is the first line of authored code
        /// executed, and as such is the logical equivalent of main() or WinMain().
        /// </summary>
        public App()
        {
            this.InitializeComponent();
        }

        /// <summary>
        /// Invoked when the application is launched normally by the end user.  Other entry points
        /// will be used such as when the application is launched to open a specific file.
        /// </summary>
        /// <param name="e">Details about the launch request and process.</param>
        protected override async void OnLaunched(LaunchActivatedEventArgs e) =>
            await ActivateAsync(null, e.PrelaunchActivated);

        /// <summary>
        /// Invoked when an archive file is opened from outside the app
        /// </summary>
        /// <param name="e"></param>
        protected override async void OnFileActivated(FileActivatedEventArgs e) =>
            await ActivateAsync(e.Files.OfType<StorageFile>().FirstOrDefault(), false);

        /// <summary>
        /// Start the app, or bring it to front if it is already running
        /// </summary>
        /// <param name="file">The file to open, if any</param>
        /// <param name="prelaunch"></param>
        private async Task ActivateAsync(StorageFile file, bool prelaunch)
        {
            bool isFirst = startup == null;
            if (isFirst) startup = StartAsync(file);
            string message = await startup;

            if (prelaunch) return;
            Window.Current.Activate();

            if (!isFirst)
            {
                if (file != null) await ArchiveCommands.OpenFileAsync(file);
            }
            else if (message != null)
            {
                await ArchiveCommands.ShowStartupMessageAsync(message);
            }
        }

        /// <summary>
        /// Load the data and create the main page
        /// </summary>
        private async Task<string> StartAsync(StorageFile file)
        {
            SystemNavigationManagerPreview.GetForCurrentView().CloseRequested += OnClosingAsync;

            string message = null;
            bool isOpened = false;

            if (file == null)
            {
                try
                {
                    isOpened = await DataManager.OpenLegacyAsync();
                    if (isOpened)
                    {
                        message = "Archives are now kept in " + DataManager.FileExtension + " files. " +
                            "Your existing data has been loaded, please save it to a file.";
                    }
                }
                catch (Exception ex)
                {
                    message = "The data of the previous version could not be loaded.\n\n" + ex.Message;
                }
            }

            if (!isOpened)
            {
                try
                {
                    if (file != null) await DataManager.OpenAsync(file);
                    else if (!await DataManager.OpenLastAsync()) DataManager.NewArchive();
                }
                catch (Exception ex)
                {
                    DataManager.NewArchive();
                    message = string.Format("{0} could not be opened, starting with an empty archive.\n\n{1}",
                        file?.Name ?? "The last archive", ex.Message);
                }
            }

            // Create a Frame to act as the navigation context and navigate to the first page
            Frame rootFrame = new Frame();
            rootFrame.NavigationFailed += OnNavigationFailed;
            Window.Current.Content = rootFrame;
            rootFrame.Navigate(typeof(MainPage));
            ArchiveCommands.UpdateTitle();

            return message;
        }

        /// <summary>
        /// Invoked when Navigation to a certain page fails
        /// </summary>
        /// <param name="sender">The Frame which failed navigation</param>
        /// <param name="e">Details about the navigation failure</param>
        void OnNavigationFailed(object sender, NavigationFailedEventArgs e)
        {
            throw new Exception("Failed to load Page " + e.SourcePageType.FullName);
        }

        /// <summary>
        /// Invoked when application is being closed by the user.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void OnClosingAsync(object sender, SystemNavigationCloseRequestedPreviewEventArgs e)
        {
            var deferral = e.GetDeferral();
            try
            {
                e.Handled = !await ArchiveCommands.ConfirmCloseAsync();
            }
            finally
            {
                deferral.Complete();
            }
        }
    }
}
