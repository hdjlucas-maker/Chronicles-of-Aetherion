using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Aetherion.UI
{
    public class LevelUpUI : MonoBehaviour
    {
        [Header("Level Up UI")]
        [SerializeField] private TextMeshProUGUI _levelText;
        [SerializeField] private TextMeshProUGUI _classText;
        [SerializeField] private GameObject _animationRoot;

        public void Show(int level, string className)
        {
            if (_levelText != null)
                _levelText.text = $"Level {level}!";

            if (_classText != null)
                _classText.text = string.IsNullOrEmpty(className) ? "New Class Unlocked" : className;

            if (_animationRoot != null)
                _animationRoot.SetActive(true);

            Debug.Log($"[LevelUpUI] Showing level up for level {level} ({className})");
        }
    }
}
