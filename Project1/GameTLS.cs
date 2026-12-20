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
        private readonly GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch = default!;
        private LightingRenderer _lightingRenderer = default!;
        private Texture2D _pixel = default!;
        private SpriteFont _hudFont = default!;
        private Song _theme = default!;
        private Player _player = default!;
        private StationRoom[] _rooms = Array.Empty<StationRoom>();
        private readonly StationProgressionState _progression = new();
        private StationInteractionSystem _interactionSystem = default!;
        private readonly RadioSystem _radio = new RadioSystem();
        private readonly InventoryComponent _inventory = new();
        private readonly WorldPickupState _worldPickups = new();
        private bool _inventoryOpen;
        private int _selectedInventorySlot;
        private RadioAudioSystem? _radioAudio;
        private KeyboardState _previousKeyboard;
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
            _inventory.TryAdd("flashlight");
            _inventory.TryEquip(0, EquipmentSlot.Flashlight);
            _inventory.TryAdd("radio");
            _inventory.TryEquip(0, EquipmentSlot.Radio);
            string gameDataDirectory = Path.Combine(AppContext.BaseDirectory, "GameData");
            _rooms = RoomDataLoader.LoadMap(
                Path.Combine(gameDataDirectory, "Maps", "Station.json"),
                Path.Combine(gameDataDirectory, "Rooms"),
                Path.Combine(gameDataDirectory, "Objects"),
                _pixel,
                message => Serilog.Log.Warning(message)).ToArray();

            if (_rooms.Length == 0)
                throw new InvalidOperationException("No valid rooms were loaded from GameData/Maps/Station.json.");

            _interactionSystem = new StationInteractionSystem(
                _rooms, _radio, _radioAudio, _progression, SetMessage,
                volume => MediaPlayer.Volume = volume, _inventory, _worldPickups);

            string saveDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TheLastSignal");
            Directory.CreateDirectory(saveDirectory);
            _savePath = Path.Combine(saveDirectory, "save.dat");

            MediaPlayer.IsRepeating = true;
            MediaPlayer.Volume = 0.25f;
            MediaPlayer.Play(_theme);

            _progression.CurrentRoomIndex = 0;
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

            if (_inventoryOpen)
            {
                if (Pressed(keyboard, Keys.I) || Pressed(keyboard, Keys.Escape))
                    _inventoryOpen = false;
                else
                {
                    for (int i = 0; i < InventoryComponent.Capacity; i++)
                        if (Pressed(keyboard, (Keys)((int)Keys.D1 + i))) _selectedInventorySlot = i;
                    if (Pressed(keyboard, Keys.F))
                    {
                        if (_inventory.GetItem(_selectedInventorySlot) != null)
                        {
                            SetMessage(_inventory.TryEquip(_selectedInventorySlot, EquipmentSlot.Flashlight)
                                ? "Flashlight equipped."
                                : "Selected item is not compatible with the flashlight slot.");
                        }
                        else
                        {
                            SetMessage(_inventory.TryUnequip(EquipmentSlot.Flashlight)
                                ? "Flashlight moved to inventory."
                                : "Flashlight slot is empty or inventory is full.");
                        }
                    }
                    if (Pressed(keyboard, Keys.R))
                    {
                        if (_inventory.GetItem(_selectedInventorySlot) != null)
                        {
                            SetMessage(_inventory.TryEquip(_selectedInventorySlot, EquipmentSlot.Radio)
                                ? "Radio equipped."
                                : "Selected item is not compatible with the radio slot.");
                        }
                        else
                        {
                            SetMessage(_inventory.TryUnequip(EquipmentSlot.Radio)
                                ? "Radio moved to inventory."
                                : "Radio slot is empty or inventory is full.");
                        }
                    }
                }
                _previousKeyboard = keyboard;
                _previousMouse = mouse;
                base.Update(gameTime);
                return;
            }

            if (Pressed(keyboard, Keys.I))
            {
                _inventoryOpen = true;
                _previousKeyboard = keyboard;
                _previousMouse = mouse;
                base.Update(gameTime);
                return;
            }

            if (_progression.IsRadioTuning)
            {
                if (Pressed(keyboard, Keys.Escape))
                {
                    _progression.IsRadioTuning = false;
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
                            _progression.IsRadioTuning = false;
                            _radioAudio?.Stop();
                            _progression.SignalHeard = true;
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

            StationRoom room = _rooms[_progression.CurrentRoomIndex];
            room.SetPower(_progression.PowerRestored);
            _player.Update(gameTime, keyboard, room);

            if (Pressed(keyboard, Keys.E))
                _interactionSystem.Interact(_player.Bounds, _player.TeleportTo);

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

        private void SaveGame()
        {
            SaveData data = new SaveData(
                _progression.CurrentRoomIndex,
                _player.Position,
                _progression.PowerRestored,
                _progression.TerminalRead,
                _progression.SignalHeard,
                _progression.GameCompleted,
                _inventory.Items,
                _inventory.GetEquipped(EquipmentSlot.Flashlight),
                _inventory.GetEquipped(EquipmentSlot.Radio),
                _worldPickups.CollectedIds.ToArray());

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

            var candidateInventory = new InventoryComponent();
            if (!candidateInventory.TryRestoreSnapshot(
                data!.InventoryItems,
                data.EquippedFlashlight,
                data.EquippedRadio))
            {
                SetMessage("Save file contains invalid inventory data.");
                return;
            }

            string[] knownWorldItemIds = _rooms
                .SelectMany(stationRoom => stationRoom.GetWorldItemIds())
                .ToArray();
            if (!_worldPickups.TryRestoreSnapshot(data.CollectedWorldItemIds, knownWorldItemIds))
            {
                SetMessage("Save file contains invalid world pickup data.");
                return;
            }

            // Both snapshots are validated before either live subsystem is changed.
            _inventory.TryRestoreSnapshot(
                data.InventoryItems,
                data.EquippedFlashlight,
                data.EquippedRadio);
            foreach (StationRoom stationRoom in _rooms)
                stationRoom.RemoveCollectedWorldItems(_worldPickups.CollectedIds);

            _progression.CurrentRoomIndex = data.RoomIndex;
            _player.TeleportTo(data.PlayerPosition);
            _progression.PowerRestored = data.PowerRestored;
            _progression.TerminalRead = data.TerminalRead;
            _progression.SignalHeard = data.SignalHeard;
            _progression.GameCompleted = data.GameCompleted;
            _interactionSystem.RefreshRadioState();

            foreach (StationRoom stationRoom in _rooms)
                stationRoom.SetPower(_progression.PowerRestored);

            MediaPlayer.Volume = _progression.SignalHeard ? 0.5f : _progression.PowerRestored ? 0.38f : 0.25f;
            SetMessage("Checkpoint loaded.");
        }

        protected override void Draw(GameTime gameTime)
        {
            StationRoom room = _rooms[_progression.CurrentRoomIndex];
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
                    _progression.IsRadioTuning,
                    _progression.PowerRestored,
                    _progression.TerminalRead,
                    _progression.SignalHeard,
                    _progression.GameCompleted,
                    _message,
                    _messageTime,
                    _visualTime,
                    _inventory,
                    _inventoryOpen,
                    _selectedInventorySlot));

            if (_menuOpen)
            {
                _spriteBatch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend);
                _pauseMenu.Draw(
                    _spriteBatch,
                    GraphicsDevice.Viewport.Width,
                    GraphicsDevice.Viewport.Height,
                    room.Name,
                    _hud.GetObjectiveText(_progression.PowerRestored, _progression.TerminalRead, _progression.SignalHeard, _progression.GameCompleted),
                    _progression.PowerRestored,
                    _progression.TerminalRead,
                    _progression.SignalHeard);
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

    }
}
