using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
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
        private Player _player = default!;
        private Texture2D _playerTexture = default!;
        private StationRoom[] _rooms = Array.Empty<StationRoom>();
        private readonly StationProgressionState _progression = new();
        private StationInteractionSystem _interactionSystem = default!;
        private readonly RadioSystem _radio = new RadioSystem();
        private readonly FlashlightSystem _flashlight = new FlashlightSystem();
        private readonly GeneratorPowerSystem _generator = new GeneratorPowerSystem();
        private PlayerSurvivalState _survival = new PlayerSurvivalState();
        private PlayerInventory _inventory = new PlayerInventory();
        private readonly WorldPickupState _worldPickups = new WorldPickupState();
        private RadioAudioSystem? _radioAudio;
        private KeyboardState _previousKeyboard;
        private string _message = "You are alone. Find out why the station went silent.";
        private float _messageTime = 8f;
        private string _savePath = string.Empty;
        private PauseMenu _pauseMenu = default!;
        private GameHud _hud = default!;
        private bool _menuOpen;
        private bool _equipmentOpen;
        private bool _journalOpen;
        private InvestigationJournal _journal = new();
        private string _journalPath = string.Empty;
        private InGameCalendar _calendar = new();
        private string _calendarPath = string.Empty;
        private bool _gameOver;
        private int _selectedInventorySlot;
        private enum StartupState { Intro, MainMenu, Gameplay }
        private StartupState _startupState = StartupState.Intro;
        private IntroCutscene _intro = default!;
        private MainMenuScreen _mainMenu = default!;
        private MainMenuMusic _menuMusic = default!;
        private GameSettings _settings = default!;
        private string _settingsPath = string.Empty;
        private MouseState _previousMouse;
        private float _visualTime;
        private bool _lightingDebugVisible;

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
            _pixel = new Texture2D(GraphicsDevice, 1, 1);
            _pixel.SetData(new[] { Color.White });
            _hudFont = Content.Load<SpriteFont>("Fonts/Hud");
            _pauseMenu = new PauseMenu(_pixel, _hudFont);
            _intro = new IntroCutscene(_pixel, _hudFont);
            _mainMenu = new MainMenuScreen(_pixel, _hudFont);
            string settingsDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TheLastSignal");
            Directory.CreateDirectory(settingsDirectory);
            _settingsPath = Path.Combine(settingsDirectory, "settings.json");
            _settings = GameSettingsStore.Load(_settingsPath);
            _journalPath = Path.Combine(settingsDirectory, "journal.json");
            _journal = InvestigationJournal.Load(
                _journalPath, warning => Serilog.Log.Warning("{JournalWarning}", warning));
            _calendarPath = Path.Combine(settingsDirectory, "calendar.dat");
            _calendar = InGameCalendar.Load(
                _calendarPath, warning => Serilog.Log.Warning("{CalendarWarning}", warning));
            RecordJournalEntry(
                "opening.station-silent",
                "The station went silent",
                "The communication station is abandoned. I need to find out why its transmissions stopped.",
                "COMMUNICATION STATION");
            _menuMusic = new MainMenuMusic();
            _menuMusic.SetVolume(0.34f * _settings.MasterVolume);
            ApplyDisplaySettings(_settings.Fullscreen);
            _hud = new GameHud(_pixel, _hudFont);
            _playerTexture = PlayerTextureFactory.Create(GraphicsDevice);
            _player = Player.CreatePlayer(_playerTexture);
            _radioAudio = new RadioAudioSystem();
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
                volume => _menuMusic.SetVolume(volume * _settings.MasterVolume),
                _generator,
                RecordRoomObjectDiscovery);

            string saveDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TheLastSignal");
            Directory.CreateDirectory(saveDirectory);
            _savePath = Path.Combine(saveDirectory, "save.dat");


            _progression.CurrentRoomIndex = 0;
            _player.TeleportTo(new Vector2(520, 180));
        }

        protected override void Update(GameTime gameTime)
        {
            KeyboardState keyboard = Keyboard.GetState();
            MouseState mouse = Mouse.GetState();
            _visualTime += (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (_startupState == StartupState.Intro)
            {
                if (Pressed(keyboard, Keys.Enter))
                {
                    _intro.StopAudio();
                    EnterMainMenu();
                }
                else
                {
                    _intro.Update(gameTime);
                    if (_intro.IsComplete)
                        EnterMainMenu();
                }

                _previousKeyboard = keyboard;
                _previousMouse = mouse;
                base.Update(gameTime);
                return;
            }

            if (_startupState == StartupState.MainMenu)
            {
                MainMenuAction menuAction = _mainMenu.Update(gameTime, keyboard, _previousKeyboard, _settings);
                if (menuAction == MainMenuAction.StartGame)
                    StartGameplay();
                else if (menuAction == MainMenuAction.ExitGame)
                    Exit();
                else if (menuAction == MainMenuAction.SettingsChanged)
                {
                    if (!GameSettingsStore.TrySave(_settingsPath, _settings))
                        Serilog.Log.Warning("Could not persist title-screen settings to {SettingsPath}.", _settingsPath);
                    _menuMusic.SetVolume(0.34f * _settings.MasterVolume);
                    if (_graphics.IsFullScreen != _settings.Fullscreen)
                        ApplyDisplaySettings(_settings.Fullscreen);
                }

                _previousKeyboard = keyboard;
                _previousMouse = mouse;
                base.Update(gameTime);
                return;
            }

            if (_gameOver)
            {
                if (Pressed(keyboard, Keys.Enter) || Pressed(keyboard, Keys.R))
                    RestartAfterGameOver();
                else if (Pressed(keyboard, Keys.Escape))
                {
                    _gameOver = false;
                    _startupState = StartupState.MainMenu;
                    _menuMusic.SetVolume(0.34f * _settings.MasterVolume);
                    _menuMusic.Play();
                }

                _previousKeyboard = keyboard;
                _previousMouse = mouse;
                base.Update(gameTime);
                return;
            }

            if (_menuOpen)
            {
                _pauseMenu.Update(
                    keyboard, _previousKeyboard, mouse, _previousMouse,
                    GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height);

                if (Pressed(keyboard, Keys.Escape) || _pauseMenu.ResumeRequested)
                    ClosePauseMenu();
                else if (_pauseMenu.ReturnToMainMenuRequested)
                    ReturnToMainMenuFromPause();
                else
                {
                    if (_pauseMenu.SaveRequested) SaveGame();
                    if (_pauseMenu.LoadRequested) LoadGame();
                }

                _previousKeyboard = keyboard;
                _previousMouse = mouse;
                base.Update(gameTime);
                return;
            }

            if (_messageTime > 0)
                _messageTime = Math.Max(0f, _messageTime - (float)gameTime.ElapsedGameTime.TotalSeconds);

            if (Pressed(keyboard, Keys.Escape))
            {
                _menuOpen = true;
                IsMouseVisible = true;
                _radioAudio?.Pause();
                _menuMusic.Pause();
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

            if (_journalOpen)
            {
                if (Pressed(keyboard, Keys.J) || Pressed(keyboard, Keys.Escape))
                    _journalOpen = false;
                _previousKeyboard = keyboard;
                _previousMouse = mouse;
                base.Update(gameTime);
                return;
            }

            if (Pressed(keyboard, Keys.J))
            {
                _journalOpen = true;
                _previousKeyboard = keyboard;
                _previousMouse = mouse;
                base.Update(gameTime);
                return;
            }

            if (_equipmentOpen)
            {
                if (Pressed(keyboard, Keys.H) || Pressed(keyboard, Keys.Escape))
                    _equipmentOpen = false;
                _previousKeyboard = keyboard;
                _previousMouse = mouse;
                base.Update(gameTime);
                return;
            }

            if (Pressed(keyboard, Keys.H))
            {
                _equipmentOpen = true;
                _previousKeyboard = keyboard;
                _previousMouse = mouse;
                base.Update(gameTime);
                return;
            }

            if (Pressed(keyboard, Keys.F10))
                _lightingDebugVisible = !_lightingDebugVisible;

            if (Pressed(keyboard, Keys.D1) || Pressed(keyboard, Keys.NumPad1)) _selectedInventorySlot = 0;
            else if (Pressed(keyboard, Keys.D2) || Pressed(keyboard, Keys.NumPad2)) _selectedInventorySlot = 1;
            else if (Pressed(keyboard, Keys.D3) || Pressed(keyboard, Keys.NumPad3)) _selectedInventorySlot = 2;
            else if (Pressed(keyboard, Keys.D4) || Pressed(keyboard, Keys.NumPad4)) _selectedInventorySlot = 3;
            else if (Pressed(keyboard, Keys.D5) || Pressed(keyboard, Keys.NumPad5)) _selectedInventorySlot = 4;
            else if (Pressed(keyboard, Keys.D6) || Pressed(keyboard, Keys.NumPad6)) _selectedInventorySlot = 5;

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
                            RecordJournalEntry(
                                "radio.unknown-signal",
                                "The unknown signal",
                                "The receiver locked onto 97.3 MHz. The voice warned anyone listening not to go outside.",
                                "RADIO ROOM");
                            _radioAudio?.PlaySignalLock();
                            SetMessage("SIGNAL FOUND: \"...if anyone can hear this, do not come outside...\"", 9f);
                            _menuMusic.SetVolume(0.5f * _settings.MasterVolume);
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
            {
                _menuOpen = true;
                IsMouseVisible = true;
                _radioAudio?.Pause();
                _menuMusic.Pause();
                _previousKeyboard = keyboard;
                _previousMouse = mouse;
                base.Update(gameTime);
                return;
            }

            if (Pressed(keyboard, Keys.Enter) && _selectedInventorySlot > 0)
            {
                if (InventoryItemUseSystem.TryUse(_inventory, _survival, _selectedInventorySlot - 1))
                    SetMessage("Item used.", 1.5f);
                else
                    SetMessage("This item cannot be used right now.", 1.5f);
            }

            if (Pressed(keyboard, Keys.T))
                UseSelectedInventoryItem();

            _flashlight.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            _survival.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            if (_calendar.Advance((float)gameTime.ElapsedGameTime.TotalSeconds) &&
                !_calendar.TrySave(_calendarPath))
                Serilog.Log.Warning("Could not save in-game calendar to {CalendarPath}.", _calendarPath);
            if (_survival.IsDead)
            {
                _gameOver = true;
                _radioAudio?.Stop();
                _menuMusic.Stop();
                _message = "SIGNAL LOST";
                _messageTime = 0f;
            }
            _generator.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            if (_progression.PowerRestored && !_generator.IsPowered)
            {
                _progression.PowerRestored = false;
                foreach (StationRoom stationRoom in _rooms)
                    stationRoom.SetPower(false);
                _radio.SetProgression(false, _progression.TerminalRead);
                _menuMusic.SetVolume(0.25f * _settings.MasterVolume);
                SetMessage("The generator dies. Every powered light in the bunker goes dark.", 6f);
            }

            if (Pressed(keyboard, Keys.F5)) SaveGame();
            if (Pressed(keyboard, Keys.F9)) LoadGame();

            StationRoom room = _rooms[_progression.CurrentRoomIndex];
            room.SetPower(_generator.IsPowered);
            _player.Update(gameTime, keyboard, room);

            if (Pressed(keyboard, Keys.E))
            {
                int previousRoomIndex = _progression.CurrentRoomIndex;
                bool powerWasRestored = _progression.PowerRestored;
                bool terminalWasRead = _progression.TerminalRead;
                _interactionSystem.Interact(_player.Bounds, _player.TeleportTo, _inventory, _worldPickups);

                if (!powerWasRestored && _progression.PowerRestored)
                {
                    RecordJournalEntry(
                        "station.generator-restored",
                        "The generator is running",
                        "The generator restarted and power returned to the bunker. The relay clicked somewhere beyond the walls.",
                        "GENERATOR ROOM");
                }

                if (!terminalWasRead && _progression.TerminalRead)
                {
                    RecordJournalEntry(
                        "station.terminal-log",
                        "Log 04: evacuation cancelled",
                        "The terminal identifies an emergency beacon carrier at 97.3 MHz. It also reports a signal received after the last broadcast ended.",
                        "CONTROL ROOM");
                }

                if (previousRoomIndex != _progression.CurrentRoomIndex)
                {
                    StationRoom discoveredRoom = _rooms[_progression.CurrentRoomIndex];
                    RecordJournalEntry(
                        "room." + _progression.CurrentRoomIndex,
                        "Location discovered: " + discoveredRoom.Name,
                        "I reached " + discoveredRoom.Name + ". I should inspect the room before moving on.",
                        discoveredRoom.Name.ToUpperInvariant());
                }
            }

            _previousKeyboard = keyboard;
            _previousMouse = mouse;
            base.Update(gameTime);
        }

        private void ClosePauseMenu()
        {
            _menuOpen = false;
            IsMouseVisible = false;
            _radioAudio?.Resume();
            _menuMusic.Resume();
        }

        private void ReturnToMainMenuFromPause()
        {
            _menuOpen = false;
            _equipmentOpen = false;
            _journalOpen = false;
            _progression.IsRadioTuning = false;
            _radioAudio?.Stop();
            _startupState = StartupState.MainMenu;
            IsMouseVisible = true;
            _menuMusic.SetVolume(0.34f * _settings.MasterVolume);
            _menuMusic.Play();
        }

        private static string FormatInventoryLine(int slot, ItemStack item)
        {
            string name = item.IsEmpty ? "EMPTY" : item.Kind.ToString().ToUpperInvariant();
            return (slot + 2) + "  " + name + (item.Quantity > 1 ? "  x" + item.Quantity : string.Empty);
        }

        private void UseSelectedInventoryItem()
        {
            if (_selectedInventorySlot == 0)
            {
                if (_flashlight.Toggle())
                    SetMessage(_flashlight.IsOn ? "Flashlight on." : "Flashlight off.", 1.2f);
                else
                    SetMessage("The flashlight battery is empty.", 1.8f);
                return;
            }

            int carriedSlot = _selectedInventorySlot - 1;
            if ((uint)carriedSlot >= PlayerInventory.CarriedSlotCount)
                return;

            ItemStack selected = _inventory.CarriedItems[carriedSlot];
            if (selected.IsEmpty)
            {
                SetMessage("The selected inventory slot is empty.", 1.5f);
                return;
            }

            if (InventoryItemUseSystem.TryUse(_inventory, _survival, carriedSlot))
            {
                SetMessage(selected.Kind == InventoryItemKind.Food ? "Food used. Hunger restored." :
                    "Medical kit used. Health restored.", 1.8f);
                return;
            }

            if (selected.Kind == InventoryItemKind.Battery)
            {
                if (_flashlight.Battery >= FlashlightSystem.MaximumBattery)
                {
                    SetMessage("The flashlight battery is already full.", 1.8f);
                    return;
                }

                _flashlight.Recharge(35f);
                _inventory.TryRemove(carriedSlot);
                SetMessage("Flashlight battery recharged.", 1.8f);
                return;
            }

            SetMessage("This item has no direct use here. Try interacting with a nearby object using E.", 2.2f);
        }

        private void EnterMainMenu()
        {
            if (_startupState != StartupState.Intro)
                return;

            _intro.StopAudio();
            _startupState = StartupState.MainMenu;
            _menuMusic.SetVolume(0.34f * _settings.MasterVolume);
            _menuMusic.Play();
        }

        private void StartGameplay()
        {
            if (_startupState != StartupState.MainMenu)
                return;

            _startupState = StartupState.Gameplay;
            _menuMusic.SetVolume(0.25f * _settings.MasterVolume);
            _menuMusic.Play();
            SetMessage("You are alone. Find out why the station went silent.", 8f);
        }

        private bool Pressed(KeyboardState state, Keys key) =>
            state.IsKeyDown(key) && !_previousKeyboard.IsKeyDown(key);

        private void RecordJournalEntry(string id, string title, string body, string location)
        {
            if (!_journal.Add(id, title, body, location))
                return;

            if (!_journal.TrySave(_journalPath))
                Serilog.Log.Warning("Could not save investigation journal to {JournalPath}.", _journalPath);
        }

        private void RecordRoomObjectDiscovery(RoomObject roomObject, StationRoom room)
        {
            if (string.IsNullOrWhiteSpace(roomObject.JournalEntryId))
                return;

            RecordJournalEntry(
                roomObject.JournalEntryId,
                roomObject.JournalTitle ?? string.Empty,
                roomObject.JournalBody ?? roomObject.InteractionText,
                room.Name.ToUpperInvariant());
        }

        private void SetMessage(string message, float seconds = 5f)
        {
            _message = message;
            _messageTime = seconds;
        }


        private void RestartAfterGameOver()
        {
            _gameOver = false;
            _menuOpen = false;
            _progression.CurrentRoomIndex = 0;
            _progression.PowerRestored = false;
            _progression.TerminalRead = false;
            _progression.SignalHeard = false;
            _progression.GameCompleted = false;
            _progression.IsRadioTuning = false;
            _survival = new PlayerSurvivalState();
            _inventory = new PlayerInventory();
            _worldPickups.Clear();
            foreach (StationRoom stationRoom in _rooms)
                stationRoom.RestoreWorldItems(_worldPickups.CollectedIds);
            _flashlight.Restore(100f, false);
            _generator.Restore(GeneratorPowerSystem.DefaultFuelSeconds, false);
            _radio.SetProgression(false, false);
            _interactionSystem.RefreshRadioState();
            foreach (StationRoom stationRoom in _rooms)
                stationRoom.SetPower(false);
            _player.TeleportTo(new Vector2(520, 180));
            _startupState = StartupState.Gameplay;
            _menuMusic.SetVolume(0.25f * _settings.MasterVolume);
            _menuMusic.Play();
            SetMessage("You are alone. Find out why the station went silent.", 8f);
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
                _flashlight.Battery,
                _flashlight.IsOn,
                _survival.Health,
                _survival.Hunger,
                _generator.RemainingFuelSeconds,
                _inventory,
                _worldPickups.CollectedIds);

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

            var knownWorldItemIds = _rooms.SelectMany(room => room.GetWorldItemIds()).ToArray();
            if (!_worldPickups.TryRestoreSnapshot(data!.CollectedWorldItemIds, knownWorldItemIds))
            {
                SetMessage("Checkpoint contains world items that do not exist in this map.");
                return;
            }

            // Apply the snapshot only after every field and coordinate has been validated.
            _progression.CurrentRoomIndex = data.RoomIndex;
            _player.TeleportTo(data.PlayerPosition);
            _progression.PowerRestored = data.PowerRestored;
            _progression.TerminalRead = data.TerminalRead;
            _progression.SignalHeard = data.SignalHeard;
            _progression.GameCompleted = data.GameCompleted;
            _flashlight.Restore(data.FlashlightBattery, data.FlashlightOn);
            _survival = new PlayerSurvivalState(data.Health, data.Hunger);
            _inventory = new PlayerInventory();
            _inventory.TrySetFlashlight(data.FlashlightItem);
            for (int i = 0; i < data.CarriedItems.Length; i++)
                _inventory.TrySetCarried(i, data.CarriedItems[i]);
            for (int i = 0; i < data.Equipment.Length; i++)
                _inventory.TryEquip((EquipmentSlot)i, data.Equipment[i]);
            _generator.Restore(data.GeneratorFuelSeconds, data.PowerRestored);
            _interactionSystem.RefreshRadioState();

            foreach (StationRoom stationRoom in _rooms)
            {
                stationRoom.RestoreWorldItems(_worldPickups.CollectedIds);
                stationRoom.SetPower(_generator.IsPowered);
            }

            _menuMusic.SetVolume((_progression.SignalHeard ? 0.5f : _progression.PowerRestored ? 0.38f : 0.25f) * _settings.MasterVolume);
            SetMessage("Checkpoint loaded.");
        }

        protected override void Draw(GameTime gameTime)
        {
            if (_startupState == StartupState.Intro)
            {
                GraphicsDevice.Clear(new Color(2, 5, 10));
                _intro.Draw(_spriteBatch, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height);
                base.Draw(gameTime);
                return;
            }

            if (_startupState == StartupState.MainMenu)
            {
                GraphicsDevice.Clear(new Color(3, 7, 12));
                _mainMenu.Draw(_spriteBatch, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height, _settings);
                base.Draw(gameTime);
                return;
            }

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
                lightRadius: Math.Max(1f, _flashlight.LightRadius),
                darknessOpacity: _generator.IsPowered ? 0.48f : LightingRenderer.DefaultDarknessOpacity,
                blockers: room.GetLightBlockers(),
                worldScale: worldScale,
                coneDirectionRadians: MathF.Atan2(_player.FacingDirection.Y, _player.FacingDirection.X),
                coneHalfAngleRadians: _flashlight.ConeHalfAngle,
                worldOffset: new Vector2(gameViewport.X, gameViewport.Y),
                additionalLights: room.GetActiveLightSources());

            if (_lightingDebugVisible && !_menuOpen && !_gameOver)
                DrawLightingDebugOverlay(room, gameViewport, worldScale, playerCenter);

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
                    _flashlight.Battery,
                    _flashlight.IsOn,
                    _flashlight.IsIlluminating,
                    _generator.IsPowered,
                    _generator.FuelFraction,
                    _survival.Health,
                    _survival.Hunger,
                    _inventory,
                    _equipmentOpen,
                    _selectedInventorySlot,
                    _journalOpen,
                    _journal.Entries,
                    _calendar.FormatHudLabel()));

            if (_gameOver)
            {
                _spriteBatch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend);
                int width = GraphicsDevice.Viewport.Width;
                int height = GraphicsDevice.Viewport.Height;
                _spriteBatch.Draw(_pixel, new Rectangle(0, 0, width, height), new Color(1, 3, 7, 238));
                string title = "SIGNAL LOST";
                string subtitle = "LIFE SUPPORT FAILURE";
                string actions = "ENTER / R  RESTART     ESC  MAIN MENU";
                Vector2 titleSize = _hudFont.MeasureString(title);
                Vector2 subSize = _hudFont.MeasureString(subtitle);
                Vector2 actionSize = _hudFont.MeasureString(actions);
                _spriteBatch.DrawString(_hudFont, title,
                    new Vector2((width - titleSize.X) * 0.5f, height * 0.39f),
                    new Color(190, 105, 91));
                _spriteBatch.DrawString(_hudFont, subtitle,
                    new Vector2((width - subSize.X) * 0.5f, height * 0.49f),
                    new Color(137, 151, 145));
                _spriteBatch.DrawString(_hudFont, actions,
                    new Vector2((width - actionSize.X) * 0.5f, height * 0.62f),
                    new Color(176, 190, 178));
                _spriteBatch.End();
            }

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
                    _progression.SignalHeard,
                    _survival.Health,
                    _survival.Hunger,
                    _flashlight.Battery,
                    _flashlight.IsOn,
                    Enumerable.Range(0, PlayerInventory.CarriedSlotCount)
                        .Select(i => FormatInventoryLine(i, _inventory.CarriedItems[i])).ToArray(),
                    _settings.Fullscreen,
                    _settings.MasterVolume);
                _spriteBatch.End();
            }

            base.Draw(gameTime);
        }

        private void DrawLightingDebugOverlay(
            StationRoom room,
            Rectangle gameViewport,
            float worldScale,
            Vector2 playerCenter)
        {
            Vector2 worldOffset = new(gameViewport.X, gameViewport.Y);
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.AlphaBlend);

            if (_flashlight.IsIlluminating)
            {
                IReadOnlyList<NumericsVector2> flashlightCircle = LightingDebugGeometry.CreateCircle(
                    new NumericsVector2(playerCenter.X, playerCenter.Y),
                    _flashlight.LightRadius);
                DrawDebugPolyline(flashlightCircle, worldScale, worldOffset, new Color(255, 220, 120, 210));
            }

            IReadOnlyList<RoomLightSource> activeLights = room.GetActiveLightSources();
            foreach (RoomLightSource light in activeLights)
            {
                IReadOnlyList<NumericsVector2> circle = LightingDebugGeometry.CreateCircle(light.Position, light.Radius);
                DrawDebugPolyline(circle, worldScale, worldOffset, new Color(255, 190, 75, 230));
                NumericsVector2 transformedCenter = LightingDebugGeometry.TransformToViewport(
                    light.Position, worldScale, new NumericsVector2(worldOffset.X, worldOffset.Y));
                Vector2 center = new(transformedCenter.X, transformedCenter.Y);
                _spriteBatch.Draw(_pixel, new Rectangle((int)center.X - 3, (int)center.Y - 3, 7, 7), Color.OrangeRed);
            }

            foreach (PolygonBlocker blocker in room.GetLightBlockers())
            {
                IReadOnlyList<NumericsVector2> vertices = blocker.Vertices;
                for (int i = 0; i < vertices.Count; i++)
                {
                    NumericsVector2 start = vertices[i];
                    NumericsVector2 end = vertices[(i + 1) % vertices.Count];
                    NumericsVector2 transformedStart = LightingDebugGeometry.TransformToViewport(
                        start, worldScale, new NumericsVector2(worldOffset.X, worldOffset.Y));
                    NumericsVector2 transformedEnd = LightingDebugGeometry.TransformToViewport(
                        end, worldScale, new NumericsVector2(worldOffset.X, worldOffset.Y));
                    DrawDebugLine(new Vector2(transformedStart.X, transformedStart.Y),
                        new Vector2(transformedEnd.X, transformedEnd.Y), new Color(70, 220, 235, 220));
                }
            }

            string status = $"LIGHT DEBUG  F10: hide  |  powered sources: {activeLights.Count}  |  blockers: {room.GetLightBlockers().Count}";
            _spriteBatch.DrawString(_hudFont, status,
                new Vector2(gameViewport.X + 8, gameViewport.Y + 8), Color.White);
            _spriteBatch.End();
        }

        private void DrawDebugPolyline(
            IReadOnlyList<NumericsVector2> points,
            float worldScale,
            Vector2 worldOffset,
            Color color)
        {
            if (points.Count < 2)
                return;

            NumericsVector2 offset = new(worldOffset.X, worldOffset.Y);
            for (int i = 0; i < points.Count - 1; i++)
            {
                NumericsVector2 start = LightingDebugGeometry.TransformToViewport(points[i], worldScale, offset);
                NumericsVector2 end = LightingDebugGeometry.TransformToViewport(points[i + 1], worldScale, offset);
                DrawDebugLine(new Vector2(start.X, start.Y), new Vector2(end.X, end.Y), color);
            }
        }

        private void DrawDebugLine(Vector2 start, Vector2 end, Color color)
        {
            Vector2 difference = end - start;
            float length = difference.Length();
            if (length <= 0.001f)
                return;

            _spriteBatch.Draw(_pixel, start, null, color, MathF.Atan2(difference.Y, difference.X),
                Vector2.Zero, new Vector2(length, 1.5f), SpriteEffects.None, 0f);
        }

        /// <summary>
        /// Applies a display mode using the monitor's native resolution in fullscreen.
        /// Keeping the old 960x540 back buffer while switching to fullscreen can leave
        /// a large unused/incorrectly scaled area on some desktop backends.
        /// </summary>
        private void ApplyDisplaySettings(bool fullscreen)
        {
            _graphics.IsFullScreen = fullscreen;
            if (fullscreen)
            {
                DisplayMode displayMode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
                _graphics.PreferredBackBufferWidth = displayMode.Width;
                _graphics.PreferredBackBufferHeight = displayMode.Height;
            }
            else
            {
                _graphics.PreferredBackBufferWidth = 960;
                _graphics.PreferredBackBufferHeight = 540;
            }

            _graphics.ApplyChanges();
            // Render targets must match the back buffer after every display transition.
            RecreateLightingRenderer();
        }

        private void RecreateLightingRenderer()
        {
            Viewport viewport = GraphicsDevice.Viewport;
            var replacement = new LightingRenderer(GraphicsDevice, viewport.Width, viewport.Height);
            _lightingRenderer?.Dispose();
            _lightingRenderer = replacement;
        }

        private Rectangle GetGameViewport()
        {
            int width = GraphicsDevice.Viewport.Width;
            int height = GraphicsDevice.Viewport.Height;
            const int horizontalPadding = 32;
            const int topHudSafeArea = 80;
            const int bottomInterfaceBandHeight = 48;
            int availableHeight = Math.Max(1, height - topHudSafeArea - bottomInterfaceBandHeight);
            float scale = Math.Min(
                (width - horizontalPadding) / (float)StationRoom.RoomWidth,
                availableHeight / (float)StationRoom.RoomHeight);
            scale = Math.Max(0.1f, scale);

            int worldWidth = (int)MathF.Round(StationRoom.RoomWidth * scale);
            int worldHeight = (int)MathF.Round(StationRoom.RoomHeight * scale);
            int availableTop = topHudSafeArea + (availableHeight - worldHeight) / 2;
            return new Rectangle(
                (width - worldWidth) / 2,
                availableTop,
                worldWidth,
                worldHeight);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _radioAudio?.Dispose();
                _intro?.Dispose();
                _menuMusic?.Dispose();
                _lightingRenderer?.Dispose();
                _spriteBatch?.Dispose();
                _pixel?.Dispose();
                _playerTexture?.Dispose();
                _hud?.Dispose();
            }

            base.Dispose(disposing);
        }

    }
}
