using NUnit.Framework;

public class RaceSettingsTests
{
    [TestCase(0f, "00:00.000")]
    [TestCase(59.5f, "00:59.500")]
    [TestCase(83.25f, "01:23.250")]
    [TestCase(float.MaxValue, "--:--.---")]
    public void FormatsLapTimes(float seconds, string expected)
    {
        Assert.AreEqual(expected, RaceSettings.FormatTime(seconds));
    }

    [Test]
    public void LapOptionsIncludeDefault()
    {
        CollectionAssert.Contains(RaceSettings.LapOptions, 3);
    }
}
