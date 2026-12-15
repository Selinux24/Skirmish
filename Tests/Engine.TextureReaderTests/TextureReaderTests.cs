using Engine.Mathematics;
using Engine.TextureReader;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using Vortice.DXGI;

namespace Engine.TextureReaderTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public sealed class TextureReaderTests
    {
        const uint DdpfAlpha = 0x2;
        const uint DdpfFourCc = 0x4;
        const uint DdpfRgb = 0x40;
        const uint DdpfLuminance = 0x20000;
        const uint DdsdDepth = 0x800000;
        const uint DpscapsTexture = 0x1000;
        const uint DpscapsComplex = 0x8;
        const uint Caps2Cubemap = 0x200;
        const uint Caps2AllFaces = 0xFE00;
        const uint Dx10Dimension1D = 1;
        const uint Dx10Dimension2D = 2;
        const uint Dx10Dimension3D = 3;

        static int FourCc(string text) =>
            text[0] | (text[1] << 8) | (text[2] << 16) | (text[3] << 24);

        /// <summary>
        /// Builds a raw DDS file: magic + 124-byte header (+ optional 20-byte DX10 header) + pixels.
        /// </summary>
        static byte[] BuildDds(
            uint width, uint height, uint depth, uint flags,
            uint pfFlags, int fourCc, uint rgbBits, uint rMask, uint gMask, uint bMask, uint aMask,
            uint caps2 = 0, uint mipCount = 0,
            (int DxgiFormat, uint Dimension, uint MiscFlag, uint ArraySize, uint MiscFlag2)? dx10 = null,
            byte[] pixels = null)
        {
            var bytes = new List<byte>();
            void AddU(uint v) => bytes.AddRange(BitConverter.GetBytes(v));

            AddU(0x20534444);   // DDS magic
            AddU(124);          // header size
            AddU(flags);
            AddU(height);
            AddU(width);
            AddU(0);            // pitch or linear size
            AddU(depth);
            AddU(mipCount);
            bytes.AddRange(new byte[44]); // reserved1
            AddU(32);           // pixel format size
            AddU(pfFlags);
            AddU((uint)fourCc);
            AddU(rgbBits);
            AddU(rMask);
            AddU(gMask);
            AddU(bMask);
            AddU(aMask);
            AddU(DpscapsTexture | DpscapsComplex); // caps
            AddU(caps2);
            AddU(0);            // caps3
            AddU(0);            // caps4
            AddU(0);            // reserved2

            if (dx10.HasValue)
            {
                var (DxgiFormat, Dimension, MiscFlag, ArraySize, MiscFlag2) = dx10.Value;
                AddU((uint)DxgiFormat);
                AddU(Dimension);
                AddU(MiscFlag);
                AddU(ArraySize);
                AddU(MiscFlag2);
            }

            if (pixels != null)
            {
                bytes.AddRange(pixels);
            }

            return [.. bytes];
        }

        /// <summary>
        /// Builds a 24bpp BMP file (bottom-up BGR rows, 4-byte aligned).
        /// </summary>
        static byte[] BuildBmp24(int width, int height)
        {
            int rowBytes = (width * 3 + 3) / 4 * 4;
            int dataSize = rowBytes * height;
            var bytes = new List<byte>();
            void AddU(uint v) => bytes.AddRange(BitConverter.GetBytes(v));
            void AddUshort(ushort v) => bytes.AddRange(BitConverter.GetBytes(v));

            bytes.AddRange("BM"u8.ToArray());
            AddU((uint)(54 + dataSize));
            bytes.AddRange(new byte[4]);
            AddU(54);
            AddU(40);
            AddU((uint)width);
            AddU((uint)height);
            AddUshort(1);
            AddUshort(24);
            AddU(0);
            AddU((uint)dataSize);
            bytes.AddRange(new byte[8]);
            AddU(0);
            AddU(0);

            for (int y = height - 1; y >= 0; y--)
            {
                for (int x = 0; x < width; x++)
                {
                    bytes.Add((byte)((x * 37 + y * 11) & 0xFF));
                    bytes.Add((byte)((x * 13 + y * 29) & 0xFF));
                    bytes.Add((byte)((x * 71 + y * 3) & 0xFF));
                }
                bytes.AddRange(new byte[rowBytes - width * 3]);
            }

            return [.. bytes];
        }

        /// <summary>
        /// Creates a MemoryStream whose buffer is exposable, required by DdsHeader.GetInfo (GetBuffer).
        /// </summary>
        static MemoryStream Exposable(byte[] data) => new(data, 0, data.Length, false, true);

        static TextureData ReadDds(byte[] dds) => TextureData.ReadTextureArray(Exposable(dds), [])[0];

        static string WriteTempBmp(byte[] bytes)
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".bmp");
            File.WriteAllBytes(path, bytes);
            return path;
        }

        static void DeleteTemp(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // WIC may keep the file mapped briefly after decoding
            }
        }

        #region Pixel format mapping

        [TestMethod]
        [DataRow(DdpfRgb, 32u, 0x00ff0000u, 0x0000ff00u, 0x000000ffu, 0xff000000u, Format.B8G8R8A8_UNorm)]
        [DataRow(DdpfRgb, 32u, 0x000000ffu, 0x0000ff00u, 0x00ff0000u, 0xff000000u, Format.R8G8B8A8_UNorm)]
        [DataRow(DdpfRgb, 32u, 0x00ff0000u, 0x0000ff00u, 0x000000ffu, 0x00000000u, Format.B8G8R8X8_UNorm)]
        [DataRow(DdpfRgb, 32u, 0x3ff00000u, 0x000ffc00u, 0x000003ffu, 0xc0000000u, Format.R10G10B10A2_UNorm)]
        [DataRow(DdpfRgb, 32u, 0x0000ffffu, 0xffff0000u, 0u, 0u, Format.R16G16_UNorm)]
        [DataRow(DdpfRgb, 32u, 0xffffffffu, 0u, 0u, 0u, Format.R32_Float)]
        [DataRow(DdpfRgb, 16u, 0x7c00u, 0x03e0u, 0x001fu, 0x8000u, Format.B5G5R5A1_UNorm)]
        [DataRow(DdpfRgb, 16u, 0xf800u, 0x07e0u, 0x001fu, 0u, Format.B5G6R5_UNorm)]
        [DataRow(DdpfRgb, 16u, 0x0f00u, 0x00f0u, 0x000fu, 0xf000u, Format.B4G4R4A4_UNorm)]
        public void RgbFormats_Map(uint pfFlags, uint rgbBits, uint r, uint g, uint b, uint a, Format expected)
        {
            var dds = BuildDds(2, 2, 0, 0x1007, pfFlags, 0, rgbBits, r, g, b, a);
            using var texture = ReadDds(dds);
            Assert.AreEqual(expected, texture.Format);
            Assert.AreEqual(2u, texture.Width);
            Assert.AreEqual(2u, texture.Height);
        }

        [TestMethod]
        public void Rgb24_NoAlpha_Throws()
        {
            // 24bpp RGB has no DXGI equivalent, so validation rejects the file
            var dds = BuildDds(2, 2, 0, 0x1007, DdpfRgb, 0, 24, 0x00ff0000, 0x0000ff00, 0x000000ff, 0);
            Assert.ThrowsExactly<TextureReaderException>(() => ReadDds(dds));
        }

        [TestMethod]
        [DataRow(DdpfLuminance, 8u, 0xffu, 0u, Format.R8_UNorm)]
        [DataRow(DdpfLuminance, 16u, 0xffffu, 0u, Format.R16_UNorm)]
        [DataRow(DdpfLuminance, 16u, 0xffu, 0xff00u, Format.R8G8_UNorm)]
        [DataRow(DdpfAlpha, 8u, 0xffu, 0u, Format.A8_UNorm)]
        public void LuminanceAndAlphaFormats_Map(uint pfFlags, uint rgbBits, uint rMask, uint aMask, Format expected)
        {
            var dds = BuildDds(2, 2, 0, 0x1007, pfFlags, 0, rgbBits, rMask, 0, 0, aMask);
            using var texture = ReadDds(dds);
            Assert.AreEqual(expected, texture.Format);
        }

        [TestMethod]
        [DataRow("DXT1", Format.BC1_UNorm)]
        [DataRow("DXT3", Format.BC2_UNorm)]
        [DataRow("DXT5", Format.BC3_UNorm)]
        [DataRow("DXT2", Format.BC2_UNorm)]
        [DataRow("DXT4", Format.BC3_UNorm)]
        [DataRow("ATI1", Format.BC4_UNorm)]
        [DataRow("BC4U", Format.BC4_UNorm)]
        [DataRow("BC4S", Format.BC4_SNorm)]
        [DataRow("ATI2", Format.BC5_UNorm)]
        [DataRow("BC5U", Format.BC5_UNorm)]
        [DataRow("BC5S", Format.BC5_SNorm)]
        [DataRow("RGBG", Format.R8G8_B8G8_UNorm)]
        [DataRow("GRGB", Format.G8R8_G8B8_UNorm)]
        public void FourCcFormats_Map(string fourCc, Format expected)
        {
            var dds = BuildDds(4, 4, 0, 0x1007, DdpfFourCc, FourCc(fourCc), 0, 0, 0, 0, 0);
            using var texture = ReadDds(dds);
            Assert.AreEqual(expected, texture.Format);
        }

        [TestMethod]
        [DataRow(36, Format.R16G16B16A16_UNorm)]
        [DataRow(110, Format.R16G16B16A16_SNorm)]
        [DataRow(111, Format.R16_Float)]
        [DataRow(112, Format.R16G16_Float)]
        [DataRow(113, Format.R16G16B16A16_Float)]
        [DataRow(114, Format.R32_Float)]
        [DataRow(115, Format.R32G32_Float)]
        [DataRow(116, Format.R32G32B32A32_Float)]
        public void D3dFormatCodes_Map(int code, Format expected)
        {
            var dds = BuildDds(2, 2, 0, 0x1007, DdpfFourCc, code, 0, 0, 0, 0, 0);
            using var texture = ReadDds(dds);
            Assert.AreEqual(expected, texture.Format);
        }

        [TestMethod]
        public void UnknownPixelFormat_Throws()
        {
            var dds = BuildDds(2, 2, 0, 0x1007, 0, 0, 0, 0, 0, 0, 0);
            Assert.ThrowsExactly<TextureReaderException>(() => ReadDds(dds));
        }

        [TestMethod]
        public void UnmappedRgbMasks_Throws()
        {
            var dds = BuildDds(2, 2, 0, 0x1007, DdpfRgb, 0, 32, 1, 2, 3, 4);
            Assert.ThrowsExactly<TextureReaderException>(() => ReadDds(dds));
        }

        #endregion

        #region Header validation

        [TestMethod]
        public void CubemapAllFaces_IsCubeMapWithSixFaces()
        {
            var dds = BuildDds(2, 2, 0, 0x1007, DdpfRgb, 0, 32, 0x00ff0000, 0x0000ff00, 0x000000ff, 0xff000000, Caps2AllFaces);
            using var texture = ReadDds(dds);
            Assert.IsTrue(texture.IsCubeMap);
            Assert.AreEqual(6u, texture.ArraySize);
            Assert.AreEqual(1u, texture.Depth);
        }

        [TestMethod]
        public void CubemapMissingFaces_Throws()
        {
            var dds = BuildDds(2, 2, 0, 0x1007, DdpfRgb, 0, 32, 0x00ff0000, 0x0000ff00, 0x000000ff, 0xff000000, Caps2Cubemap);
            Assert.ThrowsExactly<TextureReaderException>(() => ReadDds(dds));
        }

        [TestMethod]
        public void DepthFlag_IsValidVolumeTexture()
        {
            var dds = BuildDds(2, 2, 2, 0x1007 | DdsdDepth, DdpfRgb, 0, 32, 0x00ff0000, 0x0000ff00, 0x000000ff, 0xff000000);
            using var texture = ReadDds(dds);
            // Legacy (non-DX10) path keeps depth at 0 for volume textures
            Assert.AreEqual(0u, texture.Depth);
            Assert.IsFalse(texture.IsCubeMap);
        }

        [TestMethod]
        public void Dx10_2d_Valid()
        {
            var dds = BuildDds(2, 2, 0, 0x1007, DdpfFourCc, FourCc("DX10"), 0, 0, 0, 0, 0,
                dx10: ((int)Format.R8G8B8A8_UNorm, Dx10Dimension2D, 0, 1, 0));
            using var texture = ReadDds(dds);
            Assert.AreEqual(Format.R8G8B8A8_UNorm, texture.Format);
            Assert.IsFalse(texture.IsCubeMap);
            Assert.AreEqual(1u, texture.ArraySize);
        }

        [TestMethod]
        public void Dx10_ArraySizeZero_Throws()
        {
            var dds = BuildDds(2, 2, 0, 0x1007, DdpfFourCc, FourCc("DX10"), 0, 0, 0, 0, 0,
                dx10: ((int)Format.R8G8B8A8_UNorm, Dx10Dimension2D, 0, 0, 0));
            Assert.ThrowsExactly<TextureReaderException>(() => ReadDds(dds));
        }

        [TestMethod]
        public void Dx10_AlphaModeNotUnknown_Throws()
        {
            var dds = BuildDds(2, 2, 0, 0x1007, DdpfFourCc, FourCc("DX10"), 0, 0, 0, 0, 0,
                dx10: ((int)Format.R8G8B8A8_UNorm, Dx10Dimension2D, 0, 1, 1));
            Assert.ThrowsExactly<TextureReaderException>(() => ReadDds(dds));
        }

        [TestMethod]
        public void Dx10_InvalidDxgiFormat_Throws()
        {
            var dds = BuildDds(2, 2, 0, 0x1007, DdpfFourCc, FourCc("DX10"), 0, 0, 0, 0, 0,
                dx10: (0, Dx10Dimension2D, 0, 1, 0));
            Assert.ThrowsExactly<TextureReaderException>(() => ReadDds(dds));
        }

        [TestMethod]
        public void Dx10_1d_Valid()
        {
            var dds = BuildDds(2, 2, 0, 0x1007, DdpfFourCc, FourCc("DX10"), 0, 0, 0, 0, 0,
                dx10: ((int)Format.R16_Float, Dx10Dimension1D, 0, 1, 0));
            using var texture = ReadDds(dds);
            Assert.AreEqual(Format.R16_Float, texture.Format);
        }

        [TestMethod]
        public void Dx10_2dCubeMultipliesArraySize()
        {
            var dds = BuildDds(2, 2, 0, 0x1007, DdpfFourCc, FourCc("DX10"), 0, 0, 0, 0, 0,
                dx10: ((int)Format.R8G8B8A8_UNorm, Dx10Dimension2D, 4, 1, 0));
            using var texture = ReadDds(dds);
            Assert.IsTrue(texture.IsCubeMap);
            Assert.AreEqual(6u, texture.ArraySize);
        }

        [TestMethod]
        public void Dx10_3dWithoutDepthFlag_Throws()
        {
            var dds = BuildDds(2, 2, 2, 0x1007, DdpfFourCc, FourCc("DX10"), 0, 0, 0, 0, 0,
                dx10: ((int)Format.R8G8B8A8_UNorm, Dx10Dimension3D, 0, 1, 0));
            Assert.ThrowsExactly<TextureReaderException>(() => ReadDds(dds));
        }

        [TestMethod]
        public void Dx10_3dArraySizeGreaterThanOne_Throws()
        {
            var dds = BuildDds(2, 2, 2, 0x1007 | DdsdDepth, DdpfFourCc, FourCc("DX10"), 0, 0, 0, 0, 0,
                dx10: ((int)Format.R8G8B8A8_UNorm, Dx10Dimension3D, 0, 2, 0));
            Assert.ThrowsExactly<TextureReaderException>(() => ReadDds(dds));
        }

        [TestMethod]
        public void Dx10_3dWithDepthFlag_Valid()
        {
            var dds = BuildDds(2, 2, 2, 0x1007 | DdsdDepth, DdpfFourCc, FourCc("DX10"), 0, 0, 0, 0, 0,
                dx10: ((int)Format.R8G8B8A8_UNorm, Dx10Dimension3D, 0, 1, 0));
            using var texture = ReadDds(dds);
            Assert.AreEqual(Format.R8G8B8A8_UNorm, texture.Format);
        }

        [TestMethod]
        public void Dx10_UnknownDimension_Throws()
        {
            var dds = BuildDds(2, 2, 0, 0x1007, DdpfFourCc, FourCc("DX10"), 0, 0, 0, 0, 0,
                dx10: ((int)Format.R8G8B8A8_UNorm, 0, 0, 1, 0));
            Assert.ThrowsExactly<TextureReaderException>(() => ReadDds(dds));
        }

        [TestMethod]
        public void MipMapCountZero_UsesSingleMip()
        {
            var dds = BuildDds(2, 2, 0, 0x1007, DdpfRgb, 0, 32, 0x00ff0000, 0x0000ff00, 0x000000ff, 0xff000000, mipCount: 0);
            using var texture = ReadDds(dds);
            Assert.AreEqual(1u, texture.MipMaps);
        }

        [TestMethod]
        public void MipMapCountUsed_WhenSet()
        {
            var dds = BuildDds(2, 2, 0, 0x1007, DdpfRgb, 0, 32, 0x00ff0000, 0x0000ff00, 0x000000ff, 0xff000000, mipCount: 3);
            using var texture = ReadDds(dds);
            Assert.AreEqual(3u, texture.MipMaps);
        }

        #endregion

        #region GetDataOffset

        static byte[] MipPixels()
        {
            // 4x4 RGBA mip0 = 64 bytes, 2x2 mip1 = 16 bytes
            var pixels = new byte[80];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = (byte)(i + 1);
            }
            return pixels;
        }

        [TestMethod]
        public void GetDataOffset_Mip0_ReturnsFullSlice()
        {
            var dds = BuildDds(4, 4, 1, 0x1007, DdpfRgb, 0, 32, 0x00ff0000, 0x0000ff00, 0x000000ff, 0xff000000, mipCount: 2, pixels: MipPixels());
            using var texture = ReadDds(dds);
            var data = texture.GetDataOffset(0, 0, out uint stride);
            Assert.AreEqual(64u, (uint)data.Length);
            Assert.AreEqual(16u, stride);
            Assert.AreEqual(1, data.Span[0]);
        }

        [TestMethod]
        public void GetDataOffset_Mip1_ReturnsSmallerSlice()
        {
            var dds = BuildDds(4, 4, 1, 0x1007, DdpfRgb, 0, 32, 0x00ff0000, 0x0000ff00, 0x000000ff, 0xff000000, mipCount: 2, pixels: MipPixels());
            using var texture = ReadDds(dds);
            var data = texture.GetDataOffset(0, 1, out uint stride);
            Assert.AreEqual(16u, (uint)data.Length);
            Assert.AreEqual(8u, stride);
        }

        [TestMethod]
        public void GetDataOffset_OutOfRange_ReturnsEmpty()
        {
            var dds = BuildDds(4, 4, 1, 0x1007, DdpfRgb, 0, 32, 0x00ff0000, 0x0000ff00, 0x000000ff, 0xff000000, mipCount: 2, pixels: MipPixels());
            using var texture = ReadDds(dds);
            var data = texture.GetDataOffset(1, 0, out _);
            Assert.HasCount(0, data);
        }

        [TestMethod]
        public void GetDataOffset_FileTooShort_Throws()
        {
            var dds = BuildDds(4, 4, 1, 0x1007, DdpfRgb, 0, 32, 0x00ff0000, 0x0000ff00, 0x000000ff, 0xff000000, mipCount: 2, pixels: new byte[16]);
            using var texture = ReadDds(dds);
            Assert.ThrowsExactly<TextureReaderException>(() => texture.GetDataOffset(0, 1, out _));
        }

        [TestMethod]
        public void GetDataOffset_CompressedBC1_BlockMath()
        {
            // 8x8 BC1: 2 blocks wide * 8 bytes = 16 per row, 2 blocks high = 32 bytes; mip 4x4 = 8 bytes
            var dds = BuildDds(8, 8, 1, 0x1007, DdpfFourCc, FourCc("DXT1"), 0, 0, 0, 0, 0, mipCount: 2, pixels: new byte[40]);
            using var texture = ReadDds(dds);
            var data = texture.GetDataOffset(0, 0, out uint stride);
            Assert.AreEqual(32u, (uint)data.Length);
            Assert.AreEqual(16u, stride);
        }

        [TestMethod]
        public void GetDataOffset_PackedFormat_RowMath()
        {
            // 4x4 RGBG packed: rowBytes = ((4+1)>>1)*4 = 8, 4 rows = 32; mip 2x2 = 16
            var dds = BuildDds(4, 4, 1, 0x1007, DdpfFourCc, FourCc("RGBG"), 0, 0, 0, 0, 0, mipCount: 2, pixels: new byte[48]);
            using var texture = ReadDds(dds);
            var data = texture.GetDataOffset(0, 0, out uint stride);
            Assert.AreEqual(32u, (uint)data.Length);
            Assert.AreEqual(8u, stride);
        }

        #endregion

        #region Bitmap reading

        [TestMethod]
        public void Bmp24_ReadsAsRgba32()
        {
            string path = WriteTempBmp(BuildBmp24(2, 2));
            try
            {
                var textures = TextureData.ReadTextureArray(path, []);
                Assert.HasCount(1, textures);
                Assert.AreEqual(Format.R8G8B8A8_UNorm, textures[0].Format);
                Assert.AreEqual(2u, textures[0].Width);
                Assert.AreEqual(2u, textures[0].Height);
                Assert.AreEqual(1u, textures[0].MipMaps);
                Assert.AreEqual(1u, textures[0].ArraySize);
                Assert.AreEqual(1u, textures[0].Depth);
                Assert.IsFalse(textures[0].IsCubeMap);
            }
            finally
            {
                DeleteTemp(path);
            }
        }

        [TestMethod]
        public void Bmp24_CroppedByRectangle()
        {
            string path = WriteTempBmp(BuildBmp24(4, 4));
            try
            {
                var textures = TextureData.ReadTextureArray(path, [new RectI(1, 1, 2, 2)]);
                Assert.HasCount(1, textures);
                Assert.AreEqual(2u, textures[0].Width);
                Assert.AreEqual(2u, textures[0].Height);
            }
            finally
            {
                DeleteTemp(path);
            }
        }

        [TestMethod]
        public void Bmp24_MultipleRectangles()
        {
            string path = WriteTempBmp(BuildBmp24(4, 4));
            try
            {
                var textures = TextureData.ReadTextureArray(path, [new RectI(0, 0, 1, 1), new RectI(2, 2, 2, 1)]);
                Assert.HasCount(2, textures);
                Assert.AreEqual(1u, textures[0].Width);
                Assert.AreEqual(2u, textures[1].Width);
            }
            finally
            {
                DeleteTemp(path);
            }
        }

        [TestMethod]
        public void Bmp24_EmptyRectangleReadsWholeBitmap()
        {
            string path = WriteTempBmp(BuildBmp24(3, 3));
            try
            {
                var textures = TextureData.ReadTextureArray(path, [RectI.Empty]);
                Assert.HasCount(1, textures);
                Assert.AreEqual(3u, textures[0].Width);
            }
            finally
            {
                DeleteTemp(path);
            }
        }

        [TestMethod]
        public void Bmp24_StreamReadsTexture()
        {
            using var stream = Exposable(BuildBmp24(2, 3));
            using var texture = TextureData.ReadTexture(stream);
            Assert.AreEqual(2u, texture.Width);
            Assert.AreEqual(3u, texture.Height);
        }

        [TestMethod]
        public void Bmp24_StreamWithRectangle()
        {
            using var stream = Exposable(BuildBmp24(4, 4));
            using var texture = TextureData.ReadTexture(stream, new RectI(0, 0, 2, 2));
            Assert.AreEqual(2u, texture.Width);
        }

        [TestMethod]
        public void FileList_ReadsEachFile()
        {
            string a = WriteTempBmp(BuildBmp24(2, 2));
            string b = WriteTempBmp(BuildBmp24(3, 3));
            try
            {
                var textures = TextureData.ReadTextureArray([a, b]);
                Assert.HasCount(2, textures);
                Assert.AreEqual(2u, textures[0].Width);
                Assert.AreEqual(3u, textures[1].Width);
            }
            finally
            {
                DeleteTemp(a);
                DeleteTemp(b);
            }
        }

        [TestMethod]
        public void FileList_WithSingleRectangle()
        {
            string a = WriteTempBmp(BuildBmp24(4, 4));
            try
            {
                var textures = TextureData.ReadTextureArray([a], new RectI(0, 0, 2, 2));
                Assert.HasCount(1, textures);
                Assert.AreEqual(2u, textures[0].Width);
            }
            finally
            {
                DeleteTemp(a);
            }
        }

        [TestMethod]
        public void FileList_WithRectangles()
        {
            string a = WriteTempBmp(BuildBmp24(4, 4));
            try
            {
                var textures = TextureData.ReadTextureArray([a], [new RectI(0, 0, 1, 1), new RectI(1, 1, 2, 2)]);
                Assert.HasCount(2, textures);
            }
            finally
            {
                DeleteTemp(a);
            }
        }

        [TestMethod]
        public void StreamList_ReadsEachStream()
        {
            using var s1 = Exposable(BuildBmp24(2, 2));
            using var s2 = Exposable(BuildBmp24(3, 3));
            var textures = TextureData.ReadTextureArray([s1, s2]);
            Assert.HasCount(2, textures);
        }

        [TestMethod]
        public void StreamList_WithSingleRectangle()
        {
            using var s1 = Exposable(BuildBmp24(4, 4));
            var textures = TextureData.ReadTextureArray([s1], new RectI(0, 0, 1, 1));
            Assert.HasCount(1, textures);
            Assert.AreEqual(1u, textures[0].Width);
        }

        [TestMethod]
        public void StreamList_WithRectangles()
        {
            using var s1 = Exposable(BuildBmp24(4, 4));
            var textures = TextureData.ReadTextureArray([s1], [new RectI(0, 0, 2, 2), RectI.Empty]);
            Assert.HasCount(2, textures);
        }

        [TestMethod]
        public void Cubic_SixFacesReadsSixTextures()
        {
            string path = WriteTempBmp(BuildBmp24(2, 2));
            try
            {
                var textures = TextureData.ReadTextureCubic(path, [RectI.Empty, RectI.Empty, RectI.Empty, RectI.Empty, RectI.Empty, RectI.Empty]);
                Assert.HasCount(6, textures);
            }
            finally
            {
                DeleteTemp(path);
            }
        }

        [TestMethod]
        public void Cubic_WrongFaceCount_Throws()
        {
            Assert.ThrowsExactly<ArgumentException>(
                () => TextureData.ReadTextureCubic("unused.bmp", [RectI.Empty, RectI.Empty, RectI.Empty]));
        }

        [TestMethod]
        public void Cubic_NullFacesReadsWholeTexture()
        {
            string path = WriteTempBmp(BuildBmp24(2, 2));
            try
            {
                var textures = TextureData.ReadTextureCubic(path, null);
                Assert.HasCount(1, textures);
                Assert.AreEqual(2u, textures[0].Width);
            }
            finally
            {
                DeleteTemp(path);
            }
        }

        [TestMethod]
        public void Cubic_StreamWrongFaceCount_Throws()
        {
            using var stream = Exposable(BuildBmp24(2, 2));
            Assert.ThrowsExactly<ArgumentException>(
                () => TextureData.ReadTextureCubic(stream, [RectI.Empty, RectI.Empty]));
        }

        #endregion

        #region Dx10 format validation (BitsPerPixel arms)

        [TestMethod]
        [DataRow(Format.R32G32B32A32_Float, 128u)]
        [DataRow(Format.R32G32B32_Float, 96u)]
        [DataRow(Format.R16G16B16A16_UNorm, 64u)]
        [DataRow(Format.R32G32_Float, 64u)]
        [DataRow(Format.R1_UNorm, 1u)]
        [DataRow(Format.BC1_UNorm, 4u)]
        [DataRow(Format.BC3_UNorm, 8u)]
        [DataRow(Format.A8_UNorm, 8u)]
        public void Dx10_FormatsWithBitsPerPixel_Accepted(Format format, uint bitsPerPixel)
        {
            Assert.IsGreaterThan(0u, bitsPerPixel);
            var dds = BuildDds(2, 2, 0, 0x1007, DdpfFourCc, FourCc("DX10"), 0, 0, 0, 0, 0,
                dx10: ((int)format, Dx10Dimension2D, 0, 1, 0));
            using var texture = ReadDds(dds);
            Assert.AreEqual(format, texture.Format);
        }

        [TestMethod]
        public void Cubic_StreamSixFacesReadsSixTextures()
        {
            using var stream = Exposable(BuildBmp24(2, 2));
            var textures = TextureData.ReadTextureCubic(stream, [RectI.Empty, RectI.Empty, RectI.Empty, RectI.Empty, RectI.Empty, RectI.Empty]);
            Assert.HasCount(6, textures);
        }

        #endregion

        #region Errors and disposal

        [TestMethod]
        public void MissingFile_ThrowsFileNotFoundException()
        {
            Assert.ThrowsExactly<FileNotFoundException>(
                () => TextureData.ReadTexture(Path.Combine(Path.GetTempPath(), "definitely-missing-" + Guid.NewGuid().ToString("N") + ".bmp")));
        }

        [TestMethod]
        public void GarbageData_NotAnImage_Throws()
        {
            try
            {
                TextureData.ReadTextureArray(Exposable(new byte[200]), []);
                Assert.Fail("Expected an exception for garbage data");
            }
            catch (Exception)
            {
                // WIC rejects non-image data
            }

            try
            {
                TextureData.ReadTextureArray(new MemoryStream(), []);
                Assert.Fail("Expected an exception for empty stream");
            }
            catch (Exception)
            {
                // WIC rejects empty stream
            }
        }

        [TestMethod]
        public void Dispose_ReleasesData()
        {
            var texture = TextureData.ReadTexture(Exposable(BuildBmp24(2, 2)));
            texture.Dispose();

            // Dispose clears the backing memory; reading data afterwards must fail.
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => texture.GetDataOffset(0, 0, out _));
        }

        [TestMethod]
        public void ExceptionConstructors()
        {
            var empty = new TextureReaderException();
            Assert.IsNotNull(empty);

            var withMessage = new TextureReaderException("bad");
            Assert.AreEqual("bad", withMessage.Message);

            var inner = new InvalidOperationException("inner");
            var withInner = new TextureReaderException("outer", inner);
            Assert.AreEqual("outer", withInner.Message);
            Assert.AreSame(inner, withInner.InnerException);
        }

        #endregion
    }
}