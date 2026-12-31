

using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Hallitsee äänenvoimakkuussäätimen käyttöliittymää.
/// Sama komponentti soveltuu kaikille viidelle äänikanavalle.
/// </summary>
public class VolumeSliderUI : MonoBehaviour
{
    [Header("Audio Settings")]
    [SerializeField] private SettingsManager.AudioChannel audioChannel;

    [Header("UI References")]
    [SerializeField] private Slider slider;
    [SerializeField] private TMP_Text valueText;

    /// <summary>
    /// Hakee valitun äänikanavan nykyisen asetuksen
    /// ja rekisteröi tapahtumakuuntelijan.
    /// </summary>
    private void OnEnable()
    {
        if (slider == null)
            return;

        // Päivitetään liukusäädin muuttamatta itse asetusta.
        if (SettingsManager.Instance != null)
        {
            slider.SetValueWithoutNotify(
                SettingsManager.Instance.GetAudioVolume(audioChannel));
        }

        slider.onValueChanged.AddListener(OnVolumeChanged);

        UpdateValueText(slider.value);
    }

    /// <summary>
    /// Poistaa tapahtumakuuntelijan komponentin deaktivoituessa.
    /// </summary>
    private void OnDisable()
    {
        if (slider != null)
            slider.onValueChanged.RemoveListener(OnVolumeChanged);
    }

    /// <summary>
    /// Päivittää prosenttilukeman ja välittää uuden arvon
    /// valitulle äänikanavalle SettingsManagerin kautta.
    /// </summary>
    private void OnVolumeChanged(float value)
    {
        UpdateValueText(value);

        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.SetAudioVolume(
                audioChannel, value);
        }
    }

    /// <summary>
    /// Päivittää käyttöliittymässä näkyvän prosenttilukeman.
    /// </summary>
    private void UpdateValueText(float value)
    {
        if (valueText != null)
            valueText.text = $"{Mathf.RoundToInt(value)}%";
    }
}