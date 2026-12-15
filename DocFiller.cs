using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using A = DocumentFormat.OpenXml.Drawing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

namespace HotelReservation.Tests;

// Writes the real test results and screenshots into a copy of the TESTQUA Word document.
public static class DocFiller
{
    const string Dash = "—";

    public static void Fill(string source, string target, List<Rec> recs, string baseUrl, string browser)
    {
        File.Copy(source, target, true);
        using var doc = WordprocessingDocument.Open(target, true);
        var main = doc.MainDocumentPart!;
        var body = main.Document!.Body!;
        int picId = 5000;
        string when = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        // 1. Detailed test cases: Actual Result, Status and screenshot
        foreach (var r in recs)
        {
            var kids = body.ChildElements.ToList();
            int h = kids.FindIndex(e => e is Paragraph p && p.InnerText.TrimStart().StartsWith(r.Id + " " + Dash));
            if (h < 0) { Console.WriteLine("Heading not found in the document for " + r.Id); continue; }

            Table? step = null;
            int ti = -1;
            for (int i = h + 1; i < kids.Count; i++)
            {
                if (kids[i] is Table t && t.InnerText.Contains("Actual Result")) { step = t; ti = i; break; }
                if (kids[i] is Paragraph p2 && p2.InnerText.StartsWith("TC-") && p2.InnerText.Contains(Dash)) break;
            }
            if (step == null) { Console.WriteLine("Result table not found for " + r.Id); continue; }

            foreach (var row in step.Elements<TableRow>())
            {
                var cells = row.Elements<TableCell>().ToList();
                if (cells.Count < 2) continue;
                string label = cells[0].InnerText.Trim();
                var para = cells[cells.Count - 1].Elements<Paragraph>().First();
                if (label == "Actual Result") SetText(para, r.Actual);
                else if (label == "Status")
                {
                    SetText(para, r.Passed ? "PASS" : "FAIL");
                    SetColor(para, r.Passed ? "1E7B34" : "C00000");
                }
            }

            if (ti + 1 < kids.Count && kids[ti + 1] is Paragraph ev)
            {
                SetText(ev, "Evidence: screenshot of " + r.Id + " at the end of the automated run.");
                if (File.Exists(r.Shot)) ev.InsertAfterSelf(ImageParagraph(main, r.Shot, picId++));
            }
        }

        // 2. Execution summary table (last table of the document)
        var sum = body.Elements<Table>().Last();
        var rows = sum.Elements<TableRow>().ToList();
        int ex = 0, ps = 0, fl = 0;
        for (int i = 1; i < rows.Count - 1; i++)
        {
            var c = rows[i].Elements<TableCell>().ToList();
            if (c.Count < 4) continue;
            if (c[0].InnerText.Trim().StartsWith("Room and Room Type"))
            {
                SetCell(c[1], recs.Count.ToString());
                SetCell(c[2], recs.Count(x => x.Passed).ToString());
                SetCell(c[3], recs.Count(x => !x.Passed).ToString());
            }
            ex += ToInt(c[1]); ps += ToInt(c[2]); fl += ToInt(c[3]);
        }
        var total = rows[rows.Count - 1].Elements<TableCell>().ToList();
        if (total.Count >= 4)
        {
            SetCell(total[1], ex.ToString());
            SetCell(total[2], ps.ToString());
            SetCell(total[3], fl.ToString());
        }

        // 3. Sentences that depend on the results
        int pct = ex == 0 ? 0 : (int)Math.Round(100.0 * ps / ex);
        foreach (var p in body.Elements<Paragraph>())
        {
            string t = p.InnerText.TrimStart();
            if (t.StartsWith("Pass rate:"))
                SetText(p, $"Pass rate: {pct}% ({ps} of {ex} executed test cases).");
            else if (t.StartsWith("Evidence: the results image"))
                SetText(p, $"Evidence: the results image and terminal screenshot below are from the earlier run (2026-12-03). The screenshots of TC-01 to TC-05 in Section 8 are from the run of {when}.");
            else if (t.StartsWith("Evidence: the screenshot below is from"))
                SetText(p, $"Evidence: the results image and terminal screenshot below are from the earlier run (2026-12-03). The screenshots of TC-01 to TC-05 in Section 8 are from the run of {when}.");
            else if (t.StartsWith("The 20 executed"))
                SetText(p, fl == 0
                    ? $"All {ex} selected functional test cases satisfied their expected results. The five selected features demonstrated compliance with the requirements covered by this test plan. This conclusion does not establish that untested behaviors are defect-free."
                    : $"{ps} of {ex} selected functional test cases satisfied their expected results and {fl} did not (see Section 8). The failed cases show where the application does not yet comply with the requirements. This conclusion does not establish that untested behaviors are defect-free.");
            else if (t.StartsWith("Execution results for TC-06"))
                SetText(p, $"Execution results for TC-06 to TC-25 were generated automatically from the automated test run of 2026-12-03 20:32:30 against http://localhost:5080 using Chromium 130.0.6723.31. Results for TC-01 to TC-05 were generated from the run of {when} against {baseUrl} using {browser}.");
        }

        main.Document.Save();
    }

    // ------------------------------------------------------------ helpers
    static int ToInt(TableCell c) => int.TryParse(c.InnerText.Trim(), out var v) ? v : 0;

    static void SetCell(TableCell cell, string text) => SetText(cell.Elements<Paragraph>().First(), text);

    // Puts 'text' into the first run that holds text and clears the text of the others (keeps page breaks and formatting).
    static void SetText(Paragraph p, string text)
    {
        var textRuns = p.Elements<Run>().Where(r => r.Elements<Text>().Any()).ToList();
        Run run;
        if (textRuns.Count == 0)
        {
            run = new Run();
            p.AppendChild(run);
        }
        else
        {
            run = textRuns[0];
            foreach (var other in textRuns.Skip(1))
                foreach (var t in other.Elements<Text>().ToList()) t.Remove();
        }
        foreach (var t in run.Elements<Text>().ToList()) t.Remove();
        run.AppendChild(new Text(text) { Space = SpaceProcessingModeValues.Preserve });
    }

    static void SetColor(Paragraph p, string hex)
    {
        var run = p.Elements<Run>().FirstOrDefault(r => r.Elements<Text>().Any());
        if (run == null) return;
        var props = run.GetFirstChild<RunProperties>();
        if (props == null)
        {
            props = new RunProperties();
            run.PrependChild(props);
        }
        foreach (var old in props.Elements<Color>().ToList()) old.Remove();
        props.Color = new Color { Val = hex };
    }

    static Paragraph ImageParagraph(MainDocumentPart main, string path, int id)
    {
        var part = main.AddImagePart(ImagePartType.Png);
        using (var fs = File.OpenRead(path)) part.FeedData(fs);
        string rid = main.GetIdOfPart(part);

        // PNG size is stored in the file header (width at byte 16, height at byte 20).
        var head = new byte[24];
        using (var fs = File.OpenRead(path)) fs.Read(head, 0, 24);
        int w = (head[16] << 24) | (head[17] << 16) | (head[18] << 8) | head[19];
        int h = (head[20] << 24) | (head[21] << 16) | (head[22] << 8) | head[23];
        long cx = 5760000;                                   // about 6.3 inches wide
        long cy = w > 0 ? cx * h / w : 3240000;
        if (cy > 7000000) { cx = cx * 7000000 / cy; cy = 7000000; }   // keep tall pages on one page

        var drawing = new Drawing(
            new DW.Inline(
                new DW.Extent { Cx = cx, Cy = cy },
                new DW.EffectExtent { LeftEdge = 0L, TopEdge = 0L, RightEdge = 0L, BottomEdge = 0L },
                new DW.DocProperties { Id = (uint)id, Name = "Picture " + id },
                new DW.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks { NoChangeAspect = true }),
                new A.Graphic(
                    new A.GraphicData(
                        new PIC.Picture(
                            new PIC.NonVisualPictureProperties(
                                new PIC.NonVisualDrawingProperties { Id = 0U, Name = "shot" + id + ".png" },
                                new PIC.NonVisualPictureDrawingProperties()),
                            new PIC.BlipFill(new A.Blip { Embed = rid }, new A.Stretch(new A.FillRectangle())),
                            new PIC.ShapeProperties(
                                new A.Transform2D(new A.Offset { X = 0L, Y = 0L }, new A.Extents { Cx = cx, Cy = cy }),
                                new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle })))
                    { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" }))
            { DistanceFromTop = 0U, DistanceFromBottom = 0U, DistanceFromLeft = 0U, DistanceFromRight = 0U });

        return new Paragraph(new Run(drawing));
    }
}
