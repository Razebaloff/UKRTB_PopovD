using System.Net.Http;
using System.Security.Cryptography;
using System.Text;

namespace LP_PopovD_App
{
    // Real catalogue photos. A photo is a visual example, not identification
    // of the equipment physically present at the centre.
    internal sealed class InventoryIllustration:Control
    {
        private static readonly HttpClient Http=new(){Timeout=TimeSpan.FromSeconds(12)};
        private readonly string url,source,kind;
        private readonly string? fallback;
        private readonly int variant;
        private readonly CancellationTokenSource lifetime=new();
        private Bitmap? photo;
        private bool requested;
        private string message="Загрузка фотографии…";
        internal InventoryIllustration(string kind,int variant)
        {
            this.kind=kind;this.variant=variant;
            (url,source)=(kind,variant) switch
            {
                ("cone",_)=>("https://i5.walmartimages.com/seo/Cannon-Sports-15-inch-Orange-Boundary-Cone_c3ce0142-f46a-43c0-b1ab-5e0b73cf5d68.74a0d4f7a5e1fae4d988c9f4db657c82.jpeg?odnBg=FFFFFF&odnHeight=768&odnWidth=768","Cannon Sports — пример конуса"),
                ("puck",1 or 4)=>("https://winnwell.ca/cdn/shop/files/HeavyOrangePuck__94561.1594838404.1280.1280.jpg?v=1746502788&width=2048","Winnwell — пример тяжёлой шайбы"),
                ("puck",2 or 5)=>("https://cdn.shopify.com/s/files/1/2372/1713/products/puckblue.jpg?v=1757506868","Howies — пример лёгкой шайбы"),
                ("puck",_)=>("https://howieshockeytape.com/cdn/shop/files/Howies_Hockey_-_OGP-011.jpg?v=1777574742","Howies — пример стандартной шайбы"),
                ("ball",1)=>("https://hockeyshot.ca/cdn/shop/products/HeavyStickhandlingBall.jpg?v=1759287660","HockeyShot"),
                _=>("https://doironsports.ca/cdn/shop/files/wooden-ball_0178dad6-02d5-46ec-b25e-fe2a25b8ab03.jpg?v=1743445039&width=750","HockeyShot / Doiron Sports")
            };
            fallback=kind=="puck"&&variant%3==2?"https://i.sportisimo.com/products/images/2509/2509063/700x700/winnwell-hokejovy-puk-winnwell-modry-jr-odlehceny_0.jpg":
                kind=="puck"&&variant%3==0?"https://cdn.itaksport.com/25220-large_default/rubena-hokejaski-pak.jpg":null;
            Height=280;TabStop=false;AccessibleName="Фотография-пример: "+source;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        }
        protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);TryLoad();}
        protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);TryLoad();}
        private void TryLoad()
        {
            if(requested||!Visible||!IsHandleCreated||IsDisposed)return;
            requested=true;_ = LoadAsync();
        }
        private async Task LoadAsync()
        {
            CancellationToken token=lifetime.Token;
            try
            {
                var loaded=await Task.Run(async()=>
                {
                    string directory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TerritoryHockey","inventory-photos-v2");
                    string path=Path.Combine(directory,Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(url)))+".png");
                    try{if(File.Exists(path)){using var stream=File.OpenRead(path);using var cached=Image.FromStream(stream,true,true);return new Bitmap(cached);}}
                    catch(Exception error) when(error is IOException or ArgumentException or UnauthorizedAccessException){}
                    Exception? last=null;
                    foreach(string address in new[]{url,fallback}.OfType<string>())
                    {
                        for(int attempt=0;attempt<2;attempt++)
                        {
                            try
                            {
                                using var request=new HttpRequestMessage(HttpMethod.Get,address);
                                request.Headers.UserAgent.ParseAdd("Mozilla/5.0 TerritoryHockey/1.0");
                                using var response=await Http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,token);
                                response.EnsureSuccessStatusCode();
                                if(response.Content.Headers.ContentLength>8*1024*1024)throw new InvalidDataException("Photo size");
                                using var input=await response.Content.ReadAsStreamAsync(token);
                                using var data=new MemoryStream();var buffer=new byte[32768];int read;
                                while((read=await input.ReadAsync(buffer,token))>0)
                                {if(data.Length+read>8*1024*1024)throw new InvalidDataException("Photo size");data.Write(buffer,0,read);}
                                data.Position=0;using var image=Image.FromStream(data,true,true);
                                if(image.Width>5000||image.Height>5000)throw new InvalidDataException("Photo dimensions");
                                var bitmap=PhotoCutout.Extract(image,kind,variant);
                                try{Directory.CreateDirectory(directory);bitmap.Save(path,System.Drawing.Imaging.ImageFormat.Png);}
                                catch(Exception error) when(error is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.ExternalException){}
                                return bitmap;
                            }
                            catch(Exception error) when(error is not OperationCanceledException and not OutOfMemoryException){last=error;}
                        }
                    }
                    throw new IOException("Фотография недоступна",last);
                },token);
                if(IsDisposed||token.IsCancellationRequested){loaded.Dispose();return;}
                photo=loaded;Invalidate();
            }
            catch(Exception error) when(error is not OutOfMemoryException)
            {if(!IsDisposed&&!token.IsCancellationRequested){message="Фото недоступно. Нажмите для повторной загрузки.";requested=false;Invalidate();}}
        }
        protected override void OnClick(EventArgs e){base.OnClick(e);if(photo==null)TryLoad();}
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(IceDetailsPage.Background);
            var box=new Rectangle(12,8,Math.Max(1,Width-24),Math.Max(1,Height-45));
            if(photo!=null)
            {
                float scale=Math.Min(box.Width/(float)photo.Width,box.Height/(float)photo.Height);
                var dest=new RectangleF(box.X+(box.Width-photo.Width*scale)/2,box.Y+(box.Height-photo.Height*scale)/2,photo.Width*scale,photo.Height*scale);
                e.Graphics.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                e.Graphics.DrawImage(photo,dest);
            }
            else TextRenderer.DrawText(e.Graphics,message,Font,box,IceDetailsPage.Ink,TextFormatFlags.WordBreak|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(e.Graphics,"Фото-пример: "+source,Font,new Rectangle(5,Height-34,Math.Max(1,Width-10),30),IceDetailsPage.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
        }
        protected override void Dispose(bool disposing)
        {if(disposing){lifetime.Cancel();lifetime.Dispose();photo?.Dispose();}base.Dispose(disposing);}
    }
}
