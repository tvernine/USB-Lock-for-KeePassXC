using System.Collections.Generic;
using System.Linq;

namespace UsbLock
{
    /// <summary>
    /// Decides when to lock: only when a key goes from "present" to "absent".
    /// A key that is already absent at startup triggers nothing.
    /// </summary>
    public sealed class KeyWatcher
    {
        private HashSet<string> _present = new HashSet<string>();

        /// <summary>Serials of the chosen keys that were plugged in at the last check.</summary>
        public IReadOnlyCollection<string> Present => _present;

        /// <summary>Returns the chosen keys that have just been removed.</summary>
        public IList<string> Update(IEnumerable<string> chosen, IEnumerable<string> connected)
        {
            var chosenSet = new HashSet<string>(chosen);
            var now = new HashSet<string>(connected.Where(chosenSet.Contains));
            // A key unticked in the settings is not a removed key.
            var removed = _present.Where(s => chosenSet.Contains(s) && !now.Contains(s)).ToList();
            _present = now;
            return removed;
        }
    }
}
