using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using The_Last_Signal;

namespace TLS.GameObjects
{
    public class Player
    {
        #region Fields
        private static Player? _elum = null;
        private AnimatedCollisionObject _collisionSprite;
        #endregion

        #region constructors and methods who return _elum
        private Player(Texture2D texture2D)
        {
            _collisionSprite = new AnimatedCollisionObject(texture2D, new Rectangle(1, 0, 22, 64));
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

        public static Player? GetPlayer()
        {
            return _elum;
        }

        // Screen-space center used by the flashlight renderer.
        public Vector2 CenterPosition =>
            _collisionSprite.Position +
            new Vector2(_collisionSprite.Hitbox.Width, _collisionSprite.Hitbox.Height) * 0.5f;
        #endregion

        #region functions
        public void Draw(SpriteBatch spriteBatch)
        {
            _collisionSprite.Draw(spriteBatch);
        }

        public void Update(GameTime gameTime, KeyboardState state)
        {
            Walk(gameTime, state);
        }

        private void Walk(GameTime gameTime, KeyboardState state)
        {
            float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

            float speed = state.IsKeyDown(Keys.LeftShift)
                ? 250f
                : 120f;

            Vector2 direction = Vector2.Zero;

            if (state.IsKeyDown(Keys.D))
            {
                direction.X++;
                _collisionSprite.Effects = SpriteEffects.None;
            }

            if (state.IsKeyDown(Keys.A))
            {
                direction.X--;
                _collisionSprite.Effects = SpriteEffects.FlipHorizontally;
            }

            if (state.IsKeyDown(Keys.S))
            {
                direction.Y++;
            }

            if (state.IsKeyDown(Keys.W))
            {
                direction.Y--;
            }

            if (direction != Vector2.Zero)
            {
                direction.Normalize();

                Room room = GameTLS.rooms[GameTLS.currentRoom];

                float moveX = direction.X * speed * deltaTime;
                float moveY = direction.Y * speed * deltaTime;

                Rectangle nextX = _collisionSprite.Hitbox;
                nextX.Offset(moveX, 0);

                if (!room.Intersects(nextX, HitboxType.StopWalking))
                    _collisionSprite.Position += new Vector2(moveX, 0);

                Rectangle nextY = _collisionSprite.Hitbox;
                nextY.Offset(0, moveY);

                if (!room.Intersects(nextY, HitboxType.StopWalking))
                    _collisionSprite.Position += new Vector2(0, moveY);
            }
        }

        public void TeleportTo(Vector2 position)
        {
            _collisionSprite.Position = position;
        }
        #endregion
    }
}
