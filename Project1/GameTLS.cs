using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;
using TLS.GameObjects;
using TLS.GameData;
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
        private GameHud _hud = default!;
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
            Window.AllowUserResizing = false;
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
            _hud = new GameHud(_pixel, _hudFont);
            _player = Player.CreatePlayer(Content.Load<Texture2D>("Textures/PlayerAtlas"));
            _theme = Content.Load<Song>("Songs/Alone");
            _radioAudio = new RadioAudioSystem();

            _rooms = RoomDataLoader.LoadRooms(
                Path.Combine(AppContext.BaseDirectory, "GameData", "Rooms"),
                _pixel,
                message => Serilog.Log.Warning(message)).ToArray();

            if (_rooms.Length == 0)
                throw new InvalidOperationException("No valid rooms were loaded from GameData/Rooms.");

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

            if (_messageTime > 0)
                _messageTime = Math.Max(0f, _messageTime - (float)gameTime.ElapsedGameTime.TotalSeconds);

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
                    if (Pressed(keyboard, Keys.Left) || Pressed(keyboard, Keys.A))
                    {
                        if (_radio.TryTune(-1))
                        {
                            _radioAudio?.Select(_radio.CurrentBroadcast, _radio.CurrentFrequencyTenths);
                            _radioAudio?.PlayTuneStep();
                        }
                        else
                            SetMessage("The tuning dial has reached 80.0 MHz.", 1.2f);
                    }

                    if (Pressed(keyboard, Keys.Right) || Pressed(keyboard, Keys.D))
                    {
                        if (_radio.TryTune(1))
                        {
                            _radioAudio?.Select(_radio.CurrentBroadcast, _radio.CurrentFrequencyTenths);
                            _radioAudio?.PlayTuneStep();
                        }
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
                            _radioAudio?.PlaySignalLock();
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
                        _radioAudio?.PlayPowerRestored();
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
                        _radioAudio?.Select(_radio.CurrentBroadcast, _radio.CurrentFrequencyTenths);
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

                    _radioAudio?.PlayDoorTransition();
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
            Rectangle gameViewport = GetGameViewport();
            float worldScale = gameViewport.Width / (float)StationRoom.RoomWidth;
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
                worldScale: worldScale,
                coneDirectionRadians: MathF.Atan2(_player.FacingDirection.Y, _player.FacingDirection.X),
                coneHalfAngleRadians: MathF.PI / 3f,
                worldOffset: new Vector2(gameViewport.X, gameViewport.Y));

            _hud.Draw(
                _spriteBatch,
                GraphicsDevice.Viewport.Width,
                GraphicsDevice.Viewport.Height,
                new GameHudState(
                    room,
                    _player,
                    _radio,
                    gameViewport,
                    _isRadioTuning,
                    _powerRestored,
                    _terminalRead,
                    _signalHeard,
                    _gameCompleted,
                    _message,
                    _messageTime,
                    _visualTime));

            if (_menuOpen)
            {
                _spriteBatch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend);
                _pauseMenu.Draw(
                    _spriteBatch,
                    GraphicsDevice.Viewport.Width,
                    GraphicsDevice.Viewport.Height,
                    room.Name,
                    _hud.GetObjectiveText(_powerRestored, _terminalRead, _signalHeard, _gameCompleted),
                    _powerRestored,
                    _terminalRead,
                    _signalHeard);
                _spriteBatch.End();
            }

            base.Draw(gameTime);
        }

        private Rectangle GetGameViewport()
        {
            int width = GraphicsDevice.Viewport.Width;
            int height = GraphicsDevice.Viewport.Height;
            const int horizontalPadding = 32;
            const int interfaceBandHeight = 48;
            float scale = Math.Min(
                (width - horizontalPadding) / (float)StationRoom.RoomWidth,
                (height - interfaceBandHeight * 2) / (float)StationRoom.RoomHeight);
            scale = Math.Max(0.1f, scale);

            int worldWidth = (int)MathF.Round(StationRoom.RoomWidth * scale);
            int worldHeight = (int)MathF.Round(StationRoom.RoomHeight * scale);
            return new Rectangle(
                (width - worldWidth) / 2,
                (height - worldHeight) / 2,
                worldWidth,
                worldHeight);
        }

        private void RefreshRadioState()
        {
            _isRadioTuning = false;
            _radioAudio?.Stop();
            _radio.SetProgression(_powerRestored, _terminalRead);
            if (_terminalRead)
                _radio.TrySetTargetFromClue(TerminalClue);
        }

        private string[] WrapText(string text, float maxWidth)
        {
            var lines = new System.Collections.Generic.List<string>();
            string current = string.Empty;
            foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string candidate = current.Length == 0 ? word : current + " " + word;
                if (current.Length > 0 && _hudFont.MeasureString(candidate).X > maxWidth)
                {
                    lines.Add(current);
                    current = word;
                }
                else current = candidate;
            }
            if (current.Length > 0) lines.Add(current);
            if (lines.Count <= 2) return lines.ToArray();
            lines[1] = lines[1].TrimEnd('.', ' ') + "...";
            return lines.GetRange(0, 2).ToArray();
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
