using System.IO.Compression;
using System.Xml.Linq;
using LP_PopovD_App;
string p=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xlsx");
try
{
    OrderExcel.Write(p,new[]{new HockeyOrder(Guid.NewGuid(),new DateTime(2027,1,1),0,3,"=1+1 & лёд","Новый",1234.50m,"test",1)});
    using var z=ZipFile.OpenRead(p);
    foreach(var path in new[]{"[Content_Types].xml","_rels/.rels","xl/workbook.xml","xl/_rels/workbook.xml.rels","xl/worksheets/sheet1.xml","xl/styles.xml"})
    {using var s=z.GetEntry(path)!.Open();_ = XDocument.Load(s);}
    using var sheet=z.GetEntry("xl/worksheets/sheet1.xml")!.Open();
    var xml=XDocument.Load(sheet);XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    if(xml.Descendants(ns+"f").Any()||!xml.Descendants(ns+"t").Any(t=>t.Value=="=1+1 & лёд")||xml.Descendants(ns+"v").Count(t=>t.Value=="1234.50")!=2)
        throw new Exception("Неверный XLSX / формула вместо текста");
    if(xml.Descendants(ns+"pane").Single().Attribute("state")?.Value!="frozen" || xml.Descendants(ns+"autoFilter").Single().Attribute("ref")?.Value!="A1:H2")throw new Exception("Нет закрепления или фильтра.");
    Console.WriteLine("OK: XLSX, текст, числовая цена, итог, закрепление и фильтр.");
}
finally{File.Delete(p);}
