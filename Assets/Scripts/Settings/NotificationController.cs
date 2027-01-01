using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Yleiskäyttöinen ilmoitusikkunan ohjain.
/// Vastaa ilmoituksen näyttämisestä, sisällöstä
/// ja sulkemisesta.
/// </summary>
public class NotificationController : MonoBehaviour
{
    [Header("Notification UI")]

    [SerializeField] private GameObject notificationOverlay;
    [SerializeField] private TMP_Text notificationTitle;
    [SerializeField] private TMP_Text notificationMessage;
    [SerializeField] private Button acknowledgedButton;

    // Ennen ilmoituksen avaamista valittuna ollut UI-elementti.
    private GameObject previousSelection;

    /// <summary>
    /// Rekisteröi painikkeen ja piilottaa ilmoitusikkunan
    /// ohjelman käynnistyessä.
    /// </summary>
    private void Awake()
    {
        acknowledgedButton.onClick.AddListener(HideNotification);

        notificationOverlay.SetActive(false);
    }

    /// <summary>
    /// Näyttää ilmoitusikkunan annetulla otsikolla
    /// ja viestisisällöllä.
    /// </summary>
    public void ShowNotification(string title, string message)
    {
        // Tallennetaan aikaisempi UI-valinta.
        if (!notificationOverlay.activeSelf &&
            EventSystem.current != null)
        {
            previousSelection =
                EventSystem.current.currentSelectedGameObject;
        }

        // Päivitetään ilmoituksen sisältö.
        notificationTitle.text = title;
        notificationMessage.text = message;

        // Näytetään ilmoitusikkuna.
        notificationOverlay.SetActive(true);

        // Siirretään näppäimistön fokus kuittauspainikkeeseen.
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(
                acknowledgedButton.gameObject);
        }
    }

    /// <summary>
    /// Sulkee ilmoitusikkunan ja palauttaa
    /// aikaisemman UI-valinnan, jos mahdollista.
    /// </summary>
    public void HideNotification()
    {
        notificationOverlay.SetActive(false);

        if (EventSystem.current != null)
        {
            if (previousSelection != null &&
                previousSelection.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(
                    previousSelection);
            }
            else
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        previousSelection = null;
    }

    /// <summary>
    /// Poistaa tapahtumakuuntelijan objektin tuhoutuessa.
    /// </summary>
    private void OnDestroy()
    {
        if (acknowledgedButton != null)
        {
            acknowledgedButton.onClick.RemoveListener(
                HideNotification);
        }
    }
}