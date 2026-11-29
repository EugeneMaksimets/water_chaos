using UnityEngine;
using WaterChaos.Characters;

namespace WaterChaos.Mission
{
    /// <summary>
    /// The first time the toxic gas throws the player back (breathed it without a gas mask), explains it
    /// with a story card sliding in from the side. Shown once; the game keeps running.
    /// </summary>
    public sealed class ToxicGasHint : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MissionRunner _runner;

        [Tooltip("The player's gas knockback; teammates thrown by the gas do not show the tip.")]
        [SerializeField] private ToxicGasKnockback _player;

        [Header("Hint")]
        [Tooltip("Who speaks, shown above the text. Empty = no name.")]
        [SerializeField] private string _speaker = "Підказка";

        [SerializeField, TextArea(2, 5)] private string _text =
            "Зелений газ від пожежі з токсином збиває з ніг! Без протигазу він відкидає на 2 метри назад "
            + "і на мить позбавляє керування. Одягни протигаз або обходь зелену хмару стороною.";

        private bool _shown;

        private void OnEnable()
        {
            if (_player != null)
                _player.Thrown += OnThrown;
        }

        private void OnDisable()
        {
            if (_player != null)
                _player.Thrown -= OnThrown;
        }

        private void OnThrown()
        {
            if (_shown || _runner == null || _runner.Story == null)
                return;

            _shown = true;
            _runner.Story.Show(_speaker, _text);
        }
    }
}
