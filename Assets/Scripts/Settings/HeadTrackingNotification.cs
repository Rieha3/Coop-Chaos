using UnityEngine;

/// <summary>
/// Yhdistää Head Trackingin käynnistysvirheet
/// yleiskäyttöiseen ilmoitusjärjestelmään.
/// </summary>
public class HeadTrackingNotification : MonoBehaviour
{
    [SerializeField]
    private MenuPerspectiveController menuPerspectiveController;

    [SerializeField]
    private NotificationController notificationController;

    /// <summary>
    /// Rekisteröi kameravirheiden kuuntelijan.
    /// </summary>
    private void OnEnable()
    {
        if (menuPerspectiveController != null)
        {
            menuPerspectiveController.OnHeadTrackingFailed
                += HandleHeadTrackingFailure;
        }
    }

    /// <summary>
    /// Poistaa tapahtumakuuntelijan.
    /// </summary>
    private void OnDisable()
    {
        if (menuPerspectiveController != null)
        {
            menuPerspectiveController.OnHeadTrackingFailed
                -= HandleHeadTrackingFailure;
        }
    }

    /// <summary>
    /// Valitsee virhesyytä vastaavan ilmoituksen
    /// ja välittää sen NotificationControllerille.
    /// </summary>
    private void HandleHeadTrackingFailure(
        HeadTrackingRunner.StartupFailure failure)
    {
        if (notificationController == null)
            return;

        string title;
        string message;

        switch (failure)
        {
            case HeadTrackingRunner.StartupFailure.NoWebcamFound:

                title = "CAMERA NOT FOUND";
                message = "No webcam was detected.";
                break;

            case HeadTrackingRunner.StartupFailure.InvalidCameraIndex:

                title = "CAMERA UNAVAILABLE";
                message = "The selected webcam is unavailable.";
                break;

            case HeadTrackingRunner.StartupFailure.WebcamTimeout:

                title = "CAMERA STARTUP FAILED";
                message = "The webcam did not start in time.";
                break;

            default:

                title = "HEAD TRACKING UNAVAILABLE";
                message = "Head Tracking could not be initialized.";
                break;
        }

        // Kaikissa käynnistysvirheissä käytetään
        // Mouse Trackingia korvaavana seurantatapana.
        message += "\n\nMouse Tracking has been enabled instead.";

        notificationController.ShowNotification(title, message);
    }
}