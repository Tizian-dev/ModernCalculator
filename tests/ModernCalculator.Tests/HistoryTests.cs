using System;
using System.IO;
using System.Linq;
using ModernCalculator.Core;
using ModernCalculator.Services;
using ModernCalculator.ViewModels;

namespace ModernCalculator.Tests
{
    public class HistoryTests
    {
        private readonly string _path = Path.Combine(Path.GetTempPath(), "ModernCalculator.Tests", Guid.NewGuid().ToString("N"), "history.json");

        private CalculatorViewModel NewViewModel() { return new CalculatorViewModel(new HistoryStore(_path)); }
        private static void Type(CalculatorViewModel vm, string keys)
        {
            foreach (char c in keys) { CalculatorKey key; KeyboardMap.TryGetKey(c, out key); vm.KeyCommand.Execute(key); }
        }

        [Test] public void MissingFileGivesEmptyHistory() { Check.Equal(0, NewViewModel().History.Count); }
        [Test] public void NewestEntryComesFirstAndSurvivesRestart()
        {
            var vm = NewViewModel(); Type(vm, "1/3="); Type(vm, "1000*2=");
            var again = NewViewModel();
            Check.Equal(2, again.History.Count);
            Check.Equal("1000 × 2", again.History[0].Expression); Check.Equal("2,000", again.History[0].Result);
            again.UseHistoryCommand.Execute(again.History[1]);
            Type(again, "*3="); Check.Equal("1", again.DisplayText);
        }
        [Test] public void ClearHistoryPersists()
        {
            var vm = NewViewModel(); Type(vm, "1+1=");
            Check.True(vm.HasHistory, "no history"); vm.ClearHistoryCommand.Execute(null);
            Check.True(!vm.HasHistory, "still history"); Check.Equal(0, NewViewModel().History.Count);
        }
        [Test] public void CorruptFileIsToleratedAndKeptAsBackup()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)); File.WriteAllText(_path, "{ not json");
            var vm = NewViewModel(); Check.Equal(0, vm.History.Count);
            Check.True(File.Exists(_path + ".bak"), "no backup");
            Type(vm, "1+1="); Check.Equal(1, NewViewModel().History.Count);
        }
        [Test] public void InvalidEntriesAreSkipped()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            File.WriteAllText(_path, "[null,{\"expression\":\"1 + 1\",\"value\":\"2/1\",\"time\":\"2027-01-01T00:00:00Z\"},{\"expression\":\"x\",\"value\":\"1/0\"},{}]");
            Check.Equal(1, NewViewModel().History.Count);
        }
        [Test] public void HistoryIsLimited()
        {
            var vm = NewViewModel(); Type(vm, "1+1="); for (int i = 0; i < HistoryStore.MaxEntries + 5; i++) Type(vm, "=");
            Check.Equal(HistoryStore.MaxEntries, vm.History.Count); Check.Equal(HistoryStore.MaxEntries, NewViewModel().History.Count);
        }
        [Test] public void TwoWindowsDoNotOverwriteEachOther()
        {
            var a = NewViewModel(); var b = NewViewModel(); Type(a, "1+1="); Type(b, "2+2=");
            Check.Equal(2, NewViewModel().History.Count);
        }
        [Test] public void UnwritableLocationShowsNoticeInsteadOfCrashing()
        {
            Directory.CreateDirectory(_path); // Ein Ordner statt einer Datei macht das Speichern unmöglich.
            var vm = NewViewModel(); Type(vm, "1+1=");
            Check.Equal("2", vm.DisplayText); Check.Equal(1, vm.History.Count); Check.Equal(ErrorMessages.HistoryNotSaved, vm.Notice);
        }
        [Test] public void ViewModelRaisesPropertyChanged()
        {
            var vm = NewViewModel(); int count = 0; vm.PropertyChanged += (s, e) => { if (e.PropertyName == "DisplayText") count++; };
            Type(vm, "12"); Check.Equal(2, count);
        }
        [Test] public void PasteAcceptsNumbersOnly()
        {
            var vm = NewViewModel();
            vm.Paste(" 1,234.5 "); Check.Equal("1,234.5", vm.DisplayText);
            vm.Paste("3,5"); Check.Equal("3.5", vm.DisplayText);
            vm.Paste("1.234,5"); Check.Equal("1,234.5", vm.DisplayText);
            vm.Paste("-7"); Check.Equal("-7", vm.DisplayText);
            vm.Paste("hello"); Check.Equal("-7", vm.DisplayText); Check.Equal(ErrorMessages.InvalidPaste, vm.Notice);
            vm.Paste(null); Check.Equal(ErrorMessages.InvalidPaste, vm.Notice);
        }
        [Test] public void CopyTextHasNoGroupingAndIsNullOnError()
        {
            var vm = NewViewModel(); Type(vm, "1000*2="); Check.Equal("2000", vm.CopyText);
            Type(vm, "/0="); Check.Equal<string>(null, vm.CopyText);
        }
    }
}
