using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
using TMPro;

namespace Aetherion.UI
{
    public class SettingsUI : MonoBehaviour
    {
        [Header("Graphics")]
        [SerializeField] private Button _lowQualityBtn;
        [SerializeField] private Button _medQualityBtn;
        [SerializeField] private Button _highQualityBtn;
        [SerializeField] private Toggle _shadowsToggle;
        [SerializeField] private Toggle _fogToggle;
        [SerializeField] private Slider _renderScaleSlider;
        [SerializeField] private TextMeshProUGUI _renderScaleText;

        [Header("Audio")]
        [SerializeField] private Slider _masterVolumeSlider;
        [SerializeField] private Slider _musicVolumeSlider;
        [SerializeField] private Slider _sfxVolumeSlider;
        [SerializeField] private Slider _ambientVolumeSlider;

        [Header("Controls")]
        [SerializeField] private Slider _cameraSensitivitySlider;
        [SerializeField] private Toggle _invertYToggle;
        [SerializeField] private Toggle _vibrationToggle;

        [Header("Language")]
        [SerializeField] private TMP_Dropdown _languageDropdown;

        [Header("Close")]
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _applyButton;
        [SerializeField] private Button _resetButton;

        private void Start()
        {
            LoadSettings();
            SetupListeners();
        }

        private void SetupListeners()
        {
            _lowQualityBtn?.onClick.AddListener(() => SetQuality(0));
            _medQualityBtn?.onClick.AddListener(() => SetQuality(1));
            _highQualityBtn?.onClick.AddListener(() => SetQuality(2));

            _masterVolumeSlider?.onValueChanged.AddListener(v => { AudioListener.volume = v; PlayerPrefs.SetFloat("MasterVolume", v); });
            _musicVolumeSlider?.onValueChanged.AddListener(v => { Audio.MusicManager.Instance?.SetVolume(v); PlayerPrefs.SetFloat("MusicVolume", v); });
            _sfxVolumeSlider?.onValueChanged.AddListener(v => { Audio.AmbientSoundManager.Instance?.SetSFXVolume(v); PlayerPrefs.SetFloat("SFXVolume", v); });

            _renderScaleSlider?.onValueChanged.AddListener(v =>
            {
                if (_renderScaleText != null) _renderScaleText.text = $"{v:F1}x";
                PlayerPrefs.SetFloat("RenderScale", v);
                // Apply to URP asset at runtime
            });

            _cameraSensitivitySlider?.onValueChanged.AddListener(v =>
            {
                PlayerPrefs.SetFloat("CameraSensitivity", v);
                if (MobileControls.Instance != null)
                {
                    // Update sensitivity
                }
            });

            _shadowsToggle?.onValueChanged.AddListener(v => { PlayerPrefs.SetInt("Shadows", v ? 1 : 0); QualitySettings.shadows = v ? ShadowQuality.All : ShadowQuality.Disable; });
            _vibrationToggle?.onValueChanged.AddListener(v => PlayerPrefs.SetInt("Vibration", v ? 1 : 0));
            _invertYToggle?.onValueChanged.AddListener(v => PlayerPrefs.SetInt("InvertY", v ? 1 : 0));

            _closeButton?.onClick.AddListener(() => gameObject.SetActive(false));
            _applyButton?.onClick.AddListener(ApplySettings);
            _resetButton?.onClick.AddListener(ResetToDefaults);
        }

        private void SetQuality(int level)
        {
            QualitySettings.SetQualityLevel(level);
            PlayerPrefs.SetInt("QualityLevel", level);
            Debug.Log($"[Settings] Quality set to {level}");
        }

        private void LoadSettings()
        {
            if (_masterVolumeSlider  != null) _masterVolumeSlider.value  = PlayerPrefs.GetFloat("MasterVolume", 1f);
            if (_musicVolumeSlider   != null) _musicVolumeSlider.value   = PlayerPrefs.GetFloat("MusicVolume", 0.8f);
            if (_sfxVolumeSlider     != null) _sfxVolumeSlider.value     = PlayerPrefs.GetFloat("SFXVolume", 1f);
            if (_ambientVolumeSlider != null) _ambientVolumeSlider.value = PlayerPrefs.GetFloat("AmbientVolume", 0.6f);
            if (_renderScaleSlider   != null) _renderScaleSlider.value   = PlayerPrefs.GetFloat("RenderScale", 1f);
            if (_cameraSensitivitySlider != null) _cameraSensitivitySlider.value = PlayerPrefs.GetFloat("CameraSensitivity", 2f);
            if (_shadowsToggle  != null) _shadowsToggle.isOn  = PlayerPrefs.GetInt("Shadows", 1) == 1;
            if (_vibrationToggle!= null) _vibrationToggle.isOn= PlayerPrefs.GetInt("Vibration", 1) == 1;
            if (_invertYToggle  != null) _invertYToggle.isOn  = PlayerPrefs.GetInt("InvertY", 0) == 1;
        }

        private void ApplySettings()
        {
            PlayerPrefs.Save();
            Debug.Log("[Settings] Settings applied and saved.");
        }

        private void ResetToDefaults()
        {
            PlayerPrefs.DeleteAll();
            LoadSettings();
            SetQuality(1);
        }
    }
}
