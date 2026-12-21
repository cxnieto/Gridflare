using NUnit.Framework;

public class TimeFormatTests
{
    [TestCase(0f, "00:00.000")]
    [TestCase(59.5f, "00:59.500")]
    [TestCase(83.25f, "01:23.250")]
    [TestCase(float.MaxValue, "--:--.---")]
    public void FormatsLapTimes(float seconds, string expected) => Assert.AreEqual(expected, TimeFormat.Lap(seconds));

    [TestCase(-0.412f, "-0.412")]
    [TestCase(1.5f, "+1.500")]
    public void FormatsDeltas(float seconds, string expected) => Assert.AreEqual(expected, TimeFormat.Delta(seconds));
}
