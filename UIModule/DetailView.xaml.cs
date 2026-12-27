using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

namespace BangumiArchive.UIModule
{
    /// <summary>
    /// The detailed Series info view
    /// </summary>
    public sealed partial class DetailView : Page
    {
        private bool Watched;
        private ObservableCollection<SeriesIndex> Indices =>
            Watched ? DataManager.WatchedIdx : DataManager.ToWatchIdx;

        public DetailView()
        {
            InitializeComponent();
            DataContextChanged += (s, e) => Bindings.Update();
        }

        /// <summary>
        /// Receive the current SeriesIndex from previous frame
        /// </summary>
        /// <param name="e"></param>
        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            Watched = ((SeriesIndex)e.Parameter).Watched;
            if (!Watched) { SeriesSearchBox.Visibility = Visibility.Collapsed; }

            // This page is cached, the notebook may have changed since it was last shown
            Bindings.Update();
            SeriesDetail.SelectedIndex = ((SeriesIndex)e.Parameter).Index;
        }

        /// <summary>
        /// Focus the search box
        /// </summary>
        public void FocusSearch() => UIDictionary.FocusSearch(SeriesSearchBox);

        /// <summary>
        /// Add a new season
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void AddSeasonClick(object sender, RoutedEventArgs e)
        {
            AppBarButton button = (AppBarButton)sender;
            SeriesIndex si = (SeriesIndex)button.DataContext;
            si.Series.Seasons.Add(new Season());
        }

        /// <summary>
        /// Remove the last season, if the season list is not empty
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void RemoveSeasonClick(object sender, RoutedEventArgs e)
        {
            AppBarButton button = (AppBarButton)sender;
            SeriesIndex si = (SeriesIndex)button.DataContext;
            if (si.Series.Seasons.Any())
                si.Series.Seasons.RemoveAt(si.Series.Seasons.Count - 1);
        }

        /// <summary>
        /// Add a new song
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void AddSongClick(object sender, RoutedEventArgs e)
        {
            AppBarButton button = (AppBarButton)sender;
            Season s = (Season)button.DataContext;
            s.Songs.Add(new Song());
        }

        /// <summary>
        /// Delete the current song
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void DeleteSongClick(object sender, RoutedEventArgs e)
        {
            AppBarButton button = (AppBarButton)sender;
            Song song = (Song)button.DataContext;

            // The song list belongs to the season the surrounding elements are bound to
            DependencyObject parent = button;
            while (parent != null)
            {
                if (parent is FrameworkElement element && element.DataContext is Season s)
                {
                    s.Songs.Remove(song);
                    return;
                }
                parent = VisualTreeHelper.GetParent(parent);
            }
        }

        /// <summary>
        /// Change the review rank of the current Series
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ChangeRankItemClick(object sender, ItemClickEventArgs e)
        {
            ListView button = (ListView)sender;
            SeriesIndex si = (SeriesIndex)button.DataContext;
            si.Series.Review = (Review)e.ClickedItem;
        }

        /// <summary>
        /// Change the flag of the current Series
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void ChangeFlagClick(object sender, RoutedEventArgs e)
        {
            Button button = (Button)sender;
            SeriesIndex si = (SeriesIndex)button.DataContext;

            // Load the flag of the Series through file picker
            FileOpenPicker openPicker = new FileOpenPicker
            {
                ViewMode = PickerViewMode.Thumbnail,
                SuggestedStartLocation = PickerLocationId.PicturesLibrary,
                FileTypeFilter = { ".jpg", ".png" }
            };

            StorageFile file = await openPicker.PickSingleFileAsync();

            if (file == null) return;

            try
            {
                si.Series.SetFlag((await FileIO.ReadBufferAsync(file)).ToArray());
            }
            catch (Exception ex)
            {
                await ArchiveCommands.ShowMessageAsync(ex.Message, "The image could not be opened");
            }
        }

        /// <summary>
        /// Dispatch add series click
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void AddSeriesClick(object sender, RoutedEventArgs e)
        {
            if (Watched)
            {
                MainView.AddSeriesClickAsync();
            }
            else
            {
                ToWatchView.AddToWatchClickAsync();
            }
        }

        /// <summary>
        /// Back to previous page
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BackClick(object sender, RoutedEventArgs e)
        {
            if (Watched) { MainPage.NavigateMainView(); }
            else { MainPage.NavigateToWatchView(); }
        }
    }
}
