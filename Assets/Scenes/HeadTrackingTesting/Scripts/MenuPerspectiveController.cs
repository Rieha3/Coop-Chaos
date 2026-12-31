
using UnityEngine;

/// <summary>
/// Hallitsee valikon perspektiivin seurantatapaa.
/// Varmistaa, että vain yksi seurantajärjestelmä
/// ohjaa kameraa kerrallaan.
/// </summary>
public class MenuPerspectiveController : MonoBehaviour
{
    public enum PerspectiveMode
    {
        Off = 0,
        MouseTracking = 1,
        HeadTracking = 2
    }

    [Header("Perspective Mode")]
    [SerializeField]
    private PerspectiveMode perspectiveMode =
        PerspectiveMode.MouseTracking;

    [Header("Component References")]
    [SerializeField]
    private MousePerspectiveController mousePerspectiveController;

    [SerializeField]
    private HeadPerspectiveController headPerspectiveController;

    [SerializeField]
    private GameObject headTrackingObject;

    private PerspectiveMode appliedMode;

    // Nykyinen seurantatapa muiden scriptien käyttöön.
    public PerspectiveMode CurrentMode => perspectiveMode;

    // Otetaan valittu seurantatapa käyttöön käynnistyksessä.
    private void Start()
    {
        ApplyMode();
    }

    // Mahdollistaa seurantatavan vaihtamisen Inspectorista
    // myös Play-moden aikana.
    private void Update()
    {
        if (perspectiveMode != appliedMode)
        {
            ApplyMode();
        }
    }

    // Julkinen metodi tulevaa Settings-valikkoa varten.
    public void SetMode(PerspectiveMode mode)
    {
        perspectiveMode = mode;
        ApplyMode();
    }

    // Käytettävissä esimerkiksi Settings-valikon dropdownista.
    public void SetMode(int mode)
    {
        if (mode < 0 || mode > 2)
            return;

        SetMode((PerspectiveMode)mode);
    }

    // Sammutetaan ensin vanha seurantajärjestelmä.
    // Kameran perspektiiviscriptit palauttavat tällöin
    // kameran alkuperäiseen asentoonsa.
    private void DisableTracking()
    {
        if (mousePerspectiveController != null)
            mousePerspectiveController.enabled = false;

        if (headPerspectiveController != null)
            headPerspectiveController.enabled = false;

        // Sammuttaa myös webkameran.
        if (headTrackingObject != null)
            headTrackingObject.SetActive(false);
    }

    // Aktivoidaan ainoastaan valittu seurantajärjestelmä.
    private void ApplyMode()
    {
        DisableTracking();

        switch (perspectiveMode)
        {
            case PerspectiveMode.Off:
                break;

            case PerspectiveMode.MouseTracking:

                if (mousePerspectiveController != null)
                    mousePerspectiveController.enabled = true;

                break;

            case PerspectiveMode.HeadTracking:

                if (headTrackingObject != null &&
                    headPerspectiveController != null)
                {
                    headTrackingObject.SetActive(true);
                    headPerspectiveController.enabled = true;
                }

                break;
        }

        appliedMode = perspectiveMode;
    }

    // Sammutetaan seuranta myös tämän komponentin
    // poistuessa käytöstä.
    private void OnDisable()
    {
        DisableTracking();
    }
}
