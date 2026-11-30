using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace LP_PopovD_App
{
    // Минимальный стандартный XLSX (OOXML). Текстовые значения — inlineStr, не формулы.
    internal static class OrderExcel
    {
        private const string Ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        internal static void Write(string path,IReadOnlyList<HockeyOrder> rows)
        {
            string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                using(var zip=ZipFile.Open(tmp,ZipArchiveMode.Create))
                {
                    Put(zip,"[Content_Types].xml","<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/></Types>");
                    Put(zip,"_rels/.rels","<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
                    Put(zip,"xl/workbook.xml","<workbook xmlns=\""+Ns+"\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"Заказы\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
                    Put(zip,"xl/_rels/workbook.xml.rels","<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>");
                    using var stream=zip.CreateEntry("xl/worksheets/sheet1.xml").Open();
                    using var w=XmlWriter.Create(stream,new XmlWriterSettings{Encoding=new UTF8Encoding(false)});
                    w.WriteStartDocument();w.WriteStartElement("worksheet",Ns);w.WriteStartElement("sheetData",Ns);
                    void Row(params object[] vals)
                    {
                        w.WriteStartElement("row",Ns);
                        foreach(var value in vals)
                        {
                            w.WriteStartElement("c",Ns);
                            if(value is decimal number){w.WriteElementString("v",Ns,number.ToString(CultureInfo.InvariantCulture));}
                            else {w.WriteAttributeString("t","inlineStr");w.WriteStartElement("is",Ns);w.WriteElementString("t",Ns,value.ToString()??"");w.WriteEndElement();}
                            w.WriteEndElement();
                        }
                        w.WriteEndElement();
                    }
                    Row("ID","Дата","Время","Зоны","Арендатор","Статус","Цена, руб.","Логин");
                    foreach(var x in rows)Row(x.Id.ToString(),x.Date.ToString("yyyy-MM-dd"),TrainingSchedule.Slots[x.Slot].Label,x.Zones==3?"Обе зоны":$"Зона {x.Zones}",x.Tenant,x.Status,x.Price,x.Login);
                    Row("Итого","","","","","",rows.Sum(x=>x.Price),"");
                    w.WriteEndElement();w.WriteEndElement();w.WriteEndDocument();
                }
                File.Move(tmp,path,true);
            }
            finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        private static void Put(ZipArchive zip,string name,string text)
        {using var writer=new StreamWriter(zip.CreateEntry(name).Open(),new UTF8Encoding(false));writer.Write(text);}
    }
}
