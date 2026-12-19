using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TLS;
using TLS.GameObjects;
using TLS.Graphics;
using TLS.Graphics.Lighting;
using Serilog;
using Serilog.Core;
using Microsoft.Xna.Framework.Media;

namespace The_Last_Signal
{
    public class GameTLS : Game
    {
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch = default!;
        private TextureAtlas _textureAtlas = default!;
        private LightingRenderer _lightingRenderer = default!;
        public static Room[] rooms = new Room[2];
        public static uint currentRoom = 0;
        private Song _theme = default!;
        private Player _player = default!;

        private static Logger _log = new LoggerConfiguration().MinimumLevel.Verbose()
            .WriteTo.File("logs/app-.txt", rollingInterval: RollingInterval.Day)
            .CreateLogger();

        public GameTLS()
        {
            _graphics = new GraphicsDeviceManager(this);
            // The prototype currently renders at 640x360; 320x180 internal scaling is a separate task.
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
                _lightingRenderer = new LightingRenderer(
                    GraphicsDevice,
                    GraphicsDevice.PresentationParameters.BackBufferWidth,
                    GraphicsDevice.PresentationParameters.BackBufferHeight);

                _textureAtlas.LoadFromFile("TestAtlas");
                rooms[0] = new Room(Content);
                rooms[1] = new Room(Content);

                if (File.Exists("TestAtlas"))
                    rooms[currentRoom].AddHitbox(_textureAtlas.CreateAnimatedSprite("radioAnimation"), 1);
                else
                {
                    using (File.Create("TestAtlas")) { }
                    rooms[currentRoom].AddHitbox(_textureAtlas.CreateAnimatedSprite("radioAnimation"), 1);
                }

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

        protected override void Update(GameTime gameTime)
        {
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed ||
                Keyboard.GetState().IsKeyDown(Keys.Escape))
                Exit();

            rooms[currentRoom].GetHitbox(0).Update(gameTime);
            _player.Update(gameTime, Keyboard.GetState());
            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            try
            {
                Vector2 lightPosition = _player.Position;
                _lightingRenderer.Render(
                    _spriteBatch,
                    batch =>
                    {
                        rooms[currentRoom].Draw(batch);
                        _player.Draw(batch);
                    },
                    new System.Numerics.Vector2(lightPosition.X, lightPosition.Y),
                    lightRadius: 190f,
                    blockers: rooms[currentRoom].GetLightBlockers());

                // Draw future UI in a separate SpriteBatch pass after lighting composition.
                base.Draw(gameTime);
            }
            catch (Exception e)
            {
                _log.Debug(e.Message + "\n");
                throw;
            }
        }

        protected override void UnloadContent()
        {
            _lightingRenderer?.Dispose();
            _spriteBatch?.Dispose();
            base.UnloadContent();
        }
    }
}