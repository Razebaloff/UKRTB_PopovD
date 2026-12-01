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
                    Put(zip,"[Content_Types].xml","<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/></Types>");
                    Put(zip,"_rels/.rels","<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
                    Put(zip,"xl/workbook.xml","<workbook xmlns=\""+Ns+"\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><bookViews><workbookView/></bookViews><sheets><sheet name=\"Заказы\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
                    Put(zip,"xl/_rels/workbook.xml.rels","<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/><Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/></Relationships>");
                    Put(zip,"xl/styles.xml","""
                        <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
                          <fonts count="3"><font><sz val="11"/><name val="Calibri"/></font><font><b/><color rgb="FFFFFFFF"/><sz val="11"/><name val="Calibri"/></font><font><b/><sz val="11"/><name val="Calibri"/></font></fonts>
                          <fills count="3"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill><fill><patternFill patternType="solid"><fgColor rgb="FF194B70"/><bgColor indexed="64"/></patternFill></fill></fills>
                          <borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders>
                          <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
                          <cellXfs count="5">
                            <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
                            <xf numFmtId="0" fontId="1" fillId="2" borderId="0" xfId="0" applyFont="1" applyFill="1"/>
                            <xf numFmtId="4" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
                            <xf numFmtId="0" fontId="2" fillId="0" borderId="0" xfId="0" applyFont="1"/>
                            <xf numFmtId="4" fontId="2" fillId="0" borderId="0" xfId="0" applyFont="1" applyNumberFormat="1"/>
                          </cellXfs>
                          <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
                        </styleSheet>
                        """);
                    using var stream=zip.CreateEntry("xl/worksheets/sheet1.xml").Open();
                    using var w=XmlWriter.Create(stream,new XmlWriterSettings{Encoding=new UTF8Encoding(false)});
                    w.WriteStartDocument();w.WriteStartElement("worksheet",Ns);
                    w.WriteStartElement("sheetViews",Ns);w.WriteStartElement("sheetView",Ns);w.WriteAttributeString("workbookViewId","0");
                    w.WriteStartElement("pane",Ns);w.WriteAttributeString("ySplit","1");w.WriteAttributeString("topLeftCell","A2");w.WriteAttributeString("activePane","bottomLeft");w.WriteAttributeString("state","frozen");w.WriteEndElement();
                    w.WriteEndElement();w.WriteEndElement();
                    w.WriteStartElement("cols",Ns);double[] widths={38,14,16,14,45,19,18,26};
                    for(int i=0;i<widths.Length;i++){w.WriteStartElement("col",Ns);w.WriteAttributeString("min",(i+1).ToString());w.WriteAttributeString("max",(i+1).ToString());w.WriteAttributeString("width",widths[i].ToString(CultureInfo.InvariantCulture));w.WriteAttributeString("customWidth","1");w.WriteEndElement();}
                    w.WriteEndElement();
                    w.WriteStartElement("sheetData",Ns);
                    void Row(int style,params object[] vals)
                    {
                        w.WriteStartElement("row",Ns);
                        foreach(var value in vals)
                        {
                            w.WriteStartElement("c",Ns);
                            int cellStyle=value is decimal ? (style==3?4:2):style;
                            if(cellStyle!=0)w.WriteAttributeString("s",cellStyle.ToString(CultureInfo.InvariantCulture));
                            if(value is decimal number){w.WriteElementString("v",Ns,number.ToString(CultureInfo.InvariantCulture));}
                            else {w.WriteAttributeString("t","inlineStr");w.WriteStartElement("is",Ns);w.WriteElementString("t",Ns,value.ToString()??"");w.WriteEndElement();}
                            w.WriteEndElement();
                        }
                        w.WriteEndElement();
                    }
                    Row(1,"ID","Дата","Время","Зоны","Арендатор","Статус","Цена, руб.","Логин");
                    foreach(var x in rows)Row(0,x.Id.ToString(),x.Date.ToString("yyyy-MM-dd"),TrainingSchedule.Slots[x.Slot].Label,x.Zones==3?"Обе зоны":$"Зона {x.Zones}",x.Tenant,x.Status,x.Price,x.Login);
                    Row(3,"Итого по выборке","","","","","",rows.Sum(x=>x.Price),"");
                    w.WriteEndElement();
                    w.WriteStartElement("autoFilter",Ns);w.WriteAttributeString("ref",$"A1:H{rows.Count+1}");w.WriteEndElement();
                    w.WriteEndElement();w.WriteEndDocument();
                }
                File.Move(tmp,path,true);
            }
            finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        private static void Put(ZipArchive zip,string name,string text)
        {using var writer=new StreamWriter(zip.CreateEntry(name).Open(),new UTF8Encoding(false));writer.Write(text);}
    }
}
