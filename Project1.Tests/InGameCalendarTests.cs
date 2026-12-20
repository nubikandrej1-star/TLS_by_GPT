using System;
using System.IO;
using TLS.Systems;
using Xunit;

namespace TheLastSignal.Tests
{
    public sealed class InGameCalendarTests
    {
        [Fact]
        public void StartsAtTheDefinedOpeningDate()
        {
            var calendar = new InGameCalendar();

            Assert.Equal(new DateTime(1998, 10, 4, 2, 17, 0), calendar.CurrentTime);
            Assert.Equal(1, calendar.DayNumber);
        }

        [Fact]
        public void Advance_UpdatesTheDisplayedMinuteAtTheConfiguredRate()
        {
            var calendar = new InGameCalendar();

            Assert.False(calendar.Advance(4f));
            Assert.True(calendar.Advance(1f));
            Assert.Equal(new DateTime(1998, 10, 4, 2, 18, 0), calendar.CurrentTime);
        }

        [Fact]
        public void Advance_CrossesMidnightAndIncrementsDayNumber()
        {
            var calendar = new InGameCalendar(new DateTime(1998, 10, 4, 23, 59, 30));

            Assert.True(calendar.Advance(3f));

            Assert.Equal(new DateTime(1998, 10, 5, 0, 0, 6), calendar.CurrentTime);
            Assert.Equal(2, calendar.DayNumber);
        }

        [Fact]
        public void TrySaveAndLoad_PreserveDateAndTime()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".dat");
            try
            {
                var calendar = new InGameCalendar();
                calendar.Advance(123f);

                Assert.True(calendar.TrySave(path));
                InGameCalendar loaded = InGameCalendar.Load(path);

                Assert.Equal(calendar.CurrentTime, loaded.CurrentTime);
                Assert.Equal(calendar.DayNumber, loaded.DayNumber);
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        [Fact]
        public void Load_CorruptSaveFallsBackToOpeningDate()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".dat");
            try
            {
                File.WriteAllText(path, "not a calendar");
                InGameCalendar loaded = InGameCalendar.Load(path);

                Assert.Equal(InGameCalendar.DefaultStartDate, loaded.CurrentTime);
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        [Theory]
        [InlineData(-1f)]
        [InlineData(float.NaN)]
        [InlineData(float.PositiveInfinity)]
        public void Advance_RejectsInvalidElapsedTime(float elapsed)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new InGameCalendar().Advance(elapsed));
        }
    }
}
