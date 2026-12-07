using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Kimaltavia jalokiviä / timantteja tekstin reunoilla.
///
/// Liitä samaan objektiin kuin TMPMenuHoverEffect (nappi) tai mihin tahansa TMP-tekstiin (otsikko).
/// Toimii millä tahansa värillä: valitse sävyt Colors-listasta.
/// Valon suunta vaikuttaa siihen, missä kimalluksia syntyy ja kuinka kirkkaita ne ovat:
/// valoa kohti olevat reunat kimaltavat eniten.
///
/// Valon suunta (kulma): 0 = oikealta, 90 = ylhäältä, 180 = vasemmalta, 270 = alhaalta, 135 = vasen yläkulma.
/// </summary>
public class MenuSparkles : MonoBehaviour
{
    // Yhteinen valon suunta koko valikolle (asetetaan MenuLightDirection-komponentilla)
    public static float GlobalLightAngle = 135f;

    private class Sparkle
    {
        public RectTransform rt;
        public Image img;
        public float t;
        public float life;
        public float size;
        public float rot;
        public float rotSpeed;
        public float lightBrightness;
        public Color color;
    }

    private struct Edge
    {
        public Vector2 a;
        public Vector2 b;
        public Vector2 normal;
    }

    [Header("References")]
    [Tooltip("Teksti, jonka reunoille kimallukset tulevat. Tyhjä = haetaan automaattisesti.")]
    [SerializeField] private TMP_Text text;

    [Header("Milloin")]
    [Tooltip("Päällä: kimallus näkyy vain, kun nappi on valittuna. Pois: kimaltaa jatkuvasti (esim. otsikko).")]
    [SerializeField] private bool onlyWhenSelected = true;
    [Tooltip("Kuinka nopeasti kimallus tulee näkyviin ja häipyy.")]
    [SerializeField] private float fadeSpeed = 8f;

    [Header("Kimallukset")]
    [Tooltip("Montako kimallusta on yhtä aikaa käytössä.")]
    [Range(1, 40)][SerializeField] private int sparkleCount = 8;
    [Tooltip("Omat jalokivi- tai timanttikuvat (Sprite). Tyhjä = käytetään valmista nelisakaraista tähteä. " +
             "Käytä valkoista tai vaaleaa kuvaa, jolloin Colors-lista värjää sen. Texture Type: Sprite (2D and UI).")]
    [SerializeField] private Sprite[] gemSprites;
    [Tooltip("Kimallusten sävyt. Jokaiselle valitaan satunnaisesti yksi. Esim. kulta, hopea, punainen rubiini.")]
    [SerializeField] private Color[] colors = { new Color(1f, 0.9f, 0.6f, 1f) };
    [Tooltip("Valinnainen materiaali (esim. additiivinen), jos haluat vielä hehkuvamman vaikutelman.")]
    [SerializeField] private Material sparkleMaterial;
    [Tooltip("Kimallusten koko (min, max) pikseleinä.")]
    [SerializeField] private Vector2 sizeRange = new Vector2(10f, 24f);
    [Tooltip("Yhden kimalluksen kesto sekunteina (min, max).")]
    [SerializeField] private Vector2 lifetimeRange = new Vector2(0.6f, 1.4f);
    [Tooltip("Suurin tauko ennen uutta kimallusta (sekuntia).")]
    [Range(0f, 2f)][SerializeField] private float maxDelay = 0.8f;
    [Tooltip("Pyörimisnopeus (astetta sekunnissa).")]
    [SerializeField] private float rotationSpeed = 40f;
    [Tooltip("Kuinka kauas tekstin reunasta kimallukset asettuvat (pikseleinä).")]
    [SerializeField] private float edgeOffset = 4f;

    [Header("Loisto")]
    [Tooltip("Kimallusten voimakkuus. 1 = normaali, 2 = hyvin kirkas (värit vaalenevat kohti valkoista).")]
    [Range(0f, 2f)][SerializeField] private float brightness = 1f;

    [Header("Valo")]
    [Tooltip("Päällä: käytetään koko valikon yhteistä valon suuntaa (MenuLightDirection). " +
             "Pois: käytetään tämän elementin omaa kulmaa.")]
    [SerializeField] private bool useGlobalLight = true;
    [Tooltip("Oma valon suunta (0 = oikealta, 90 = ylhäältä, 180 = vasemmalta, 270 = alhaalta).")]
    [Range(0f, 360f)][SerializeField] private float localLightAngle = 135f;
    [Tooltip("Valinnainen: objekti (esim. UI-merkki), jonka suunnasta valo tulee. Ohittaa kulman.")]
    [SerializeField] private Transform lightSource;
    [Tooltip("Kuinka paljon valon suunta vaikuttaa (0 = ei lainkaan, 1 = täysin). " +
             "Valoa vasten olevat reunat kimaltavat enemmän, varjon puolella olevat vähemmän.")]
    [Range(0f, 1f)][SerializeField] private float lightInfluence = 0.7f;
    [Tooltip("Kuinka terävästi valon suunta rajautuu. Suurempi = kimallus keskittyy tiukemmin valon puolelle.")]
    [Range(0.5f, 4f)][SerializeField] private float lightSharpness = 1.5f;

    private Selectable selectable;
    private RectTransform container;
    private readonly List<Sparkle> sparkles = new List<Sparkle>();
    private readonly List<Edge> edges = new List<Edge>();
    private Vector2 edgesCenter;
    private string cachedText;
    private float intensity;
    private bool visible;

    private static Sprite defaultSprite;

    private void Awake()
    {
        if (text == null)
            text = GetComponentInChildren<TMP_Text>();

        if (text == null)
            text = GetComponent<TMP_Text>();

        selectable = GetComponentInParent<Selectable>();
    }

    private void OnEnable()
    {
        if (text == null) return;

        EnsureCreated();
        RebuildEdges();

        intensity = 0f;
        visible = false;
        HideAll();
    }

    private void OnDisable()
    {
        intensity = 0f;
        visible = false;
        HideAll();
    }

    private void Update()
    {
        if (text == null || container == null) return;

        bool active = !onlyWhenSelected || IsSelected();
        float dt = Time.unscaledDeltaTime;

        intensity = Mathf.MoveTowards(intensity, active ? 1f : 0f, dt * fadeSpeed);

        if (intensity <= 0f)
        {
            if (visible)
            {
                visible = false;
                HideAll();
            }
            return;
        }

        if (!visible)
        {
            visible = true;
            RebuildEdges();
            foreach (Sparkle s in sparkles) Respawn(s, true);
        }
        else if (text.text != cachedText)
        {
            // Teksti vaihtui (esim. kielen vaihto): lasketaan reunat uudelleen
            RebuildEdges();
        }

        foreach (Sparkle s in sparkles)
            Tick(s, dt);
    }

    private bool IsSelected()
    {
        EventSystem es = EventSystem.current;

        return es != null &&
               selectable != null &&
               es.currentSelectedGameObject == selectable.gameObject;
    }

    // ---------- LUONTI ----------

    private void EnsureCreated()
    {
        if (container != null) return;

        GameObject go = new GameObject("Sparkles", typeof(RectTransform));
        go.layer = gameObject.layer;

        container = go.GetComponent<RectTransform>();
        container.SetParent(text.transform, false);
        container.anchorMin = container.anchorMax = new Vector2(0.5f, 0.5f);
        container.sizeDelta = Vector2.zero;
        container.localPosition = Vector3.zero;
        container.localScale = Vector3.one;

        // Layout Group ei saa järjestellä kimalluksia
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.ignoreLayout = true;

        for (int i = 0; i < sparkleCount; i++)
        {
            GameObject sg = new GameObject("Sparkle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            sg.layer = gameObject.layer;

            Image img = sg.GetComponent<Image>();
            img.raycastTarget = false;
            img.enabled = false;

            if (sparkleMaterial != null)
                img.material = sparkleMaterial;

            RectTransform rt = sg.GetComponent<RectTransform>();
            rt.SetParent(container, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);

            sparkles.Add(new Sparkle { rt = rt, img = img });
        }
    }

    // Kerää tekstin kirjainten ylä- ja alareunat sekä ensimmäisen ja viimeisen kirjaimen sivut
    private void RebuildEdges()
    {
        edges.Clear();
        if (text == null) return;

        text.ForceMeshUpdate();
        cachedText = text.text;

        TMP_TextInfo info = text.textInfo;
        int first = -1;
        int last = -1;

        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo ci = info.characterInfo[i];
            if (!ci.isVisible) continue;

            if (first < 0) first = i;
            last = i;

            edges.Add(new Edge { a = ci.topLeft, b = ci.topRight, normal = Vector2.up });
            edges.Add(new Edge { a = ci.bottomLeft, b = ci.bottomRight, normal = Vector2.down });
        }

        if (first >= 0)
        {
            TMP_CharacterInfo f = info.characterInfo[first];
            TMP_CharacterInfo l = info.characterInfo[last];

            edges.Add(new Edge { a = f.bottomLeft, b = f.topLeft, normal = Vector2.left });
            edges.Add(new Edge { a = l.bottomRight, b = l.topRight, normal = Vector2.right });
        }

        // Tekstin keskipiste (apuna "ulospäin"-suunnan laskemiseen)
        if (edges.Count > 0)
        {
            Vector2 min = edges[0].a;
            Vector2 max = edges[0].a;

            foreach (Edge e in edges)
            {
                min = Vector2.Min(min, Vector2.Min(e.a, e.b));
                max = Vector2.Max(max, Vector2.Max(e.a, e.b));
            }

            edgesCenter = (min + max) * 0.5f;
        }
        else
        {
            edgesCenter = Vector2.zero;
        }
    }

    // ---------- VALO ----------

    private Vector2 LightDirection()
    {
        if (lightSource != null)
        {
            Vector2 d = (Vector2)(lightSource.position - transform.position);
            if (d.sqrMagnitude > 0.0001f) return d.normalized;
        }

        float angle = (useGlobalLight ? GlobalLightAngle : localLightAngle) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    // Valitsee reunalta pisteen. Kun valolla on vaikutusta, arvotaan useampi ehdokas
    // ja valitaan se, joka on käännetty eniten valoa kohti.
    private void PickPoint(out Vector2 pos, out float lightFactor)
    {
        pos = edgesCenter;
        lightFactor = 0.5f;

        if (edges.Count == 0) return;

        Vector2 lightDir = LightDirection();
        int tries = lightInfluence > 0.01f ? 3 : 1;
        float best = -1f;

        for (int i = 0; i < tries; i++)
        {
            Edge e = edges[Random.Range(0, edges.Count)];
            Vector2 p = Vector2.Lerp(e.a, e.b, Random.value);

            Vector2 outward = (p - edgesCenter);
            outward = outward.sqrMagnitude > 0.0001f ? outward.normalized : e.normal;

            Vector2 n = (e.normal + outward * 0.5f).normalized;

            float facing = Mathf.Clamp01(Vector2.Dot(n, lightDir) * 0.5f + 0.5f);
            facing = Mathf.Pow(facing, lightSharpness);

            if (facing > best)
            {
                best = facing;
                lightFactor = facing;
                pos = p + n * edgeOffset;
            }
        }
    }

    // ---------- KIMALLUKSET ----------

    private void Respawn(Sparkle s, bool initial)
    {
        PickPoint(out Vector2 pos, out float lf);

        s.rt.localPosition = new Vector3(pos.x, pos.y, 0f);

        s.life = Random.Range(lifetimeRange.x, lifetimeRange.y);

        // Alussa porrastetaan käynnistys, jotta kaikki eivät välähdä yhtä aikaa
        s.t = -Random.Range(0f, initial ? maxDelay + 0.5f : maxDelay);

        // Valoa kohti olevat reunat saavat isomman ja kirkkaamman kimalluksen
        s.size = Random.Range(sizeRange.x, sizeRange.y) * Mathf.Lerp(1f - 0.5f * lightInfluence, 1f, lf);
        s.lightBrightness = Mathf.Lerp(1f - 0.8f * lightInfluence, 1f, lf);

        s.rot = Random.Range(0f, 360f);
        s.rotSpeed = Random.Range(-1f, 1f) * rotationSpeed;

        s.color = (colors != null && colors.Length > 0)
            ? colors[Random.Range(0, colors.Length)]
            : Color.white;

        s.img.sprite = (gemSprites != null && gemSprites.Length > 0)
            ? gemSprites[Random.Range(0, gemSprites.Length)]
            : GetDefaultSprite();

        s.rt.sizeDelta = new Vector2(s.size, s.size);
    }

    private void Tick(Sparkle s, float dt)
    {
        s.t += dt;

        if (s.t < 0f)
        {
            s.img.enabled = false;
            return;
        }

        float p = s.t / s.life;

        if (p >= 1f)
        {
            Respawn(s, false);
            s.img.enabled = false;
            return;
        }

        s.img.enabled = true;

        // Pehmeä sisään- ja uloshäivytys
        float env = Mathf.Sin(p * Mathf.PI);
        env *= env;

        // Pieni tuikkiminen päälle
        float twinkle = 0.75f + 0.25f * Mathf.Sin(s.t * 18f + s.rot);

        Color c = s.color;

        // Yli 1:n voimakkuus vaalentaa väriä kohti valkoista (kirkas "loiste")
        if (brightness > 1f)
            c = Color.Lerp(c, Color.white, Mathf.Clamp01((brightness - 1f) * 0.5f));

        c.a = Mathf.Clamp01(env * twinkle * s.lightBrightness * brightness * intensity) * s.color.a;
        s.img.color = c;

        float scale = Mathf.Lerp(0.3f, 1f, env) * (0.8f + 0.2f * brightness);
        s.rt.localScale = Vector3.one * scale;

        s.rot += s.rotSpeed * dt;
        s.rt.localRotation = Quaternion.Euler(0f, 0f, s.rot);
    }

    private void HideAll()
    {
        foreach (Sparkle s in sparkles)
        {
            if (s.img != null) s.img.enabled = false;
        }
    }

    // Valmis nelisakarainen tähti, jos omaa kuvaa ei ole annettu
    private static Sprite GetDefaultSprite()
    {
        if (defaultSprite != null) return defaultSprite;

        const int n = 64;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        Color32[] px = new Color32[n * n];

        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f;
                float dy = (y + 0.5f) / n * 2f - 1f;

                float a = Mathf.Abs(dx);
                float b = Mathf.Abs(dy);

                float cross = Mathf.Exp(-9f * Mathf.Min(a, b)) *
                              Mathf.Pow(Mathf.Clamp01(1f - Mathf.Max(a, b)), 1.5f);
                float core = Mathf.Exp(-14f * (dx * dx + dy * dy));

                byte alpha = (byte)(Mathf.Clamp01(cross + core) * 255f);
                px[y * n + x] = new Color32(255, 255, 255, alpha);
            }
        }

        tex.SetPixels32(px);
        tex.Apply();

        defaultSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        defaultSprite.name = "DefaultSparkle";

        return defaultSprite;
    }
}
