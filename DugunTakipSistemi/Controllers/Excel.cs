using System.IO.Compression;
using System.Xml.Linq;
using System.Globalization;
namespace DugunTakipSistemi.Controllers;

static class Excel
{
    public static byte[] Yaz(List<Satir> rows) => Tablo("Kasa",
        ["Tarih", "Tür", "Kategori", "Kişi / firma", "Açıklama", "Kanal", "Tutar (TL)"],
        rows.Select(x => new object[]{x.Tarih.ToString("dd.MM.yyyy"), x.Tur, x.Kategori, x.Ad, x.Aciklama, x.Kanal, x.Tur=="Gider" ? -x.Tutar : x.Tutar}));

    public static byte[] Tablo(string name, string[] titles, IEnumerable<object[]> data)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            void Write(string path, XElement xml) { using var stream = zip.CreateEntry(path).Open(); xml.Save(stream); }
            XNamespace types = "http://schemas.openxmlformats.org/package/2006/content-types", rels = "http://schemas.openxmlformats.org/package/2006/relationships", ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main", r = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
            Write("[Content_Types].xml", new XElement(types + "Types", new XElement(types + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")), new[] { "workbook", "worksheets/sheet1" }.Select(x => new XElement(types + "Override", new XAttribute("PartName", "/xl/" + x + ".xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml." + (x == "workbook" ? "sheet.main" : "worksheet") + "+xml")))));
            XElement Link(string t, string dest) => new(rels + "Relationships", new XElement(rels + "Relationship", new XAttribute("Id", "rId1"), new XAttribute("Type", r.NamespaceName + "/" + t), new XAttribute("Target", dest)));
            Write("_rels/.rels", Link("officeDocument", "xl/workbook.xml"));
            Write("xl/_rels/workbook.xml.rels", Link("worksheet", "worksheets/sheet1.xml"));
            Write("xl/workbook.xml", new XElement(ns + "workbook", new XElement(ns + "sheets", new XElement(ns + "sheet", new XAttribute("name", name), new XAttribute("sheetId", 1), new XAttribute(r + "id", "rId1")))));
            XElement Row(params object[] vals) => new(ns + "row", vals.Select(v => v is decimal d ? new XElement(ns + "c", new XElement(ns + "v", d.ToString(CultureInfo.InvariantCulture))) : new XElement(ns + "c", new XAttribute("t", "inlineStr"), new XElement(ns + "is", new XElement(ns+"t", new XAttribute(XNamespace.Xml+"space","preserve"), string.Concat((v?.ToString()??"").Where(c => !char.IsControl(c) || c==10 || c==9)))))));
            var rows = data.ToList();
            var cols = titles.Select((title,i) => new XElement(ns+"col",
                new XAttribute("min",i+1), new XAttribute("max",i+1),
                new XAttribute("width",Math.Clamp(rows.Select(row=>row[i]?.ToString()?.Length??0).Append(title.Length).Max()+5,14,90)),
                new XAttribute("customWidth",1)));
            var pane = new XElement(ns+"pane",new XAttribute("ySplit",1),new XAttribute("topLeftCell","A2"),new XAttribute("state","frozen"));
            Write("xl/worksheets/sheet1.xml",new XElement(ns+"worksheet",
                new XElement(ns+"sheetPr",new XElement(ns+"pageSetUpPr",new XAttribute("fitToPage",1))),
                new XElement(ns+"sheetViews",new XElement(ns+"sheetView",new XAttribute("workbookViewId",0),pane)),
                new XElement(ns+"cols",cols), new XElement(ns+"sheetData",Row(titles),rows.Select(Row)),
                new XElement(ns+"autoFilter",new XAttribute("ref",$"A1:{(char)('A'+titles.Length-1)}{rows.Count+1}")),
                new XElement(ns+"pageSetup",new XAttribute("orientation","landscape"),new XAttribute("fitToWidth",1),new XAttribute("fitToHeight",0))));
        }
        return ms.ToArray();
    }
}
