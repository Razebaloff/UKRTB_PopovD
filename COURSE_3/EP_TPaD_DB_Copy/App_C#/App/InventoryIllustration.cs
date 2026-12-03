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
        private readonly string url,source;
        private readonly CancellationTokenSource lifetime=new();
        private Bitmap? photo;
        private bool requested;
        private string message="Загрузка фотографии…";
        internal InventoryIllustration(string kind,int variant)
        {
            (url,source)=(kind,variant) switch
            {
                ("cone",_)=>("https://nwscdn.com/media/catalog/product/cache/h900xw900/h/i/high-visible-ice-hockey-cones-in-orange_21.jpg","FORZA / Net World Sports"),
                ("puck",1 or 4)=>("https://winnwell.ca/cdn/shop/files/HeavyOrangePuck__94561.1594838404.1280.1280.jpg?v=1746502788&width=2048","Winnwell — пример тяжёлой шайбы"),
                ("puck",2 or 5)=>("https://i.sportisimo.com/products/images/2509/2509063/700x700/winnwell-hokejovy-puk-winnwell-modry-jr-odlehceny_0.jpg","Winnwell / Sportisimo — пример лёгкой шайбы"),
                ("puck",_)=>("https://cdn.itaksport.com/25220-large_default/rubena-hokejaski-pak.jpg","Rubena / Itak Sport — пример стандартной шайбы"),
                ("ball",1)=>("https://hockeyshot.ca/cdn/shop/products/HeavyStickhandlingBall.jpg?v=1759287660","HockeyShot"),
                _=>("https://doironsports.ca/cdn/shop/files/wooden-ball_0178dad6-02d5-46ec-b25e-fe2a25b8ab03.jpg?v=1743445039&width=750","HockeyShot / Doiron Sports")
            };
            Height=320;TabStop=false;AccessibleName="Фотография-пример: "+source;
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
                    string directory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TerritoryHockey","inventory-photos");
                    string path=Path.Combine(directory,Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(url)))+".jpg");
                    static Bitmap Decode(byte[] data)
                    {
                        using var stream=new MemoryStream(data);
                        using var image=Image.FromStream(stream,true,true);
                        if(image.Width>5000||image.Height>5000)throw new InvalidDataException("Photo dimensions");
                        return new Bitmap(image);
                    }
                    try{if(File.Exists(path))return Decode(await File.ReadAllBytesAsync(path,token));}
                    catch(Exception error) when(error is IOException or ArgumentException or UnauthorizedAccessException){}
                    using var response=await Http.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,token);
                    response.EnsureSuccessStatusCode();
                    if(response.Content.Headers.ContentLength>8*1024*1024)throw new InvalidDataException("Photo size");
                    using var input=await response.Content.ReadAsStreamAsync(token);
                    using var data=new MemoryStream();var buffer=new byte[32768];int read;
                    while((read=await input.ReadAsync(buffer,token))>0)
                    {if(data.Length+read>8*1024*1024)throw new InvalidDataException("Photo size");data.Write(buffer,0,read);}
                    byte[] bytes=data.ToArray();var bitmap=Decode(bytes);
                    try{Directory.CreateDirectory(directory);await File.WriteAllBytesAsync(path,bytes,token);}
                    catch(Exception error) when(error is IOException or UnauthorizedAccessException or OperationCanceledException){}
                    return bitmap;
                },token);
                if(IsDisposed||token.IsCancellationRequested){loaded.Dispose();return;}
                photo=loaded;Invalidate();
            }
            catch(Exception error) when(error is not OutOfMemoryException)
            {if(!IsDisposed){message="Фотография временно недоступна. Проверьте подключение к интернету.";Invalidate();}}
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(IceDetailsPage.Surface);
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
