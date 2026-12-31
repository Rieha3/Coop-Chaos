using UnityEngine;

/// <summary>
/// Hallitsee pelaajan asetuksia käyttöliittymästä riippumatta.
/// Säilyy scenevaihtojen yli.
/// </summary>
public class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance { get; private set; }

    /// <summary>
    /// Määrittelee pelaajan säädettävissä olevat äänikanavat.
    /// Käytetään SettingsManagerissa ja VolumeSliderUI:ssa.
    /// </summary>
    public enum AudioChannel
    {
        Master,
        Music,
        SFX,
        Ambient,
        UI
    }
    [Header("Audio Settings")]
    [SerializeField, Range(0, 100)] private int masterVolume = 100;
    [SerializeField, Range(0, 100)] private int musicVolume = 100;
    [SerializeField, Range(0, 100)] private int sfxVolume = 100;
    [SerializeField, Range(0, 100)] private int ambientVolume = 100;
    [SerializeField, Range(0, 100)] private int uiVolume = 100;

    /// <summary>
    /// Varmistaa, että käytössä on vain yksi SettingsManager.
    /// Säilyttää managerin scenevaihtojen yli.
    /// </summary>
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }


    /// <summary>
    /// Päivittää valitun äänikanavan äänenvoimakkuuden
    /// ja välittää uuden arvon AudioManagerille.
    /// Vastaanottaa prosenttiarvon väliltä 0–100.
    /// </summary>
    public void SetAudioVolume(AudioChannel channel, float percentage)
    {
        int volume = Mathf.Clamp(
            Mathf.RoundToInt(percentage), 0, 100);

        switch (channel)
        {
            case AudioChannel.Master:
                masterVolume = volume;
                break;

            case AudioChannel.Music:
                musicVolume = volume;
                break;

            case AudioChannel.SFX:
                sfxVolume = volume;
                break;

            case AudioChannel.Ambient:
                ambientVolume = volume;
                break;

            case AudioChannel.UI:
                uiVolume = volume;
                break;

            default:
                return;
        }

        ApplyAudioSettings();
    }

    /// <summary>
    /// Palauttaa valitun äänikanavan nykyisen
    /// äänenvoimakkuuden prosentteina.
    /// </summary>
    public int GetAudioVolume(AudioChannel channel)
    {
        switch (channel)
        {
            case AudioChannel.Master:
                return masterVolume;

            case AudioChannel.Music:
                return musicVolume;

            case AudioChannel.SFX:
                return sfxVolume;

            case AudioChannel.Ambient:
                return ambientVolume;

            case AudioChannel.UI:
                return uiVolume;

            default:
                return 100;
        }
    }

    /// <summary>
    /// Välittää kaikki viisi äänenvoimakkuusasetusta
    /// AudioManagerille.
    /// Muuntaa prosenttiarvot välille 0–1.
    /// </summary>
    public void ApplyAudioSettings()
    {
        if (AudioManager.Instance == null)
            return;

        AudioManager.Instance.SetMasterVolume(masterVolume / 100f);
        AudioManager.Instance.SetMusicVolume(musicVolume / 100f);
        AudioManager.Instance.SetSFXVolume(sfxVolume / 100f);
        AudioManager.Instance.SetAmbientVolume(ambientVolume / 100f);
        AudioManager.Instance.SetUIVolume(uiVolume / 100f);
    }

    /// <summary>
    /// Vapauttaa Singleton-viittauksen managerin tuhoutuessa.
    /// </summary>
    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
