using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using System.Xml;
using Windows.Storage.Streams;
using Windows.UI.Xaml.Media.Imaging;

namespace BangumiArchive
{
    /// <summary>
    /// The data structure that holds each Bangumi item 
    /// </summary>
    [DataContract]
    public class BangumiNotebook : INotifyPropertyChanged
    {
        [DataMember]
        internal string Title
        {
            get { return title; }
            set
            {
                title = value;
                OnPropertyChanged("Title");
            }
        }
        private string title;

        [DataMember]
        internal ObservableCollection<Series> Watched;
        [DataMember]
        internal ObservableCollection<Series> ToWatch;

        public BangumiNotebook(string t)
        {
            Title = t;
            Watched = new ObservableCollection<Series>();
            ToWatch = new ObservableCollection<Series>();
        }

        /// <summary>
        /// Fill in members missing from the file, constructors are skipped on deserialization
        /// </summary>
        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            title ??= "";
            Watched ??= new ObservableCollection<Series>();
            ToWatch ??= new ObservableCollection<Series>();
        }

        public override string ToString() => Title;

        internal void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    /// <summary>
    /// Series class
    /// </summary>
    [DataContract]
    public class Series : INotifyPropertyChanged
    {
        [DataMember]
        public string Title
        {
            get { return title; }
            set
            {
                title = value;
                OnPropertyChanged("Title");
            }
        }
        private string title;

        [DataMember]
        internal string SubTitle
        {
            get { return subtitle; }
            set
            {
                subtitle = value;
                OnPropertyChanged("SubTitle");
            }
        }
        private string subtitle;

        [DataMember]
        private int Rank;
        internal Review Review
        {
            get { return (Review)Rank; }
            set
            {
                Rank = (int)value;
                OnPropertyChanged("Review");
            }
        }

        [DataMember]
        internal ObservableCollection<Season> Seasons;
        [DataMember]
        internal ObservableCollection<string> CVs;
        [DataMember]
        internal bool IsWatching;
        public bool? IsWatchingNullable
        {
            get { return IsWatching; }
            set { IsWatching = (bool)value; }
        }
        [DataMember]
        internal bool IsLive;
        public bool? IsLiveNullable
        {
            get { return IsLive; }
            set { IsLive = (bool)value; }
        }

        [DataMember]
        internal byte[] FlagByte;
        /// <summary>
        /// The decoded flag, decoded on first use and cached until the flag is changed
        /// </summary>
        public BitmapImage Flag
        {
            get
            {
                if (_flag == null && FlagByte != null && FlagByte.Length > 0)
                {
                    // Flags are never displayed larger than 40x40
                    _flag = new BitmapImage
                    {
                        DecodePixelType = DecodePixelType.Logical,
                        DecodePixelWidth = 40
                    };
                    _ = LoadBitmapAsync(_flag, FlagByte);
                }
                return _flag;
            }
        }
        private BitmapImage _flag;

        public Series(string t = "")
        {
            Title = t;
            SubTitle = "";
            Review = Review.NoRank;
            Seasons = new ObservableCollection<Season>();
            CVs = new ObservableCollection<string>();
            IsWatchingNullable = false;
            IsLiveNullable = false;

            FlagByte = null;
        }

        /// <summary>
        /// Fill in members missing from the file, constructors are skipped on deserialization
        /// </summary>
        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            title ??= "";
            subtitle ??= "";
            if (!Enum.IsDefined(typeof(Review), Rank)) Rank = (int)Review.NoRank;
            Seasons ??= new ObservableCollection<Season>();
            CVs ??= new ObservableCollection<string>();
        }

        /// <summary>
        /// Replace the flag
        /// </summary>
        /// <param name="data"></param>
        internal void SetFlag(byte[] data)
        {
            FlagByte = data;
            _flag = null;
            OnPropertyChanged("Flag");
        }

        public bool HasSeason() { return Seasons.Count > 0; }

        public override string ToString() { return Title; }

        /// <summary>
        /// Decode byte[] into the bitmap image
        /// </summary>
        private static async Task LoadBitmapAsync(BitmapImage bitmap, byte[] data)
        {
            try
            {
                using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
                await stream.WriteAsync(data.AsBuffer());
                stream.Seek(0);
                await bitmap.SetSourceAsync(stream);
            }
            catch (Exception)
            {
                // Not a readable image, leave the flag blank
            }
        }

        internal void OnPropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    /// <summary>
    /// Enum for series review
    /// </summary>
    public enum Review
    {
        Rank5 = 0,
        Rank4 = 1,
        Rank3 = 2,
        Rank2 = 3,
        Rank1 = 4,
        NoRank = 5,
    }

    public static class ReviewHelper
    {
        public readonly static List<Review> All = Enum.GetValues(typeof(Review)).Cast<Review>().ToList();
        public static int Count => All.Count;

        public static string ToString(Review r)
        {
            return r switch
            {
                Review.Rank5 => "Rank 5",
                Review.Rank4 => "Rank 4",
                Review.Rank3 => "Rank 3",
                Review.Rank2 => "Rank 2",
                Review.Rank1 => "Rank 1",
                _ => "No Rank",
            };
        }

        public static Review FromString(string s)
        {
            return s switch
            {
                "Rank 5" => Review.Rank5,
                "Rank 4" => Review.Rank4,
                "Rank 3" => Review.Rank3,
                "Rank 2" => Review.Rank2,
                "Rank 1" => Review.Rank1,
                _ => Review.NoRank,
            };
        }
    }

    /// <summary>
    /// Season class
    /// </summary>
    [DataContract]
    internal class Season : INotifyPropertyChanged
    {
        [DataMember] internal string SeasonTitle;
        // A calendar day, saved without UTC offset so that it is the same in every time zone
        internal DateTime Date;
        [DataMember(Name = "Date")]
        private string DateText
        {
            get { return XmlConvert.ToString(Date, XmlDateTimeSerializationMode.Unspecified); }
            set
            {
                // Older versions saved an offset, ignore it to keep the day as it was entered
                int time = value.IndexOf('T');
                int offset = time < 0 ? -1 : value.IndexOfAny(new[] { 'Z', '+', '-' }, time);
                Date = XmlConvert.ToDateTime(offset < 0 ? value : value.Substring(0, offset),
                    XmlDateTimeSerializationMode.Unspecified);
            }
        }
        [DataMember] internal string Company;
        [DataMember] internal ObservableCollection<Song> Songs;
        [DataMember] internal int Episode;
        [DataMember] internal int Extra;
        [DataMember] internal int Time;
        [DataMember] internal int Length;

        public Season()
        {
            SeasonTitle = "";
            Date = DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Unspecified);
            Company = "";
            Songs = new ObservableCollection<Song>();
            Extra = 0;
            Time = 0;
            Episode = 12;
            Length = 24;
        }

        /// <summary>
        /// Fill in members missing from the file, constructors are skipped on deserialization
        /// </summary>
        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            SeasonTitle ??= "";
            Company ??= "";
            Songs ??= new ObservableCollection<Song>();
        }

        /// <summary>
        /// The date in the form used by CalendarDatePicker
        /// </summary>
        internal DateTimeOffset? PickerDate
        {
            get
            {
                if (Date.Year < 1900) return null;
                return new DateTimeOffset(DateTime.SpecifyKind(Date, DateTimeKind.Local));
            }
            set
            {
                if (value is DateTimeOffset picked)
                {
                    DateTime day = DateTime.SpecifyKind(picked.LocalDateTime.Date, DateTimeKind.Unspecified);
                    if (day != Date.Date) Date = day;
                }
                else
                {
                    // A season always has a date, show the current one again when it is deselected
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("PickerDate"));
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    [DataContract]
    internal class Song
    {
        [DataMember] public string Name;

        public Song()
        {
            Name = "";
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context) => Name ??= "";
    }
}
