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
    
    // VIDEO-asetusten PlayerPrefs-tallennusavaimet.
    private const string ResolutionWidthKey = "Settings.Video.ResolutionWidth";
    private const string ResolutionHeightKey = "Settings.Video.ResolutionHeight";
    private const string DisplayModeKey = "Settings.Video.DisplayMode";
    private const string FPSLimitKey = "Settings.Video.FPSLimit";
    private const string VSyncKey = "Settings.Video.VSync";
    private const string GraphicsQualityKey = "Settings.Video.GraphicsQuality";
    private const string MenuPerspectiveKey =
    "Settings.Video.MenuPerspective";

    // Pelaajan valitsema valikon perspektiivin seurantatapa.
    // 0 = Off
    // 1 = Mouse Tracking
    // 2 = Head Tracking
    [SerializeField]
    private MenuPerspectiveController.PerspectiveMode menuPerspective =
        MenuPerspectiveController.PerspectiveMode.MouseTracking;

    // Ilmoittaa seurantajärjestelmälle ja käyttöliittymälle
    // perspektiiviasetuksen muuttumisesta.
    public event System.Action<MenuPerspectiveController.PerspectiveMode>
        OnMenuPerspectiveChanged;

    // Viivästetyn tallennuksen hallinta.
    private bool settingsDirty;
    private float nextSaveTime;

    [Header("Audio Settings")]
    [SerializeField, Range(0, 100)] private int masterVolume = 100;
    [SerializeField, Range(0, 100)] private int musicVolume = 100;
    [SerializeField, Range(0, 100)] private int sfxVolume = 100;
    [SerializeField, Range(0, 100)] private int ambientVolume = 100;
    [SerializeField, Range(0, 100)] private int uiVolume = 100;

    [Header("Video Settings")]
    [SerializeField] private int resolutionWidth;
    [SerializeField] private int resolutionHeight;
    [SerializeField] private FullScreenMode displayMode =
    FullScreenMode.FullScreenWindow;
    [SerializeField] private int fpsLimit = 60;
    [SerializeField] private bool vSyncEnabled = true;
    [SerializeField] private int graphicsQuality = -1;
    // Projektin alkuperäinen grafiikkataso ennen
    // käyttäjän tallennettujen asetusten käyttöönottoa.
    private int defaultGraphicsQuality;

    // Ilmoittaa käyttöliittymälle VSync-asetuksen muuttumisesta.
    public event System.Action<bool> OnVSyncChanged;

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

        defaultGraphicsQuality = QualitySettings.GetQualityLevel();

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

        // Grafiikkataso, VSync ja FPS-rajoitus.
        ApplyGraphicsQuality();

        // Resoluutio ja näyttötila.
        ApplyResolution();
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
    /// Asettaa käyttäjän valitseman resoluution.
    /// Säilyttää nykyisen näyttötilan.
    /// </summary>
    public void SetResolution(int width, int height)
    {
        if (width <= 0 || height <= 0)
            return;

        resolutionWidth = width;
        resolutionHeight = height;

        ApplyResolution();
        SaveSettings();
    }

    /// <summary>
    /// Palauttaa käyttäjän valitseman resoluution.
    /// Jos valintaa ei vielä ole, palauttaa nykyisen resoluution.
    /// </summary>
    public Vector2Int GetResolution()
    {
        if (resolutionWidth <= 0 || resolutionHeight <= 0)
            return new Vector2Int(Screen.width, Screen.height);

        return new Vector2Int(resolutionWidth, resolutionHeight);
    }

    /// <summary>
    /// Ottaa valitun resoluution käyttöön
    /// muuttamatta nykyistä näyttötilaa.
    /// </summary>
    public void ApplyResolution()
    {
        if (resolutionWidth <= 0 || resolutionHeight <= 0)
            return;

        Screen.SetResolution(
            resolutionWidth,
            resolutionHeight,
            displayMode);
    }

    /// <summary>
    /// Asettaa käyttäjän valitseman näyttötilan.
    /// Säilyttää valitun resoluution.
    /// </summary>
    public void SetDisplayMode(FullScreenMode mode)
    {
        displayMode = mode;

        ApplyDisplayMode();
        SaveSettings();
    }

    /// <summary>
    /// Palauttaa käyttäjän valitseman näyttötilan.
    /// </summary>
    public FullScreenMode GetDisplayMode()
    {
        return displayMode;
    }

    /// <summary>
    /// Ottaa näyttötilan käyttöön yhdessä
    /// valitun resoluution kanssa.
    /// </summary>
    public void ApplyDisplayMode()
    {
        Vector2Int resolution = GetResolution();

        Screen.SetResolution(
            resolution.x,
            resolution.y,
            displayMode);
    }

    /// <summary>
    /// Asettaa käyttäjän valitseman FPS-rajoituksen.
    /// Arvo -1 tarkoittaa, ettei ohjelmallista
    /// FPS-rajoitusta aseteta.
    /// </summary>
    public void SetFPSLimit(int limit)
    {
        // Hyväksytään vain tuetut vaihtoehdot.
        if (limit != 30 &&
            limit != 60 &&
            limit != 120 &&
            limit != 144 &&
            limit != -1)
        {
            return;
        }

        fpsLimit = limit;

        ApplyFPSLimit();
        SaveSettings();
    }

    /// <summary>
    /// Palauttaa käyttäjän valitseman FPS-rajoituksen.
    /// </summary>
    public int GetFPSLimit()
    {
        return fpsLimit;
    }

    /// <summary>
    /// Ottaa valitun FPS-rajoituksen käyttöön.
    /// VSync voi ohittaa tämän rajoituksen.
    /// </summary>
    public void ApplyFPSLimit()
    {
        Application.targetFrameRate = fpsLimit;
    }

    /// <summary>
    /// Asettaa VSyncin käyttöön tai pois käytöstä.
    /// Säilyttää käyttäjän valitseman FPS-rajoituksen.
    /// </summary>
    public void SetVSync(bool enabled)
    {
        vSyncEnabled = enabled;

        ApplyVSync();

        // Ilmoitetaan käyttöliittymälle muutoksesta.
        OnVSyncChanged?.Invoke(vSyncEnabled);

        SaveSettings();
    }

    /// <summary>
    /// Palauttaa käyttäjän valitseman VSync-asetuksen.
    /// </summary>
    public bool GetVSync()
    {
        return vSyncEnabled;
    }

    /// <summary>
    /// Ottaa VSync-asetuksen käyttöön.
    /// 0 = VSync pois käytöstä.
    /// 1 = Synkronointi jokaiseen näytön virkistykseen.
    /// </summary>
    public void ApplyVSync()
    {
        QualitySettings.vSyncCount = vSyncEnabled ? 1 : 0;

        // Varmistetaan, että valittu FPS-rajoitus
        // on käytössä, kun VSync poistetaan käytöstä.
        ApplyFPSLimit();
    }

    /// <summary>
    /// Asettaa käyttäjän valitseman grafiikkatason.
    /// Hyväksyy vain projektissa määritellyt tasot.
    /// </summary>
    public void SetGraphicsQuality(int qualityIndex)
    {
        if (qualityIndex < 0 ||
            qualityIndex >= QualitySettings.names.Length)
        {
            return;
        }

        graphicsQuality = qualityIndex;

        ApplyGraphicsQuality();
        SaveSettings();
    }

    /// <summary>
    /// Palauttaa käyttäjän valitseman grafiikkatason.
    /// Jos valintaa ei ole, käytetään Unityn nykyistä tasoa.
    /// </summary>
    public int GetGraphicsQuality()
    {
        if (graphicsQuality < 0 ||
            graphicsQuality >= QualitySettings.names.Length)
        {
            return QualitySettings.GetQualityLevel();
        }

        return graphicsQuality;
    }

    /// <summary>
    /// Ottaa valitun grafiikkatason käyttöön.
    /// Palauttaa sen jälkeen pelaajan omat VSync-
    /// ja FPS-asetukset.
    /// </summary>
    public void ApplyGraphicsQuality()
    {
        graphicsQuality = GetGraphicsQuality();

        QualitySettings.SetQualityLevel(graphicsQuality, true);

        // Grafiikkatason vaihtaminen voi muuttaa VSynciä.
        // Palautetaan siksi pelaajan omat asetukset.
        ApplyVSync();
    }

    /// <summary>
    /// Asettaa valikon perspektiivin seurantatavan,
    /// tallentaa asetuksen ja ilmoittaa muutoksesta.
    /// </summary>
    public void SetMenuPerspective(
        MenuPerspectiveController.PerspectiveMode mode)
    {
        // Hyväksytään vain tuetut seurantatilat.
        if (!System.Enum.IsDefined(
            typeof(MenuPerspectiveController.PerspectiveMode), mode))
            return;

        // Vältetään tarpeettomat uudelleenaktivoinnit.
        if (menuPerspective == mode)
            return;

        menuPerspective = mode;

        // Tallennetaan muuttunut asetus.
        SaveSettings();

        // Ilmoitetaan muutoksesta kuuntelijoille.
        OnMenuPerspectiveChanged?.Invoke(menuPerspective);
    }

    /// <summary>
    /// Palauttaa pelaajan nykyisen perspektiiviasetuksen.
    /// </summary>
    public MenuPerspectiveController.PerspectiveMode GetMenuPerspective()
    {
        return menuPerspective;
    }

    /// <summary>
    /// Palauttaa kaikki toteutetut käyttäjäasetukset
    /// oletusarvoihinsa ja tallentaa ne pysyvästi.
    /// </summary>
    public void ResetDefaults()
    {
        // AUDIO-asetukset.
        masterVolume = 100;
        musicVolume = 100;
        sfxVolume = 100;
        ambientVolume = 100;
        uiVolume = 100;

        // VIDEO-asetukset.
        resolutionWidth = Screen.currentResolution.width;
        resolutionHeight = Screen.currentResolution.height;

        displayMode = FullScreenMode.FullScreenWindow;
        fpsLimit = 60;
        vSyncEnabled = true;
        graphicsQuality = defaultGraphicsQuality;

        // Palautetaan valikon perspektiivin oletusasetus.
        // Sammuttaa samalla mahdollisesti aktiivisen Head Trackingin.
        SetMenuPerspective(
            MenuPerspectiveController.PerspectiveMode.MouseTracking);
            
        // CONTROLS-asetukset lisätään myöhemmin.

        // Otetaan palautetut asetukset käyttöön.
        ApplyAudioSettings();
        ApplyGraphicsQuality();
        ApplyResolution();

        // Tallennetaan asetukset välittömästi.
        SaveSettings();
        FlushSettings();

        // Ilmoitetaan käyttöliittymälle asetusten palautuksesta.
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

        // Tallennetaan VIDEO-asetukset.
        PlayerPrefs.SetInt(ResolutionWidthKey, resolutionWidth);
        PlayerPrefs.SetInt(ResolutionHeightKey, resolutionHeight);
        PlayerPrefs.SetInt(DisplayModeKey, (int)displayMode);
        PlayerPrefs.SetInt(FPSLimitKey, fpsLimit);
        PlayerPrefs.SetInt(VSyncKey, vSyncEnabled ? 1 : 0);
        PlayerPrefs.SetInt(GraphicsQualityKey, graphicsQuality);

        // Tallennetaan valikon perspektiivin seurantatapa.
        PlayerPrefs.SetInt(
            MenuPerspectiveKey,
            (int)menuPerspective);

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

        // Ladataan tallennettu resoluutio.
        // Oletuksena käytetään näytön nykyistä resoluutiota.
        resolutionWidth = PlayerPrefs.GetInt(
            ResolutionWidthKey, Screen.currentResolution.width);

        resolutionHeight = PlayerPrefs.GetInt(
            ResolutionHeightKey, Screen.currentResolution.height);

        // Virheellisen resoluution varalta palautetaan oletusarvot.
        if (resolutionWidth <= 0 || resolutionHeight <= 0)
        {
            resolutionWidth = Screen.currentResolution.width;
            resolutionHeight = Screen.currentResolution.height;
        }

        // Ladataan näyttötila.
        displayMode = (FullScreenMode)PlayerPrefs.GetInt(
            DisplayModeKey, (int)FullScreenMode.FullScreenWindow);

        // Hyväksytään vain käyttöliittymän tukemat näyttötilat.
        if (displayMode != FullScreenMode.ExclusiveFullScreen &&
            displayMode != FullScreenMode.FullScreenWindow &&
            displayMode != FullScreenMode.Windowed)
        {
            displayMode = FullScreenMode.FullScreenWindow;
        }

        // Ladataan FPS-rajoitus.
        fpsLimit = PlayerPrefs.GetInt(FPSLimitKey, 60);

        // Virheellisen FPS-arvon varalta käytetään oletusarvoa.
        if (fpsLimit != 30 &&
            fpsLimit != 60 &&
            fpsLimit != 120 &&
            fpsLimit != 144 &&
            fpsLimit != -1)
        {
            fpsLimit = 60;
        }

        // Ladataan VSync-asetus.
        vSyncEnabled = PlayerPrefs.GetInt(VSyncKey, 1) != 0;

        // Ladataan grafiikkataso.
        graphicsQuality = PlayerPrefs.GetInt(GraphicsQualityKey, -1);

        // Tarkistetaan, että grafiikkataso on edelleen olemassa.
        if (graphicsQuality < 0 ||
            graphicsQuality >= QualitySettings.names.Length)
        {
            graphicsQuality = QualitySettings.GetQualityLevel();
        }

        // Ladataan tallennettu perspektiiviasetus.
        // Oletusarvona käytetään Mouse Trackingia.
        int savedPerspective = PlayerPrefs.GetInt(
            MenuPerspectiveKey,
            (int)MenuPerspectiveController.PerspectiveMode.MouseTracking);

        // Tarkistetaan tallennetun arvon kelvollisuus.
        if (System.Enum.IsDefined(
            typeof(MenuPerspectiveController.PerspectiveMode),
            savedPerspective))
        {
            menuPerspective =
                (MenuPerspectiveController.PerspectiveMode)savedPerspective;
        }
        else
        {
            menuPerspective =
                MenuPerspectiveController.PerspectiveMode.MouseTracking;
        }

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
