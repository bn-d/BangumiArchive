using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Media;
using TextBox = Windows.UI.Xaml.Controls.TextBox;

namespace BangumiArchive.UIModule
{
    public partial class UIDictionary
    {
        // Longer than any number needed, while the statistics can't overflow
        private const int MaxDigits = 4;

        public UIDictionary()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Focus a search box, the actual one is inside its template
        /// </summary>
        /// <param name="searchBox"></param>
        public static void FocusSearch(AutoSuggestBox searchBox)
        {
            if (VisualTreeHelper.GetChildrenCount(searchBox) > 0 &&
                VisualTreeHelper.GetChild(searchBox, 0) is Control inner)
            {
                inner.Focus(FocusState.Keyboard);
            }
        }

        /// <summary>
        /// Give search result for search box 
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="args"></param>
        public static void SearchTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput && sender.Text.Any())
            {
                var suggestions = new List<SeriesIndex>();

                foreach (SeriesIndex i in DataManager.WatchedIdx)
                {
                    if (i.Series.Title.IndexOf(sender.Text, StringComparison.CurrentCultureIgnoreCase) >= 0
                        || i.Series.SubTitle.IndexOf(sender.Text, StringComparison.CurrentCultureIgnoreCase) >= 0)
                    {
                        suggestions.Add(i);
                    }
                }
                if (suggestions.Count > 0)
                    sender.ItemsSource = suggestions.OrderByDescending(i => i.Series.Title.StartsWith(sender.Text, StringComparison.CurrentCultureIgnoreCase) ||
                                                                            i.Series.SubTitle.StartsWith(sender.Text, StringComparison.CurrentCultureIgnoreCase)).ThenBy(i => i.Series.Title).ToList();
                else
                    sender.ItemsSource = new string[] { "No results found" };
            }
        }

        /// <summary>
        /// Handle the search result
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="args"></param>
        public static void SearchQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
        {
            if (args.ChosenSuggestion != null && args.ChosenSuggestion is SeriesIndex index)
            {
                MainPage.NavigateDetailView(index);
            }
        }

        /// <summary>
        /// Trim text for text box
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public static void TrimText(object sender, RoutedEventArgs e)
        {
            TextBox TB = (TextBox)sender;
            TB.Text = TB.Text.Trim();
        }

        /// <summary>
        /// Trim text for auto suggests box
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public static void TrimTextSuggest(object sender, RoutedEventArgs e)
        {
            AutoSuggestBox TB = (AutoSuggestBox)sender;
            TB.Text = TB.Text.Trim();
        }

        /// <summary>
        /// Only allow digit in text box
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public static void OnlyDigitBeforeTextChanging(TextBox sender, TextBoxBeforeTextChangingEventArgs e)
        {
            e.Cancel = e.NewText.Length > MaxDigits || e.NewText.Any(c => c < '0' || c > '9');
        }

        /// <summary>
        /// Show the actual value of a number that was left empty
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public static void FillEmptyNumber(object sender, RoutedEventArgs e)
        {
            TextBox TB = (TextBox)sender;
            if (TB.Text.Length == 0) TB.Text = "0";
        }

        /// <summary>
        /// Give suggestion to company input
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public static void CompanyTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs e)
        {
            // Find suggestions for search
            if (e.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
            {
                // Every suggestion can be chosen as company, so there is no "No results found" here
                string text = sender.Text;
                sender.ItemsSource = text.Length == 0 ? null : DataManager.GetCompanies()
                    .Where(i => i.IndexOf(text, StringComparison.CurrentCultureIgnoreCase) >= 0)
                    .OrderByDescending(i => i.StartsWith(text, StringComparison.CurrentCultureIgnoreCase))
                    .ToList();
            }
        }
    }
    /// <summary>
    /// Convert review rank to rank color
    /// </summary>
    public class RankColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return (Review)value switch
            {
                Review.Rank5 => new SolidColorBrush(Colors.White),
                Review.Rank4 => new SolidColorBrush(Color.FromArgb(255, 91, 235, 226)),
                Review.Rank3 => new SolidColorBrush(Color.FromArgb(255, 224, 231, 16)),
                Review.Rank2 => new SolidColorBrush(Color.FromArgb(255, 191, 191, 191)),
                Review.Rank1 => new SolidColorBrush(Color.FromArgb(255, 240, 133, 61)),
                _ => new SolidColorBrush(Colors.Black),
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Convert between numbers and the text in their text box
    /// </summary>
    public class NumberConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return ((int)value).ToString(CultureInfo.InvariantCulture);
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            // Empty while the user is typing
            return int.TryParse((string)value, NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : 0;
        }
    }

    /// <summary>
    /// Convert song list to string summary
    /// </summary>
    public class SongListConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            ObservableCollection<Song> s = (ObservableCollection<Song>)value;
            if (s == null || !s.Any())
                return "Anime Song";
            else if (s.Count == 1)
                return "1 Song";
            else return string.Concat(s.Count.ToString(), " Songs");
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// A simple pair
    /// </summary>
    public class Pair<FirstT, SecondT> : INotifyPropertyChanged
    {
        public FirstT First;
        private SecondT second;
        public SecondT Second
        {
            get { return second; }
            set
            {
                second = value;
                OnPropertyChanged("Second");
            }
        }

        public Pair(FirstT f, SecondT s)
        {
            First = f;
            Second = s;
        }

        internal void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }
}

