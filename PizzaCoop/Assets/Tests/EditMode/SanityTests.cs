// Proves the Edit Mode runner compiles and runs tests. Delete once real tests exist.
using NUnit.Framework;

public class SanityTests
{
    [Test]
    public void TestRunner_RunsEditModeTests()
    {
        Assert.AreEqual(4, 2 + 2);
    }
}
