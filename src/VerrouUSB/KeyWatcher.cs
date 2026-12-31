using System.Collections.Generic;
using System.Linq;

namespace VerrouUSB
{
    /// <summary>
    /// Décide quand verrouiller : seulement au passage « présente » vers « absente ».
    /// Une clé déjà absente au démarrage ne déclenche rien.
    /// </summary>
    public sealed class KeyWatcher
    {
        private HashSet<string> _present = new HashSet<string>();

        /// <summary>Numéros des clés choisies branchées au dernier contrôle.</summary>
        public IReadOnlyCollection<string> Present => _present;

        /// <summary>Renvoie les clés choisies qui viennent d'être retirées.</summary>
        public IList<string> Update(IEnumerable<string> chosen, IEnumerable<string> connected)
        {
            var chosenSet = new HashSet<string>(chosen);
            var now = new HashSet<string>(connected.Where(chosenSet.Contains));
            // Une clé décochée dans les réglages n'est pas une clé retirée.
            var removed = _present.Where(s => chosenSet.Contains(s) && !now.Contains(s)).ToList();
            _present = now;
            return removed;
        }
    }
}
