using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Soittaa valikon UI-äänet AudioManagerin kautta.
///
/// Liitä YKSI kappale napit sisältävään paneeliin (esim. ButtonContainer).
/// Script hoitaa kaikki sen alla olevat napit:
/// - Select-ääni: aina kun valinta siirtyy napille (hiiri, nuolet/WASD tai gamepad)
/// - Click-ääni: kun nappia painetaan
///
/// Toimii sekä main menussa että pause menussa. Tyhjä ääninimi = ei ääntä.
/// Äänen pitää olla AudioManagerin UI Sounds -listassa (Audio Name, isot/pienet kirjaimet merkitsevät).
///
/// Yksittäiselle napille voi antaa oman äänen "Overrides"-listassa.
/// Tyhjä kenttä overridessa = käytetään paneelin yhteistä ääntä.
/// </summary>
public class MenuButtonSounds : MonoBehaviour
{
    [System.Serializable]
    public class SoundOverride
    {
        [Tooltip("Nappi (tai muu valittava elementti, esim. Slider) jolle ääni määritellään.")]
        public Selectable target;

        [Tooltip("Oma Select-ääni tälle napille. Tyhjä = paneelin yhteinen ääni.")]
        public string selectSoundName = "";

        [Tooltip("Oma Click-ääni tälle napille. Tyhjä = paneelin yhteinen ääni.")]
        public string clickSoundName = "";

        [Tooltip("Päällä: tälle napille ei soi Select-ääntä lainkaan.")]
        public bool muteSelect = false;

        [Tooltip("Päällä: tälle napille ei soi Click-ääntä lainkaan.")]
        public bool muteClick = false;
    }

    [Header("Yhteiset äänet (AudioManagerin UI Sounds -lista)")]
    [Tooltip("Soi kun valinta siirtyy napille. Tyhjä = ei ääntä.")]
    [SerializeField] private string selectSoundName = "";

    [Tooltip("Soi kun nappia painetaan. Tyhjä = ei ääntä.")]
    [SerializeField] private string clickSoundName = "";

    [Header("Napkohtaiset äänet (valinnainen)")]
    [Tooltip("Lisää tähän vain napit, joille haluat poiketa yhteisistä äänistä.")]
    [SerializeField] private List<SoundOverride> overrides = new List<SoundOverride>();

    [Header("Asetukset")]
    [Tooltip("Valikon avautuessa ensimmäinen automaattinen valinta ei soita ääntä " +
             "tämän ajan (sekuntia) sisällä.")]
    [SerializeField] private float ignoreSelectionAfterEnable = 0.15f;

    [Header("Vianetsintä")]
    [Tooltip("Päällä: kirjoittaa Consoleen, mitkä napit rekisteröitiin ja mikä ääni soitetaan. " +
             "Laita pois, kun kaikki toimii.")]
    [SerializeField] private bool debugLog = false;

    private readonly List<Button> buttons = new List<Button>();
    private readonly Dictionary<Button, UnityAction> clickHandlers = new Dictionary<Button, UnityAction>();
    private readonly Dictionary<GameObject, SoundOverride> overrideLookup = new Dictionary<GameObject, SoundOverride>();

    private GameObject lastSelected;
    private float ignoreUntil;

    private void OnEnable()
    {
        // Napkohtaiset äänet nopeaan hakuun
        overrideLookup.Clear();
        foreach (SoundOverride o in overrides)
        {
            if (o != null && o.target != null)
                overrideLookup[o.target.gameObject] = o;
        }

        // Rekisteröidään klikkaus kaikille paneelin napeille (myös piilotetuille).
        // Jos nappeja lisätään ajon aikana, paneeli pitää kytkeä pois ja takaisin päälle.
        buttons.Clear();
        clickHandlers.Clear();
        GetComponentsInChildren<Button>(true, buttons);

        foreach (Button b in buttons)
        {
            Button captured = b;
            UnityAction handler = () => PlayClick(captured);
            b.onClick.AddListener(handler);
            clickHandlers[b] = handler;
        }

        // Valikon avautuessa tehtävä automaattinen valinta ei saa soida
        ignoreUntil = Time.unscaledTime + ignoreSelectionAfterEnable;

        lastSelected = EventSystem.current != null
            ? EventSystem.current.currentSelectedGameObject
            : null;

        if (debugLog)
        {
            Debug.Log($"[MenuButtonSounds] {name}: {buttons.Count} nappia rekisteröity. " +
                      $"Select='{selectSoundName}', Click='{clickSoundName}', overrides={overrides.Count}", this);
        }
    }

    private void OnDisable()
    {
        foreach (KeyValuePair<Button, UnityAction> pair in clickHandlers)
        {
            if (pair.Key != null) pair.Key.onClick.RemoveListener(pair.Value);
        }

        clickHandlers.Clear();
        buttons.Clear();
        overrideLookup.Clear();
    }

    private void Update()
    {
        EventSystem es = EventSystem.current;
        if (es == null) return;

        GameObject current = es.currentSelectedGameObject;

        // Valinnan hetkellinen katoaminen ei ole uusi valinta
        // (esim. MenuSelectionKeeper palauttaa saman napin heti takaisin).
        if (current == null || current == lastSelected) return;

        lastSelected = current;

        if (Time.unscaledTime < ignoreUntil) return;

        // Soitetaan ääni vain tämän paneelin omille elementeille
        if (!current.transform.IsChildOf(transform)) return;

        Play(SelectNameFor(current));
    }

    private void PlayClick(Button button)
    {
        if (button == null) return;

        string soundName = ClickNameFor(button.gameObject);

        if (debugLog)
            Debug.Log($"[MenuButtonSounds] Klikattu: {button.name}, click-ääni '{soundName}'", this);

        Play(soundName);
    }

    private string SelectNameFor(GameObject target)
    {
        if (overrideLookup.TryGetValue(target, out SoundOverride o))
        {
            if (o.muteSelect) return "";
            if (!string.IsNullOrEmpty(o.selectSoundName)) return o.selectSoundName;
        }

        return selectSoundName;
    }

    private string ClickNameFor(GameObject target)
    {
        if (overrideLookup.TryGetValue(target, out SoundOverride o))
        {
            if (o.muteClick) return "";
            if (!string.IsNullOrEmpty(o.clickSoundName)) return o.clickSoundName;
        }

        return clickSoundName;
    }

    private void Play(string soundName)
    {
        if (string.IsNullOrEmpty(soundName)) return;

        if (AudioManager.Instance == null)
        {
            if (debugLog)
                Debug.LogWarning("[MenuButtonSounds] AudioManager.Instance puuttuu, ääntä ei soiteta.", this);
            return;
        }

        if (debugLog)
            Debug.Log($"[MenuButtonSounds] Soitetaan UI-ääni '{soundName}'", this);

        AudioManager.Instance.PlayUI(soundName);
    }
}