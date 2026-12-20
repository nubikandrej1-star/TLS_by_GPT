using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace TLS.GameObjects
{
    public class Player
    {
        private static Player? _elum;
        private readonly AnimatedCollisionObject _collisionSprite;
        private readonly Texture2D _texture;
        private readonly PlayerAnimationController _animation = new PlayerAnimationController();

        private Player(Texture2D texture2D)
        {
            _texture = texture2D;
            _collisionSprite = new AnimatedCollisionObject(
                texture2D,
                PlayerTextureFactory.GetFrameRectangle(_animation.Facing, _animation.FrameIndex));
        }

        public static Player CreatePlayer(Texture2D texture2D)
        {
            if (_elum == null)
            {
                _elum = new Player(texture2D);
                _elum._collisionSprite.Position = new Vector2(102, 275);
            }
            return _elum;
        }

        public static Player? GetPlayer() => _elum;

        public Rectangle Bounds => _collisionSprite.Hitbox;
        public Vector2 Position => _collisionSprite.Position;
        public Vector2 FacingDirection { get; private set; } = Vector2.UnitX;
        public PlayerFacingDirection SpriteFacingDirection => _animation.Facing;
        public int AnimationFrameIndex => _animation.FrameIndex;
        public bool IsMoving => _animation.IsMoving;

        public void Draw(SpriteBatch spriteBatch)
        {
            _collisionSprite.Region.SourceRectangle =
                PlayerTextureFactory.GetFrameRectangle(_animation.Facing, _animation.FrameIndex);
            _collisionSprite.Draw(spriteBatch);

            Rectangle marker = GetFacingMarkerBounds(Bounds, FacingDirection);
            spriteBatch.Draw(_texture, marker, PlayerTextureFactory.MarkerPixel, new Color(205, 226, 194));
            if (Math.Abs(FacingDirection.X) > Math.Abs(FacingDirection.Y))
                spriteBatch.Draw(_texture, new Rectangle(marker.X, marker.Y + 2, marker.Width, 1),
                    PlayerTextureFactory.MarkerPixel, new Color(119, 167, 145));
        }

        public static Rectangle GetFacingMarkerBounds(Rectangle bounds, Vector2 facing)
        {
            if (Math.Abs(facing.X) > Math.Abs(facing.Y))
                return new Rectangle(facing.X < 0 ? bounds.Left + 4 : bounds.Right - 7, bounds.Top + 11, 3, 2);
            return new Rectangle(bounds.Left + (bounds.Width - 3) / 2,
                facing.Y < 0 ? bounds.Top + 5 : bounds.Top + 15, 3, 2);
        }

        public void Update(GameTime gameTime, KeyboardState state, StationRoom room)
        {
            float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            float speed = state.IsKeyDown(Keys.LeftShift) ? 330f : 165f;
            Vector2 direction = GetMovementDirection(state);

            _animation.Update(direction, gameTime.ElapsedGameTime);
            _collisionSprite.Region.SourceRectangle =
                PlayerTextureFactory.GetFrameRectangle(_animation.Facing, _animation.FrameIndex);

            if (direction == Vector2.Zero)
                return;

            // Sprite direction is selected from the dominant axis, but the flashlight
            // keeps the full normalized movement vector for diagonal aiming.
            FacingDirection = ResolveFacingDirection(direction, FacingDirection);
            float moveX = direction.X * speed * deltaTime;
            float moveY = direction.Y * speed * deltaTime;

            Rectangle nextX = _collisionSprite.Hitbox;
            nextX.Offset((int)moveX, 0);
            if (!room.Intersects(nextX))
                _collisionSprite.Position += new Vector2(moveX, 0);

            Rectangle nextY = _collisionSprite.Hitbox;
            nextY.Offset(0, (int)moveY);
            if (!room.Intersects(nextY))
                _collisionSprite.Position += new Vector2(0, moveY);
        }

        /// <summary>Converts the current WASD input into a normalized movement direction.</summary>
        public static Vector2 GetMovementDirection(KeyboardState state)
        {
            Vector2 direction = Vector2.Zero;

            if (state.IsKeyDown(Keys.D)) direction.X++;
            if (state.IsKeyDown(Keys.A)) direction.X--;
            if (state.IsKeyDown(Keys.S)) direction.Y++;
            if (state.IsKeyDown(Keys.W)) direction.Y--;

            if (direction != Vector2.Zero)
                direction.Normalize();

            return direction;
        }

        /// <summary>
        /// Updates flashlight facing only when movement input is present; idle input
        /// preserves the previous direction so the beam does not snap back to a default.
        /// </summary>
        public static Vector2 ResolveFacingDirection(Vector2 movementDirection, Vector2 currentFacing)
        {
            if (movementDirection == Vector2.Zero)
                return currentFacing;

            movementDirection.Normalize();
            return movementDirection;
        }

        public void TeleportTo(Vector2 position)
        {
            _collisionSprite.Position = position;
            _animation.Stop();
            _collisionSprite.Region.SourceRectangle =
                PlayerTextureFactory.GetFrameRectangle(_animation.Facing, _animation.FrameIndex);
        }
    }
}
