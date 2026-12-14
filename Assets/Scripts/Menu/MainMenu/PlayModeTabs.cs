// =====================================================================
// PlayModeTabs.cs – Co-op Chaos
// PLAY-sivun välilehdet: LOCAL CO-OP (pinkki, P1) ja ONLINE CO-OP (syaani, P2).
// Lisää tämä skripti PlayPanel-prefabin juureen ja raahaa kentät Inspectorissa.
//
// Kun välilehti valitaan (klikkaus tai Enter):
//  - sen sisältö näytetään ja toinen piilotetaan
//  - valittu välilehti täytetään omalla värillään, toinen reunus-tyyliin
//  - paneelin reunus ja PLAY-otsikko vaihtavat väriä
//
// Välilehtinapit ovat MenuButton-prefabeja, joissa on MenuButtonStyle.
// =====================================================================

using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayModeTabs : MonoBehaviour
{
    public enum Mode { Local, Online }

    [Header("Välilehtinapit")]
    public Button localTab;
    public Button onlineTab;

    [Header("Sisällöt (yksi näkyy kerrallaan)")]
    public GameObject localContent;
    public GameObject onlineContent;

    [Header("Värit")]
    public Color localColor = new Color32(0xFF, 0x2F, 0xB3, 255);   // #FF2FB3 (P1, päävalikon pinkki)
    public Color onlineColor = new Color32(0x00, 0xE5, 0xFF, 255);  // #00E5FF (P2)

    [Header("Komeetan värit välilehdissä")]
    [Tooltip("Komeetta Local-välilehden ympärillä. Ei saa olla sama kuin Local Color, muuten ei erotu.")]
    public Color localCometColor = Color.white;
    [Tooltip("Komeetta Online-välilehden ympärillä.")]
    public Color onlineCometColor = new Color32(0xFF, 0x2F, 0xB3, 255);

    [Header("Värin mukana vaihtuvat (valinnainen)")]
    [Tooltip("Paneeli, jonka reunus vaihtaa väriä.")]
    public BorderedPanel modePanel;
    [Tooltip("PLAY-otsikko. Tyhjä = otsikon väri ei muutu.")]
    public TMP_Text title;

    [Header("Aloitus")]
    [Tooltip("Mikä välilehti on auki, kun PLAY-sivu avataan.")]
    public Mode startMode = Mode.Local;

    // Muut skriptit (esim. LEVEL SELECT) voivat lukea valitun pelitilan
    public Mode CurrentMode { get; private set; }

    private void Awake()
    {
        if (localTab != null) localTab.onClick.AddListener(() => Show(Mode.Local));
        if (onlineTab != null) onlineTab.onClick.AddListener(() => Show(Mode.Online));
    }

    // Joka kerta, kun PLAY-sivu avataan, aloitetaan oletusvälilehdestä
    private void OnEnable()
    {
        Show(startMode);
    }

    public void Show(Mode mode)
    {
        CurrentMode = mode;
        bool local = mode == Mode.Local;

        if (localContent != null) localContent.SetActive(local);
        if (onlineContent != null) onlineContent.SetActive(!local);

        StyleTab(localTab, localColor, localCometColor, local);
        StyleTab(onlineTab, onlineColor, onlineCometColor, !local);

        Color active = local ? localColor : onlineColor;

        if (modePanel != null)
        {
            modePanel.borderColor = active;
            modePanel.SetVerticesDirty();
        }

        if (title != null)
            title.color = active;
    }

    // Valittu välilehti = täytetty, toinen = reunus-tyyli, kumpikin omalla värillään
    private static void StyleTab(Button tab, Color color, Color comet, bool selected)
    {
        if (tab == null) return;

        MenuButtonStyle style = tab.GetComponent<MenuButtonStyle>();
        if (style == null) return;

        style.accentColor = color;
        style.style = selected ? MenuButtonStyle.Style.Filled : MenuButtonStyle.Style.Outline;
        style.overrideCometColor = true;
        style.cometColor = comet;
        style.Apply(false);
    }
}