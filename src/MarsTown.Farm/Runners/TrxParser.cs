using System.Xml;
using System.Xml.Linq;

namespace MarsTown.Farm.Runners;

/// <summary>
/// Reads a TRX test result file into one result per test (research R4): <c>Passed</c> is green, <c>Failed</c> is red,
/// other outcomes are ignored; empty, invalid or non-TRX XML is unreadable. Results are sorted by name.
/// </summary>
public static class TrxParser
{
    private static readonly XNamespace Trx = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010";

    public static TestRunResult Parse(string? trx)
    {
        if (string.IsNullOrWhiteSpace(trx))
        {
            return TestRunResult.Unreadable("the test run wrote no results");
        }

        XDocument doc;
        try
        {
            doc = XDocument.Parse(trx);
        }
        catch (XmlException e)
        {
            return TestRunResult.Unreadable($"the test results are not valid XML: {e.Message}");
        }

        if (doc.Root?.Name != Trx + "TestRun")
        {
            return TestRunResult.Unreadable("the test results are not a TRX file");
        }

        var tests = doc.Descendants(Trx + "UnitTestResult")
            .Select(r => (Name: (string?)r.Attribute("testName"), Outcome: (string?)r.Attribute("outcome")))
            .Where(r => !string.IsNullOrEmpty(r.Name) && r.Outcome is "Passed" or "Failed")
            .Select(r => new TestOutcome(r.Name!, r.Outcome == "Failed" ? TestColor.Red : TestColor.Green))
            .OrderBy(t => t.Name, StringComparer.Ordinal)
            .ToList();
        return TestRunResult.Ran(tests);
    }
}
