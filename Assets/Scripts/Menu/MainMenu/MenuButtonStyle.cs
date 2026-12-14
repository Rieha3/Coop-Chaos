// =====================================================================
// MenuButtonStyle.cs – Co-op Chaos
// Värittää MenuButtonin valitulla korostusvärillä. Lisätään MenuButton-
// prefabin juureen, jolloin jokainen nappi voi valita oman tyylinsä:
//
//   Prefab Default = napin omat värit (päävalikon napit), ei muutoksia
//   Outline        = tumma tausta, värillinen reunus ja teksti
//   Filled         = värillinen tausta ja reunus, tumma teksti
//
// Väri näkyy heti editorissa. Komeetta (NeonBorder) pysyy pinkkinä,
// ellei Override Comet Color ole päällä.
// =====================================================================

using UnityEngine;
using UnityEngine.UI;
using TMPro;

[ExecuteAlways]
[DefaultExecutionOrder(-100)]   // ajetaan ennen NeonBorderia, jotta se muistaa oikean tekstivärin
public class MenuButtonStyle : MonoBehaviour
{
    public enum Style { PrefabDefault, Outline, Filled }

    [Header("Tyyli")]
    [Tooltip("Prefab Default = ei muutoksia. Outline = tumma + värillinen reunus. Filled = värillinen tausta.")]
    public Style style = Style.PrefabDefault;

    [Tooltip("Korostusväri, esim. oranssi FFB000 (P1 / Local) tai syaani 00E5FF (P2 / Online).")]
    public Color accentColor = new Color32(0xFF, 0xB0, 0x00, 255);

    [Tooltip("Tumma taustaväri Outline-tyylissä.")]
    public Color darkColor = new Color32(0x0B, 0x02, 0x19, 255);

    [Tooltip("Tekstin väri Filled-tyylissä (tumma, jotta erottuu värillisestä taustasta).")]
    public Color filledTextColor = new Color32(0x1A, 0x0B, 0x2E, 255);

    [Header("Komeetta")]
    [Tooltip("Päällä: komeetan väri vaihdetaan alla olevaan. Pois: komeetta pysyy prefabin värisenä (pinkki).")]
    public bool overrideCometColor = false;
    public Color cometColor = Color.white;

    private void Awake()
    {
        Apply(false);
    }

    private void OnEnable()
    {
        if (!Application.isPlaying) Apply(false);
    }

#if UNITY_EDITOR
    // Inspectorin muutos: väritetään hetken päästä (Unity ei salli kaikkia muutoksia suoraan OnValidatessa)
    private void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null) Apply(true);
        };
    }
#endif

    public void Apply(bool markDirty)
    {
        if (style == Style.PrefabDefault) return;

        Image img = GetComponent<Image>();
        Outline outline = GetComponent<Outline>();
        TMP_Text text = GetComponentInChildren<TMP_Text>(true);
        NeonBorder neon = GetComponentInChildren<NeonBorder>(true);

        bool filled = style == Style.Filled;

        if (img != null) img.color = filled ? accentColor : darkColor;
        if (outline != null) outline.effectColor = accentColor;
        if (text != null) text.color = filled ? filledTextColor : accentColor;

        if (neon != null)
        {
            // Täytetyssä napissa tumma teksti ei saa muuttua pinkiksi
            neon.tintText = !filled;
            if (overrideCometColor) neon.cometColor = cometColor;

            // Pelin aikana: kerrotaan komeetalle napin uusi tekstiväri
            if (Application.isPlaying && text != null)
                neon.SetNormalTextColor(text.color);
        }

#if UNITY_EDITOR
        if (markDirty && !Application.isPlaying)
        {
            MarkDirty(img);
            MarkDirty(outline);
            MarkDirty(text);
            MarkDirty(neon);
        }
#endif
    }

#if UNITY_EDITOR
    // Kertoo Unitylle, että arvot muuttuivat, jotta ne tallentuvat sceneen / prefabiin
    private static void MarkDirty(Object o)
    {
        if (o == null) return;
        UnityEditor.EditorUtility.SetDirty(o);
        UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    }
#endif
}