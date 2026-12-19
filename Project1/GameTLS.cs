using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TLS;
using TLS.GameObjects;
using Serilog;
using Serilog.Core;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Media;

namespace The_Last_Signal
{
    public class GameTLS : Game
    {
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch = default!;

        private TextureAtlas _textureAtlas = default!;
        public static Room[] rooms = new Room[2];
        public static uint currentRoom = 0;

        private Song _theme = default!;
        private Player _player = default!;
        private Texture2D _pixel = default!;
        private Texture2D _lightMask = default!;
        private Color[] _lightMaskData = default!;
        private KeyboardState _previousKeyboardState;
        private bool _flashlightEnabled = true;
        private float _visualTime;

        private static Logger _log = new LoggerConfiguration().MinimumLevel.Verbose()
            .WriteTo.File("logs/app-.txt", rollingInterval: RollingInterval.Day)
            .CreateLogger();

        public GameTLS()
        {
            _graphics = new GraphicsDeviceManager(this);
            _graphics.PreferredBackBufferWidth = 640;
            _graphics.PreferredBackBufferHeight = 360;
            _graphics.IsFullScreen = true;
            _graphics.ApplyChanges();

            Window.Title = "The Last Signal";
            Content.RootDirectory = "Content";
            IsMouseVisible = true;
        }

        protected override void Initialize()
        {
            try
            {
                _textureAtlas = new TextureAtlas(Content.Load<Texture2D>("Textures/RadioAtlas"));
                _player = Player.CreatePlayer(Content.Load<Texture2D>("Textures/PlayerAtlas"));
                _theme = Content.Load<Song>("Songs/Alone");
                MediaPlayer.IsRepeating = true;
                MediaPlayer.Volume = 0.4f;
            }
            catch (Exception e)
            {
                _log.Debug(e.Message + "\n");
                throw;
            }

            base.Initialize();
        }

        protected override void LoadContent()
        {
            try
            {
                _spriteBatch = new SpriteBatch(GraphicsDevice);
                _pixel = new Texture2D(GraphicsDevice, 1, 1);
                _pixel.SetData(new[] { Color.White });

                // Half-resolution mask keeps the light edge crisp and inexpensive.
                _lightMask = new Texture2D(GraphicsDevice, 320, 180, false, SurfaceFormat.Color);
                _lightMaskData = new Color[320 * 180];

                ConfigureRadioAtlas();
                rooms[0] = new Room(Content);
                rooms[1] = new Room(Content);

                rooms[currentRoom].AddHitbox(_textureAtlas.CreateAnimatedSprite("radioAnimation"), 1);

                rooms[currentRoom].GetHitbox(0).SetAnimation(0);
                rooms[currentRoom].GetHitbox(0).Scale = new Vector2(3.0f);
                rooms[currentRoom].GetHitbox(0).CorrectHytboxByScale();
                rooms[currentRoom].GetHitbox(0).Position =
                    new Vector2(Window.ClientBounds.Width, Window.ClientBounds.Height) * 0.5f;
                rooms[currentRoom].GetHitbox(0).HitboxType = HitboxType.StopWalking;

                MediaPlayer.Play(_theme);
            }
            catch (Exception e)
            {
                _log.Debug(e.Message + "\n");
                throw;
            }
        }

        private void ConfigureRadioAtlas()
        {
            Texture2D texture = _textureAtlas.Texture ??
                throw new InvalidOperationException("Radio atlas texture was not loaded.");

            // The committed radio sheet contains four 32x15 frames in a 2x2 grid.
            if (texture.Width < 64 || texture.Height < 31)
                throw new InvalidOperationException(
                    $"RadioAtlas must be at least 64x31 pixels; received {texture.Width}x{texture.Height}.");

            _textureAtlas.AddRegion("radio-1", 0, 0, 32, 15);
            _textureAtlas.AddRegion("radio-2", 32, 0, 32, 15);
            _textureAtlas.AddRegion("radio-3", 0, 16, 32, 15);
            _textureAtlas.AddRegion("radio-4", 32, 16, 32, 15);

            TextureRegion[] frames =
            {
                _textureAtlas.GetRegion("radio-1"),
                _textureAtlas.GetRegion("radio-2"),
                _textureAtlas.GetRegion("radio-3"),
                _textureAtlas.GetRegion("radio-4")
            };
            _textureAtlas.AddAnimation("radioAnimation", new Animation(frames, 250));
        }

        protected override void Update(GameTime gameTime)
        {
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed ||
                Keyboard.GetState().IsKeyDown(Keys.Escape))
            {
                Exit();
            }

            _visualTime += (float)gameTime.ElapsedGameTime.TotalSeconds;

            KeyboardState keyboardState = Keyboard.GetState();
            if (keyboardState.IsKeyDown(Keys.F) && _previousKeyboardState.IsKeyUp(Keys.F))
                _flashlightEnabled = !_flashlightEnabled;
            _previousKeyboardState = keyboardState;

            rooms[currentRoom].GetHitbox(0).Update(gameTime);
            _player.Update(gameTime, keyboardState);

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            try
            {
                GraphicsDevice.Clear(new Color(5, 8, 13));

                _spriteBatch.Begin(
                    sortMode: SpriteSortMode.Deferred,
                    blendState: BlendState.AlphaBlend,
                    samplerState: SamplerState.PointClamp);

                rooms[currentRoom].Draw(_spriteBatch);
                _player.Draw(_spriteBatch);

                DrawAtmosphere();
                DrawFlashlightMask();
                DrawRadioHud();

                _spriteBatch.End();
                base.Draw(gameTime);
            }
            catch (Exception e)
            {
                _log.Debug(e.Message + "\n");
                throw;
            }
        }

        // A restrained blue-grey grade, scanlines and edge falloff make the scene
        // feel like a degraded signal without blurring the pixel-art sprites.
        private void DrawAtmosphere()
        {
            int width = GraphicsDevice.Viewport.Width;
            int height = GraphicsDevice.Viewport.Height;

            _spriteBatch.Draw(_pixel, new Rectangle(0, 0, width, height),
                new Color(8, 15, 25, 34));

            byte pulse = (byte)(5 + 4 * (0.5f + 0.5f * (float)Math.Sin(_visualTime * 1.7f)));
            _spriteBatch.Draw(_pixel, new Rectangle(0, 0, width, 3),
                new Color(100, 145, 160, (int)pulse));

            for (int y = 3; y < height; y += 4)
            {
                _spriteBatch.Draw(_pixel, new Rectangle(0, y, width, 1),
                    new Color(2, 7, 12, 24));
            }

            int edge = Math.Max(18, width / 16);
            for (int i = 0; i < 5; i++)
            {
                byte alpha = (byte)(13 + i * 5);
                int inset = i * edge / 5;
                int band = Math.Max(1, edge / 5);
                Color shade = new Color(1, 4, 9, (int)alpha);
                _spriteBatch.Draw(_pixel, new Rectangle(inset, 0, band, height), shade);
                _spriteBatch.Draw(_pixel, new Rectangle(width - inset - band, 0, band, height), shade);
                _spriteBatch.Draw(_pixel, new Rectangle(0, inset, width, band), shade);
                _spriteBatch.Draw(_pixel, new Rectangle(0, height - inset - band, width, band), shade);
            }

            // Sparse drifting dust catches the light and gives empty rooms depth.
            for (int i = 0; i < 24; i++)
            {
                float seed = i * 37.17f;
                float x = (float)((seed * 19.0f + Math.Sin(_visualTime * 0.18f + seed) * 13.0f) % width);
                float y = (float)(((seed * 11.0f - _visualTime * (5.0f + i % 4)) % height + height) % height);
                _spriteBatch.Draw(_pixel, new Rectangle((int)x, (int)y, 1, 1),
                    new Color(145, 170, 177, 65));
            }
        }

        // Builds a soft directional darkness mask. The mouse aims the beam; F toggles it.
        private void DrawFlashlightMask()
        {
            int maskWidth = _lightMask.Width;
            int maskHeight = _lightMask.Height;
            int screenWidth = GraphicsDevice.Viewport.Width;
            int screenHeight = GraphicsDevice.Viewport.Height;
            Vector2 lightOrigin = _player.CenterPosition;
            Vector2 aim = new Vector2(Mouse.GetState().X, Mouse.GetState().Y) - lightOrigin;
            if (aim.LengthSquared() < 1f) aim = Vector2.UnitX;
            else aim.Normalize();

            const float range = 225f;
            const float coneCosine = 0.78f;
            for (int y = 0; y < maskHeight; y++)
            {
                for (int x = 0; x < maskWidth; x++)
                {
                    byte alpha = 224;
                    if (_flashlightEnabled)
                    {
                        Vector2 point = new Vector2((x + 0.5f) * screenWidth / maskWidth,
                            (y + 0.5f) * screenHeight / maskHeight);
                        Vector2 offset = point - lightOrigin;
                        float distance = offset.Length();
                        if (distance < range && distance > 0.001f)
                        {
                            float dot = Vector2.Dot(offset / distance, aim);
                            float cone = MathHelper.Clamp((dot - coneCosine) / (1f - coneCosine), 0f, 1f);
                            cone = cone * cone * (3f - 2f * cone);
                            float radial = 1f - distance / range;
                            radial = radial * radial * (3f - 2f * radial);
                            alpha = (byte)(224f - cone * radial * 167f);
                        }
                        else if (distance <= 0.001f) alpha = 34;
                    }
                    _lightMaskData[y * maskWidth + x] = new Color(3, 7, 13, (int)alpha);
                }
            }
            _lightMask.SetData(_lightMaskData);
            _spriteBatch.Draw(_lightMask, new Rectangle(0, 0, screenWidth, screenHeight), Color.White);
        }

        // Compact diegetic radio readout. It stays deliberately quiet so it
        // supports the atmosphere instead of turning the screen into a HUD wall.
        private void DrawRadioHud()
        {
            int width = GraphicsDevice.Viewport.Width;
            int height = GraphicsDevice.Viewport.Height;
            int left = 14;
            int top = height - 43;
            int panelWidth = 116;
            int panelHeight = 29;

            _spriteBatch.Draw(_pixel, new Rectangle(left, top, panelWidth, panelHeight),
                new Color(4, 9, 14, 190));
            _spriteBatch.Draw(_pixel, new Rectangle(left, top, panelWidth, 1),
                new Color(92, 139, 148, 180));
            _spriteBatch.Draw(_pixel, new Rectangle(left, top, 1, panelHeight),
                new Color(92, 139, 148, 130));

            // Frequency scale and a slowly wandering tuning marker.
            _spriteBatch.Draw(_pixel, new Rectangle(left + 8, top + 9, 98, 1),
                new Color(73, 103, 110, 170));
            for (int i = 0; i < 13; i++)
            {
                int x = left + 8 + i * 8;
                int tickHeight = i % 3 == 0 ? 5 : 2;
                _spriteBatch.Draw(_pixel, new Rectangle(x, top + 6, 1, tickHeight),
                    new Color(105, 139, 143, 190));
            }

            int markerX = left + 8 + (int)((_visualTime * 7f) % 98f);
            _spriteBatch.Draw(_pixel, new Rectangle(markerX, top + 4, 2, 11),
                new Color(177, 205, 174, 235));

            _spriteBatch.Draw(_pixel, new Rectangle(left + 8, top + 19, 25, 2),
                new Color(118, 158, 151, 200));
            _spriteBatch.Draw(_pixel, new Rectangle(left + 38, top + 19, 15, 2),
                new Color(118, 158, 151, 130));

            for (int i = 0; i < 4; i++)
            {
                int barHeight = 3 + i * 3;
                _spriteBatch.Draw(_pixel,
                    new Rectangle(left + 88 + i * 5, top + 23 - barHeight, 3, barHeight),
                    new Color(132, 174, 153, 115 + i * 25));
            }

            Color lightColor = _flashlightEnabled ? new Color(177, 205, 174, 220) : new Color(86, 98, 101, 130);
            _spriteBatch.Draw(_pixel, new Rectangle(width - 54, 14, 8, 5), lightColor);
            _spriteBatch.Draw(_pixel, new Rectangle(width - 51, 11, 2, 3), lightColor);
            _spriteBatch.Draw(_pixel, new Rectangle(width - 57, 16, 2, 1), lightColor);
            _spriteBatch.Draw(_pixel, new Rectangle(width - 45, 16, 2, 1), lightColor);

            // Small REC indicator with a subtle pulse.
            byte recAlpha = (byte)(145 + 90 * (0.5f + 0.5f * (float)Math.Sin(_visualTime * 3.2f)));
            _spriteBatch.Draw(_pixel, new Rectangle(width - 25, 15, 4, 4),
                new Color(190, 72, 61, (int)recAlpha));
            _spriteBatch.Draw(_pixel, new Rectangle(width - 17, 16, 10, 2),
                new Color(154, 171, 169, 150));
        }
    }
}
