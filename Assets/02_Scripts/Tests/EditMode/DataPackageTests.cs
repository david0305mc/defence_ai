using System.Globalization;
using NUnit.Framework;

namespace DefenceAI.Tests
{
    public sealed class DataPackageTests
    {
        public sealed class TableRow
        {
            public string Id { get; set; }
            public long Cost { get; set; }
            public float DurationSec { get; set; }
            public int[] Levels { get; set; }
        }

        [Test]
        public void CsvTableReadsLongResourcesAndArraysIndependentOfEditorCulture()
        {
            var previousCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                var rows = CSVSerializer.Deserialize<TableRow>(
                    "Id|Cost|DurationSec|Levels\nwall|3000000000|1.5|1,2,3\n");
                Assert.That(rows.Length, Is.EqualTo(1));
                Assert.That(rows[0].Id, Is.EqualTo("wall"));
                Assert.That(rows[0].Cost, Is.EqualTo(3000000000L));
                Assert.That(rows[0].DurationSec, Is.EqualTo(1.5f));
                CollectionAssert.AreEqual(new[] { 1, 2, 3 }, rows[0].Levels);
            }
            finally { CultureInfo.CurrentCulture = previousCulture; }
        }
    }
}
