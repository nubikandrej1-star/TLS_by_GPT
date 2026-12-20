using System;
using Microsoft.Xna.Framework;

namespace TLS.GameObjects
{
    /// <summary>Cardinal view used by the survivor's directional sprite atlas.</summary>
    public enum PlayerFacingDirection
    {
        North,
        South,
        East,
        West
    }

    /// <summary>
    /// Deterministic four-direction walk-cycle timing. Movement remains continuous;
    /// only the visual facing resolves diagonals to the dominant cardinal axis.
    /// </summary>
    public sealed class PlayerAnimationController
    {
        public const int IdleFrameIndex = 0;
        public const int FirstWalkFrameIndex = 1;
        public const int WalkFrameCount = 3;
        public static readonly TimeSpan FrameDuration = TimeSpan.FromMilliseconds(120);

        private TimeSpan _elapsed;

        public PlayerFacingDirection Facing { get; private set; } = PlayerFacingDirection.East;
        public int FrameIndex { get; private set; } = IdleFrameIndex;
        public bool IsMoving { get; private set; }

        public void Update(Vector2 movementDirection, TimeSpan elapsed)
        {
            if (elapsed < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(elapsed));

            if (movementDirection == Vector2.Zero)
            {
                Stop();
                return;
            }

            PlayerFacingDirection nextFacing = ResolveFacingDirection(movementDirection);
            if (nextFacing != Facing)
            {
                Facing = nextFacing;
                FrameIndex = IdleFrameIndex;
                _elapsed = TimeSpan.Zero;
            }

            IsMoving = true;
            _elapsed += elapsed;
            if (_elapsed < FrameDuration)
                return;

            long elapsedFrames = _elapsed.Ticks / FrameDuration.Ticks;
            _elapsed -= TimeSpan.FromTicks(elapsedFrames * FrameDuration.Ticks);
            FrameIndex = FirstWalkFrameIndex +
                (int)((FrameIndex + elapsedFrames - FirstWalkFrameIndex) % WalkFrameCount);
        }

        public void Stop()
        {
            IsMoving = false;
            FrameIndex = IdleFrameIndex;
            _elapsed = TimeSpan.Zero;
        }

        /// <summary>
        /// Exact diagonal ties resolve vertically. This keeps sprite selection stable
        /// while the movement vector and flashlight can retain their diagonal angle.
        /// </summary>
        public static PlayerFacingDirection ResolveFacingDirection(Vector2 movementDirection)
        {
            if (movementDirection == Vector2.Zero)
                throw new ArgumentException("Movement direction must be non-zero.", nameof(movementDirection));

            if (Math.Abs(movementDirection.X) > Math.Abs(movementDirection.Y))
                return movementDirection.X < 0f
                    ? PlayerFacingDirection.West
                    : PlayerFacingDirection.East;

            return movementDirection.Y < 0f
                ? PlayerFacingDirection.North
                : PlayerFacingDirection.South;
        }
    }
}
