using System;
using System.Threading.Tasks;
using Windows.UI.Xaml.Controls;

namespace BangumiArchive.UIModule
{
    /// <summary>
    /// A content dialog for the input of the name of anime
    /// </summary>
    public sealed partial class InputDialog : ContentDialog
    {
        public static bool IsOpen { get; private set; }

        private InputDialog(string message, string text)
        {
            InitializeComponent();
            Title = message;
            Inbox.Text = text;
            Inbox.SelectAll();
            UpdateButton();
        }

        /// <summary>
        /// Ask for a name
        /// </summary>
        /// <param name="message"></param>
        /// <param name="text">The initial name</param>
        /// <returns>The trimmed name, null if cancelled</returns>
        public static async Task<string> PromptAsync(string message, string text = "")
        {
            // Showing two content dialogs at once throws
            if (IsOpen) return null;

            IsOpen = true;
            try
            {
                var dialog = new InputDialog(message, text);
                return await dialog.ShowAsync() == ContentDialogResult.Primary ? dialog.Inbox.Text.Trim() : null;
            }
            finally
            {
                IsOpen = false;
                ArchiveCommands.OpenPendingFile();
            }
        }

        private void InboxTextChanged(object sender, TextChangedEventArgs e) => UpdateButton();

        private void UpdateButton() => IsPrimaryButtonEnabled = !string.IsNullOrWhiteSpace(Inbox.Text);
    }
}
