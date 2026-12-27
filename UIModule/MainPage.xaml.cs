using System;
using Windows.System;
using Windows.UI.Core;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;

namespace BangumiArchive.UIModule
{
    public sealed partial class MainPage : Page
    {

        private static MainPage current;
        private static Pivot static_MainPivot;
        private static Frame static_MainFrame;
        private static Frame static_ToWatchFrame;

        public MainPage()
        {
            InitializeComponent();
            DataContextChanged += (s, e) => Bindings.Update();

            current = this;
            static_MainPivot = MainPivot;
            static_MainFrame = MainFrame;
            static_ToWatchFrame = ToWatchFrame;

            // The other tabs are created when they are first shown
            MainFrame.Navigate(typeof(MainView));
            MainPivot.SelectionChanged += (s, e) => ShowTab();

            AddShortcuts();
        }

        /// <summary>
        /// Create or update the content of the selected tab
        /// </summary>
        private void ShowTab()
        {
            switch (MainPivot.SelectedIndex)
            {
                case 1:
                    if (ToWatchFrame.Content == null) ToWatchFrame.Navigate(typeof(ToWatchView));
                    break;
                case 2:
                    if (ScheduleFrame.Content is ScheduleView schedule) schedule.Refresh();
                    else ScheduleFrame.Navigate(typeof(ScheduleView));
                    break;
                case 3:
                    if (StatisticsFrame.Content is StatisticsView statistics) statistics.Refresh();
                    else if (StatisticsFrame.Content == null) StatisticsFrame.Navigate(typeof(StatisticsView));
                    break;
            }
        }

        /// <summary>
        /// Reload everything after the archive has been replaced
        /// </summary>
        public static void Reload()
        {
            current.ReloadAll();
            current.Bindings.Update();
        }

        /// <summary>
        /// Reload all frames created so far
        /// </summary>
        private void ReloadAll()
        {
            MainFrame.Navigate(typeof(MainView));
            ((MainView)MainFrame.Content).Refresh();

            if (ToWatchFrame.Content != null)
            {
                ToWatchFrame.Navigate(typeof(ToWatchView));
                ((ToWatchView)ToWatchFrame.Content).Refresh();
            }

            if (ScheduleFrame.Content != null)
            {
                ((ScheduleView)ScheduleFrame.Content).Refresh();
            }

            if (StatisticsFrame.Content != null)
            {
                StatisticsFrame.Navigate(typeof(StatisticsView));
                ((StatisticsView)StatisticsFrame.Content).Refresh();
            }

            // The history refers to series of the previous archive or notebook
            foreach (Frame frame in new[] { MainFrame, ToWatchFrame, StatisticsFrame })
            {
                frame.BackStack.Clear();
            }
        }

        /// <summary>
        /// Navigate to the MainView
        /// </summary>
        public static void NavigateMainView()
        {
            static_MainFrame.Navigate(typeof(MainView));
            static_MainPivot.SelectedIndex = 0;
        }

        /// <summary>
        /// Navigate to the ToWatchView
        /// </summary>
        public static void NavigateToWatchView()
        {
            static_ToWatchFrame.Navigate(typeof(ToWatchView));
            static_MainPivot.SelectedIndex = 1;
        }

        /// <summary>
        /// Navigate to Series DetailView
        /// </summary>
        /// <param name="index"></param>
        public static void NavigateDetailView(SeriesIndex index)
        {
            if (index.Watched)
            {
                static_MainFrame.Navigate(typeof(DetailView), index);
                static_MainPivot.SelectedIndex = 0;
            }
            else
            {
                static_ToWatchFrame.Navigate(typeof(DetailView), index);
                static_MainPivot.SelectedIndex = 1;
            }
        }

        /// <summary>
        /// Register the keyboard shortcuts, they work on every tab
        /// </summary>
        private void AddShortcuts()
        {
            const VirtualKeyModifiers ctrl = VirtualKeyModifiers.Control;
            const VirtualKeyModifiers shift = VirtualKeyModifiers.Shift;

            AddShortcut(VirtualKey.N, ctrl, ArchiveCommands.New);
            AddShortcut(VirtualKey.O, ctrl, ArchiveCommands.Open);
            AddShortcut(VirtualKey.S, ctrl, ArchiveCommands.Save);
            AddShortcut(VirtualKey.S, ctrl | shift, ArchiveCommands.SaveAs);

            AddShortcut(VirtualKey.F, ctrl, FocusSearch);
            AddShortcut(VirtualKey.N, ctrl | shift, AddSeries);
            AddShortcut(VirtualKey.Left, VirtualKeyModifiers.Menu, GoBack);
            AddShortcut(VirtualKey.F5, VirtualKeyModifiers.None, ShowTab);

            for (int i = 0; i < MainPivot.Items.Count; ++i)
            {
                int tab = i;
                AddShortcut(VirtualKey.Number1 + i, ctrl, () => MainPivot.SelectedIndex = tab);
            }
        }

        private void AddShortcut(VirtualKey key, VirtualKeyModifiers modifiers, Action action)
        {
            var accelerator = new KeyboardAccelerator { Key = key, Modifiers = modifiers };
            accelerator.Invoked += (s, e) =>
            {
                e.Handled = true;
                // Don't change anything behind an open dialog
                if (!InputDialog.IsOpen) action();
            };
            RootGrid.KeyboardAccelerators.Add(accelerator);
        }

        /// <summary>
        /// Go to the search box, which is on the main tab
        /// </summary>
        private async void FocusSearch()
        {
            MainPivot.SelectedIndex = 0;
            // The tab can only be focused once it has been laid out
            await Dispatcher.RunAsync(CoreDispatcherPriority.Low, () =>
            {
                if (MainFrame.Content is MainView main) main.FocusSearch();
                else if (MainFrame.Content is DetailView detail) detail.FocusSearch();
            });
        }

        /// <summary>
        /// Add a series to the list of the current tab
        /// </summary>
        private void AddSeries()
        {
            if (MainPivot.SelectedIndex == 1) ToWatchView.AddToWatchClickAsync();
            else MainView.AddSeriesClickAsync();
        }

        /// <summary>
        /// Leave the details or songs shown in the current tab
        /// </summary>
        private void GoBack()
        {
            switch (MainPivot.SelectedIndex)
            {
                case 0 when MainFrame.Content is DetailView:
                    NavigateMainView();
                    break;
                case 1 when ToWatchFrame.Content is DetailView:
                    NavigateToWatchView();
                    break;
                case 3 when StatisticsFrame.Content is SongView:
                    StatisticsFrame.Navigate(typeof(StatisticsView));
                    break;
            }
        }

        /// <summary>
        /// Add new Notebook
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void AddNotebookClickAsync(object sender, Windows.UI.Xaml.RoutedEventArgs e)
        {
            // Show input dialog to get the new Notebook name
            string name = await InputDialog.PromptAsync("Add Notebook");
            if (name == null) return;

            DataManager.Notebook.Add(name);

            ReloadAll();
        }

        /// <summary>
        /// Rename the current Notebook
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void RenameNotebookClickAsync(object sender, Windows.UI.Xaml.RoutedEventArgs e)
        {
            AppBarButton button = (AppBarButton)sender;
            BangumiNotebook notebook = (BangumiNotebook)button.DataContext;

            // Show input dialog to get the new Notebook name
            string name = await InputDialog.PromptAsync("Rename Notebook", notebook.Title);
            if (name == null) return;

            notebook.Title = name;
        }

        /// <summary>
        /// Delete the current Notebook
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void DeleteNotebookClick(object sender, Windows.UI.Xaml.RoutedEventArgs e)
        {
            AppBarButton button = (AppBarButton)sender;
            BangumiNotebook notebook = (BangumiNotebook)button.DataContext;

            if (!await ArchiveCommands.ConfirmDeleteAsync(notebook.Title)) return;

            if (DataManager.Notebook.Remove(notebook)) ReloadAll();
        }

        /// <summary>
        /// Change the current Notebook
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void NotebookItemClick(object sender, ItemClickEventArgs e)
        {
            if (DataManager.Notebook.Change((BangumiNotebook)e.ClickedItem)) ReloadAll();
        }
    }
}
