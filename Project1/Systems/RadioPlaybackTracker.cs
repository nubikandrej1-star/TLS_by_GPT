using System.Collections.Generic;

namespace TLS.Systems
{
    /// <summary>
    /// Tracks broadcasts that are intentionally available only once per game session.
    /// </summary>
    public sealed class RadioPlaybackTracker
    {
        private readonly HashSet<int> _heardOnce = new HashSet<int>();

        public bool TryBeginPlayback(RadioBroadcast broadcast)
        {
            if (!broadcast.PlayOnce)
                return true;

            return _heardOnce.Add(broadcast.FrequencyTenths);
        }

        public bool HasBeenHeard(RadioBroadcast broadcast) =>
            broadcast.PlayOnce && _heardOnce.Contains(broadcast.FrequencyTenths);
    }
}
