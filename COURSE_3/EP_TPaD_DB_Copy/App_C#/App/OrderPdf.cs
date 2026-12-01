using System.Globalization;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace LP_PopovD_App
{
    // Табличный отчёт A4 landscape с повторяющимися заголовками, переносами текста и итогами.
    internal static class OrderPdf
    {
        private static readonly CultureInfo Ru=CultureInfo.GetCultureInfo("ru-RU");
        internal static void Write(string path,IReadOnlyList<HockeyOrder> rows,string title,string login,string role)
        {
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                using var doc=new PdfDocument();
                doc.Info.Title="Территория хоккея — "+title;
                XFont normal=new("Arial",9), small=new("Arial",8), bold=new("Arial",9,XFontStyleEx.Bold), heading=new("Arial",18,XFontStyleEx.Bold);
                var ink=new XSolidBrush(XColor.FromArgb(12,34,57));
                var blue=new XSolidBrush(XColor.FromArgb(25,75,112));
                var pale=new XSolidBrush(XColor.FromArgb(234,244,249));
                var edge=new XPen(XColor.FromArgb(190,210,221),0.4);
                const double margin=28, line=12;
                double[] widths={112,67,70,62,165,95,85,128};
                string[] headers={"ID заказа","Дата","Время","Зоны","Арендатор","Статус","Цена, руб.","Логин"};
                double width=widths.Sum();
                XGraphics? g=null;
                double y=0,bottom=0,pageWidth=0;
                DateTime created=TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow,"Ekaterinburg Standard Time");
                List<string> Wrap(string value,double maxWidth,XFont font)
                {
                    List<string> lines=new(); string current="";
                    foreach(char ch in value.Replace("\r"," ").Replace("\n"," "))
                    {
                        if(current.Length>0&&g!.MeasureString(current+ch,font).Width>maxWidth){lines.Add(current);current="";}
                        current+=ch;
                    }
                    lines.Add(current);return lines;
                }
                void NewPage()
                {
                    g?.Dispose();
                    PdfPage page=doc.AddPage();page.Size=PageSize.A4;page.Orientation=PageOrientation.Landscape;
                    pageWidth=page.Width.Point;bottom=page.Height.Point-42;
                    g=XGraphics.FromPdfPage(page);
                    g.DrawString("ТЕРРИТОРИЯ ХОККЕЯ",heading,blue,new XRect(margin,margin,width,24),XStringFormats.TopLeft);
                    g.DrawString(title+" — отчёт по выбранным фильтрам",bold,ink,new XRect(margin,55,width,16),XStringFormats.TopLeft);
                    g.DrawString("Сформирован: "+created.ToString("dd.MM.yyyy HH:mm",Ru)+" (Уфа)",small,ink,new XRect(margin,73,width,12),XStringFormats.TopLeft);
                    g.DrawString("Учётная запись: "+login+" · "+role,small,ink,new XRect(margin,87,width,12),XStringFormats.TopLeft);
                    y=105;double x=margin;
                    for(int i=0;i<headers.Length;i++)
                    {g.DrawRectangle(blue,x,y,widths[i],23);g.DrawString(headers[i],bold,XBrushes.White,new XRect(x+5,y+5,widths[i]-10,15),XStringFormats.TopLeft);x+=widths[i];}
                    y+=23;
                    g.DrawString("Страница "+doc.PageCount,small,ink,new XRect(margin,page.Height.Point-28,pageWidth-margin*2,15),XStringFormats.TopLeft);
                }
                try
                {
                    NewPage();
                    int index=0;
                    foreach(var order in rows)
                    {
                        string[] values={order.Id.ToString(),order.Date.ToString("dd.MM.yyyy",Ru),TrainingSchedule.Slots[order.Slot].Label,order.Zones==3?"Обе зоны":$"Зона {order.Zones}",order.Tenant,order.Status,order.Price.ToString("N2",Ru),order.Login};
                        var lines=values.Select((value,i)=>Wrap(value,widths[i]-10,normal)).ToArray();
                        double height=lines.Max(a=>a.Count)*line+10;
                        if(y+height>bottom)NewPage();
                        double x=margin;
                        for(int i=0;i<lines.Length;i++)
                        {
                            if(index%2==1)g!.DrawRectangle(pale,x,y,widths[i],height);
                            g!.DrawRectangle(edge,x,y,widths[i],height);
                            for(int j=0;j<lines[i].Count;j++)
                                g.DrawString(lines[i][j],normal,ink,new XRect(x+5,y+5+j*line,widths[i]-10,line),XStringFormats.TopLeft);
                            x+=widths[i];
                        }
                        y+=height;index++;
                    }
                    if(y+48>bottom)NewPage();
                    g!.DrawString($"Записей: {rows.Count}    |    Итого по выборке: {rows.Sum(r=>r.Price).ToString("N2",Ru)} руб.",bold,ink,new XRect(margin,y+10,width,15),XStringFormats.TopLeft);
                    g.DrawString("Сумма включает все выбранные статусы и не является суммой фактической оплаты.",small,ink,new XRect(margin,y+27,width,15),XStringFormats.TopLeft);
                }
                finally{g?.Dispose();}
                doc.Save(temp);
                File.Move(temp,path,true);
            }
            finally{if(File.Exists(temp))File.Delete(temp);}
        }
    }
}
