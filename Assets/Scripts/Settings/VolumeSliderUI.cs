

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
    /// Synkronoi käyttöliittymän asetusten kanssa
    /// ja rekisteröi tarvittavat tapahtumakuuntelijat.
    /// </summary>
    private void OnEnable()
    {
        if (slider == null)
            return;

        if (SettingsManager.Instance != null)
        {
            RefreshFromSettings();

            SettingsManager.Instance.OnSettingsReset +=
                RefreshFromSettings;
        }

        slider.onValueChanged.AddListener(OnVolumeChanged);

        UpdateValueText(slider.value);
    }

    /// <summary>
    /// Poistaa tapahtumakuuntelijat, kun käyttöliittymä
    /// poistetaan käytöstä.
    /// </summary>
    private void OnDisable()
    {
        if (slider != null)
            slider.onValueChanged.RemoveListener(OnVolumeChanged);

        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.OnSettingsReset -=
                RefreshFromSettings;
        }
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
    /// Päivittää liukusäätimen ja prosenttitekstin
    /// SettingsManagerissa olevan arvon mukaisiksi.
    /// Ei laukaise OnValueChanged-tapahtumaa.
    /// </summary>
    private void RefreshFromSettings()
    {
        if (slider == null || SettingsManager.Instance == null)
            return;

        slider.SetValueWithoutNotify(
            SettingsManager.Instance.GetAudioVolume(audioChannel));

        UpdateValueText(slider.value);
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