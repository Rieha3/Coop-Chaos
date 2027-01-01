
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
    // Head Trackingin käynnistymisestä vastaava komponentti.
    private HeadTrackingRunner headTrackingRunner;

    // Välittää käynnistysvirheen tulevalle ilmoitusikkunalle.
    public event System.Action<HeadTrackingRunner.StartupFailure>
        OnHeadTrackingFailed;

    // Nykyinen seurantatapa muiden scriptien käyttöön.
    public PerspectiveMode CurrentMode => perspectiveMode;

    /// <summary>
    /// Ottaa käyttöön SettingsManagerin määrittelemän
    /// seurantatavan ja kuuntelee asetuksen muutoksia.
    /// Toimii myös itsenäisessä HeadTracking-testiscenessä.
    /// </summary>
    private void OnEnable()
    {
        // Etsitään Runner myös silloin, kun HeadTracking
        // on vielä deaktivoituna.
        if (headTrackingObject != null)
        {
            headTrackingRunner =
                headTrackingObject.GetComponentInChildren<HeadTrackingRunner>(true);

            if (headTrackingRunner != null)
            {
                headTrackingRunner.OnStartupFailed +=
                    HandleHeadTrackingFailure;
            }
        }

        // Kytkeydytään SettingsManageriin.
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.OnMenuPerspectiveChanged += SetMode;

            perspectiveMode =
                SettingsManager.Instance.GetMenuPerspective();
        }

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

    /// <summary>
    /// Vaihtaa seurantatapaa vain tarvittaessa.
    /// Estää esimerkiksi webkameran turhan
    /// sammuttamisen ja uudelleenkäynnistämisen.
    /// </summary>
    public void SetMode(PerspectiveMode mode)
    {
        perspectiveMode = mode;

        if (appliedMode != mode && isActiveAndEnabled)
        {
            ApplyMode();
        }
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

    /// <summary>
    /// Palauttaa Mouse Trackingin käyttöön,
    /// jos Head Trackingin käynnistäminen epäonnistuu.
    /// </summary>
    private void HandleHeadTrackingFailure(
        HeadTrackingRunner.StartupFailure failure)
    {
        // Reagoidaan vain aktiivisen Head Trackingin virheisiin.
        if (perspectiveMode != PerspectiveMode.HeadTracking)
            return;

        // Päivitetään SettingsManager ja sitä kautta
        // myös Menu Perspective -dropdown.
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.SetMenuPerspective(
                PerspectiveMode.MouseTracking);
        }

        // Varmistetaan palautuminen myös ilman SettingsManageria
        // tai jos sen arvo oli jo Mouse Tracking.
        SetMode(PerspectiveMode.MouseTracking);

        // Välitetään virheen syy ilmoitusikkunalle.
        OnHeadTrackingFailed?.Invoke(failure);
    }

    /// <summary>
    /// Lopettaa asetustapahtuman kuuntelemisen
    /// ja sammuttaa seurantajärjestelmät.
    /// </summary>
    private void OnDisable()
    {
        // Poistetaan Head Trackingin virhetapahtuman kuuntelija.
        if (headTrackingRunner != null)
        {
            headTrackingRunner.OnStartupFailed -=
                HandleHeadTrackingFailure;
        }

        // Poistetaan SettingsManagerin tapahtumakuuntelija.
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.OnMenuPerspectiveChanged -= SetMode;
        }

        DisableTracking();
    }
}
