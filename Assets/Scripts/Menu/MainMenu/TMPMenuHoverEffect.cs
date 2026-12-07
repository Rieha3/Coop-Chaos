using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TMPMenuHoverEffect : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    public enum StylePreset
    {
        Custom,   // käytetään Inspectorin omia arvoja
        Silver,   // vaalea hopea, tumma reuna, hopeanhohtoinen korostus
        Gold      // vaalea kulta, tumma reuna, kullanhohtoinen korostus
    }

    [Header("References")]
    [SerializeField] private TMP_Text text;

    [Header("Style Preset")]
    [Tooltip("Valmis tyyli, joka antaa luettavan kontrastin millä tahansa taustalla (vaalea teksti + tumma reuna, " +
             "korostuksessa kirkas reuna ja hehku). Custom = käytetään alla olevia omia arvoja. " +
             "Valittu tyyli ylikirjoittaa värit ajon aikana ja kytkee Outlinen ja Glowin päälle.")]
    [SerializeField] private StylePreset preset = StylePreset.Custom;

    [Header("Highlight")]
    [Tooltip("Päällä: pelkkä hiiren hover korostaa napin, vaikka nappi ei ole valittuna. " +
             "Pidä POIS, jos napissa on MenuButtonHover (se valitsee napin hoverilla), " +
             "jolloin hiiri, nuolet, WASD ja gamepad käyttävät samaa tilaa.")]
    [SerializeField] private bool highlightOnPointerHover = false;

    [Header("Material")]
    [Tooltip("Asettaa tekstin materiaalin Face Colorin valkoiseksi tämän tekstin omassa " +
             "materiaalikopiossa. Silloin lopullinen väri tulee pelkästään tämän skriptin " +
             "väreistä (Normal Color / Hover Color), eikä materiaalin Face Color (esim. musta) sekoitu siihen. " +
             "Muihin teksteihin tämä ei vaikuta.")]
    [SerializeField] private bool overrideMaterialFaceColor = true;

    [Tooltip("Päällä: tämän tekstin materiaalin kaikki muut tehosteet (ääriviiva, Underlay-varjo, Bevel, " +
             "hehku, Face Dilate, Softness) nollataan ja tekstin oma värigradientti kytketään pois. " +
             "Silloin ulkoasu tulee ainoastaan tästä skriptistä, eikä fontin materiaalin asetukset sekoitu siihen. " +
             "Vaikuttaa vain tämän tekstin omaan materiaalikopioon.")]
    [SerializeField] private bool resetMaterialEffects = true;

    [Header("Custom Material (esim. kulta)")]
    [Tooltip("Valinnainen: valmis TMP-materiaali (esim. grafiikkataiteilijan tekemä kulta), jolla teksti piirretään. " +
             "Tyhjä = käytetään fontin omaa materiaalia kuten ennen. Kun tähän on vedetty materiaali, " +
             "skripti EI nollaa materiaalin tehosteita eikä aseta Face Coloria valkoiseksi, vaan materiaalin " +
             "oma ulkoasu säilyy. Jokainen teksti saa oman kopion, joten eri napeilla voi olla eri materiaali. " +
             "Materiaalin pitää käyttää TextMeshPro/Distance Field -shaderia.")]
    [SerializeField] private Material customMaterial;

    [Tooltip("Päällä: materiaalin valon suunta seuraa valikon yhteistä valoa (MenuLightDirection). " +
             "Valo tulee siis samalta puolelta kuin kimaltavat jalokivet, ja metallin kiilto osuu oikealle puolelle kirjainta. " +
             "Vaatii materiaalin, jossa on Lighting-osio (Bevel / Specular).")]
    [SerializeField] private bool followMenuLight = true;

    [Tooltip("Hienosäätö asteina, jos kiilto näyttää tulevan väärältä puolelta (kokeile 180 kääntääksesi).")]
    [Range(-180f, 180f)][SerializeField] private float lightAngleOffset = 0f;

    [Tooltip("Kuinka monta astetta valo heilahtelee edestakaisin korostetussa napissa. " +
             "Tekee metallin pinnalle liikkuvan kimalluksen. 0 = ei liikettä, 10-25 sopii.")]
    [Range(0f, 90f)][SerializeField] private float lightSwingAmount = 0f;

    [Tooltip("Heilahtelun nopeus. 1-3 on rauhallinen.")]
    [SerializeField] private float lightSwingSpeed = 2f;

    [Header("Valon puoleinen kirkkaus (gradientti)")]
    [Tooltip("Päällä: tekstin valon puoleinen reuna on vaaleampi ja vastakkainen reuna tummempi. " +
             "Suunta seuraa valikon valoa (MenuLightDirection) + Light Angle Offset. Toimii myös ilman Custom Materialia.")]
    [SerializeField] private bool useLightGradient = false;

    [Tooltip("Väri valon puoleisessa reunassa. Valkoinen = materiaalin oma väri sellaisenaan.")]
    [SerializeField] private Color lightSideColor = Color.white;

    [Tooltip("Väri varjon puoleisessa reunassa. Tummempi = suurempi ero. Esim. (0.5, 0.45, 0.35).")]
    [SerializeField] private Color shadowSideColor = new Color(0.5f, 0.45f, 0.35f, 1f);

    [Tooltip("Kuinka jyrkkä siirtymä valon ja varjon välillä on. 1 = tasainen, 2-3 = terävämpi.")]
    [Range(0.5f, 3f)][SerializeField] private float lightGradientContrast = 1.5f;

    [Header("Shine (liikkuva kiilto)")]
    [Tooltip("Päällä: kun painike korostetaan, kirkas kiiltovana liukuu tekstin yli. " +
             "Vaatii materiaalin Face Texture -kuvan (Gold_Face_Shine.png), jonka Tiling on X 0.5, Y 1.")]
    [SerializeField] private bool useShine = false;

    [Tooltip("Kuinka kauan yksi kiiltosipaisu kestää sekunteina. 0.6-1.2 on luonteva.")]
    [Min(0.05f)][SerializeField] private float shineDuration = 0.8f;

    [Tooltip("0 = kiilto sipaisee vain kerran, kun painike valitaan. " +
             "Suurempi arvo = toistuu tämän väliajan (sekunteina) välein, kun painike pysyy valittuna.")]
    [Min(0f)][SerializeField] private float shineRepeatInterval = 0f;

    [Tooltip("Päällä: kiilto kulkee toiseen suuntaan.")]
    [SerializeField] private bool shineReverse = false;

    [Header("Animation")]
    [SerializeField] private float transitionSpeed = 10f;

    [Header("Color")]
    [SerializeField] private bool useColorChange = true;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color hoverColor = Color.yellow;

    [Header("Scale")]
    [SerializeField] private bool useScaleChange = true;
    [SerializeField] private float normalScale = 1f;
    [SerializeField] private float hoverScale = 1.1f;

    [Header("Outline (reunaviiva)")]
    [Tooltip("Päällä: skripti ohjaa ääriviivaa kokonaan ja ohittaa materiaalin omat " +
             "Outline-asetukset (väri ja paksuus). Pois: ääriviiva on pois päältä, jos Reset Material Effects " +
             "on päällä, muuten materiaalin omat asetukset jäävät voimaan.")]
    [SerializeField] private bool useOutline = true;
    [SerializeField] private Color normalOutlineColor = Color.black;
    [SerializeField] private Color hoverOutlineColor = Color.yellow;
    [SerializeField] private float normalOutlineWidth = 0f;
    [SerializeField] private float hoverOutlineWidth = 0.2f;

    [Header("Glow (hehku)")]
    [Tooltip("Päällä: tekstin ympärille tulee pehmeä hehku. Vaatii TextMeshPro/Distance Field -shaderin " +
             "(Mobile-shaderi ei tue hehkua). Hehkun voimakkuus tulee värin Alphasta.")]
    [SerializeField] private bool useGlow = false;
    [Tooltip("Hehkun väri normaalitilassa. Alpha 0 = ei hehkua. Aseta alpha > 0, jos haluat jatkuvan hehkun " +
             "(esim. otsikoille).")]
    [SerializeField] private Color normalGlowColor = new Color(1f, 0.84f, 0.3f, 0f);
    [Tooltip("Hehkun väri korostettuna (esim. kulta tai hopea). Alpha = voimakkuus.")]
    [SerializeField] private Color hoverGlowColor = new Color(1f, 0.84f, 0.3f, 0.8f);
    [Tooltip("Hehkun leveys ulospäin normaalitilassa (0-1).")]
    [Range(0f, 1f)][SerializeField] private float normalGlowOuter = 0.3f;
    [Tooltip("Hehkun leveys ulospäin korostettuna (0-1).")]
    [Range(0f, 1f)][SerializeField] private float hoverGlowOuter = 0.5f;
    [Tooltip("Hehkun sisäosa (0-1). Pieni arvo = hehku alkaa kirjaimen reunasta.")]
    [Range(0f, 1f)][SerializeField] private float glowInner = 0.05f;
    [Tooltip("Hehkun pehmeys/terävyys (0-1). Suurempi = tiukempi ja kirkkaampi lähellä kirjainta.")]
    [Range(0f, 1f)][SerializeField] private float glowPower = 0.75f;

    [Header("Shimmer (kimallus)")]
    [Tooltip("Päällä: hehku väreilee ja sen väri vaihtelee hiukan toiseen sävyyn (vaatii Use Glow).")]
    [SerializeField] private bool useShimmer = false;
    [Tooltip("Sävy, johon hehku väreillessään sekoittuu (esim. valkoinen tai vaalea hopea).")]
    [SerializeField] private Color shimmerColor = new Color(1f, 0.97f, 0.85f, 1f);
    [Tooltip("Kimalluksen nopeus. 2-4 on rauhallinen, 6+ nopea.")]
    [SerializeField] private float shimmerSpeed = 3f;
    [Tooltip("Kuinka paljon hehkun väri sekoittuu Shimmer Coloriin (0-1).")]
    [Range(0f, 1f)][SerializeField] private float shimmerColorMix = 0.5f;
    [Tooltip("Kuinka voimakkaasti hehkun kirkkaus väreilee (0-1). 0 = ei väreilyä.")]
    [Range(0f, 1f)][SerializeField] private float shimmerIntensity = 0.35f;

    [Header("Pulse")]
    [SerializeField] private bool usePulse = false;
    [SerializeField] private float pulseAmount = 0.03f;
    [SerializeField] private float pulseSpeed = 4f;

    [Header("Letter Spacing")]
    [SerializeField] private bool useSpacing = false;
    [SerializeField] private float normalSpacing = 0f;
    [SerializeField] private float hoverSpacing = 5f;

    private bool isHovered;
    private bool highlighted;

    // Nappi (Selectable), jonka valintaa seurataan. Löytyy tältä objektilta tai sen vanhemmilta,
    // joten skripti toimii sekä napissa että napin lapsiobjektissa.
    private Selectable selectable;

    // Tämän skriptin OMA materiaalikopio tekstille (ei jaettu muiden tekstien kanssa)
    private Material materialInstance;

    private Color currentTextColor;
    private Color targetTextColor;

    private Color currentOutlineColor;
    private Color targetOutlineColor;

    private float currentOutlineWidth;
    private float targetOutlineWidth;

    private Color currentGlowColor;
    private Color targetGlowColor;
    private float currentGlowOuter;
    private float targetGlowOuter;

    private float currentSpacing;
    private float targetSpacing;

    private Vector3 targetScale;
    private Vector3 baseTargetScale;

    // Materiaalin valon kulma (TMP:n Lighting-osio)
    private static readonly int LightAngleId = Shader.PropertyToID("_LightAngle");
    private float baseLightAngle;   // materiaalin oma kulma radiaaneina
    private float lastLightAngle = float.NaN;
    private float swingMix;         // 0 = ei heilahtelua, 1 = täysi heilahtelu
    private float lastGradientAngle = float.NaN;

    // Shine
    private static readonly int FaceTexId = Shader.PropertyToID("_FaceTex");
    private float shineT = -1f;          // -1 = ei käynnissä
    private float nextShineTime;

    private void Awake()
    {
        ApplyPreset();

        if (text == null)
            text = GetComponentInChildren<TMP_Text>();

        if (text == null)
        {
            Debug.LogError("TMPMenuHoverEffect: TMP_Text ei löytynyt.", this);
            enabled = false;
            return;
        }

        selectable = GetComponentInParent<Selectable>();

        // Staattinen otsikko (jatkuva hehku, ei nappia) ei tarvitse Selectablea
        if (selectable == null && !(useGlow && normalGlowColor.a > 0f))
            Debug.LogWarning("TMPMenuHoverEffect: Selectable (Button) ei löytynyt. " +
                             "Korostus ei seuraa valintaa, vain hoveria (jos Highlight On Pointer Hover on päällä).", this);

        currentTextColor = normalColor;
        targetTextColor = normalColor;

        currentOutlineColor = normalOutlineColor;
        targetOutlineColor = normalOutlineColor;

        currentOutlineWidth = normalOutlineWidth;
        targetOutlineWidth = normalOutlineWidth;

        currentGlowColor = normalGlowColor;
        targetGlowColor = normalGlowColor;
        currentGlowOuter = normalGlowOuter;
        targetGlowOuter = normalGlowOuter;

        currentSpacing = normalSpacing;
        targetSpacing = normalSpacing;

        targetScale = Vector3.one * normalScale;
        baseTargetScale = targetScale;

        // Ei ylikirjoiteta tekstin omaa väriä, jos värinmuutos ei ole käytössä
        if (useColorChange)
            text.color = normalColor;
    }

    private void OnEnable()
    {
        // Materiaali asetetaan myös Startissa ja Updatessa, koska TMP-teksti ei välttämättä ole vielä
        // valmis tässä vaiheessa
        EnsureMaterial();
    }

    private void Start()
    {
        EnsureMaterial();
    }

    // Kun valikko suljetaan (paneeli kytketään pois), nappi palautetaan heti normaalitilaan,
    // jotta se ei näy korostettuna, kun valikko avataan uudelleen.
    private void OnDisable()
    {
        ResetToNormalImmediate();
    }

    private void OnDestroy()
    {
        if (materialInstance != null)
            Destroy(materialInstance);
    }

    private void Update()
    {
        // Jos TMP on vaihtanut materiaalin (esim. alustuksen yhteydessä), asetetaan oma materiaali takaisin
        if (materialInstance == null || text.fontSharedMaterial != materialInstance)
            EnsureMaterial();

        if (materialInstance == null) return; // TMP ei ole vielä valmis

        UpdateMaterialLight();
        UpdateLightGradient();
        UpdateShine();

        // Korostus seuraa napin valintaa suoraan EventSystemistä (hiiri, nuolet, WASD ja gamepad).
        bool shouldHighlight = IsSelected() || (highlightOnPointerHover && isHovered);

        if (shouldHighlight != highlighted)
        {
            highlighted = shouldHighlight;

            if (highlighted) { ApplyHoverState(); StartShine(); }
            else ApplyNormalState();
        }

        if (highlighted && usePulse)
        {
            float pulse =
                Mathf.Sin(Time.unscaledTime * pulseSpeed)
                * pulseAmount;

            targetScale = baseTargetScale * (1f + pulse);
        }

        float t = Time.unscaledDeltaTime * transitionSpeed;

        // Päivitetään vain, kun arvo ei ole vielä perillä (säästää suorituskykyä,
        // koska TMP rakentaa tekstin uudelleen jokaisesta muutoksesta)

        if (useColorChange && currentTextColor != targetTextColor)
        {
            currentTextColor = Color.Lerp(currentTextColor, targetTextColor, t);
            text.color = currentTextColor;
        }

        if (useScaleChange && transform.localScale != targetScale)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, t);
        }

        if (useSpacing && !Mathf.Approximately(currentSpacing, targetSpacing))
        {
            currentSpacing = Mathf.Lerp(currentSpacing, targetSpacing, t);
            text.characterSpacing = currentSpacing;
        }

        if (useOutline &&
            (currentOutlineColor != targetOutlineColor ||
             !Mathf.Approximately(currentOutlineWidth, targetOutlineWidth)))
        {
            currentOutlineColor = Color.Lerp(currentOutlineColor, targetOutlineColor, t);
            currentOutlineWidth = Mathf.Lerp(currentOutlineWidth, targetOutlineWidth, t);

            ApplyOutline(currentOutlineColor, currentOutlineWidth);
        }

        // Hehku ja kimallus päivittyvät joka ruudulla niin kauan kuin hehku on näkyvissä.
        // Pelkkä materiaalin arvon muutos ei rakenna tekstiä uudelleen, joten tämä on kevyttä.
        if (useGlow && (currentGlowColor.a > 0.001f || targetGlowColor.a > 0.001f))
        {
            currentGlowColor = Color.Lerp(currentGlowColor, targetGlowColor, t);
            currentGlowOuter = Mathf.Lerp(currentGlowOuter, targetGlowOuter, t);

            Color shown = currentGlowColor;

            if (useShimmer && shown.a > 0.001f)
            {
                float time = Time.unscaledTime * shimmerSpeed;

                // Hidas aalto vaihtaa sävyä, nopeampi "tuikkiva" aalto väreilyttää kirkkautta
                float wave = 0.5f + 0.5f * Mathf.Sin(time);
                float twinkle = 0.5f + 0.5f * Mathf.Sin(time * 2.7f + 1.3f);

                float alpha = shown.a * (1f - shimmerIntensity + shimmerIntensity * twinkle);
                shown = Color.Lerp(shown, shimmerColor, wave * shimmerColorMix);
                shown.a = alpha;
            }

            ApplyGlow(shown, currentGlowOuter);
        }
    }

    private bool IsSelected()
    {
        EventSystem es = EventSystem.current;

        return es != null &&
               selectable != null &&
               es.currentSelectedGameObject == selectable.gameObject;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
    }

    // ---------- MATERIAALI ----------

    // Luo skriptin oman materiaalikopion ja asettaa sen tekstille viralliselle reitille.
    // Näin tiedetään varmasti, että muokattava materiaali on se, jolla teksti piirtyy.
    private void EnsureMaterial()
    {
        if (text == null) return;

        Material shared = text.fontSharedMaterial;
        if (shared == null) return;                       // TMP ei ole vielä valmis
        if (materialInstance != null && shared == materialInstance) return; // jo asetettu

        if (materialInstance == null)
        {
            // Oma materiaali (esim. kulta) tai fontin oma materiaali pohjaksi
            Material source = customMaterial != null ? customMaterial : shared;

            materialInstance = new Material(source);
            materialInstance.name = source.name + " (MenuHover)";

            // Valmis materiaali on voitu tehdä toiselle fontille. Kopioidaan tämän tekstin fontin
            // kirjainkartta (atlas) ja sen mitat, jotta kirjaimet piirtyvät oikein.
            if (customMaterial != null)
                CopyFontAtlas(materialInstance, shared);
        }

        text.fontSharedMaterial = materialInstance;

        ConfigureMaterial();
    }

    private void CopyFontAtlas(Material target, Material fontMaterial)
    {
        Material src = (text.font != null && text.font.material != null) ? text.font.material : fontMaterial;
        if (src == null) return;

        if (src.HasProperty("_MainTex") && target.HasProperty("_MainTex"))
            target.SetTexture("_MainTex", src.GetTexture("_MainTex"));

        string[] floats = { "_TextureWidth", "_TextureHeight", "_GradientScale", "_WeightNormal", "_WeightBold" };
        foreach (string f in floats)
        {
            if (src.HasProperty(f) && target.HasProperty(f))
                target.SetFloat(f, src.GetFloat(f));
        }
    }

    // Ohjaa materiaalin Lighting-osion valon kulmaa valikon yhteisen valon mukaan.
    // MenuSparkles-valon kulma: 0 = oikealta, 90 = ylhäältä. TMP:n kulma mitataan ylhäältä myötäpäivään.
    private void UpdateMaterialLight()
    {
        if (customMaterial == null) return;
        if (!followMenuLight && lightSwingAmount <= 0f) return;
        if (!materialInstance.HasProperty(LightAngleId)) return;

        swingMix = Mathf.Lerp(swingMix, highlighted ? 1f : 0f, Time.unscaledDeltaTime * transitionSpeed);

        float angle = followMenuLight
            ? (90f - MenuSparkles.GlobalLightAngle + lightAngleOffset) * Mathf.Deg2Rad
            : baseLightAngle;

        if (lightSwingAmount > 0f)
            angle += Mathf.Sin(Time.unscaledTime * lightSwingSpeed) * lightSwingAmount * swingMix * Mathf.Deg2Rad;

        if (float.IsNaN(lastLightAngle) || Mathf.Abs(angle - lastLightAngle) > 0.0005f)
        {
            lastLightAngle = angle;
            materialInstance.SetFloat(LightAngleId, angle);
        }
    }

    // Liikuttaa Face Texture -kuvan offsetia, jolloin tekstuurin kirkas vana kulkee tekstin yli.
    // Kuva on tehty niin, että X-offset 0 ja 1 näyttävät samalta, joten liike alkaa ja päättyy saumattomasti.
    private void StartShine()
    {
        if (!useShine || materialInstance == null) return;
        shineT = 0f;
    }

    private void UpdateShine()
    {
        if (!useShine || materialInstance == null || !materialInstance.HasProperty(FaceTexId)) return;

        if (shineT < 0f)
        {
            bool repeatNow = highlighted && shineRepeatInterval > 0f && Time.unscaledTime >= nextShineTime;
            if (!repeatNow) return;
            shineT = 0f;
        }

        shineT += Time.unscaledDeltaTime / Mathf.Max(0.05f, shineDuration);

        float e = Mathf.Clamp01(shineT);
        e = e * e * (3f - 2f * e);

        materialInstance.SetTextureOffset(FaceTexId, new Vector2(shineReverse ? -e : e, 0f));

        if (shineT >= 1f)
        {
            shineT = -1f;
            nextShineTime = Time.unscaledTime + shineRepeatInterval;
            materialInstance.SetTextureOffset(FaceTexId, Vector2.zero);
        }
    }

    // Tekee tekstiin neljän kulman värigradientin, jossa valon puoleinen reuna on vaaleampi.
    // Kulma: 0 = valo oikealta, 90 = ylhäältä (sama kuin MenuSparkles.GlobalLightAngle).
    private void UpdateLightGradient()
    {
        if (!useLightGradient)
        {
            if (!float.IsNaN(lastGradientAngle))
            {
                text.enableVertexGradient = false;
                lastGradientAngle = float.NaN;
            }
            return;
        }

        float angleDeg = MenuSparkles.GlobalLightAngle + lightAngleOffset;

        if (!float.IsNaN(lastGradientAngle) && Mathf.Abs(Mathf.DeltaAngle(angleDeg, lastGradientAngle)) < 0.2f)
            return;

        lastGradientAngle = angleDeg;

        float a = angleDeg * Mathf.Deg2Rad;
        Vector2 light = new Vector2(Mathf.Cos(a), Mathf.Sin(a));

        text.enableVertexGradient = true;
        text.colorGradient = new VertexGradient(
            CornerColor(new Vector2(-1f, 1f), light),
            CornerColor(new Vector2(1f, 1f), light),
            CornerColor(new Vector2(-1f, -1f), light),
            CornerColor(new Vector2(1f, -1f), light));
    }

    private Color CornerColor(Vector2 corner, Vector2 light)
    {
        // corner on (+-1, +-1). Pistetulo kertoo, kuinka lähellä valon suuntaa kulma on (-1 ... 1).
        float d = Vector2.Dot(corner.normalized, light);
        float t = Mathf.Clamp01(0.5f + d * 0.5f * lightGradientContrast);
        return Color.Lerp(shadowSideColor, lightSideColor, t);
    }

    // Asettaa materiaaliin nykyiset arvot. Kutsutaan alussa ja aina, kun materiaali asetetaan uudelleen.
    private void ConfigureMaterial()
    {
        bool hasCustom = customMaterial != null;

        if (hasCustom && materialInstance.HasProperty(LightAngleId))
            baseLightAngle = materialInstance.GetFloat(LightAngleId);

        // Nollataan materiaalin muut tehosteet ja tekstin oma väriliuku, jotta ulkoasu tulee vain tästä skriptistä.
        // Oman materiaalin (esim. kulta) ulkoasua ei nollata.
        if (resetMaterialEffects && !hasCustom)
            ResetMaterialEffects();

        // TMP: lopullinen väri = text.color x materiaalin Face Color.
        // Asetetaan Face Color valkoiseksi, jolloin vain text.color vaikuttaa.
        if (overrideMaterialFaceColor && !hasCustom)
            materialInstance.SetColor(ShaderUtilities.ID_FaceColor, Color.white);

        // Ääriviiva: kytketään shaderin ääriviivatoiminto päälle ja asetetaan nykyiset arvot,
        // jolloin materiaalin omat Outline-asetukset eivät jää voimaan.
        if (useOutline)
        {
            materialInstance.EnableKeyword("OUTLINE_ON");
            ApplyOutline(currentOutlineColor, currentOutlineWidth);
        }

        // Hehku: kytketään shaderin hehkutoiminto päälle ja asetetaan nykyiset arvot
        if (useGlow)
        {
            materialInstance.EnableKeyword("GLOW_ON");
            materialInstance.SetFloat(ShaderUtilities.ID_GlowOffset, 0f);
            materialInstance.SetFloat(ShaderUtilities.ID_GlowInner, glowInner);
            materialInstance.SetFloat(ShaderUtilities.ID_GlowPower, glowPower);
            ApplyGlow(currentGlowColor, currentGlowOuter);
        }

        // Lisätila kirjainten ympärille, ettei ääriviiva tai hehku leikkaudu reunoilta
        if (useOutline || useGlow)
            text.extraPadding = true;
    }

    // Nollaa materiaalin tehosteet tämän tekstin omassa kopiossa.
    // Outline ja Glow kytketään myöhemmin takaisin päälle vain, jos skripti käyttää niitä.
    private void ResetMaterialEffects()
    {
        Material m = materialInstance;

        m.DisableKeyword("OUTLINE_ON");
        m.DisableKeyword("UNDERLAY_ON");
        m.DisableKeyword("UNDERLAY_INNER");
        m.DisableKeyword("GLOW_ON");
        m.DisableKeyword("BEVEL_ON");

        SetFloatIfExists(m, "_FaceDilate", 0f);
        SetFloatIfExists(m, "_OutlineSoftness", 0f);
        SetFloatIfExists(m, "_OutlineWidth", 0f);

        // Tekstin oma värigradientti kertoisi skriptin värin
        text.enableVertexGradient = false;
    }

    private static void SetFloatIfExists(Material m, string property, float value)
    {
        if (m.HasProperty(property))
            m.SetFloat(property, value);
    }

    // Valmiit tyylit: vaalea teksti, tumma reuna (luettava millä tahansa taustalla)
    // ja korostuksessa kirkas reuna, hehku ja kimallus.
    private void ApplyPreset()
    {
        if (preset == StylePreset.Custom) return;

        useColorChange = true;
        useOutline = true;
        useGlow = true;

        normalOutlineWidth = 0.2f;
        hoverOutlineWidth = 0.2f;
        normalGlowOuter = 0.3f;
        hoverGlowOuter = 0.5f;

        if (preset == StylePreset.Silver)
        {
            normalColor = new Color32(205, 212, 224, 255);
            hoverColor = new Color32(255, 255, 255, 255);

            normalOutlineColor = new Color32(12, 14, 20, 255);
            hoverOutlineColor = new Color32(150, 175, 215, 255);

            normalGlowColor = new Color32(190, 210, 255, 0);
            hoverGlowColor = new Color32(190, 210, 255, 210);

            shimmerColor = new Color32(255, 255, 255, 255);
        }
        else if (preset == StylePreset.Gold)
        {
            normalColor = new Color32(226, 200, 140, 255);
            hoverColor = new Color32(255, 238, 175, 255);

            normalOutlineColor = new Color32(32, 22, 6, 255);
            hoverOutlineColor = new Color32(255, 196, 64, 255);

            normalGlowColor = new Color32(255, 196, 64, 0);
            hoverGlowColor = new Color32(255, 196, 64, 210);

            shimmerColor = new Color32(255, 246, 214, 255);
        }
    }

    private void ApplyOutline(Color color, float width)
    {
        if (materialInstance == null) return;

        materialInstance.SetColor(ShaderUtilities.ID_OutlineColor, color);
        materialInstance.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
    }

    private void ApplyGlow(Color color, float outer)
    {
        if (materialInstance == null) return;

        materialInstance.SetColor(ShaderUtilities.ID_GlowColor, color);
        materialInstance.SetFloat(ShaderUtilities.ID_GlowOuter, outer);
    }

    // ---------- TILAT ----------

    private void ApplyHoverState()
    {
        // Jos reuna tai hehku on näkymätön, vaihdetaan väri heti korostusväriin.
        // Muuten väri ehtisi liukua normaaliväristä (esim. punainen) korostusväriin näkyvissä.
        if (currentOutlineWidth <= 0.001f)
            currentOutlineColor = hoverOutlineColor;

        if (currentGlowColor.a <= 0.001f)
        {
            Color g = hoverGlowColor;
            g.a = 0f;
            currentGlowColor = g;
        }

        targetTextColor = hoverColor;

        baseTargetScale =
            Vector3.one * hoverScale;

        targetScale = baseTargetScale;

        targetOutlineColor = hoverOutlineColor;
        targetOutlineWidth = hoverOutlineWidth;

        targetGlowColor = hoverGlowColor;
        targetGlowOuter = hoverGlowOuter;

        targetSpacing = hoverSpacing;
    }

    private void ApplyNormalState()
    {
        targetTextColor = normalColor;

        targetScale =
            Vector3.one * normalScale;

        // Jos normaalitilassa reunaa ei näy (leveys 0), pidetään nykyinen väri, kun reuna häipyy.
        // Muuten reuna vaihtaisi väriä näkyvästi ennen kuin katoaa.
        targetOutlineColor = normalOutlineWidth > 0.001f
            ? normalOutlineColor
            : currentOutlineColor;

        targetOutlineWidth =
            normalOutlineWidth;

        // Sama hehkulle: jos normaalitilassa hehkua ei ole (alpha 0), väri pysyy, kun hehku häipyy
        if (normalGlowColor.a > 0.001f)
        {
            targetGlowColor = normalGlowColor;
        }
        else
        {
            Color g = currentGlowColor;
            g.a = 0f;
            targetGlowColor = g;
        }

        targetGlowOuter = normalGlowOuter;

        targetSpacing =
            normalSpacing;
    }

    // Palauttaa kaiken heti normaalitilaan ilman siirtymää
    private void ResetToNormalImmediate()
    {
        isHovered = false;
        highlighted = false;

        if (text == null) return;

        ApplyNormalState();

        shineT = -1f;
        if (materialInstance != null && materialInstance.HasProperty(FaceTexId))
            materialInstance.SetTextureOffset(FaceTexId, Vector2.zero);

        currentTextColor = targetTextColor;
        currentOutlineColor = targetOutlineColor;
        currentOutlineWidth = targetOutlineWidth;
        currentGlowColor = targetGlowColor;
        currentGlowOuter = targetGlowOuter;
        currentSpacing = targetSpacing;

        if (useColorChange)
            text.color = currentTextColor;

        if (useScaleChange)
            transform.localScale = targetScale;

        if (useSpacing)
            text.characterSpacing = currentSpacing;

        if (useOutline)
            ApplyOutline(currentOutlineColor, currentOutlineWidth);

        if (useGlow)
            ApplyGlow(currentGlowColor, currentGlowOuter);
    }
}
