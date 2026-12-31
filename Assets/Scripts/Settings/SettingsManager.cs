using UnityEngine;

[DefaultExecutionOrder(-100)]

/// <summary>
/// Hallitsee pelaajan asetuksia käyttöliittymästä riippumatta.
/// Säilyy scenevaihtojen yli.
/// </summary>
public class SettingsManager : MonoBehaviour
{
    

    public static SettingsManager Instance { get; private set; }

    // Tapahtuma, jolla ilmoitetaan käyttöliittymälle
    // kaikkien asetusten palauttamisesta oletusarvoihin.
    public event System.Action OnSettingsReset;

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

    // PlayerPrefs-avaimet ääniasetusten pysyvään tallentamiseen.
    private const string MasterVolumeKey = "Settings.Audio.Master";
    private const string MusicVolumeKey = "Settings.Audio.Music";
    private const string SFXVolumeKey = "Settings.Audio.SFX";
    private const string AmbientVolumeKey = "Settings.Audio.Ambient";
    private const string UIVolumeKey = "Settings.Audio.UI";
    
    // Viivästetyn tallennuksen hallinta.
    private bool settingsDirty;
    private float nextSaveTime;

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

        // Ladataan tallennetut pelaaja-asetukset.
        LoadSettings();
    }

    /// <summary>
    /// Ottaa ladatut asetukset käyttöön pelin käynnistyessä.
    /// Tässä vaiheessa AudioManagerin Awake on jo suoritettu.
    /// </summary>
    private void Start()
    {
        ApplyAudioSettings();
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

        SaveSettings();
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
    /// Palauttaa kaikki pelaaja-asetukset oletusarvoihin,
    /// ottaa ne käyttöön ja tallentaa ne pysyvästi.
    /// </summary>
    public void ResetDefaults()
    {
        // AUDIO
        masterVolume = 100;
        musicVolume = 100;
        sfxVolume = 100;
        ambientVolume = 100;
        uiVolume = 100;

        // VIDEO
        // Lisätään myöhemmin.

        // CONTROLS
        // Lisätään myöhemmin.

        // Otetaan oletusasetukset käyttöön.
        ApplyAudioSettings();

        // Tallennetaan asetukset välittömästi.
        SaveSettings();
        FlushSettings();

        // Ilmoitetaan käyttöliittymälle asetusten palauttamisesta.
        OnSettingsReset?.Invoke();
    }

    /// <summary>
    /// Tallentaa kaikki nykyiset pelaaja-asetukset PlayerPrefsiin.
    /// Laajennetaan myöhemmin VIDEO- ja CONTROLS-asetuksilla.
    /// </summary>
    public void SaveSettings()
    {
        PlayerPrefs.SetInt(MasterVolumeKey, masterVolume);
        PlayerPrefs.SetInt(MusicVolumeKey, musicVolume);
        PlayerPrefs.SetInt(SFXVolumeKey, sfxVolume);
        PlayerPrefs.SetInt(AmbientVolumeKey, ambientVolume);
        PlayerPrefs.SetInt(UIVolumeKey, uiVolume);

        // Merkitään asetukset tallennettaviksi.
        settingsDirty = true;

        // Siirretään levylle kirjoittamista sekunnilla.
        nextSaveTime = Time.realtimeSinceStartup + 1f;
    }

    /// <summary>
    /// Lataa pelaajan aikaisemmin tallentamat asetukset.
    /// Jos tallennettua arvoa ei ole, käytetään oletusarvoa.
    /// Clamp suojaa virheellisiltä tallennusarvoilta.
    /// </summary>
    private void LoadSettings()
    {
        masterVolume = Mathf.Clamp(
            PlayerPrefs.GetInt(MasterVolumeKey, 100), 0, 100);

        musicVolume = Mathf.Clamp(
            PlayerPrefs.GetInt(MusicVolumeKey, 100), 0, 100);

        sfxVolume = Mathf.Clamp(
            PlayerPrefs.GetInt(SFXVolumeKey, 100), 0, 100);

        ambientVolume = Mathf.Clamp(
            PlayerPrefs.GetInt(AmbientVolumeKey, 100), 0, 100);

        uiVolume = Mathf.Clamp(
            PlayerPrefs.GetInt(UIVolumeKey, 100), 0, 100);
    }

    /// <summary>
    /// Kirjoittaa muuttuneet asetukset pysyvästi levylle.
    /// </summary>
    private void FlushSettings()
    {
        if (!settingsDirty)
            return;

        PlayerPrefs.Save();
        settingsDirty = false;
    }

    /// <summary>
    /// Tallentaa asetukset, kun viimeisestä muutoksesta
    /// on kulunut riittävästi aikaa.
    /// Toimii myös pelin ollessa pausella.
    /// </summary>
    private void Update()
    {
        if (settingsDirty &&
            Time.realtimeSinceStartup >= nextSaveTime)
        {
            FlushSettings();
        }
    }

    /// <summary>
    /// Varmistaa tallennuksen peliä suljettaessa.
    /// </summary>
    private void OnApplicationQuit()
    {
        FlushSettings();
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
