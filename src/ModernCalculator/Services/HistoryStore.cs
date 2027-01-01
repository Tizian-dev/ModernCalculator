using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using ModernCalculator.Core;

namespace ModernCalculator.Services
{
    /// <summary>Speichert die History als JSON-Datei im Benutzerprofil, neueste Einträge zuerst.</summary>
    public sealed class HistoryStore
    {
        public const int MaxEntries = 200;

        private static readonly DataContractJsonSerializer Serializer = new DataContractJsonSerializer(typeof(Entry[]));
        private readonly string _path;

        public HistoryStore(string path) { _path = path; }

        public static string DefaultPath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ModernCalculator", "history.json");
            }
        }

        /// <summary>
        /// Lädt alle gültigen Einträge. Liefert null, wenn die Datei gerade nicht lesbar ist.
        /// Eine beschädigte Datei wird als ".bak" aufgehoben und als leer behandelt.
        /// </summary>
        public IList<CalculationRecord> Load()
        {
            try
            {
                if (!File.Exists(_path)) return new List<CalculationRecord>();
                using (FileStream stream = File.OpenRead(_path))
                {
                    var entries = (Entry[])Serializer.ReadObject(stream) ?? new Entry[0];
                    return entries.Select(ToRecord).Where(r => r != null).Take(MaxEntries).ToList();
                }
            }
            catch (SerializationException)
            {
                BackUpCorruptFile();
                return new List<CalculationRecord>();
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        public bool Save(IEnumerable<CalculationRecord> records)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                // Erst vollständig in eine Nebendatei schreiben, damit ein Abbruch die History nicht zerstört.
                string temporary = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    using (FileStream stream = File.Create(temporary))
                        Serializer.WriteObject(stream, records.Take(MaxEntries).Select(ToEntry).ToArray());
                    if (File.Exists(_path)) File.Replace(temporary, _path, null);
                    else File.Move(temporary, _path);
                }
                finally { File.Delete(temporary); }
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        private void BackUpCorruptFile()
        {
            try { File.Copy(_path, _path + ".bak", true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static Entry ToEntry(CalculationRecord record)
        {
            return new Entry
            {
                Expression = record.Expression,
                Value = record.Result.Serialize(),
                Time = record.Time.ToString("o", CultureInfo.InvariantCulture)
            };
        }

        private static CalculationRecord ToRecord(Entry entry)
        {
            Number value;
            if (entry == null || string.IsNullOrWhiteSpace(entry.Expression) || !Number.TryDeserialize(entry.Value, out value))
                return null;
            DateTime time;
            DateTime.TryParse(entry.Time, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out time);
            return new CalculationRecord(entry.Expression, value, time);
        }

        [DataContract]
        private sealed class Entry
        {
            [DataMember(Name = "expression", Order = 0)] public string Expression { get; set; }
            [DataMember(Name = "value", Order = 1)] public string Value { get; set; }
            [DataMember(Name = "time", Order = 2)] public string Time { get; set; }
        }
    }
}
