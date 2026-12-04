using UnityEngine;

/// <summary>
/// Asettaa koko valikon yhteisen valon suunnan MenuSparkles-komponenteille.
///
/// Liitä YKSI kappale mihin tahansa valikon objektiin (esim. Canvas tai Panel).
/// Kulma: 0 = valo oikealta, 90 = ylhäältä, 180 = vasemmalta, 270 = alhaalta, 135 = vasen yläkulma.
///
/// Valinnaisesti voit vetää Light Markeriin UI-objektin (esim. pienen kuvan taustakuvassa
/// kohdassa, josta valo tulee). Silloin kulma lasketaan ruudun keskipisteestä merkkiin päin.
/// Marker toimii Overlay-Canvasissa.
/// </summary>
public class MenuLightDirection : MonoBehaviour
{
    [Tooltip("Valon tulosuunta asteina (0 = oikealta, 90 = ylhäältä, 180 = vasemmalta, 270 = alhaalta).")]
    [Range(0f, 360f)][SerializeField] private float angle = 135f;

    [Tooltip("Valinnainen: UI-objekti, jonka suunnasta valo tulee. Ohittaa kulman.")]
    [SerializeField] private Transform lightMarker;

    private void OnEnable()
    {
        Apply();
    }

    private void OnValidate()
    {
        Apply();
    }

    private void Update()
    {
        // Päivitetään vain, jos marker on käytössä (marker voi liikkua)
        if (lightMarker != null) Apply();
    }

    private void Apply()
    {
        if (lightMarker != null)
        {
            Vector2 center = new Vector2(Screen.width, Screen.height) * 0.5f;
            Vector2 d = (Vector2)lightMarker.position - center;

            if (d.sqrMagnitude > 0.01f)
                angle = Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 360f);
        }

        MenuSparkles.GlobalLightAngle = angle;
    }
}
