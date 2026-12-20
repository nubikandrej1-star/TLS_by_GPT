using Microsoft.Xna.Framework;
using TLS.GameObjects;
using Xunit;

namespace TheLastSignal.Tests
{
    public sealed class PlayerTextureFactoryTests
    {
        [Fact]
        public void BuildPixels_CreatesExpectedTextureWithTransparentMargins()
        {
            Color[] pixels = PlayerTextureFactory.BuildPixels();

            Assert.Equal(PlayerTextureFactory.TextureWidth * PlayerTextureFactory.TextureHeight, pixels.Length);
            Assert.All(Enumerable.Range(0, PlayerTextureFactory.TextureHeight), y =>
            {
                Assert.Equal(Color.Transparent, pixels[y * PlayerTextureFactory.TextureWidth]);
                Assert.Equal(Color.Transparent, pixels[y * PlayerTextureFactory.TextureWidth + PlayerTextureFactory.TextureWidth - 1]);
            });
            Assert.Contains(pixels, pixel => pixel.A == byte.MaxValue);
        }

        [Fact]
        public void PlayerFrame_FitsInsideGeneratedTexture()
        {
            Rectangle frame = PlayerTextureFactory.PlayerFrame;

            Assert.Equal(new Rectangle(1, 0, 22, 64), frame);
            Assert.True(frame.X >= 0 && frame.Y >= 0);
            Assert.True(frame.Right <= PlayerTextureFactory.TextureWidth);
            Assert.True(frame.Bottom <= PlayerTextureFactory.TextureHeight);
        }

        [Fact]
        public void BuildPixels_ContainsMultipleOpaquePaletteColors()
        {
            Color[] opaqueColors = PlayerTextureFactory.BuildPixels()
                .Where(pixel => pixel.A == byte.MaxValue)
                .Distinct()
                .ToArray();

            Assert.True(opaqueColors.Length >= 8);
        }
    }
}
