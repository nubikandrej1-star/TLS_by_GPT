using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;
using TLS.GameObjects;
using TLS.Systems;
using TLS.Graphics;
using TLS.Graphics.Lighting;
using TLS.UI;
using NumericsVector2 = System.Numerics.Vector2;

namespace The_Last_Signal
{
    public class GameTLS : Game
    {
        private const string TerminalClue =
            "LOG 04: Evacuation cancelled. Emergency beacon carrier: 97.3 MHz. The radio room received a signal AFTER the last broadcast ended.";

        private readonly GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch = default!;
        private LightingRenderer _lightingRenderer = default!;
        private Texture2D _pixel = default!;
        private SpriteFont _hudFont = default!;
        private Song _theme = default!;
        private Player _player = default!;
        private StationRoom[] _rooms = Array.Empty<StationRoom>();
        private readonly RadioSystem _radio = new RadioSystem();
        private RadioAudioSystem? _radioAudio;
        private int _currentRoom;
        private bool _isRadioTuning;
        private KeyboardState _previousKeyboard;
        private bool _powerRestored;
        private bool _terminalRead;
        private bool _signalHeard;
        private bool _gameCompleted;
        private string _message = "You are alone. Find out why the station went silent.";
        private float _messageTime = 8f;
        private string _savePath = string.Empty;
        private PauseMenu _pauseMenu = default!;
        private bool _menuOpen;
        private MouseState _previousMouse;
        private float _visualTime;

        public GameTLS()
        {
            _graphics = new GraphicsDeviceManager(this)
            {
                PreferredBackBufferWidth = 960,
                PreferredBackBufferHeight = 540,
                IsFullScreen = false,
                SynchronizeWithVerticalRetrace = true
            };
            Window.Title = "The Last Signal";
            Content.RootDirectory = "Content";
            IsMouseVisible = false;
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            _lightingRenderer = new LightingRenderer(
                GraphicsDevice,
                GraphicsDevice.PresentationParameters.BackBufferWidth,
                GraphicsDevice.PresentationParameters.BackBufferHeight);
            _pixel = new Texture2D(GraphicsDevice, 1, 1);
            _pixel.SetData(new[] { Color.White });
            _hudFont = Content.Load<SpriteFont>("Fonts/Hud");
            _pauseMenu = new PauseMenu(_pixel, _hudFont);
            _player = Player.CreatePlayer(Content.Load<Texture2D>("Textures/PlayerAtlas"));
            _theme = Content.Load<Song>("Songs/Alone");
            _radioAudio = new RadioAudioSystem();

            _rooms = new[]
            {
                new StationRoom("Station Entrance", _pixel),
                new StationRoom("Main Corridor", _pixel),
                new StationRoom("Generator Room", _pixel),
                new StationRoom("Control Room", _pixel),
                new StationRoom("Radio Room", _pixel)
            };

            string saveDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TheLastSignal");
            Directory.CreateDirectory(saveDirectory);
            _savePath = Path.Combine(saveDirectory, "save.dat");

            MediaPlayer.IsRepeating = true;
            MediaPlayer.Volume = 0.25f;
            MediaPlayer.Play(_theme);

            _currentRoom = 0;
            _player.TeleportTo(new Vector2(520, 180));
        }

        protected override void Update(GameTime gameTime)
        {
            KeyboardState keyboard = Keyboard.GetState();
            MouseState mouse = Mouse.GetState();
            _visualTime += (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (_messageTime > 0)
                _messageTime -= (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (_menuOpen)
            {
                if (Pressed(keyboard, Keys.Escape) || Pressed(keyboard, Keys.H))
                {
                    _menuOpen = false;
                    IsMouseVisible = false;
                    _radioAudio?.Resume();
                    MediaPlayer.Resume();
                }
                else
                {
                    _pauseMenu.Update(
                        keyboard,
                        _previousKeyboard,
                        mouse,
                        _previousMouse,
                        GraphicsDevice.Viewport.Width,
                        GraphicsDevice.Viewport.Height);
                }

                _previousKeyboard = keyboard;
                _previousMouse = mouse;
                base.Update(gameTime);
                return;
            }

            if (Pressed(keyboard, Keys.H))
            {
                _menuOpen = true;
                IsMouseVisible = true;
                _radioAudio?.Pause();
                MediaPlayer.Pause();
                _pauseMenu.Update(
                    keyboard,
                    _previousKeyboard,
                    mouse,
                    _previousMouse,
                    GraphicsDevice.Viewport.Width,
                    GraphicsDevice.Viewport.Height);
                _previousKeyboard = keyboard;
                _previousMouse = mouse;
                base.Update(gameTime);
                return;
            }

            if (_isRadioTuning)
            {
                if (Pressed(keyboard, Keys.Escape))
                {
                    _isRadioTuning = false;
                    _radioAudio?.Stop();
                    SetMessage("You lower the receiver.");
                }
                else
                {
                    if (Pressed(keyboard, Keys.Left))
                    {
                        if (_radio.TryTune(-1))
                            _radioAudio?.Select(_radio.CurrentBroadcast);
                        else
                            SetMessage("The tuning dial has reached 80.0 MHz.", 1.2f);
                    }

                    if (Pressed(keyboard, Keys.Right))
                    {
                        if (_radio.TryTune(1))
                            _radioAudio?.Select(_radio.CurrentBroadcast);
                        else
                            SetMessage("The tuning dial has reached 100.0 MHz.", 1.2f);
                    }

                    if (Pressed(keyboard, Keys.Enter))
                    {
                        if (_radio.TryConfirmSignal())
                        {
                            _isRadioTuning = false;
                            _radioAudio?.Stop();
                            _signalHeard = true;
                            SetMessage("SIGNAL FOUND: \"...if anyone can hear this, do not come outside...\"", 9f);
                            MediaPlayer.Volume = 0.5f;
                        }
                        else
                        {
                            SetMessage(
                                "No lock. Signal strength: " + _radio.SignalStrengthPercent + "%.",
                                2f);
                        }
                    }
                }

                _previousKeyboard = keyboard;
                _previousMouse = mouse;
                base.Update(gameTime);
                return;
            }

            if (Pressed(keyboard, Keys.Escape))
                Exit();

            if (Pressed(keyboard, Keys.F5)) SaveGame();
            if (Pressed(keyboard, Keys.F9)) LoadGame();

            StationRoom room = _rooms[_currentRoom];
            room.SetPower(_powerRestored);
            _player.Update(gameTime, keyboard, room);

            if (Pressed(keyboard, Keys.E))
                Interact(room);

            _previousKeyboard = keyboard;
            _previousMouse = mouse;
            base.Update(gameTime);
        }

        private bool Pressed(KeyboardState state, Keys key) =>
            state.IsKeyDown(key) && !_previousKeyboard.IsKeyDown(key);

        private void SetMessage(string message, float seconds = 5f)
        {
            _message = message;
            _messageTime = seconds;
        }

        private void Interact(StationRoom room)
        {
            RoomObject? target = room.GetInteractable(_player.Bounds);
            if (target == null)
            {
                SetMessage("Nothing within reach.");
                return;
            }

            switch (target.Type)
            {
                case RoomObjectType.Generator:
                    if (!_powerRestored)
                    {
                        _powerRestored = true;
                        foreach (StationRoom stationRoom in _rooms)
                            stationRoom.SetPower(true);
                        SetMessage("The generator coughs back to life. Somewhere, a relay clicks.");
                        MediaPlayer.Volume = 0.38f;
                    }
                    break;

                case RoomObjectType.Terminal:
                    if (!_powerRestored)
                    {
                        SetMessage("The terminal has no power.");
                        break;
                    }

                    if (!_terminalRead)
                    {
                        _terminalRead = true;
                        _radio.SetProgression(_powerRestored, _terminalRead);

                        if (!_radio.TrySetTargetFromClue(TerminalClue))
                        {
                            _terminalRead = false;
                            _radio.SetProgression(_powerRestored, _terminalRead);
                            SetMessage("The terminal log is damaged. Its receiver frequency cannot be recovered.", 8f);
                            break;
                        }

                        SetMessage(TerminalClue, 8f);
                    }
                    else
                    {
                        SetMessage("LOG 04 remains on screen. No personnel records follow it.");
                    }
                    break;

                case RoomObjectType.Radio:
                    if (!_powerRestored)
                    {
                        SetMessage("The radio is dead. Restore power first.");
                        break;
                    }
                    if (!_terminalRead)
                    {
                        SetMessage("The receiver is locked to a channel marked in the control-room log. Check the terminal.");
                        break;
                    }
                    if (!_signalHeard)
                    {
                        if (!_radio.CanTune)
                        {
                            SetMessage("The receiver cannot decode the terminal frequency.");
                            break;
                        }

                        _isRadioTuning = true;
                        _radioAudio?.Select(_radio.CurrentBroadcast);
                        SetMessage("The receiver wakes. Find the beacon frequency and press ENTER to lock it.", 4f);
                    }
                    else if (!_gameCompleted)
                    {
                        _gameCompleted = true;
                        SetMessage("END OF CHAPTER ONE. The signal repeats your own voice, recorded tomorrow.", 10f);
                    }
                    else
                    {
                        SetMessage("The signal keeps repeating. It never answers questions.");
                    }
                    break;

                case RoomObjectType.Door:
                    if (target.RequiresPower && !_powerRestored)
                    {
                        SetMessage("The magnetic lock has no power.");
                        break;
                    }

                    _currentRoom = target.TargetRoom;
                    _player.TeleportTo(target.TargetPosition);
                    SetMessage(_rooms[_currentRoom].Name, 2.5f);
                    break;
            }
        }

        private void SaveGame()
        {
            SaveData data = new SaveData(
                _currentRoom,
                _player.Position,
                _powerRestored,
                _terminalRead,
                _signalHeard,
                _gameCompleted);

            if (SaveManager.TrySave(
                _savePath,
                data,
                _rooms.Length,
                _player.Bounds.Width,
                _player.Bounds.Height,
                out _))
            {
                SetMessage("Game saved. F9 loads this checkpoint.");
            }
            else
            {
                SetMessage("Could not save the game. The previous checkpoint was preserved.");
            }
        }

        private void LoadGame()
        {
            if (!SaveManager.TryLoad(
                _savePath,
                _rooms.Length,
                _player.Bounds.Width,
                _player.Bounds.Height,
                out SaveData? data,
                out string errorMessage))
            {
                SetMessage(errorMessage);
                return;
            }

            // Apply the snapshot only after every field and coordinate has been validated.
            _currentRoom = data!.RoomIndex;
            _player.TeleportTo(data.PlayerPosition);
            _powerRestored = data.PowerRestored;
            _terminalRead = data.TerminalRead;
            _signalHeard = data.SignalHeard;
            _gameCompleted = data.GameCompleted;
            RefreshRadioState();

            foreach (StationRoom stationRoom in _rooms)
                stationRoom.SetPower(_powerRestored);

            MediaPlayer.Volume = _signalHeard ? 0.5f : _powerRestored ? 0.38f : 0.25f;
            SetMessage("Checkpoint loaded.");
        }

        protected override void Draw(GameTime gameTime)
        {
            StationRoom room = _rooms[_currentRoom];
            Vector2 playerCenter = _player.Position +
                new Vector2(_player.Bounds.Width, _player.Bounds.Height) * 0.5f;

            _lightingRenderer.Render(
                _spriteBatch,
                batch =>
                {
                    room.Draw(batch);
                    _player.Draw(batch);
                },
                new NumericsVector2(playerCenter.X, playerCenter.Y),
                lightRadius: 190f,
                blockers: room.GetLightBlockers(),
                worldScale: 1.5f,
                coneDirectionRadians: MathF.Atan2(_player.FacingDirection.Y, _player.FacingDirection.X),
                coneHalfAngleRadians: MathF.PI / 3f);

            // Atmospheric treatment is intentionally between world lighting and HUD.
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend);
            DrawAtmosphere();
            _spriteBatch.End();

            // HUD remains a separate pass after lighting and atmosphere.
            _spriteBatch.Begin(
                samplerState: SamplerState.PointClamp,
                transformMatrix: Matrix.CreateScale(1.5f));

            DrawPanel(new Rectangle(0, 0, 640, 48), new Color(7, 10, 15, 235));
            _spriteBatch.DrawString(_hudFont, "THE LAST SIGNAL", new Vector2(12, 5), new Color(180, 205, 213));
            _spriteBatch.DrawString(_hudFont, room.Name, new Vector2(12, 25), Color.White);

            string objective = GetObjectiveText();
            _spriteBatch.DrawString(_hudFont, objective, new Vector2(255, 7), new Color(190, 202, 190));

            string status = "POWER " + (_powerRestored ? "ONLINE" : "OFFLINE")
                + "   LOG " + (_terminalRead ? "READ" : "UNREAD")
                + "   SIGNAL " + (_signalHeard ? "FOUND" : "UNKNOWN");
            _spriteBatch.DrawString(_hudFont, status, new Vector2(255, 27), new Color(135, 151, 161));

            if (_isRadioTuning)
                DrawRadioOverlay();

            if (_messageTime > 0)
            {
                DrawPanel(new Rectangle(16, 278, 608, 54), new Color(7, 10, 15, 235));
                _spriteBatch.DrawString(_hudFont, _message, new Vector2(26, 289), Color.White);
            }

            DrawPanel(new Rectangle(0, 338, 640, 22), new Color(7, 10, 15, 230));
            string controls = _isRadioTuning
                ? "LEFT/RIGHT Tune   ENTER Lock   ESC Close"
                : "WASD Move   SHIFT Run   E Interact   F5 Save   F9 Load   H Menu   ESC Quit";
            _spriteBatch.DrawString(_hudFont, controls,
                new Vector2(12, 341), new Color(145, 155, 165));
            DrawMenuShortcut();

            _spriteBatch.End();

            if (_menuOpen)
            {
                _spriteBatch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend);
                _pauseMenu.Draw(
                    _spriteBatch,
                    GraphicsDevice.Viewport.Width,
                    GraphicsDevice.Viewport.Height,
                    room.Name,
                    objective,
                    _powerRestored,
                    _terminalRead,
                    _signalHeard);
                _spriteBatch.End();
            }

            base.Draw(gameTime);
        }

        private string GetObjectiveText() =>
            _gameCompleted
                ? "Objective: Chapter complete"
                : !_powerRestored
                    ? "Objective: Restore power in Generator Room"
                    : !_terminalRead
                        ? "Objective: Read the terminal in Control Room"
                        : !_signalHeard
                            ? "Objective: Tune the radio in Radio Room"
                            : "Objective: Listen to the signal again";

        private void DrawAtmosphere()
        {
            int width = GraphicsDevice.Viewport.Width;
            int height = GraphicsDevice.Viewport.Height;

            _spriteBatch.Draw(_pixel, new Rectangle(0, 0, width, height),
                new Color(8, 15, 25, 26));

            byte pulse = (byte)(4 + 3 * (0.5f + 0.5f * (float)Math.Sin(_visualTime * 1.7f)));
            _spriteBatch.Draw(_pixel, new Rectangle(0, 0, width, 3),
                new Color(100, 145, 160, (int)pulse));

            for (int y = 3; y < height; y += 4)
                _spriteBatch.Draw(_pixel, new Rectangle(0, y, width, 1),
                    new Color(2, 7, 12, 18));

            int edge = Math.Max(18, width / 16);
            for (int i = 0; i < 5; i++)
            {
                byte alpha = (byte)(10 + i * 4);
                int inset = i * edge / 5;
                int band = Math.Max(1, edge / 5);
                Color shade = new Color(1, 4, 9, (int)alpha);
                _spriteBatch.Draw(_pixel, new Rectangle(inset, 0, band, height), shade);
                _spriteBatch.Draw(_pixel, new Rectangle(width - inset - band, 0, band, height), shade);
                _spriteBatch.Draw(_pixel, new Rectangle(0, inset, width, band), shade);
                _spriteBatch.Draw(_pixel, new Rectangle(0, height - inset - band, width, band), shade);
            }

            for (int i = 0; i < 18; i++)
            {
                float seed = i * 37.17f;
                float x = (float)(((seed * 19.0f + Math.Sin(_visualTime * 0.18f + seed) * 13.0f) % width + width) % width);
                float y = (float)(((seed * 11.0f - _visualTime * (5.0f + i % 4)) % height + height) % height);
                _spriteBatch.Draw(_pixel, new Rectangle((int)x, (int)y, 1, 1),
                    new Color(145, 170, 177, 48));
            }
        }

        private void DrawMenuShortcut()
        {
            DrawPanel(new Rectangle(602, 7, 24, 22), new Color(7, 13, 19, 190));
            DrawPanel(new Rectangle(602, 7, 24, 1), new Color(90, 133, 143, 180));
            _spriteBatch.DrawString(_hudFont, "H", new Vector2(610, 10),
                new Color(170, 190, 187, 220));
        }

        private void RefreshRadioState()
        {
            _isRadioTuning = false;
            _radioAudio?.Stop();
            _radio.SetProgression(_powerRestored, _terminalRead);

            if (_terminalRead)
                _radio.TrySetTargetFromClue(TerminalClue);
        }

        private void DrawRadioOverlay()
        {
            DrawPanel(new Rectangle(104, 92, 432, 160), new Color(3, 7, 12, 245));
            _spriteBatch.DrawString(_hudFont, "SHORTWAVE RECEIVER",
                new Vector2(124, 106), new Color(180, 205, 213));
            _spriteBatch.DrawString(_hudFont,
                "FREQUENCY  " + _radio.CurrentFrequencyText + " MHz",
                new Vector2(124, 132), Color.White);
            _spriteBatch.DrawString(_hudFont,
                "SIGNAL  " + _radio.SignalStrengthPercent + "%",
                new Vector2(124, 158), new Color(190, 202, 190));

            DrawPanel(new Rectangle(124, 184, 392, 10), new Color(35, 42, 48));
            int signalWidth = 392 * _radio.SignalStrengthPercent / 100;
            if (signalWidth > 0)
                DrawPanel(new Rectangle(124, 184, signalWidth, 10), new Color(105, 170, 150));

            _spriteBatch.DrawString(_hudFont, _radio.CurrentBroadcastName,
                new Vector2(124, 204), new Color(180, 205, 213));
            _spriteBatch.DrawString(_hudFont, _radio.CurrentBroadcastMessage,
                new Vector2(124, 224), Color.White);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _radioAudio?.Dispose();
                _lightingRenderer?.Dispose();
                _spriteBatch?.Dispose();
                _pixel?.Dispose();
            }

            base.Dispose(disposing);
        }

        private void DrawPanel(Rectangle bounds, Color color) =>
            _spriteBatch.Draw(_pixel, bounds, color);
    }
}
