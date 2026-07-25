using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Aetherion.Achievements;

namespace Aetherion.UI
{
    public class AchievementToastUI : MonoBehaviour
    {
        [Header("Achievement Toast")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _descriptionText;
        [SerializeField] private Image _iconImage;
        [SerializeField] private GameObject _toastRoot;

        public void Show(AchievementDefinition achievement)
        {
            if (achievement == null) return;

            if (_titleText != null)
                _titleText.text = achievement.Title;

            if (_descriptionText != null)
                _descriptionText.text = achievement.Description;

            if (_iconImage != null)
            {
                _iconImage.gameObject.SetActive(!string.IsNullOrEmpty(achievement.IconId));
            }

            if (_toastRoot != null)
                _toastRoot.SetActive(true);

            Debug.Log($"[AchievementToastUI] Achievement unlocked: {achievement.Title}");
        }
    }
}
