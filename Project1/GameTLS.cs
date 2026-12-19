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

            // Atmosphere is clipped conceptually to the world frame. All interface
            // elements live in dedicated top/bottom bands outside that frame.
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend);
            DrawAtmosphere(gameViewport);
            DrawTopHud(room);
            if (_isRadioTuning)
                DrawRadioOverlay();
            else
                DrawBottomHud(room);
            _spriteBatch.End();

            if (_menuOpen)
            {
                _spriteBatch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend);
                _pauseMenu.Draw(
                    _spriteBatch,
                    GraphicsDevice.Viewport.Width,
                    GraphicsDevice.Viewport.Height,
                    room.Name,
                    GetObjectiveText(),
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

        private string GetObjectiveText() =>
            _gameCompleted
                ? "CHAPTER COMPLETE"
                : !_powerRestored
                    ? "RESTORE POWER IN GENERATOR ROOM"
                    : !_terminalRead
                        ? "READ THE TERMINAL IN CONTROL ROOM"
                        : !_signalHeard
                            ? "TUNE THE RADIO IN RADIO ROOM"
                            : "LISTEN TO THE SIGNAL AGAIN";

        private void DrawTopHud(StationRoom room)
        {
            int width = GraphicsDevice.Viewport.Width;
            DrawPanel(new Rectangle(0, 0, width, 44), new Color(5, 10, 15, 245));
            DrawPanel(new Rectangle(0, 43, width, 1), new Color(74, 112, 115, 210));
            DrawPanel(new Rectangle(12, 7, 2, 29), new Color(112, 173, 151));

            _spriteBatch.DrawString(_hudFont, "OBJECTIVE",
                new Vector2(22, 5), new Color(112, 158, 145));
            _spriteBatch.DrawString(_hudFont, GetObjectiveText(),
                new Vector2(22, 21), new Color(220, 226, 214));
            _spriteBatch.DrawString(_hudFont, room.Name.ToUpperInvariant(),
                new Vector2(width - 380, 15), new Color(150, 174, 169));
            _spriteBatch.DrawString(_hudFont, _powerRestored ? "POWER  ONLINE" : "POWER  OFFLINE",
                new Vector2(width - 235, 15),
                _powerRestored ? new Color(126, 194, 145) : new Color(190, 126, 105));
            DrawMenuShortcut();
        }

        private void DrawBottomHud(StationRoom room)
        {
            int width = GraphicsDevice.Viewport.Width;
            int height = GraphicsDevice.Viewport.Height;
            int top = height - 48;
            DrawPanel(new Rectangle(0, top, width, 48), new Color(5, 10, 15, 245));
            DrawPanel(new Rectangle(0, top, width, 1), new Color(74, 112, 115, 210));
            DrawPanel(new Rectangle(width / 2 - 1, top + 9, 1, 30), new Color(54, 76, 79));

            if (_messageTime > 0f && !string.IsNullOrWhiteSpace(_message))
            {
                string[] lines = WrapText(_message, width * 0.47f);
                int lineCount = Math.Min(lines.Length, 2);
                for (int i = 0; i < lineCount; i++)
                    _spriteBatch.DrawString(_hudFont, lines[i],
                        new Vector2(16, top + 7 + i * _hudFont.LineSpacing),
                        new Color(207, 218, 211));
            }
            else
            {
                _spriteBatch.DrawString(_hudFont, "WASD  MOVE     SHIFT  RUN",
                    new Vector2(16, top + 17), new Color(122, 145, 143));
            }

            RoomObject? target = room.GetInteractable(_player.Bounds);
            string prompt = target == null
                ? "H  OPTIONS"
                : target.Type switch
                {
                    RoomObjectType.Generator => "E  RESTART GENERATOR",
                    RoomObjectType.Terminal => "E  READ TERMINAL",
                    RoomObjectType.Radio when !_powerRestored => "RESTORE POWER FIRST",
                    RoomObjectType.Radio when !_terminalRead => "READ CONTROL-ROOM LOG FIRST",
                    RoomObjectType.Radio => "E  TUNE RECEIVER",
                    RoomObjectType.Door when target.RequiresPower && !_powerRestored => "DOOR LOCKED  ·  NO POWER",
                    RoomObjectType.Door => "E  OPEN DOOR",
                    _ => target.InteractionText
                };
            _spriteBatch.DrawString(_hudFont, "NEARBY",
                new Vector2(width / 2 + 18, top + 7), new Color(112, 158, 145));
            _spriteBatch.DrawString(_hudFont, prompt,
                new Vector2(width / 2 + 18, top + 23), new Color(222, 218, 197));
        }

        private void DrawAtmosphere(Rectangle area)
        {
            _spriteBatch.Draw(_pixel, area, new Color(8, 15, 25, 26));

            byte pulse = (byte)(4 + 3 * (0.5f + 0.5f * (float)Math.Sin(_visualTime * 1.7f)));
            _spriteBatch.Draw(_pixel, new Rectangle(area.X, area.Y, area.Width, 2),
                new Color(100, 145, 160, (int)pulse));

            for (int y = area.Y + 3; y < area.Bottom; y += 4)
                _spriteBatch.Draw(_pixel, new Rectangle(area.X, y, area.Width, 1),
                    new Color(2, 7, 12, 18));

            int edge = Math.Max(12, area.Width / 18);
            for (int i = 0; i < 5; i++)
            {
                byte alpha = (byte)(10 + i * 4);
                int inset = i * edge / 5;
                int band = Math.Max(1, edge / 5);
                Color shade = new Color(1, 4, 9, (int)alpha);
                _spriteBatch.Draw(_pixel, new Rectangle(area.X + inset, area.Y, band, area.Height), shade);
                _spriteBatch.Draw(_pixel, new Rectangle(area.Right - inset - band, area.Y, band, area.Height), shade);
            }

            for (int i = 0; i < 18; i++)
            {
                float seed = i * 37.17f;
                float x = area.X + (float)(((seed * 19.0f + Math.Sin(_visualTime * 0.18f + seed) * 13.0f) % area.Width + area.Width) % area.Width);
                float y = area.Y + (float)(((seed * 11.0f - _visualTime * (5.0f + i % 4)) % area.Height + area.Height) % area.Height);
                _spriteBatch.Draw(_pixel, new Rectangle((int)x, (int)y, 1, 1),
                    new Color(145, 170, 177, 48));
            }
        }

        private void DrawMenuShortcut()
        {
            int width = GraphicsDevice.Viewport.Width;
            DrawPanel(new Rectangle(width - 78, 5, 68, 32), new Color(8, 16, 22, 210));
            DrawPanel(new Rectangle(width - 78, 5, 2, 32), new Color(90, 133, 143, 180));
            _spriteBatch.DrawString(_hudFont, "H",
                new Vector2(width - 68, 8), new Color(190, 211, 202, 230));
            _spriteBatch.DrawString(_hudFont, "MENU",
                new Vector2(width - 68, 23), new Color(135, 158, 157, 220));
        }

        private void DrawRadioOverlay()
        {
            int width = GraphicsDevice.Viewport.Width;
            int top = GraphicsDevice.Viewport.Height - 48;
            DrawPanel(new Rectangle(0, top, width, 48), new Color(3, 8, 13, 250));
            DrawPanel(new Rectangle(0, top, width, 1), new Color(94, 145, 151));
            int? target = _radio.TargetFrequencyTenths;
            string targetText = target.HasValue
                ? (target.Value / 10).ToString() + "." + (target.Value % 10).ToString() + " MHz"
                : "UNKNOWN";

            _spriteBatch.DrawString(_hudFont, "SHORTWAVE RECEIVER  /  TARGET " + targetText,
                new Vector2(14, top + 5), new Color(151, 190, 177));
            _spriteBatch.DrawString(_hudFont,
                "DIAL  " + _radio.CurrentFrequencyText + " MHz",
                new Vector2(14, top + 23), new Color(226, 232, 220));
            _spriteBatch.DrawString(_hudFont,
                "ACCURACY " + _radio.TargetAccuracyPercent + "%",
                new Vector2(190, top + 23), new Color(177, 199, 185));

            DrawPanel(new Rectangle(320, top + 27, 132, 8), new Color(34, 44, 48));
            int accuracyWidth = 132 * _radio.TargetAccuracyPercent / 100;
            if (accuracyWidth > 0)
                DrawPanel(new Rectangle(320, top + 27, accuracyWidth, 8),
                    new Color(105, 183, 145));

            string lockHint = _radio.TargetAccuracyPercent >= 99
                ? "SIGNAL ALIGNED  ·  PRESS ENTER"
                : "A / D OR ARROWS  TUNE";
            _spriteBatch.DrawString(_hudFont, lockHint,
                new Vector2(470, top + 7), new Color(210, 213, 190));
            _spriteBatch.DrawString(_hudFont, "ENTER  LOCK     ESC  EXIT",
                new Vector2(470, top + 25), new Color(133, 158, 157));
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
