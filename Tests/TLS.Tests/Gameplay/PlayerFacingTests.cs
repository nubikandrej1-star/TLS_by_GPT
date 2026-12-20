using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TLS.GameObjects;
using Xunit;

namespace TLS.Tests.Gameplay;

public sealed class PlayerFacingTests
{
    [Theory]
    [InlineData(Keys.W, 0f, -1f)]
    [InlineData(Keys.S, 0f, 1f)]
    [InlineData(Keys.A, -1f, 0f)]
    [InlineData(Keys.D, 1f, 0f)]
    public void CardinalInput_ProducesExpectedFacing(Keys key, float expectedX, float expectedY)
    {
        Vector2 direction = Player.GetMovementDirection(new KeyboardState(key));

        AssertVectorApproximately(new Vector2(expectedX, expectedY), direction);
    }

    [Fact]
    public void DiagonalInput_IsNormalizedInAllFourQuadrants()
    {
        (Keys First, Keys Second, Vector2 Expected)[] cases =
        {
            (Keys.W, Keys.A, Vector2.Normalize(new Vector2(-1f, -1f))),
            (Keys.W, Keys.D, Vector2.Normalize(new Vector2(1f, -1f))),
            (Keys.S, Keys.A, Vector2.Normalize(new Vector2(-1f, 1f))),
            (Keys.S, Keys.D, Vector2.Normalize(new Vector2(1f, 1f)))
        };

        foreach (var testCase in cases)
        {
            Vector2 actual = Player.GetMovementDirection(
                new KeyboardState(testCase.First, testCase.Second));

            AssertVectorApproximately(testCase.Expected, actual);
            Assert.InRange(actual.Length(), 0.9999f, 1.0001f);
        }
    }

    [Fact]
    public void NoMovementInput_ProducesZeroDirection()
    {
        Assert.Equal(Vector2.Zero, Player.GetMovementDirection(new KeyboardState()));
    }

    [Fact]
    public void IdleInput_PreservesPreviousFacingDirection()
    {
        Vector2 previousFacing = Vector2.Normalize(new Vector2(-1f, -1f));

        Vector2 actual = Player.ResolveFacingDirection(Vector2.Zero, previousFacing);

        Assert.Equal(previousFacing, actual);
    }

    [Fact]
    public void MovementInput_UpdatesFacingToNormalizedDirection()
    {
        Vector2 actual = Player.ResolveFacingDirection(
            new Vector2(3f, 4f),
            Vector2.UnitX);

        AssertVectorApproximately(new Vector2(0.6f, 0.8f), actual);
    }

    [Theory]
    [InlineData(1f, 0f, 15, 11)]
    [InlineData(-1f, 0f, 4, 11)]
    [InlineData(0f, -1f, 9, 5)]
    [InlineData(0f, 1f, 9, 15)]
    public void FacingMarker_IsPlacedOnTheVisibleSideOfTheHood(float x, float y, int expectedX, int expectedY)
    {
        Rectangle marker = Player.GetFacingMarkerBounds(new Rectangle(0, 0, 22, 64), new Vector2(x, y));
        Assert.Equal(new Rectangle(expectedX, expectedY, 3, 2), marker);
    }

    private static void AssertVectorApproximately(Vector2 expected, Vector2 actual)
    {
        Assert.InRange(Vector2.Distance(expected, actual), 0f, 0.0001f);
    }
}
