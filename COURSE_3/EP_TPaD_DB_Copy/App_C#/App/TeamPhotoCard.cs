using SharpImage=SixLabors.ImageSharp.Image;
using SixLabors.ImageSharp.Formats.Png;
using System.Net.Http;

namespace LP_PopovD_App
{
    // The FHR pages publish two distinct WebP images. Download the original
    // only on first use; subsequent openings read the local cache.
    internal sealed class TeamPhotoCard:UserControl
    {
        internal const string PpfoPhoto="https://img.fhr.ru/team_photos/4b/61/5183531.webp";
        internal const string UfoPhoto="https://img.fhr.ru/team_photos/32/25/1775039.webp";
        internal string SourceUrl {get;}
        private static readonly HttpClient client=new(){Timeout=TimeSpan.FromSeconds(15),MaxResponseContentBufferSize=12*1024*1024};
        private static readonly string cacheDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TerritoryHockey","TeamPhotos");
        private readonly PictureBox picture=new(){Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=IceDetailsPage.Surface};
        private readonly Label status=new(){Dock=DockStyle.Bottom,Height=42,TextAlign=ContentAlignment.MiddleCenter,ForeColor=IceDetailsPage.Muted};
        private readonly CancellationTokenSource lifetime=new();
        private bool started,disposing;
        internal TeamPhotoCard(string url,string caption,Action openSource)
        {
            if(url!=PpfoPhoto&&url!=UfoPhoto)throw new ArgumentException("Unknown photo source.",nameof(url));
            SourceUrl=url;AccessibleName=caption;picture.AccessibleName=caption;
            Height=400;BackColor=IceDetailsPage.Background;
            status.Text="ФХР · загрузка фотографии";
            status.Cursor=Cursors.Hand;status.Click+=(_,_)=>openSource();
            picture.Cursor=Cursors.Hand;picture.Click+=(_,_)=>openSource();
            Controls.Add(picture);Controls.Add(status);
        }
        protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);BeginLoad();}
        protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);BeginLoad();}
        private async void BeginLoad()
        {
            if(started||disposing||!Visible||!IsHandleCreated)return;
            started=true;
            var token=lifetime.Token;
            try
            {
                var image=await Task.Run(()=>LoadAsync(SourceUrl,token),token);
                if(disposing||IsDisposed||token.IsCancellationRequested){image.Dispose();return;}
                picture.Image=image;status.Text="Источник: Федерация хоккея России · открыть карточку команды";
            }
            catch(OperationCanceledException) when(token.IsCancellationRequested){}
            catch(Exception)
            {
                if(!disposing&&!IsDisposed&&!token.IsCancellationRequested)
                {
                    status.Text="Фотография недоступна · открыть оригинальную страницу ФХР";
                    started=false;
                }
            }
        }
        private static async Task<Bitmap> LoadAsync(string url,CancellationToken token)
        {
            string path=Path.Combine(cacheDir,url==PpfoPhoto?"5183531.png":"1775039.png");
            if(File.Exists(path))
            {
                try{using var cached=System.Drawing.Image.FromFile(path);return new Bitmap(cached);}
                catch(ArgumentException){}
                catch(IOException){}
            }
            byte[] bytes=await client.GetByteArrayAsync(url,token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            var info=SharpImage.Identify(bytes);
            if(info.Width<=0||info.Height<=0||(long)info.Width*info.Height>20_000_000)
                throw new InvalidDataException("Invalid image dimensions.");
            using var decoded=SharpImage.Load(bytes);
            using var output=new MemoryStream();
            decoded.Save(output,new PngEncoder());
            token.ThrowIfCancellationRequested();
            byte[] png=output.ToArray();
            try
            {
                Directory.CreateDirectory(cacheDir);
                string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                try{File.WriteAllBytes(temp,png);File.Move(temp,path,true);}
                finally{if(File.Exists(temp))File.Delete(temp);}
            }
            catch(IOException){}
            catch(UnauthorizedAccessException){}
            output.Position=0;
            using var result=System.Drawing.Image.FromStream(output);
            return new Bitmap(result);
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing&&!this.disposing)
            {
                this.disposing=true;lifetime.Cancel();lifetime.Dispose();
                var old=picture.Image;picture.Image=null;old?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
