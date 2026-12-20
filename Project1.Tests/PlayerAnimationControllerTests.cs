using System;
using Microsoft.Xna.Framework;
using TLS.GameObjects;
using Xunit;

namespace TheLastSignal.Tests
{
    public sealed class PlayerAnimationControllerTests
    {
        [Fact]
        public void Walking_AdvancesThroughThreeFramesAndLoops()
        {
            var animation = new PlayerAnimationController();

            animation.Update(Vector2.UnitX, PlayerAnimationController.FrameDuration);
            Assert.Equal(1, animation.FrameIndex);

            animation.Update(Vector2.UnitX, PlayerAnimationController.FrameDuration);
            Assert.Equal(2, animation.FrameIndex);

            animation.Update(Vector2.UnitX, PlayerAnimationController.FrameDuration);
            Assert.Equal(3, animation.FrameIndex);

            animation.Update(Vector2.UnitX, PlayerAnimationController.FrameDuration);
            Assert.Equal(1, animation.FrameIndex);
        }

        [Fact]
        public void DirectionChange_ResetsWalkCycleToIdleFrame()
        {
            var animation = new PlayerAnimationController();
            animation.Update(Vector2.UnitX, PlayerAnimationController.FrameDuration * 2);
            Assert.Equal(2, animation.FrameIndex);

            animation.Update(-Vector2.UnitY, TimeSpan.Zero);

            Assert.Equal(PlayerFacingDirection.North, animation.Facing);
            Assert.Equal(PlayerAnimationController.IdleFrameIndex, animation.FrameIndex);
            Assert.True(animation.IsMoving);
        }

        [Fact]
        public void IdleInput_ResetsWalkCycleAndPreservesLastFacing()
        {
            var animation = new PlayerAnimationController();
            animation.Update(-Vector2.UnitX, PlayerAnimationController.FrameDuration * 2);

            animation.Update(Vector2.Zero, PlayerAnimationController.FrameDuration);

            Assert.False(animation.IsMoving);
            Assert.Equal(PlayerAnimationController.IdleFrameIndex, animation.FrameIndex);
            Assert.Equal(PlayerFacingDirection.West, animation.Facing);
        }

        [Theory]
        [InlineData(1f, 0.2f, PlayerFacingDirection.East)]
        [InlineData(-1f, 0.2f, PlayerFacingDirection.West)]
        [InlineData(0.2f, -1f, PlayerFacingDirection.North)]
        [InlineData(0.2f, 1f, PlayerFacingDirection.South)]
        [InlineData(1f, -1f, PlayerFacingDirection.North)]
        [InlineData(-1f, 1f, PlayerFacingDirection.South)]
        public void DiagonalInput_ResolvesToDominantCardinalDirection(
            float x, float y, PlayerFacingDirection expected)
        {
            Assert.Equal(expected,
                PlayerAnimationController.ResolveFacingDirection(new Vector2(x, y)));
        }

        [Fact]
        public void NegativeElapsedTime_IsRejected()
        {
            var animation = new PlayerAnimationController();

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                animation.Update(Vector2.UnitX, TimeSpan.FromMilliseconds(-1)));
        }
    }
}
