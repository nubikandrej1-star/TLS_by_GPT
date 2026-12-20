using System.Linq;
using Microsoft.Xna.Framework;
using TLS.GameObjects;
using Xunit;

namespace TheLastSignal.Tests
{
    public sealed class PlayerTextureFactoryTests
    {
        [Fact]
        public void BuildPixels_CreatesFourDirectionAtlasWithTransparentCellGutters()
        {
            Color[] pixels = PlayerTextureFactory.BuildPixels();

            Assert.Equal(PlayerTextureFactory.TextureWidth * PlayerTextureFactory.TextureHeight, pixels.Length);
            for (int row = 0; row < PlayerTextureFactory.DirectionCount; row++)
            for (int frame = 0; frame < PlayerTextureFactory.FramesPerDirection; frame++)
            {
                int left = frame * PlayerTextureFactory.CellWidth;
                int right = left + PlayerTextureFactory.CellWidth - 1;
                for (int y = row * PlayerTextureFactory.FrameHeight;
                     y < (row + 1) * PlayerTextureFactory.FrameHeight; y++)
                {
                    Assert.Equal(Color.Transparent, pixels[y * PlayerTextureFactory.TextureWidth + left]);
                    Assert.Equal(Color.Transparent, pixels[y * PlayerTextureFactory.TextureWidth + right]);
                }
            }

            Assert.Contains(pixels, pixel => pixel.A == byte.MaxValue);
        }

        [Fact]
        public void PlayerFrame_FitsInsideGeneratedTexture()
        {
            Rectangle frame = PlayerTextureFactory.PlayerFrame;

            Assert.Equal(new Rectangle(1, 64, 22, 64), frame);
            Assert.True(frame.X >= 0 && frame.Y >= 0);
            Assert.True(frame.Right <= PlayerTextureFactory.TextureWidth);
            Assert.True(frame.Bottom <= PlayerTextureFactory.TextureHeight);
        }

        [Theory]
        [InlineData(PlayerFacingDirection.North, 0, 1, 0)]
        [InlineData(PlayerFacingDirection.South, 0, 1, 64)]
        [InlineData(PlayerFacingDirection.East, 0, 1, 128)]
        [InlineData(PlayerFacingDirection.West, 0, 1, 192)]
        [InlineData(PlayerFacingDirection.West, 3, 73, 192)]
        public void GetFrameRectangle_MapsDirectionAndFrameToAtlas(
            PlayerFacingDirection direction, int frame, int expectedX, int expectedY)
        {
            Assert.Equal(new Rectangle(expectedX, expectedY, 22, 64),
                PlayerTextureFactory.GetFrameRectangle(direction, frame));
        }

        [Fact]
        public void GetFrameRectangle_RejectsOutOfRangeFrame()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                PlayerTextureFactory.GetFrameRectangle(PlayerFacingDirection.North, 4));
        }

        [Fact]
        public void BuildPixels_ContainsDetailedMultiColorCharacterArt()
        {
            Color[] opaqueColors = PlayerTextureFactory.BuildPixels()
                .Where(pixel => pixel.A == byte.MaxValue)
                .Distinct()
                .ToArray();

            Assert.True(opaqueColors.Length >= 8);
        }
    }
}
