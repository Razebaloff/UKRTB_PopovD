using SkiaSharp;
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
        private bool started,disposing,loading;
        private string CachePath=>Path.Combine(cacheDir,SourceUrl==PpfoPhoto?"5183531.png":"1775039.png");
        private string AssetName=>SourceUrl==PpfoPhoto?"TeamPPFO":"TeamUFO";
        private readonly CapsuleButton retry=new(){Text="ПОВТОРИТЬ",Dock=DockStyle.Fill};
        private readonly CapsuleButton import=new(){Text="ДОБАВИТЬ ФОТО",Dock=DockStyle.Fill};
        internal TeamPhotoCard(string url,string caption,Action openSource)
        {
            if(url!=PpfoPhoto&&url!=UfoPhoto)throw new ArgumentException("Unknown photo source.",nameof(url));
            SourceUrl=url;AccessibleName=caption;picture.AccessibleName=caption;
            Height=460;BackColor=IceDetailsPage.Background;
            status.Text="ФХР · загрузка фотографии";
            status.Cursor=Cursors.Hand;status.Click+=(_,_)=>openSource();
            picture.Cursor=Cursors.Hand;picture.Click+=(_,_)=>openSource();
            var actions=new TableLayoutPanel{Dock=DockStyle.Bottom,Height=54,ColumnCount=2,RowCount=1,Visible=false};
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            retry.SetScale(1);import.SetScale(1);
            retry.Click+=(_,_)=>{started=false;BeginLoad();};
            import.Click+=async (_,_)=>await ImportAsync();
            actions.Controls.Add(retry,0,0);actions.Controls.Add(import,1,0);
            Controls.Add(picture);Controls.Add(actions);Controls.Add(status);UiLocalization.Apply(status);
            status.TextChanged+=(_,_)=>actions.Visible=picture.Image==null&&!loading;
        }
        protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);BeginLoad();}
        protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);BeginLoad();}
        private async void BeginLoad()
        {
            if(started||loading||disposing||!Visible||!IsHandleCreated)return;
            started=true;loading=true;
            status.Text="ФХР · загрузка фотографии";
            var token=lifetime.Token;
            try
            {
                var image=await Task.Run(()=>LoadAsync(token),token);
                if(disposing||IsDisposed||token.IsCancellationRequested){image.Dispose();return;}
                SetPhoto(image);
            }
            catch(OperationCanceledException) when(token.IsCancellationRequested){}
            catch(Exception error)
            {
                if(!disposing&&!IsDisposed&&!token.IsCancellationRequested)
                {
                    loading=false;
                    status.Text=error is HttpRequestException http&&http.StatusCode.HasValue
                        ? $"ФХР: HTTP {(int)http.StatusCode.Value} · откройте источник или добавьте сохранённое фото"
                        : "Не удалось получить фото ФХР · откройте источник или добавьте сохранённое фото";
                    started=false;
                }
            }
            finally{loading=false;}
        }
        private void SetPhoto(Bitmap image)
        {
            var old=picture.Image;picture.Image=image;old?.Dispose();
            status.Text="Источник: Федерация хоккея России · открыть карточку команды";
        }
        private async Task ImportAsync()
        {
            if(loading||disposing)return;
            using var dialog=new OpenFileDialog{Title="Выберите оригинальную командную фотографию ФХР",
                Filter="Изображения|*.webp;*.jpg;*.jpeg;*.png;*.bmp|Все файлы|*.*",CheckFileExists=true,Multiselect=false};
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            loading=true;
            var token=lifetime.Token;
            try
            {
                string file=dialog.FileName;
                var image=await Task.Run(async ()=>
                {
                    if(new FileInfo(file).Length>12*1024*1024)throw new InvalidDataException("Слишком большой файл.");
                    byte[] bytes=await File.ReadAllBytesAsync(file,token);
                    return DecodeAndCache(bytes,CachePath,token);
                },token);
                if(disposing||IsDisposed||token.IsCancellationRequested){image.Dispose();return;}
                SetPhoto(image);started=true;
            }
            catch(OperationCanceledException) when(token.IsCancellationRequested){}
            catch(Exception){if(!disposing&&!IsDisposed){loading=false;status.Text="Не удалось открыть выбранное изображение. Выберите оригинал JPG, PNG или WebP.";}}
            finally{loading=false;}
        }
        private async Task<Bitmap> LoadAsync(CancellationToken token)
        {
            // Prefer a bundled original: never depend on network availability
            // when the official image has already been added to the repository.
            foreach(string extension in new[]{".jpg",".png",".webp"})
            {
                using var resource=typeof(TeamPhotoCard).Assembly.GetManifestResourceStream("LP_PopovD_App.Assets."+AssetName+extension);
                if(resource!=null)
                {
                    using var data=new MemoryStream();await resource.CopyToAsync(data,token).ConfigureAwait(false);
                    return DecodeAndCache(data.ToArray(),CachePath,token);
                }
                string local=Path.Combine(AppContext.BaseDirectory,"Assets",AssetName+extension);
                if(File.Exists(local)&&new FileInfo(local).Length<=12*1024*1024)
                    return DecodeAndCache(await File.ReadAllBytesAsync(local,token).ConfigureAwait(false),CachePath,token);
            }
            if(File.Exists(CachePath))
            {
                try{using var cached=System.Drawing.Image.FromFile(CachePath);return new Bitmap(cached);}
                catch(ArgumentException){}
                catch(IOException){}
            }
            using var request=new HttpRequestMessage(HttpMethod.Get,SourceUrl);
            request.Headers.Referrer=new Uri(SourceUrl==PpfoPhoto?InformationPanel.TeamUrl:InformationPanel.TeamArchiveUrl);
            request.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
            request.Headers.Accept.ParseAdd("image/avif,image/webp,image/png,image/jpeg,image/*;q=0.8");
            using var response=await client.SendAsync(request,HttpCompletionOption.ResponseContentRead,token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            byte[] bytes=await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
            return DecodeAndCache(bytes,CachePath,token);
        }
        internal static Bitmap DecodeAndCache(byte[] bytes,string path,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            using var data=SKData.CreateCopy(bytes);
            using var codec=SKCodec.Create(data)??throw new InvalidDataException("Unsupported image format.");
            var info=codec.Info;
            if(info.Width<=0||info.Height<=0||(long)info.Width*info.Height>20_000_000)
                throw new InvalidDataException("Invalid image dimensions.");
            using var decoded=SKBitmap.Decode(codec)??throw new InvalidDataException("Image decode failed.");
            using var encoded=decoded.Encode(SKEncodedImageFormat.Png,100)??throw new InvalidDataException("Image encode failed.");
            using var output=new MemoryStream(encoded.ToArray());
            token.ThrowIfCancellationRequested();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                try{File.WriteAllBytes(temp,output.ToArray());File.Move(temp,path,true);}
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
