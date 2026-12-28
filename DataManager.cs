using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Xml;
using Windows.Storage;
using Windows.Storage.AccessCache;
using Windows.Storage.Provider;
using Windows.Storage.Streams;
using BangumiArchiveType =
    System.Collections.ObjectModel.ObservableCollection<BangumiArchive.BangumiNotebook>;

namespace BangumiArchive
{
    /// <summary>
    /// A class that wraps Series and index
    /// </summary>
    public class SeriesIndex
    {
        public int Index;
        public bool Watched;
        public Series Series { get; }

        public SeriesIndex(Series series, int index, bool watched)
        {
            Series = series;
            Index = index;
            Watched = watched;
        }

        public string IndexString =>
            Watched ? (Index + 1).ToString() : "";

        public override string ToString() { return Series.Title; }
    }

    /// <summary>
    /// A class for all the global variable
    /// </summary>
    public static class DataManager
    {
        public const string FileExtension = ".bgmarc";
        public const string LegacyExtension = ".xml";

        // Where versions without archive files kept the data
        private const string LegacyFileName = "BangumiArchive.xml";
        private const string LegacyOfferedKey = "LegacyOffered";
        private const string LegacyDoneKey = "LegacyDone";
        private const string LastFileToken = "LastArchive";

        private static readonly DataContractSerializer Serializer =
            new DataContractSerializer(typeof(BangumiArchiveType));

        private static int ArcIndex = 0;
        internal static BangumiArchiveType Archive;
        private static ObservableCollection<SeriesIndex> WatchedIndices;
        private static ObservableCollection<SeriesIndex> ToWatchIndices;

        // Hash of the archive as last read from or written to file, null if it is in no file yet
        private static byte[] SavedHash;

        /// <summary>
        /// The opened file, null if the archive has not been saved to a file yet
        /// </summary>
        public static StorageFile CurrentFile { get; private set; }

        internal static ObservableCollection<Series> WatchedSeries
        {
            get { return Archive[ArcIndex].Watched; }
            set { Archive[ArcIndex].Watched = value; }
        }

        public static ObservableCollection<SeriesIndex> WatchedIdx => WatchedIndices;
        internal static ObservableCollection<Series> ToWatchSeries
        {
            get { return Archive[ArcIndex].ToWatch; }
            set { Archive[ArcIndex].ToWatch = value; }
        }
        public static ObservableCollection<SeriesIndex> ToWatchIdx => ToWatchIndices;

        /// <summary>
        /// Start with a new empty archive
        /// </summary>
        public static void NewArchive()
        {
            var archive = new BangumiArchiveType { new BangumiNotebook("New Notebook") };
            SetArchive(archive, null, ComputeHash(Serialize(archive)));
        }

        /// <summary>
        /// Open an archive file. If it can't be read this throws and the current archive is kept.
        /// </summary>
        /// <param name="file"></param>
        public static async Task OpenAsync(StorageFile file)
        {
            var (archive, hash) = await ReadAsync(file);

            if (string.Equals(file.FileType, FileExtension, StringComparison.OrdinalIgnoreCase))
            {
                SetArchive(archive, file, hash);
                RememberFile(file);
            }
            else
            {
                // XML exported by older versions, has to be saved as a new archive file
                SetArchive(archive, null, null);
            }
        }

        /// <summary>
        /// Open the data older versions kept in local storage, until an archive is saved after this.
        /// The local copy is never modified or deleted.
        /// </summary>
        /// <returns>false if there is no such data</returns>
        public static async Task<bool> OpenLegacyAsync()
        {
            var settings = ApplicationData.Current.LocalSettings.Values;
            if (settings.ContainsKey(LegacyDoneKey)) return false;

            IStorageItem item = await ApplicationData.Current.LocalFolder.TryGetItemAsync(LegacyFileName);
            if (!(item is StorageFile file)) return false;

            // Also if it turns out to be unreadable, or it would be tried on every launch
            settings[LegacyOfferedKey] = true;
            await OpenAsync(file);
            return true;
        }

        /// <summary>
        /// Open the file used last time
        /// </summary>
        /// <returns>false if there is no such file</returns>
        public static async Task<bool> OpenLastAsync()
        {
            var list = StorageApplicationPermissions.FutureAccessList;
            if (!list.ContainsItem(LastFileToken)) return false;

            await OpenAsync(await list.GetFileAsync(LastFileToken));
            return true;
        }

        /// <summary>
        /// Write the archive to a file, which becomes the current file. Throws if it can't be written.
        /// </summary>
        /// <param name="file"></param>
        public static async Task SaveAsync(StorageFile file)
        {
            byte[] data = Serialize(Archive);

            // Let sync providers such as OneDrive wait for the complete file
            CachedFileManager.DeferUpdates(file);
            await FileIO.WriteBytesAsync(file, data);
            FileUpdateStatus status = await CachedFileManager.CompleteUpdatesAsync(file);
            if (status != FileUpdateStatus.Complete && status != FileUpdateStatus.CompleteAndRenamed)
                throw new IOException(string.Format("{0} could not be updated ({1}).", file.Name, status));

            CurrentFile = file;
            SavedHash = ComputeHash(data);
            RememberFile(file);

            // Once the old data has been offered, saving any archive settles which one is in use
            var settings = ApplicationData.Current.LocalSettings.Values;
            if (settings.ContainsKey(LegacyOfferedKey)) settings[LegacyDoneKey] = true;
        }

        /// <summary>
        /// Check whether data have changed since last saving
        /// </summary>
        /// <returns></returns>
        public static bool IsDataChanged() =>
            SavedHash == null || !SavedHash.SequenceEqual(ComputeHash(Serialize(Archive)));

        /// <summary>
        /// All the companies in the current notebook
        /// </summary>
        public static IEnumerable<string> GetCompanies() =>
            WatchedSeries.SelectMany(a => a.Seasons).Select(s => s.Company)
                .Where(c => !string.IsNullOrEmpty(c)).Distinct();

        /// <summary>
        /// Replace the whole archive
        /// </summary>
        private static void SetArchive(BangumiArchiveType archive, StorageFile file, byte[] savedHash)
        {
            Archive = archive;
            ArcIndex = 0;
            CurrentFile = file;
            SavedHash = savedHash;
            ResetSeriesIndices();
        }

        /// <summary>
        /// Reopen this file on the next launch
        /// </summary>
        private static void RememberFile(StorageFile file)
        {
            try
            {
                StorageApplicationPermissions.FutureAccessList.AddOrReplace(LastFileToken, file);
            }
            catch (Exception)
            {
                // Some locations can't be remembered, the file itself is still usable
            }
        }

        /// <summary>
        /// Read an archive and its hash
        /// </summary>
        private static async Task<(BangumiArchiveType, byte[])> ReadAsync(StorageFile file)
        {
            IBuffer buffer = await FileIO.ReadBufferAsync(file);

            return await Task.Run(() =>
            {
                BangumiArchiveType archive = null;
                try
                {
                    using Stream stream = buffer.AsStream();
                    archive = (BangumiArchiveType)Serializer.ReadObject(stream);
                }
                catch (SerializationException) { }
                catch (XmlException) { }
                catch (FormatException) { }

                if (archive == null)
                    throw new InvalidDataException(file.Name + " is not a valid Bangumi archive.");
                if (archive.Count == 0) archive.Add(new BangumiNotebook("New Notebook"));

                // Hash what would be written rather than the file itself, so files
                // formatted differently don't count as changed
                return (archive, ComputeHash(Serialize(archive)));
            });
        }

        private static byte[] Serialize(BangumiArchiveType archive)
        {
            using MemoryStream stream = new MemoryStream();
            Serializer.WriteObject(stream, archive);
            return stream.ToArray();
        }

        private static byte[] ComputeHash(byte[] data)
        {
            using SHA256 sha = SHA256.Create();
            return sha.ComputeHash(data);
        }

        /// <summary>
        /// Reset the index list
        /// </summary>
        private static void ResetSeriesIndices()
        {
            WatchedIndices = new ObservableCollection<SeriesIndex>(
                WatchedSeries.Select((s, i) => new SeriesIndex(s, i, true)));
            ToWatchIndices = new ObservableCollection<SeriesIndex>(
                ToWatchSeries.Select((s, i) => new SeriesIndex(s, i, false)));
        }

        public class Notebook
        {
            /// <summary>
            /// Add a new Notebook
            /// </summary>
            /// <param name="name"></param>
            public static void Add(string name)
            {
                Archive.Add(new BangumiNotebook(name));
                Change(Archive.Count - 1);
            }

            /// <summary>
            /// Remove the selected Notebook
            /// </summary>
            /// <param name="dataContext"></param>
            public static bool Remove(BangumiNotebook notebook)
            {
                int index = Archive.IndexOf(notebook);
                if (index < 0) return false;

                // Add new notebook if this is the last one
                if (Archive.Count <= 1)
                {
                    Archive.Add(new BangumiNotebook("New Notebook"));
                }

                Archive.RemoveAt(index);
                if (index == ArcIndex)
                {
                    ArcIndex = 0;
                    ResetSeriesIndices();
                    return true;
                }
                else if (index < ArcIndex)
                {
                    ArcIndex -= 1;
                }
                return false;
            }

            /// <summary>
            /// Change the current Notebook
            /// </summary>
            /// <param name="notebook"></param>
            public static bool Change(BangumiNotebook notebook)
            {
                return Change(Archive.IndexOf(notebook));
            }

            /// <summary>
            /// Change the current Notebook
            /// </summary>
            /// <param name="clickedItem"></param>
            public static bool Change(int index)
            {
                if (index < 0 || ArcIndex == index) return false;

                ArcIndex = index;
                ResetSeriesIndices();
                return true;
            }
        }

        public class Watched
        {
            /// <summary>
            /// Add a new series to the watched list
            /// </summary>
            /// <param name="name"></param>
            /// <returns></returns>
            public static SeriesIndex Add(string name)
            {
                int index = WatchedSeries.Count;
                Series series = new Series(name);
                WatchedSeries.Add(series);
                WatchedIndices.Add(new SeriesIndex(series, index, true));

                return WatchedIndices[index];
            }
        }

        public class ToWatch
        {
            /// <summary>
            /// Add a new series to the to-watch list
            /// </summary>
            /// <param name="name"></param>
            /// <returns></returns>
            public static SeriesIndex Add(string name)
            {
                int index = ToWatchSeries.Count;
                Series series = new Series(name);
                ToWatchSeries.Add(series);
                ToWatchIndices.Add(new SeriesIndex(series, index, false));

                return ToWatchIndices[index];
            }

            /// <summary>
            /// Move the selected to-watch series to the watched list
            /// </summary>
            /// <param name="index"></param>
            /// <returns></returns>
            public static SeriesIndex MoveToWatched(int index)
            {
                int watchedIndex = WatchedSeries.Count;

                Series series = ToWatchSeries[index];
                WatchedSeries.Add(series);
                WatchedIndices.Add(new SeriesIndex(series, watchedIndex, true));

                Remove(index);

                return WatchedIndices[watchedIndex];
            }

            /// <summary>
            /// Remove the selected to-watch series
            /// </summary>
            /// <param name="index"></param>
            public static void Remove(int index)
            {
                ToWatchSeries.RemoveAt(index);
                ToWatchIdx.RemoveAt(index);
                foreach (var si in ToWatchIdx)
                {
                    if (si.Index > index) { si.Index -= 1; }
                }
            }
        }

    }
}
