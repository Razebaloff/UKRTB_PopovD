using System.Buffers.Binary;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;

namespace Verdant.Game;

internal sealed partial class GameWindow
{
    internal const int UltraWidth = 30720;
    internal const int UltraHeight = 17280;
    private bool exportRendering;

    private static void ConfigureGraphics(Graphics g, bool offline)
    {
        g.PageUnit = GraphicsUnit.Pixel;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.CompositingQuality = offline ? CompositingQuality.HighQuality : CompositingQuality.Default;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
    }

    private void Export32K()
    {
        bool wasPaused = paused;
        timer.Stop();
        try
        {
            using var dialog = new SaveFileDialog
            {
                Title = "Сохранить игровой кадр 32K UHD",
                Filter = "PNG без потерь (*.png)|*.png",
                DefaultExt = "png",
                AddExtension = true,
                FileName = $"VerdantGuard-32K-{DateTime.Now:yyyyMMdd-HHmmss}.png"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            paused = wasPaused;
            UseWaitCursor = true;
            RenderPng(dialog.FileName, UltraWidth, UltraHeight);
            Notify("Кадр 32K сохранён: " + Path.GetFileName(dialog.FileName));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or ExternalException or OutOfMemoryException)
        {
            Notify("Не удалось сохранить 32K: " + ex.Message);
        }
        finally
        {
            paused = wasPaused;
            UseWaitCursor = false;
            lastTime = clock.Elapsed.TotalSeconds;
            timer.Start();
            Invalidate();
        }
    }

    // Render original world-space geometry directly into bounded-height strips.
    // PNG encoding streams scanlines; no full 2 GiB ARGB surface is created.
    private void RenderPng(string path, int width, int height)
    {
        if (width <= 0 || height <= 0 || (long)width * 9 != (long)height * 16)
            throw new ArgumentOutOfRangeException(nameof(width));
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var savedMouse = mouse;
        exportRendering = true;
        mouse = new(-1);
        try
        {
            using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536))
            {
                PngWriter.Write(file, width, height, write =>
                {
                    const int stripHeight = 256;
                    float factor = width / 1280f;
                    var row = new byte[checked(width * 3 + 1)];
                    row[0] = 1; // PNG Sub filter: differences between adjacent RGB pixels.
                    for (int y = 0; y < height; y += stripHeight)
                    {
                        int rows = Math.Min(stripHeight, height - y);
                        using var bitmap = new Bitmap(width, rows, PixelFormat.Format24bppRgb);
                        using (var g = Graphics.FromImage(bitmap))
                        {
                            g.Clear(Art.Ink);
                            ConfigureGraphics(g, true);
                            using var transform = new Matrix(factor, 0, 0, factor, 0, -y);
                            g.Transform = transform;
                            RenderScene(g);
                        }
                        var data = bitmap.LockBits(new Rectangle(0, 0, width, rows), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                        try
                        {
                            for (int r = 0; r < rows; r++)
                            {
                                Marshal.Copy(IntPtr.Add(data.Scan0, r * data.Stride), row, 1, width * 3);
                                for (int i = 1; i < row.Length; i += 3)
                                    (row[i], row[i + 2]) = (row[i + 2], row[i]); // BGR -> RGB.
                                for (int i = row.Length - 1; i >= 4; i--)
                                    row[i] = unchecked((byte)(row[i] - row[i - 3]));
                                write(row);
                            }
                        }
                        finally { bitmap.UnlockBits(data); }
                    }
                });
            }
            File.Move(temp, path, true);
        }
        finally
        {
            exportRendering = false;
            mouse = savedMouse;
            hotspots.Clear();
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    internal void ValidateRendering(bool full32K)
    {
        timer.Stop();
        string dir = Path.Combine(Path.GetTempPath(), "VerdantRender-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            if (full32K)
            {
                string ultra = Path.Combine(dir, "full32k.png");
                RenderPng(ultra, UltraWidth, UltraHeight);
                using var image = File.OpenRead(ultra);
                Span<byte> header = stackalloc byte[24];
                image.ReadExactly(header);
                if (BinaryPrimitives.ReadInt32BigEndian(header[16..20]) != UltraWidth ||
                    BinaryPrimitives.ReadInt32BigEndian(header[20..24]) != UltraHeight)
                    throw new InvalidDataException("Incorrect 32K PNG dimensions.");
                image.Seek(-12, SeekOrigin.End);
                Span<byte> end = stackalloc byte[12];
                image.ReadExactly(end);
                if (!end[4..8].SequenceEqual("IEND"u8))
                    throw new InvalidDataException("Incomplete 32K PNG.");
            }
            foreach (bool battleScene in new[] { false, true })
            {
                if (battleScene)
                {
                    StartBattle();
                    using var frame = new Bitmap(2560, 1440);
                    using var surface = Graphics.FromImage(frame);
                    scale = 2;
                    ConfigureGraphics(surface, true);
                    surface.ScaleTransform(scale, scale);
                    RenderScene(surface);
                    if (terrain is null || terrain.Width != 1920 || terrain.Height != 1280)
                        throw new InvalidDataException("Terrain cache is not native resolution.");
                }
                string path = Path.Combine(dir, battleScene ? "battle.png" : "title.png");
                RenderPng(path, 2560, 1440);
                using var result = new Bitmap(path);
                if (result.Width != 2560 || result.Height != 1440)
                    throw new InvalidDataException("Incorrect render dimensions.");
                if (result.GetPixel(300, 100).ToArgb() == result.GetPixel(1500, 1250).ToArgb())
                    throw new InvalidDataException("Render appears empty.");
            }
        }
        finally { Directory.Delete(dir, true); }
    }
}

internal static class PngWriter
{
    private static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];
    private static readonly uint[] CrcTable = CreateCrcTable();

    public static void Write(Stream target, int width, int height, Action<Action<byte[]>> render)
    {
        target.Write(Signature);
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(0, 4), width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4, 4), height);
        header[8] = 8; header[9] = 2; // 8-bit RGB, no alpha or interlace.
        Chunk(target, "IHDR", header);
        Chunk(target, "sRGB", new byte[] { 0 });
        using (var chunks = new IdatStream(target))
        {
            using (var compressed = new ZLibStream(chunks, CompressionLevel.Fastest, true))
                render(row => compressed.Write(row));
            chunks.Flush();
        }
        Chunk(target, "IEND", ReadOnlySpan<byte>.Empty);
    }

    private static uint[] CreateCrcTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            uint c = i;
            for (int j = 0; j < 8; j++) c = (c & 1) != 0 ? 0xedb88320u ^ (c >> 1) : c >> 1;
            table[i] = c;
        }
        return table;
    }

    private static void Chunk(Stream target, string kind, ReadOnlySpan<byte> data)
    {
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        target.Write(length);
        byte[] name = Encoding.ASCII.GetBytes(kind);
        target.Write(name);
        target.Write(data);
        uint crc = 0xffffffffu;
        foreach (byte value in name) crc = CrcTable[(crc ^ value) & 255] ^ (crc >> 8);
        foreach (byte value in data) crc = CrcTable[(crc ^ value) & 255] ^ (crc >> 8);
        BinaryPrimitives.WriteUInt32BigEndian(length, crc ^ 0xffffffffu);
        target.Write(length);
    }

    private sealed class IdatStream(Stream target) : Stream
    {
        private readonly byte[] buffer = new byte[65536];
        private int count;
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush()
        {
            if (count == 0) return;
            Chunk(target, "IDAT", buffer.AsSpan(0, count));
            count = 0;
        }
        public override void Write(byte[] data, int offset, int length) => Write(data.AsSpan(offset, length));
        public override void Write(ReadOnlySpan<byte> data)
        {
            while (!data.IsEmpty)
            {
                int take = Math.Min(buffer.Length - count, data.Length);
                data[..take].CopyTo(buffer.AsSpan(count));
                count += take;
                data = data[take..];
                if (count == buffer.Length) Flush();
            }
        }
        protected override void Dispose(bool disposing) { if (disposing) Flush(); base.Dispose(disposing); }
        public override int Read(byte[] data, int offset, int length) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }
}
