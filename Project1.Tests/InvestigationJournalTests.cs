using System;
using System.IO;
using TLS.Systems;
using Xunit;

namespace TheLastSignal.Tests
{
    public sealed class InvestigationJournalTests
    {
        [Fact]
        public void Add_TrimsValuesAndRejectsDuplicateIds()
        {
            var journal = new InvestigationJournal();

            Assert.True(journal.Add(" station.power ", " Generator restored ", " The relay is alive. ", " Bunker "));
            Assert.False(journal.Add("station.power", "Duplicate", "Duplicate entry.", "Bunker"));

            JournalEntry entry = Assert.Single(journal.Entries);
            Assert.Equal("station.power", entry.Id);
            Assert.Equal("Generator restored", entry.Title);
            Assert.Equal("The relay is alive.", entry.Body);
            Assert.Equal("Bunker", entry.Location);
        }

        [Theory]
        [InlineData("", "Title", "Body", "Location")]
        [InlineData("id", "", "Body", "Location")]
        [InlineData("id", "Title", "", "Location")]
        [InlineData("id", "Title", "Body", "")]
        public void Add_RejectsIncompleteEntries(string id, string title, string body, string location)
        {
            var journal = new InvestigationJournal();

            Assert.False(journal.Add(id, title, body, location));
            Assert.Empty(journal.Entries);
        }

        [Fact]
        public void TrySaveAndLoad_PreserveEntriesInOrder()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
            try
            {
                var journal = new InvestigationJournal();
                Assert.True(journal.Add("power", "Power restored", "The generator is running.", "Generator Room"));
                Assert.True(journal.Add("terminal", "Terminal log", "The beacon carrier is 97.3 MHz.", "Control Room"));

                Assert.True(journal.TrySave(path));

                InvestigationJournal loaded = InvestigationJournal.Load(path);
                Assert.Equal(journal.Entries, loaded.Entries);
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        [Fact]
        public void Load_CorruptFileReturnsAnEmptyJournalWithoutThrowing()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
            try
            {
                File.WriteAllText(path, "{ this is not valid json");
                InvestigationJournal loaded = InvestigationJournal.Load(path);

                Assert.Empty(loaded.Entries);
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        [Fact]
        public void TrySave_RejectsBlankPath()
        {
            Assert.False(new InvestigationJournal().TrySave(" "));
        }
    }
}
