# Build a local media pack. Only public stock video and catalogue example images.
# This script is never called by the running application.
from pathlib import Path
import concurrent.futures, html, io, json, os, re, subprocess, tempfile
import requests
import imageio_ffmpeg
from PIL import Image, ImageChops
from collections import deque

out=Path(__file__).resolve().parents[1]/"App"/"Media"
out.mkdir(parents=True,exist_ok=True)
headers={"User-Agent":"Mozilla/5.0 (compatible; TerritoryHockeyMedia/1.0; educational project)"}
clips=[
 (6847315,"a-hockey-player-dribbling-a-hockey-puck","Tima Miroshnichenko"),
 (6847325,"hockey-players-practice-shooting-and-blocking","Tima Miroshnichenko"),
 (6848075,"ice-hockey-players-entering-the-ice-rink","Tima Miroshnichenko"),
 (6847563,"ice-hockey-players-getting-ready-to-play","Tima Miroshnichenko"),
 (8960735,"man-coaching-the-hockey-team","Ron Lach"),
 (6338120,"hockey-players-in-an-ice-rink","Tony Schnagl"),
 (6338119,"ice-hockey-team-entering-the-rink","Tony Schnagl"),
 (9057559,"a-person-marking-on-calendar","SHVETS production"),
]
pictures={
 "cone":["https://nwscdn.com/media/catalog/product/cache/h900xw900/h/i/high-visible-ice-hockey-cones-in-orange_21.jpg","https://i5.walmartimages.com/seo/Cannon-Sports-15-inch-Orange-Boundary-Cone_c3ce0142-f46a-43c0-b1ab-5e0b73cf5d68.74a0d4f7a5e1fae4d988c9f4db657c82.jpeg?odnBg=FFFFFF&odnHeight=768&odnWidth=768"],
 "puck0":["https://howieshockeytape.com/cdn/shop/files/Howies_Hockey_-_OGP-011.jpg?v=1777574742","https://cdn.itaksport.com/25220-large_default/rubena-hokejaski-pak.jpg"],
 "puck1":["https://winnwell.ca/cdn/shop/files/HeavyOrangePuck__94561.1594838404.1280.1280.jpg?v=1746502788&width=2048","https://winnwell.ca/products/heavy-puck"],
 "puck2":["https://cdn.shopify.com/s/files/1/2372/1713/products/puckblue.jpg?v=1757506868","https://i.sportisimo.com/products/images/2509/2509063/700x700/winnwell-hokejovy-puk-winnwell-modry-jr-odlehceny_0.jpg"],
 "ball0":["https://doironsports.ca/cdn/shop/files/wooden-ball_0178dad6-02d5-46ec-b25e-fe2a25b8ab03.jpg?v=1743445039&width=750","https://hockeyrevolution.eu/products/hockey-revolution-swedish-stickhandling-ball-12pcs"],
 "ball1":["https://hockeyshot.ca/cdn/shop/products/HeavyStickhandlingBall.jpg?v=1759287660"],
}
def get(url,limit):
    with requests.get(url,headers=headers,timeout=(8,25),stream=True) as response:
        response.raise_for_status()
        data=bytearray()
        for block in response.iter_content(65536):
            data.extend(block)
            if len(data)>limit: raise ValueError("file too large")
        return bytes(data)
def video_candidates(i,slug):
    page=f"https://www.pexels.com/video/{slug}-{i}/"
    # Pexels exposes several resolutions for the same licensed video.
    urls=[f"https://videos.pexels.com/video-files/{i}/{i}-hd_{w}_{h}_{fps}fps.mp4"
        for w,h in [(1280,720),(1920,1080),(720,1280),(1080,1920)] for fps in (25,30)]
    urls.extend([f"https://www.pexels.com/download/video/{i}/"])
    try:
        raw=get(page,5_000_000).decode("utf-8","replace").replace("\\/","/").replace("\\u002F","/")
        found=re.findall(r'https://videos\.pexels\.com/[^"<>\s\\]+?\.mp4',html.unescape(raw))
        urls=list(dict.fromkeys([x for x in found if str(i) in x]+urls))
    except Exception: pass
    return page,urls
def make_clip(index, item):
    i,slug,author=item; target=out/f"rule{index}.gif"
    if target.exists():
        with Image.open(target) as im:
            if getattr(im,"n_frames",1)>10:return index,"existing"
    page,urls=video_candidates(i,slug)
    with tempfile.TemporaryDirectory() as td:
        raw=Path(td)/"video.mp4"; temp=Path(td)/"clip.gif"
        for url in urls:
            try:
                raw.write_bytes(get(url,80_000_000))
                subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(),"-v","error","-y","-i",str(raw),"-t","4","-an","-vf",
                    "fps=20,scale=480:270:force_original_aspect_ratio=decrease:flags=lanczos,pad=480:270:(ow-iw)/2:(oh-ih)/2,split[a][b];[a]palettegen=max_colors=128[p];[b][p]paletteuse=dither=bayer",
                    "-loop","0",str(temp)],check=True,timeout=60,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
                with Image.open(temp) as im:
                    if getattr(im,"n_frames",1)<20:raise ValueError("not a motion clip")
                target.write_bytes(temp.read_bytes())
                return index,{"page":page,"author":author,"license":"Pexels License","source":url,"edit":"4 seconds, resized, silent animated GIF"}
            except Exception:continue
    return index,"unavailable"
def cutout(raw,key):
    im=Image.open(io.BytesIO(raw)).convert("RGBA");im.thumbnail((640,640),Image.Resampling.LANCZOS)
    w,h=im.size
    pix=im.load();seen=set();q=deque()
    def seed(x,y):
        if (x,y) in seen:return
        r,g,b,a=pix[x,y]
        if a<24 or (min(r,g,b)>210 and max(r,g,b)-min(r,g,b)<35):
            seen.add((x,y));q.append((x,y))
    for x in range(w):seed(x,0);seed(x,h-1)
    for y in range(h):seed(0,y);seed(w-1,y)
    while q:
        x,y=q.popleft();pix[x,y]=(0,0,0,0)
        if x>0:seed(x-1,y)
        if x<w-1:seed(x+1,y)
        if y>0:seed(x,y-1)
        if y<h-1:seed(x,y+1)
    box=im.getchannel("A").getbbox()
    if not box:raise ValueError("empty picture")
    return im.crop(box)
def make_photo(item):
    key,urls=item;target=out/(key+".png")
    if target.exists():
        with Image.open(target) as im:
            if im.mode=="RGBA":return key,"existing"
    for url in urls:
        try:
            raw=get(url,12_000_000)
            try:im=cutout(raw,key)
            except Exception:
                # A product page may publish its exact photograph as og:image.
                page=raw.decode("utf-8","replace")
                match=re.search(r'<meta[^>]+property=["\']og:image["\'][^>]+content=["\']([^"\']+)',page,re.I)
                if not match:raise
                image_url=html.unescape(match.group(1))
                if image_url.startswith("//"):image_url="https:"+image_url
                im=cutout(get(image_url,12_000_000),key)
                url=image_url
            im.save(target)
            return key,{"source":url,"description":"Catalogue example; background removed. Not identification of the centre's actual equipment. Check rights before public distribution."}
        except Exception:continue
    return key,"unavailable"
with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
    results=list(pool.map(lambda p:make_clip(*p),enumerate(clips)))+list(pool.map(make_photo,pictures.items()))
manifest={str(k):v for k,v in results}
(out/"SOURCES.json").write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding="utf-8")
print(json.dumps(manifest,ensure_ascii=False,indent=2))
if any(v=="unavailable" for v in manifest.values()):
    print("Some external sources failed; partial media pack was prepared.")
