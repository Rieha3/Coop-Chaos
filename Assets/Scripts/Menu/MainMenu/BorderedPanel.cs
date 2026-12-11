// =====================================================================
// BorderedPanel.cs – Co-op Chaos
// UI-paneeli, jossa on täyttöväri ja reunus.
// Korvaa yhdistelmän Image + Outline.
//
// MIKSI: Unityn Outline-komponentti piirtää koko kuvan neljä kopiota
// reunuksen värillä. Jos paneelin tausta on läpinäkyvä, kopiot näkyvät
// sen läpi ja koko paneeli värjäytyy. Tämä skripti piirtää täytön ja
// reunuksen erikseen, joten tausta voi olla läpinäkyvä.
//
// KÄYTTÖ:
// 1. Poista objektista Outline ja Image (tässä järjestyksessä).
// 2. Add Component → Bordered Panel.
// 3. Säädä Fill Color, Border Color ja Border Width Inspectorissa.
// Toimii Vertical Layout Groupin ja Content Size Fitterin kanssa.
// =====================================================================

using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class BorderedPanel : MaskableGraphic
{
    [Header("Värit")]
    [Tooltip("Paneelin taustaväri. Alpha < 255 = tausta näkyy läpi.")]
    public Color fillColor = new Color32(0x14, 0x0A, 0x26, 225);   // #140A26, A 225

    [Tooltip("Reunuksen väri.")]
    public Color borderColor = new Color32(0xFF, 0x2F, 0xB3, 255); // #FF2FB3

    [Header("Reunus")]
    [Tooltip("Reunuksen paksuus pikseleinä. Reunus piirretään paneelin sisäreunaan.")]
    [Min(0f)] public float borderWidth = 3f;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect r = GetPixelAdjustedRect();
        float b = Mathf.Min(borderWidth, r.width * 0.5f, r.height * 0.5f);

        // Graphicin oma Color toimii yhteisenä sävyttäjänä (pidä valkoisena).
        Color fill = fillColor * color;
        Color border = borderColor * color;

        // Täyttö: reunuksen sisäpuolelle, ei reunuksen alle
        AddQuad(vh, new Rect(r.xMin + b, r.yMin + b, r.width - 2f * b, r.height - 2f * b), fill);

        if (b <= 0f) return;

        // Reunus neljänä palana, jotka eivät mene päällekkäin
        AddQuad(vh, new Rect(r.xMin, r.yMax - b, r.width, b), border);               // ylä
        AddQuad(vh, new Rect(r.xMin, r.yMin, r.width, b), border);                   // ala
        AddQuad(vh, new Rect(r.xMin, r.yMin + b, b, r.height - 2f * b), border);     // vasen
        AddQuad(vh, new Rect(r.xMax - b, r.yMin + b, b, r.height - 2f * b), border); // oikea
    }

    private static void AddQuad(VertexHelper vh, Rect q, Color c)
    {
        if (q.width <= 0f || q.height <= 0f || c.a <= 0f) return;

        int i = vh.currentVertCount;
        vh.AddVert(new Vector3(q.xMin, q.yMin), c, Vector4.zero);
        vh.AddVert(new Vector3(q.xMin, q.yMax), c, Vector4.zero);
        vh.AddVert(new Vector3(q.xMax, q.yMax), c, Vector4.zero);
        vh.AddVert(new Vector3(q.xMax, q.yMin), c, Vector4.zero);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i + 2, i + 3, i);
    }

#if UNITY_EDITOR
    // Päivittää näkymän heti, kun arvoja muutetaan Inspectorissa
    protected override void OnValidate()
    {
        base.OnValidate();
        SetVerticesDirty();
    }
#endif
}