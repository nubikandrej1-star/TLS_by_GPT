using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TLS.GameObjects;

namespace TLS.Systems
{
    /// <summary>Mutable progression snapshot owned by the active station chapter.</summary>
    public sealed class StationProgressionState
    {
        public int CurrentRoomIndex { get; set; }
        public bool IsRadioTuning { get; set; }
        public bool PowerRestored { get; set; }
        public bool TerminalRead { get; set; }
        public bool SignalHeard { get; set; }
        public bool GameCompleted { get; set; }
    }

    /// <summary>Runs station object interactions while keeping progression out of GameTLS.</summary>
    public sealed class StationInteractionSystem
    {
        private const string TerminalClue =
            "LOG 04: Evacuation cancelled. Emergency beacon carrier: 97.3 MHz. The radio room received a signal AFTER the last broadcast ended.";

        private readonly IReadOnlyList<StationRoom> _rooms;
        private readonly RadioSystem _radio;
        private readonly RadioAudioSystem? _radioAudio;
        private readonly StationProgressionState _state;
        private readonly Action<string, float> _setMessage;
        private readonly Action<float> _setMusicVolume;
        private readonly GeneratorPowerSystem _generator;
        private readonly Action<RoomObject, StationRoom>? _recordDiscovery;

        public StationInteractionSystem(
            IReadOnlyList<StationRoom> rooms,
            RadioSystem radio,
            RadioAudioSystem? radioAudio,
            StationProgressionState state,
            Action<string, float> setMessage,
            Action<float> setMusicVolume,
            GeneratorPowerSystem? generator = null,
            Action<RoomObject, StationRoom>? recordDiscovery = null)
        {
            _rooms = rooms ?? throw new ArgumentNullException(nameof(rooms));
            _radio = radio ?? throw new ArgumentNullException(nameof(radio));
            _radioAudio = radioAudio;
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _setMessage = setMessage ?? throw new ArgumentNullException(nameof(setMessage));
            _setMusicVolume = setMusicVolume ?? throw new ArgumentNullException(nameof(setMusicVolume));
            _generator = generator ?? new GeneratorPowerSystem();
            _recordDiscovery = recordDiscovery;
        }

        public void Interact(
            Rectangle playerBounds,
            Action<Vector2> teleport,
            PlayerInventory? inventory = null,
            WorldPickupState? worldPickups = null)
        {
            if (_state.CurrentRoomIndex < 0 || _state.CurrentRoomIndex >= _rooms.Count)
            {
                _setMessage("The current room is unavailable.", 5f);
                return;
            }

            StationRoom room = _rooms[_state.CurrentRoomIndex];
            RoomObject? target = room.GetInteractable(playerBounds);
            if (target == null)
            {
                _setMessage("Nothing within reach.", 5f);
                return;
            }

            switch (target.Type)
            {
                case RoomObjectType.Item:
                    if (inventory == null || worldPickups == null ||
                        !Enum.TryParse(target.ItemId, true, out InventoryItemKind itemKind) ||
                        !worldPickups.TryCollect(target.WorldItemId ?? string.Empty, itemKind, inventory))
                    {
                        _setMessage("Inventory full or item already collected. Nothing was taken.", 4f);
                        break;
                    }

                    room.TryRemoveObject(target);
                    _setMessage(itemKind.ToString() + " added to inventory.", 3f);
                    break;

                case RoomObjectType.Generator:
                    if (!_generator.TryStart())
                    {
                        _setMessage("The generator is out of fuel. The bunker falls silent again.", 5f);
                        break;
                    }

                    bool firstStart = !_state.PowerRestored;
                    _state.PowerRestored = true;
                    _radio.SetProgression(true, _state.TerminalRead);
                    _radioAudio?.PlayPowerRestored();
                    foreach (StationRoom stationRoom in _rooms)
                        stationRoom.SetPower(true);
                    _setMessage(firstStart
                        ? "The generator coughs back to life. Somewhere, a relay clicks."
                        : "The generator catches again. The remaining fuel is running low.", 5f);
                    _setMusicVolume(0.38f);
                    break;

                case RoomObjectType.Terminal:
                    if (!_state.PowerRestored)
                    {
                        _setMessage("The terminal has no power.", 5f);
                        break;
                    }

                    if (!_state.TerminalRead)
                    {
                        _state.TerminalRead = true;
                        _radio.SetProgression(_state.PowerRestored, _state.TerminalRead);

                        if (!_radio.TrySetTargetFromClue(TerminalClue))
                        {
                            _state.TerminalRead = false;
                            _radio.SetProgression(_state.PowerRestored, _state.TerminalRead);
                            _setMessage("The terminal log is damaged. Its receiver frequency cannot be recovered.", 8f);
                            break;
                        }

                        _setMessage(TerminalClue, 8f);
                    }
                    else
                    {
                        _setMessage("LOG 04 remains on screen. No personnel records follow it.", 5f);
                    }
                    break;

                case RoomObjectType.Radio:
                    if (!_state.PowerRestored)
                    {
                        _setMessage("The radio is dead. Restore power first.", 5f);
                        break;
                    }
                    if (!_state.TerminalRead)
                    {
                        _setMessage("The receiver is locked to a channel marked in the control-room log. Check the terminal.", 5f);
                        break;
                    }
                    if (!_state.SignalHeard)
                    {
                        if (!_radio.CanTune)
                        {
                            _setMessage("The receiver cannot decode the terminal frequency.", 5f);
                            break;
                        }

                        _state.IsRadioTuning = true;
                        _radioAudio?.Select(_radio.CurrentBroadcast, _radio.CurrentFrequencyTenths);
                        _setMessage("The receiver wakes. Find the beacon frequency and press ENTER to lock it.", 4f);
                    }
                    else if (!_state.GameCompleted)
                    {
                        _state.GameCompleted = true;
                        _setMessage("END OF CHAPTER ONE. The signal repeats your own voice, recorded tomorrow.", 10f);
                    }
                    else
                    {
                        _setMessage("The signal keeps repeating. It never answers questions.", 5f);
                    }
                    break;

                case RoomObjectType.Door:
                    if (target.RequiresPower && !_state.PowerRestored)
                    {
                        _setMessage("The magnetic lock has no power.", 5f);
                        break;
                    }

                    if (target.TargetRoom < 0 || target.TargetRoom >= _rooms.Count ||
                        target.TargetPosition.X < 0 || target.TargetPosition.X >= StationRoom.RoomWidth ||
                        target.TargetPosition.Y < 0 || target.TargetPosition.Y >= StationRoom.RoomHeight)
                    {
                        _setMessage("The door mechanism is damaged.", 5f);
                        break;
                    }

                    StationRoom destinationRoom = _rooms[target.TargetRoom];
                    if (!PlayerSpawnResolver.TryResolve(
                        destinationRoom, target.TargetPosition, out Vector2 safeSpawn))
                    {
                        _setMessage("The doorway is blocked. There is no safe place to enter.", 5f);
                        break;
                    }

                    _radioAudio?.PlayDoorTransition();
                    _state.CurrentRoomIndex = target.TargetRoom;
                    teleport(safeSpawn);
                    _setMessage(destinationRoom.Name, 2.5f);
                    break;

                default:
                    if (!string.IsNullOrWhiteSpace(target.InteractionText))
                    {
                        if (!string.IsNullOrWhiteSpace(target.JournalEntryId))
                            _recordDiscovery?.Invoke(target, room);
                        _setMessage(target.InteractionText, 6f);
                    }
                    else
                    {
                        _setMessage("There is nothing useful to inspect here.", 3f);
                    }
                    break;
            }
        }

        public void RefreshRadioState()
        {
            _state.IsRadioTuning = false;
            _radioAudio?.Stop();
            _radio.SetProgression(_state.PowerRestored, _state.TerminalRead);
            if (_state.TerminalRead)
                _radio.TrySetTargetFromClue(TerminalClue);
        }
    }
}