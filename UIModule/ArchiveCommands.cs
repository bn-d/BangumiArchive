using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.UI.Popups;
using Windows.UI.ViewManagement;

namespace BangumiArchive.UIModule
{
    /// <summary>
    /// The file commands, including their pickers and dialogs
    /// </summary>
    public static class ArchiveCommands
    {
        // Only one command runs at a time, showing a second dialog or picker throws
        private static bool isBusy = false;

        public static async void New() => await RunAsync(async () =>
        {
            if (!await ConfirmDiscardAsync()) return false;

            DataManager.NewArchive();
            MainPage.Reload();
            return true;
        });

        public static async void Open() => await RunAsync(async () =>
        {
            if (!await ConfirmDiscardAsync()) return false;

            FileOpenPicker picker = new FileOpenPicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                FileTypeFilter = { DataManager.FileExtension, DataManager.LegacyExtension }
            };
            StorageFile file = await picker.PickSingleFileAsync();
            if (file == null) return false;

            await DataManager.OpenAsync(file);
            MainPage.Reload();
            return true;
        });

        public static async void Save() => await RunAsync(SaveCurrentAsync);

        public static async void SaveAs() => await RunAsync(PickAndSaveAsync);

        /// <summary>
        /// Open a file while the app is already running
        /// </summary>
        /// <param name="file"></param>
        internal static Task<bool> OpenFileAsync(StorageFile file) => RunAsync(async () =>
        {
            if (!await ConfirmDiscardAsync()) return false;

            await DataManager.OpenAsync(file);
            MainPage.Reload();
            return true;
        });

        /// <summary>
        /// Ask to save unsaved changes before closing
        /// </summary>
        /// <returns>Whether the app can be closed</returns>
        internal static Task<bool> ConfirmCloseAsync() => RunAsync(ConfirmDiscardAsync);

        /// <summary>
        /// Ask before deleting a whole notebook
        /// </summary>
        /// <param name="name"></param>
        internal static Task<bool> ConfirmDeleteAsync(string name) => RunAsync(async () =>
        {
            var delete = new UICommand("Delete");
            var dialog = new MessageDialog(
                string.Format("All series in \"{0}\" will be deleted.", name), "Delete this notebook?")
            {
                Commands = { delete, new UICommand("Cancel") },
                DefaultCommandIndex = 1,
                CancelCommandIndex = 1
            };
            return await dialog.ShowAsync() == delete;
        });

        /// <summary>
        /// Show the name of the current file in the title bar
        /// </summary>
        internal static void UpdateTitle()
        {
            ApplicationView.GetForCurrentView().Title = DataManager.CurrentFile?.Name ?? "Untitled";
        }

        internal static async Task ShowMessageAsync(string message, string title)
        {
            try
            {
                await new MessageDialog(message, title).ShowAsync();
            }
            catch (Exception)
            {
                // Another dialog is already open
            }
        }

        /// <summary>
        /// Run a command unless another one is still running, and report its failure
        /// </summary>
        /// <returns>Whether the command was completed</returns>
        private static async Task<bool> RunAsync(Func<Task<bool>> command)
        {
            if (isBusy) return false;

            isBusy = true;
            try
            {
                return await command();
            }
            catch (Exception e)
            {
                await ShowMessageAsync(e.Message, "The archive could not be opened or saved");
                return false;
            }
            finally
            {
                isBusy = false;
                UpdateTitle();
            }
        }

        private static async Task<bool> SaveCurrentAsync()
        {
            if (DataManager.CurrentFile == null) return await PickAndSaveAsync();

            await DataManager.SaveAsync(DataManager.CurrentFile);
            return true;
        }

        private static async Task<bool> PickAndSaveAsync()
        {
            FileSavePicker picker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                SuggestedFileName = DataManager.CurrentFile?.DisplayName ?? "BangumiArchive",
                FileTypeChoices = { { "Bangumi Archive", new List<string> { DataManager.FileExtension } } }
            };
            StorageFile file = await picker.PickSaveFileAsync();
            if (file == null) return false;

            await DataManager.SaveAsync(file);
            return true;
        }

        /// <summary>
        /// Ask to save unsaved changes
        /// </summary>
        /// <returns>false if the current archive has to be kept open</returns>
        private static async Task<bool> ConfirmDiscardAsync()
        {
            if (!DataManager.IsDataChanged()) return true;

            var save = new UICommand("Save");
            var discard = new UICommand("Don't save");
            var cancel = new UICommand("Cancel");
            var dialog = new MessageDialog(
                string.Format("There are unsaved changes in {0}.", DataManager.CurrentFile?.Name ?? "this archive"),
                "Do you want to save your changes?")
            {
                Commands = { save, discard, cancel },
                DefaultCommandIndex = 0,
                CancelCommandIndex = 2
            };

            IUICommand result = await dialog.ShowAsync();
            if (result == save) return await SaveCurrentAsync();
            return result == discard;
        }
    }
}
