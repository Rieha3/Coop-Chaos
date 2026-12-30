using UnityEngine;
using UnityEngine.UI;

public class HeadTrackingDebugView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HeadTrackingRunner headTrackingRunner;
    [SerializeField] private RawImage webcamPreview;

    [Header("Preview Settings")]
    [SerializeField] private bool mirrorHorizontally = true;

    /// <summary>
    /// Näyttää HeadTrackingRunnerin olemassa olevan kamerakuvan.
    /// Ei käynnistä omaa webkamerayhteyttä.
    /// </summary>
    private void Update()
    {
        if (headTrackingRunner == null || webcamPreview == null)
            return;

        WebCamTexture webcam = headTrackingRunner.WebcamTexture;

        // Piilotetaan esikatselu, jos kamera ei ole käynnissä.
        if (webcam == null || !webcam.isPlaying)
        {
            webcamPreview.enabled = false;
            webcamPreview.texture = null;
            return;
        }

        webcamPreview.enabled = true;
        webcamPreview.texture = webcam;

        // Peilataan kuva tarvittaessa luonnolliseksi peilikuvaksi.
        float x = mirrorHorizontally ? 1f : 0f;
        float width = mirrorHorizontally ? -1f : 1f;

        // Korjataan kameran mahdollinen pystysuuntainen peilaus.
        float y = webcam.videoVerticallyMirrored ? 1f : 0f;
        float height = webcam.videoVerticallyMirrored ? -1f : 1f;

        webcamPreview.uvRect = new Rect(x, y, width, height);

        // Huomioidaan kamerakuvan rotaatio.
        webcamPreview.rectTransform.localEulerAngles =
            new Vector3(0f, 0f, -webcam.videoRotationAngle);
    }

    /// <summary>
    /// Piilotetaan kamerakuva, kun debug-komponentti sammutetaan.
    /// </summary>
    private void OnDisable()
    {
        if (webcamPreview != null)
        {
            webcamPreview.enabled = false;
            webcamPreview.texture = null;
        }
    }
}