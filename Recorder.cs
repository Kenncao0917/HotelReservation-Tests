namespace HotelReservation.Tests;

public class Rec
{
    public string Id { get; set; } = "";
    public bool Passed { get; set; }
    public string Actual { get; set; } = "";
    public string Shot { get; set; } = "";
}

// Keeps the result of every test so it can be written into the Word document at the end.
public static class Recorder
{
    public static readonly List<Rec> All = new();
    public static string BrowserInfo = "";
    public static string ResultsDir
    {
        get
        {
            var d = Path.Combine(Settings.ProjectDir, "results");
            Directory.CreateDirectory(d);
            return d;
        }
    }
}

// Runs once after all tests finish and fills the document.
[SetUpFixture]
public class FinishRun
{
    [OneTimeTearDown]
    public void WriteDocument()
    {
        var s = Settings.Load();
        var input = Path.Combine(Settings.ProjectDir, s.InputDocument);
        var output = Path.Combine(Settings.ProjectDir, s.OutputDocument);
        if (!File.Exists(input))
        {
            Console.WriteLine("Document not found: " + input + " (results and screenshots are still in the results folder).");
            return;
        }
        try
        {
            var recs = Recorder.All.OrderBy(r => r.Id).ToList();
            DocFiller.Fill(input, output, recs, s.BaseUrl, Recorder.BrowserInfo);
            Console.WriteLine("Document written: " + output);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Could not write the document: " + ex.Message);
        }
    }
}
