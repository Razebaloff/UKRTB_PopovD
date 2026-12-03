using System.Net.Http;
using System.Drawing.Drawing2D;
namespace LP_PopovD_App
{
    internal sealed class RentalRulePreview:Control
    {
        private static readonly HttpClient Http=new(){Timeout=TimeSpan.FromSeconds(15)};
        private static readonly string[] Photos={
            "https://images.pexels.com/photos/6468721/pexels-photo-6468721.jpeg?auto=compress&cs=tinysrgb&w=1100",
            "https://images.pexels.com/photos/6468610/pexels-photo-6468610.jpeg?auto=compress&cs=tinysrgb&w=1100",
            "https://images.pexels.com/photos/6847538/pexels-photo-6847538.jpeg?auto=compress&cs=tinysrgb&w=1100",
            "https://dimin.com/assets/images/NoCrop_800x800/11251f14abca4a1eb82065138188bb50.jpg",
            "https://www.rmit.edu.au/content/dam/rmit/au/en/news/card-payment-stock-1220x732.jpeg",
            "https://images.pexels.com/photos/6847906/pexels-photo-6847906.jpeg?auto=compress&cs=tinysrgb&w=1100",
            "https://images.pexels.com/photos/6847357/pexels-photo-6847357.jpeg?auto=compress&cs=tinysrgb&w=1100",
            "https://www.rmit.edu.au/content/dam/rmit/au/en/news/card-payment-stock-1220x732.jpeg"
        };
        private static readonly string[] Captions={"Тренировка с инвентарём","Бережное использование оборудования","Занятие в своей зоне","Раздевалка — пример","Отдельная оплата услуг тренера","Дополнительные участники · 250 ₽","Доступ только участникам тренировки","Менее 24 часов · расчёт 20%"};
        private readonly int kind;
        private readonly System.Windows.Forms.Timer timer=new(){Interval=33};
        private readonly System.Diagnostics.Stopwatch clock=new();
        private readonly CancellationTokenSource life=new();
        private Bitmap? photo;
        private bool loading,failed;
        internal RentalRulePreview(int kind)
        {
            this.kind=Math.Clamp(kind,0,Photos.Length-1);Height=260;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
            timer.Tick+=(_,_)=>{if(Visible)Invalidate();else Stop();};
        }
        internal void Start(){if(!timer.Enabled){clock.Restart();timer.Start();}if(photo==null&&!loading){failed=false;_ = LoadAsync();}Invalidate();}
        internal void Stop(){timer.Stop();clock.Stop();}
        private async Task LoadAsync()
        {
            loading=true;var token=life.Token;
            try
            {
                var image=await Task.Run(async()=>
                {
                    string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TerritoryHockey","rule-photos-v1");
                    string file=Path.Combine(dir,kind+".jpg");
                    byte[] data;
                    if(File.Exists(file))data=await File.ReadAllBytesAsync(file,token);
                    else
                    {
                        using var request=new HttpRequestMessage(HttpMethod.Get,Photos[kind]);request.Headers.UserAgent.ParseAdd("Mozilla/5.0");
                        using var response=await Http.SendAsync(request,token);response.EnsureSuccessStatusCode();
                        data=await response.Content.ReadAsByteArrayAsync(token);
                        if(data.Length>10*1024*1024)throw new IOException("Photo size");
                        try{Directory.CreateDirectory(dir);await File.WriteAllBytesAsync(file,data,token);}catch(IOException){}
                    }
                    using var stream=new MemoryStream(data);using var raw=Image.FromStream(stream,true,true);
                    return new Bitmap(raw);
                },token);
                if(IsDisposed||token.IsCancellationRequested){image.Dispose();return;}
                photo=image;Invalidate();
            }
            catch(Exception error) when(error is not OutOfMemoryException){if(!IsDisposed&&!token.IsCancellationRequested){failed=true;Invalidate();}}
            finally{loading=false;}
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;g.Clear(IceDetailsPage.Background);
            if(Width<4||Height<4)return;
            float t=(float)(clock.Elapsed.TotalSeconds%6/6),wave=(1-MathF.Cos(t*MathF.PI*2))/2;
            if(photo!=null)
            {
                float scale=Math.Max(Width/(float)photo.Width,Height/(float)photo.Height)*(1+.12f*wave);
                float w=photo.Width*scale,h=photo.Height*scale;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.DrawImage(photo,new RectangleF((Width-w)/2,(Height-h)/2,w,h));
                using var fade=new LinearGradientBrush(new Rectangle(0,Height-70,Width,70),Color.Transparent,Color.FromArgb(230,12,34,57),90f);
                g.FillRectangle(fade,0,Height-70,Width,70);
            }
            else TextRenderer.DrawText(g,failed?"Фото временно недоступно":"Загрузка фотографии…",Font,new Rectangle(4,4,Width-8,Height-40),IceDetailsPage.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g,Captions[kind],Font,new Rectangle(12,Height-34,Width-24,28),IceDetailsPage.Ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
        }
        protected override void Dispose(bool disposing){if(disposing){Stop();timer.Dispose();life.Cancel();life.Dispose();photo?.Dispose();}base.Dispose(disposing);}
    }
}
