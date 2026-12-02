using System.Globalization;
using System.Text;

namespace StruturaTerreno;

internal static class PdfReportWriter
{
    private sealed record Line(double X, double Y, double Size, bool Bold, string Text);

    public static void Write(string path, StudyData data, ZoneRule rule, MunicipalityAnalysis analysis)
    {
        var pages=new List<List<Line>>();
        List<Line> page=new(); double y=0;
        void NewPage() { page=new();pages.Add(page);y=800;page.Add(new Line(40,y,11,true,"STRUTURA | RELATÓRIO E MEMORIAL URBANÍSTICO"));y-=25; }
        NewPage();
        page.Add(new Line(40,y,9,false,$"Emitido em {DateTime.Now:dd/MM/yyyy HH:mm} | {analysis.Overall}"));y-=22;
        string text=MunicipalityEngine.BuildMemorial(data,rule,analysis)+Environment.NewLine+Environment.NewLine+MunicipalityEngine.BuildAreaSheet(data,rule,analysis);
        foreach(string original in text.Replace("\r", "").Split('\n'))
        {
            if(original==Credits.CompactLine)continue;
            bool heading=original.Length>0 && original.Length<70 && original==original.ToUpperInvariant();
            if(heading && y<100)NewPage();
            foreach(string line in Wrap(original,heading?74:96))
            { if(y<60)NewPage();page.Add(new Line(40,y,heading?10:9,heading,line));y-=heading?18:14; }
        }
        for(int i=0;i<pages.Count;i++)
        { pages[i].Add(new Line(40,35,7,false,Credits.CompactLine));pages[i].Add(new Line(450,35,7,false,$"Página {i+1} de {pages.Count}")); }
        WritePdf(path,pages);
    }
    private static IEnumerable<string> Wrap(string text,int width)
    {
        if(string.IsNullOrEmpty(text)){yield return "";yield break;}
        while(text.Length>width)
        { int split=text.LastIndexOf(' ',width);if(split<width/3)split=width;yield return text[..split];text=text[split..].TrimStart(); }
        if(text.Length>0)yield return text;
    }

    private static void WritePdf(string path, List<List<Line>> pages)
    {
        using var ms = new MemoryStream();
        var offsets = new List<long> { 0 };
        void Raw(string s)
        {
            byte[] b = Encoding.Latin1.GetBytes(s);
            ms.Write(b, 0, b.Length);
        }
        void Obj(int id, string body)
        {
            while (offsets.Count <= id) offsets.Add(0);
            offsets[id] = ms.Position;
            Raw($"{id} 0 obj\n{body}\nendobj\n");
        }

        Raw("%PDF-1.4\n%âãÏÓ\n");
        const int catalogId = 1, pagesId = 2, fontId = 3, boldFontId = 4;
        int pageCount = pages.Count;
        int firstPageId = 5;
        int firstContentId = firstPageId + pageCount;
        int totalObjects = 4 + (pageCount * 2);

        Obj(fontId, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        Obj(boldFontId, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");
        string kids = string.Join(" ", Enumerable.Range(0, pageCount).Select(i => $"{firstPageId + i} 0 R"));
        Obj(pagesId, $"<< /Type /Pages /Kids [{kids}] /Count {pageCount} >>");
        Obj(catalogId, $"<< /Type /Catalog /Pages {pagesId} 0 R >>");

        for (int i = 0; i < pageCount; i++)
        {
            int pageId = firstPageId + i;
            int contentId = firstContentId + i;
            Obj(pageId, $"<< /Type /Page /Parent {pagesId} 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 {fontId} 0 R /F2 {boldFontId} 0 R >> >> /Contents {contentId} 0 R >>");

            var content = new StringBuilder();
            foreach (Line l in pages[i].Where(l => l.Y >= 30))
            {
                string escaped = EscapePdf(l.Text);
                string font = l.Bold ? "F2" : "F1";
                content.Append($"BT /{font} {Num(l.Size)} Tf 1 0 0 1 {Num(l.X)} {Num(l.Y)} Tm ({escaped}) Tj ET\n");
            }
            byte[] cb = Encoding.Latin1.GetBytes(content.ToString());
            Obj(contentId, $"<< /Length {cb.Length} >>\nstream\n{content}endstream");
        }

        long xref = ms.Position;
        Raw($"xref\n0 {totalObjects + 1}\n");
        Raw("0000000000 65535 f \n");
        for (int i = 1; i <= totalObjects; i++) Raw($"{offsets[i]:0000000000} 00000 n \n");
        Raw($"trailer\n<< /Size {totalObjects + 1} /Root {catalogId} 0 R >>\nstartxref\n{xref}\n%%EOF");

        Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
        File.WriteAllBytes(path, ms.ToArray());
    }

    private static string Num(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    private static string EscapePdf(string s)
    {
        s = s.Replace("—", "-").Replace("–", "-").Replace("…", "...").Replace("•", "-");
        return s.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
    }
}
