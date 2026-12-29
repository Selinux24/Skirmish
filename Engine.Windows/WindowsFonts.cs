using Engine.UI;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Engine.Windows
{
    /// <summary>
    /// Windows fonts helper
    /// </summary>
    public class WindowsFonts : IFonts
    {
        /// <summary>
        /// Parses the specified font family string
        /// </summary>
        /// <param name="fontFamily">Comma separated font family string</param>
        /// <returns>Returns an array of families</returns>
        private static string[] ParseFontFamilies(string fontFamily)
        {
            string[] fonts = fontFamily.Split(",".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            if (fonts.Length == 0)
            {
                return [];
            }

            string[] trimmed = new string[fonts.Length];
            for (int i = 0; i < fonts.Length; i++)
            {
                trimmed[i] = fonts[i]?.Trim();
            }

            return Array.FindAll(trimmed, f => !string.IsNullOrEmpty(f));
        }
        /// <summary>
        /// Creates a font map
        /// </summary>
        /// <param name="generator">Keycode generator</param>
        /// <param name="mapParams">Font map parameters</param>
        /// <param name="family">Font family</param>
        /// <param name="size">Font size</param>
        /// <param name="style">Font style</param>
        /// <returns>Returns the font map description</returns>
        private static FontMapDescription FromFamily(FontMapKeycodeGenerator generator, FontMapProcessParameters mapParams, FontFamily family, float size, FontMapStyles style)
        {
            //Calc the destination texture width and height
            var mapSize = MeasureMap(generator, mapParams, family, size, style);

            var fontDesc = new FontMapDescription()
            {
                FontName = family.Name,
                FontSize = size,
                FontStyle = style,
                Map = [],
            };

            using (var bmp = new Bitmap(mapSize.Width, mapSize.Height))
            using (var gra = System.Drawing.Graphics.FromImage(bmp))
            using (var fmt = StringFormat.GenericDefault)
            using (var fnt = new Font(family, size, (FontStyle)style, GraphicsUnit.Pixel))
            {
                gra.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                gra.FillRegion(
                    Brushes.Transparent,
                    new Region(new RectangleF(0, 0, mapSize.Width, mapSize.Height)));

                float left = 0f;
                float top = 0f;
                int charSeparationPixels = (int)(size * mapParams.CharSeparationThr);

                foreach (char c in generator.Keys)
                {
                    var s = gra.MeasureString(
                        c.ToString(),
                        fnt,
                        int.MaxValue,
                        fmt);

                    //The measured box includes side bearings, so the advance is the extra width that
                    //repeating the character adds
                    var doubled = gra.MeasureString(
                        c.ToString() + c,
                        fnt,
                        int.MaxValue,
                        fmt);

                    //Cells are snapped to whole pixels: a fractional cell makes the glyph occupy a
                    //fraction of a texel, so each character would land on a different pixel phase
                    //and some glyphs would render one pixel off the baseline
                    float cellWidth = MathF.Ceiling(s.Width);
                    float cellHeight = MathF.Ceiling(s.Height);

                    if (left + cellWidth >= mapSize.Width)
                    {
                        //Next texture line with lineSeparationPixels
                        left = 0;
                        top += (int)cellHeight + mapParams.LineSeparationPixels;
                    }

                    gra.DrawString(
                        c.ToString(),
                        fnt,
                        Brushes.White,
                        left,
                        top,
                        fmt);

                    var chr = new FontMapChar()
                    {
                        X = left,
                        Y = top,
                        Width = cellWidth,
                        Height = cellHeight,
                        Advance = MathF.Max(1f, doubled.Width - s.Width),
                    };

                    fontDesc.Map.Add(c, chr);

                    left += (int)cellWidth + charSeparationPixels;
                }

                fontDesc.GetSpaceSize(out _, out float wsHeight);

                //GdiPlus trims trailing white spaces, so the space advance is measured
                //with an embedded space
                float wsWidth = MathF.Max(
                    1f,
                    gra.MeasureString(" a", fnt, int.MaxValue, fmt).Width -
                    gra.MeasureString("a", fnt, int.MaxValue, fmt).Width);

                //Adds the white space
                var wsChr = new FontMapChar()
                {
                    X = left,
                    Y = top,
                    Width = MathF.Ceiling(wsWidth),
                    Height = MathF.Ceiling(wsHeight),
                    Advance = wsWidth,
                };
                fontDesc.Map.Add(' ', wsChr);

                fontDesc.TextureWidth = bmp.Width;
                fontDesc.TextureHeight = bmp.Height;

                //Generate the texture
                fontDesc.ImageStream = new MemoryStream();
                SaveImageTolerant(bmp, fontDesc.ImageStream);
            }

            return fontDesc;
        }

        /// <summary>
        /// Saves the bitmap to the target stream, tolerating environments where the
        /// System.Drawing PNG encoder is unavailable (e.g. Windows Server runner images).
        /// On PNG failure it writes an uncompressed 32-bit BMP directly from the pixels,
        /// which requires no codec and keeps downstream texture creation working.
        /// </summary>
        private static void SaveImageTolerant(Bitmap bmp, MemoryStream stream)
        {
            try
            {
                bmp.Save(stream, ImageFormat.Png);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is ExternalException)
            {
                stream.SetLength(0);
                WriteBmp32(bmp, stream);
            }
        }

        /// <summary>
        /// Writes the bitmap as an uncompressed 32-bit BMP (BI_RGB). No System.Drawing
        /// codec is required, so this works even when the PNG/JPG encoders are missing.
        /// </summary>
        private static void WriteBmp32(Bitmap bmp, Stream stream)
        {
            int width = bmp.Width;
            int height = bmp.Height;
            int rowSize = width * 4;
            int imageSize = rowSize * height;
            int dataOffset = 54;
            int fileSize = dataOffset + imageSize;

            var rect = new Rectangle(0, 0, width, height);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            byte[] pixels = new byte[imageSize];
            Marshal.Copy(data.Scan0, pixels, 0, imageSize);
            bmp.UnlockBits(data);

            using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);

            writer.Write([(byte)'B', (byte)'M']);
            writer.Write(fileSize);
            writer.Write(0);            // reserved
            writer.Write(dataOffset);   // pixel data offset
            writer.Write(40);           // DIB header size
            writer.Write(width);
            writer.Write(height);       // positive => bottom-up
            writer.Write((short)1);     // planes
            writer.Write((short)32);    // bits per pixel
            writer.Write(0);            // compression: BI_RGB
            writer.Write(imageSize);
            writer.Write(0);            // x pixels per meter
            writer.Write(0);            // y pixels per meter
            writer.Write(0);            // colors used
            writer.Write(0);            // colors important

            // BMP rows are stored bottom-up; the pixel buffer is top-down.
            for (int y = height - 1; y >= 0; y--)
            {
                writer.Write(pixels, y * rowSize, rowSize);
            }
        }
        /// <summary>
        /// Gets the font map size
        /// </summary>
        /// <param name="generator">Keycode generator</param>
        /// <param name="mapParams">Font map parameters</param>
        /// <param name="family">Font family</param>
        /// <param name="size">Font size</param>
        /// <param name="style">Font style</param>
        /// <returns>Returns the font map size</returns>
        private static Size MeasureMap(FontMapKeycodeGenerator generator, FontMapProcessParameters mapParams, FontFamily family, float size, FontMapStyles style)
        {
            int width = 0;
            int height = 0;

            using (var bmp = new Bitmap(100, 100))
            using (var gra = System.Drawing.Graphics.FromImage(bmp))
            using (var fmt = StringFormat.GenericDefault)
            using (var fnt = new Font(family, size, (FontStyle)style, GraphicsUnit.Pixel))
            {
                float left = 0f;
                float top = 0f;
                int charSeparationPixels = (int)(size * mapParams.CharSeparationThr);

                foreach (char c in generator.Keys)
                {
                    var s = gra.MeasureString(
                        c.ToString(),
                        fnt,
                        int.MaxValue,
                        fmt);

                    //Same whole-pixel cells as FromFamily, so the estimated texture size matches
                    float cellWidth = MathF.Ceiling(s.Width);
                    float cellHeight = MathF.Ceiling(s.Height);

                    if (left + cellWidth >= mapParams.MaxTextureSize)
                    {
                        //Next line with lineSeparationPixels
                        left = 0;
                        top += (int)cellHeight + mapParams.LineSeparationPixels;

                        //Store height
                        height = Math.Max(height, (int)top + (int)cellHeight + 1);
                    }

                    //Store width
                    width = Math.Max(width, (int)left + (int)cellWidth);

                    left += (int)cellWidth + charSeparationPixels;
                }
            }

            width = Helper.NextPowerOfTwo(width);
            height = Helper.NextPowerOfTwo(height);

            return new Size(width, height);
        }

        /// <inheritdoc/>
        public FontMapDescription FromFile(FontMapKeycodeGenerator generator, FontMapProcessParameters mapParams, string fileName, float size, FontMapStyles style)
        {
            using var collection = new PrivateFontCollection();
            collection.AddFontFile(fileName);

            using var family = new FontFamily(collection.Families[0].Name, collection);
            return FromFamily(generator, mapParams, family, size, style);
        }
        /// <inheritdoc/>
        public FontMapDescription FromFamilyName(FontMapKeycodeGenerator generator, FontMapProcessParameters mapParams, string familyName, float size, FontMapStyles style)
        {
            using var fontFamily = new FontFamily(familyName);
            return FromFamily(generator, mapParams, fontFamily, size, style);
        }

        /// <inheritdoc/>
        public string FindFonts(string fontFamily)
        {
            if (string.IsNullOrWhiteSpace(fontFamily))
            {
                return null;
            }

            var fonts = ParseFontFamilies(fontFamily);
            if (fonts.Length == 0)
            {
                return null;
            }

            var font = Array.Find(fonts, fnt =>
            {
                return Array.Exists(FontFamily.Families, f => string.Equals(f.Name, fnt, StringComparison.OrdinalIgnoreCase));
            });

            return font;
        }

        /// <inheritdoc/>
        public string GetFromFileFontName(string fileName)
        {
            using var collection = new PrivateFontCollection();
            collection.AddFontFile(fileName);

            return collection.Families[0].Name;
        }
    }
}
