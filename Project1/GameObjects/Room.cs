using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Rectangle = Microsoft.Xna.Framework.Rectangle;

namespace TLS.GameObjects
{
    // Бажано доробити логіку кімнати так щоб вана мала список з атласув текстур і кожен об'єкт міг брати текстуру з атласу, а не з окремого файлу.
    // Це дозволить оптимізувати рендеринг та зменшити кількість завантажень текстур.
    // Також треба щоб Draw виконувався в порядку цих атласів, спочатку рендерились об'єкти з першого атласу, потім з другого і так далі.

    public class Room
    {
        private uint lastId = 0;
        private Dictionary<uint, AnimatedCollisionObject> hitboxes { get; set; } = new Dictionary<uint, AnimatedCollisionObject>();
        private readonly List<Rectangle> _lightBlockers = new List<Rectangle>();
        private ContentManager contentManager;

        public IReadOnlyList<Rectangle> LightBlockers => _lightBlockers;

        public void AddLightBlocker(Rectangle bounds)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0)
                throw new ArgumentOutOfRangeException(nameof(bounds), "Light blockers must have positive dimensions.");

            _lightBlockers.Add(bounds);
        }

        public Room(ContentManager content)
        {
            contentManager = content;
        }

        public void AddHitbox(Texture2D texture, Rectangle rectangle)
        {
            hitboxes.Add(lastId, new AnimatedCollisionObject(texture, rectangle));
            lastId++;
        }
        public void AddHitbox(Sprite sprite)
        {
            hitboxes.Add(lastId, new AnimatedCollisionObject(sprite));
            lastId++;
        }
        public void AddHitbox(AnimatedSprite animatedSprite, uint maxAnamations)
        {
            AnimatedCollisionObject collisionObject = new AnimatedCollisionObject(animatedSprite);
            collisionObject.InitAnimation(maxAnamations);
            collisionObject.AddAnimation(0, animatedSprite.Animation);
            hitboxes.Add(lastId, collisionObject);
            lastId++;
        }

        public AnimatedCollisionObject GetHitbox(uint id)
        {
            return hitboxes[id];
        }
        public bool Intersects(Rectangle rectangle, HitboxType hitboxType)
        {
            foreach (var hitbox in hitboxes)
            {
                if (hitbox.Value.Hitbox.Intersects(rectangle) && hitbox.Value.HitboxType == hitboxType)
                    return true;
            }

            if (hitboxType == HitboxType.StopWalking)
            {
                for (int i = 0; i < _lightBlockers.Count; i++)
                    if (_lightBlockers[i].Intersects(rectangle))
                        return true;
            }

            return false;
        }

        public void Draw(SpriteBatch spriteBatch, Texture2D pixel)
        {
            foreach (var hitbox in hitboxes)
                hitbox.Value.Draw(spriteBatch);

            for (int i = 0; i < _lightBlockers.Count; i++)
            {
                Rectangle bounds = _lightBlockers[i];
                spriteBatch.Draw(pixel, bounds, new Microsoft.Xna.Framework.Color(37, 43, 49));
                spriteBatch.Draw(pixel, new Rectangle(bounds.X, bounds.Y, bounds.Width, 2),
                    new Microsoft.Xna.Framework.Color(91, 105, 109));
                spriteBatch.Draw(pixel, new Rectangle(bounds.X, bounds.Y, 2, bounds.Height),
                    new Microsoft.Xna.Framework.Color(65, 77, 82));
            }
        }
    }
}
