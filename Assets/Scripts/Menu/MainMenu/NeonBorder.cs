// =====================================================================
// NeonBorder.cs – Co-op Chaos
// Neonvärinen "komeetta", joka kiertää napin reunaa, kun nappi on valittuna
// (hiiri, nuolinäppäimet tai peliohjain). Häntä haalistuu loppua kohti,
// ja viivan ympärillä on pehmeä hehku. Napin teksti vaihtuu samalla
// komeetan väriseksi (Tint Text, voi kytkeä pois).
//
// KÄYTTÖ (MenuButton-prefabissa):
// 1. Luo napin alle tyhjä lapsiobjekti nimeltä "NeonBorder".
// 2. Rect Transform: venytä koko napin kokoiseksi (stretch-stretch, kaikki 0).
// 3. Add Component → Neon Border.
// 4. Pidä NeonBorder napin viimeisenä lapsena, jotta se piirtyy päällimmäiseksi.
//
// Skripti etsii napin (Button) automaattisesti yläpuolelta.
// Toimii WebGL:ssä: tavallista UI-grafiikkaa, ei erikoisshaderia.
// =====================================================================

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(CanvasRenderer))]
public class NeonBorder : MaskableGraphic
{
    [Header("Milloin näkyy")]
    [Tooltip("Päällä: komeetta näkyy vain, kun nappi on valittuna. Pois: kiertää koko ajan (testaukseen).")]
    public bool onlyWhenSelected = true;

    [Tooltip("Kuinka nopeasti komeetta syttyy ja sammuu.")]
    [Min(0.1f)] public float fadeSpeed = 6f;

    [Header("Komeetta")]
    [Tooltip("Komeetan väri.")]
    public Color cometColor = new Color32(0xFF, 0x2F, 0xB3, 255);   // #FF2FB3

    [Tooltip("Kuinka paljon komeetan kärki vaalenee kohti valkoista (0 = ei lainkaan).")]
    [Range(0f, 1f)] public float headWhiteness = 0.5f;

    [Tooltip("Montako komeettaa kiertää yhtä aikaa (tasaisin välein).")]
    [Range(1, 4)] public int cometCount = 1;

    [Tooltip("Kierrosta sekunnissa. 0.5 = yksi kierros kahdessa sekunnissa.")]
    public float lapsPerSecond = 0.6f;

    [Tooltip("Hännän pituus osuutena koko reunasta (0.3 = 30 %).")]
    [Range(0.05f, 0.9f)] public float tailLength = 0.3f;

    [Header("Viiva ja hehku")]
    [Tooltip("Komeetan viivan paksuus pikseleinä.")]
    [Min(0.5f)] public float lineWidth = 3f;

    [Tooltip("Hehkun leveys viivan molemmin puolin pikseleinä. 0 = ei hehkua.")]
    [Min(0f)] public float glowWidth = 8f;

    [Tooltip("Hehkun voimakkuus.")]
    [Range(0f, 1f)] public float glowStrength = 0.5f;

    [Tooltip("Kuinka paljon napin reunan ulkopuolella komeetta kulkee (px). " +
             "1.5 osuu Outline-komponentin 3 px reunuksen keskelle.")]
    public float pathOffset = 1.5f;

    [Tooltip("Palojen pituus, joista häntä rakennetaan. Pienempi = sileämpi, raskaampi.")]
    [Range(1f, 10f)] public float segmentLength = 3f;

    [Header("Teksti")]
    [Tooltip("Päällä: napin teksti vaihtuu valittuna komeetan väriseksi (tai alla olevaan väriin).")]
    public bool tintText = true;

    [Tooltip("Napin teksti. Tyhjä = haetaan automaattisesti napin sisältä.")]
    public TMP_Text buttonText;

    [Tooltip("Tekstin väri valittuna. Alpha 0 = käytetään komeetan väriä.")]
    public Color selectedTextColor = new Color(1f, 1f, 1f, 0f);

    private Selectable selectable;
    private float intensity;
    private Color normalTextColor;
    private float lastTextMix = -1f;

    // ------------------------------------------------------------------
    // Alustus
    // ------------------------------------------------------------------
    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;   // komeetta ei saa estää napin klikkausta
        selectable = GetComponentInParent<Selectable>();

        if (buttonText == null && selectable != null)
            buttonText = selectable.GetComponentInChildren<TMP_Text>();

        // Muistetaan tekstin normaali väri (Vertex Color), johon palataan
        if (buttonText != null)
            normalTextColor = buttonText.color;
    }

#if UNITY_EDITOR
    protected override void Reset()
    {
        base.Reset();
        raycastTarget = false;
    }

    protected override void OnValidate()
    {
        base.OnValidate();
        SetVerticesDirty();
    }
#endif

    protected override void OnDisable()
    {
        // Kun paneeli piilotetaan, komeetta sammuu heti
        intensity = 0f;
        UpdateTextColor();
        base.OnDisable();
    }

    // ------------------------------------------------------------------
    // Joka ruutu: onko nappi valittuna → syttyy / sammuu
    // ------------------------------------------------------------------
    private void Update()
    {
        if (!Application.isPlaying) return;

        bool active = !onlyWhenSelected || IsSelected();
        float previous = intensity;

        // unscaledDeltaTime: toimii myös, kun peli on pausella (taukovalikko)
        intensity = Mathf.MoveTowards(intensity, active ? 1f : 0f, Time.unscaledDeltaTime * fadeSpeed);

        // Piirretään uudelleen vain, kun komeetta näkyy tai juuri sammui
        if (intensity > 0f || previous > 0f)
            SetVerticesDirty();

        UpdateTextColor();
    }

    // Kun napin perusväri vaihtuu kesken pelin (esim. välilehti valitaan),
    // MenuButtonStyle kertoo uuden värin tällä, jotta teksti palaa oikeaan väriin.
    public void SetNormalTextColor(Color c)
    {
        normalTextColor = c;
        lastTextMix = -1f;
        UpdateTextColor();
    }

    // Liukuu tekstin normaalivärin ja korostusvärin välillä samassa tahdissa kuin komeetta
    private void UpdateTextColor()
    {
        if (!tintText || buttonText == null || !Application.isPlaying) return;
        if (Mathf.Approximately(intensity, lastTextMix)) return;

        lastTextMix = intensity;
        Color target = selectedTextColor.a > 0f ? selectedTextColor : cometColor;
        buttonText.color = Color.Lerp(normalTextColor, target, intensity);
    }

    private bool IsSelected()
    {
        EventSystem es = EventSystem.current;
        return es != null && selectable != null && es.currentSelectedGameObject == selectable.gameObject;
    }

    // ------------------------------------------------------------------
    // Piirto
    // ------------------------------------------------------------------
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (intensity <= 0f) return;

        Rect r = rectTransform.rect;
        float x0 = r.xMin - pathOffset, x1 = r.xMax + pathOffset;
        float y0 = r.yMin - pathOffset, y1 = r.yMax + pathOffset;
        float w = x1 - x0, h = y1 - y0;
        float perimeter = 2f * (w + h);
        if (perimeter <= 0f) return;

        float tail = Mathf.Max(segmentLength, tailLength * perimeter);
        int steps = Mathf.CeilToInt(tail / segmentLength);
        float headBase = Time.unscaledTime * lapsPerSecond * perimeter;

        // Kaksi kierrosta: ensin hehku, sitten viiva sen päälle
        for (int pass = 0; pass < 2; pass++)
        {
            for (int c = 0; c < cometCount; c++)
            {
                float head = headBase + c * perimeter / cometCount;

                for (int i = 0; i <= steps; i++)
                {
                    float s = i * segmentLength;
                    if (s > tail) break;

                    float f = 1f - s / tail;          // 1 = kärki, 0 = hännän pää
                    float a = f * f * intensity;
                    if (a <= 0.003f) continue;

                    PointAt(head - s, x0, y0, w, h, perimeter, out Vector2 p, out Vector2 t, out Vector2 n);

                    Color col = Color.Lerp(cometColor, Color.white, headWhiteness * Mathf.Pow(f, 8f));
                    col.a = cometColor.a * a;
                    col *= color;   // Graphicin oma Color (pidä valkoisena)

                    if (pass == 0) AddGlow(vh, p, t, n, col);
                    else AddCore(vh, p, t, n, col);
                }
            }
        }
    }

    // Piste reunalla etäisyydellä d vasemmasta yläkulmasta myötäpäivään.
    // t = kulkusuunta, n = suunta ulospäin.
    private static void PointAt(float d, float x0, float y0, float w, float h, float perimeter,
                                out Vector2 p, out Vector2 t, out Vector2 n)
    {
        d = ((d % perimeter) + perimeter) % perimeter;
        float x1 = x0 + w, y1 = y0 + h;

        if (d < w) { p = new Vector2(x0 + d, y1); t = Vector2.right; n = Vector2.up; return; }
        d -= w;
        if (d < h) { p = new Vector2(x1, y1 - d); t = Vector2.down; n = Vector2.right; return; }
        d -= h;
        if (d < w) { p = new Vector2(x1 - d, y0); t = Vector2.left; n = Vector2.down; return; }
        d -= w;
        p = new Vector2(x0, y0 + d); t = Vector2.up; n = Vector2.left;
    }

    private void AddCore(VertexHelper vh, Vector2 p, Vector2 t, Vector2 n, Color c)
    {
        float halfLen = segmentLength * 0.5f;   // palat vierekkäin, ei päällekkäin
        float halfW = lineWidth * 0.5f;

        AddQuad(vh,
            p - t * halfLen - n * halfW, p - t * halfLen + n * halfW,
            p + t * halfLen + n * halfW, p + t * halfLen - n * halfW,
            c, c, c, c);
    }

    private void AddGlow(VertexHelper vh, Vector2 p, Vector2 t, Vector2 n, Color c)
    {
        if (glowWidth <= 0f || glowStrength <= 0f) return;

        float halfLen = segmentLength * 0.5f;   // palat vierekkäin, ei päällekkäin
        float halfW = lineWidth * 0.5f;
        float outer = halfW + glowWidth;

        Color inner = c; inner.a *= glowStrength;
        Color clear = inner; clear.a = 0f;

        // Ulkopuoli ja sisäpuoli: kirkas viivan vieressä, häipyy reunaa kohti
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 a = n * (halfW * side);
            Vector2 b = n * (outer * side);

            AddQuad(vh,
                p - t * halfLen + a, p - t * halfLen + b,
                p + t * halfLen + b, p + t * halfLen + a,
                inner, clear, clear, inner);
        }
    }

    private static void AddQuad(VertexHelper vh, Vector2 v0, Vector2 v1, Vector2 v2, Vector2 v3,
                                Color c0, Color c1, Color c2, Color c3)
    {
        int i = vh.currentVertCount;
        vh.AddVert(v0, c0, Vector4.zero);
        vh.AddVert(v1, c1, Vector4.zero);
        vh.AddVert(v2, c2, Vector4.zero);
        vh.AddVert(v3, c3, Vector4.zero);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i + 2, i + 3, i);
    }
}