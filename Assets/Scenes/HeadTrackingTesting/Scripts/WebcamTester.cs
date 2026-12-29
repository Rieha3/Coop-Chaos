using UnityEngine;
using UnityEngine.UI;

public class WebcamTester : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RawImage webcamPreview;

    [Header("Camera Settings")]
    [SerializeField] private int cameraIndex = 0;
    [SerializeField] private int requestedWidth = 640;
    [SerializeField] private int requestedHeight = 480;
    [SerializeField] private int requestedFPS = 30;
    [SerializeField] private bool mirrorHorizontally = true;

    private WebCamTexture webcamTexture;
    private bool cameraReady;

    // Etsitään käytettävissä olevat webkamerat
    // ja käynnistetään valittu kamera.
    private void OnEnable()
    {
        WebCamDevice[] devices = WebCamTexture.devices;

        Debug.Log("Webcams found: " + devices.Length);

        for (int i = 0; i < devices.Length; i++)
        {
            Debug.Log("Camera " + i + ": " + devices[i].name);
        }

        if (devices.Length == 0)
        {
            Debug.LogWarning("No webcam found.");
            return;
        }

        if (webcamPreview == null)
        {
            Debug.LogWarning("Webcam Preview is missing.");
            return;
        }

        cameraIndex = Mathf.Clamp(
            cameraIndex, 0, devices.Length - 1);

        webcamTexture = new WebCamTexture(
            devices[cameraIndex].name,
            requestedWidth,
            requestedHeight,
            requestedFPS);

        webcamPreview.texture = webcamTexture;
        webcamTexture.Play();

        Debug.Log("Starting webcam: " +
            devices[cameraIndex].name);
    }

    private void Update()
    {
        if (webcamTexture == null ||
            !webcamTexture.didUpdateThisFrame)
        {
            return;
        }

        // Ilmoitetaan kameran todellinen resoluutio,
        // kun ensimmäinen käyttökelpoinen kuva saadaan.
        if (!cameraReady && webcamTexture.width > 16)
        {
            cameraReady = true;

            Debug.Log("Webcam ready: " +
                webcamTexture.width + " x " +
                webcamTexture.height);
        }

        // Korjataan tarvittaessa kuvan peilaus.
        webcamPreview.uvRect = new Rect(
            mirrorHorizontally ? 1f : 0f,
            webcamTexture.videoVerticallyMirrored ? 1f : 0f,
            mirrorHorizontally ? -1f : 1f,
            webcamTexture.videoVerticallyMirrored ? -1f : 1f);

        // Huomioidaan kameran ilmoittama kuvan rotaatio.
        webcamPreview.rectTransform.localRotation =
            Quaternion.Euler(
                0f, 0f, -webcamTexture.videoRotationAngle);
    }

    // Vapautetaan kamera, kun komponentti
    // poistetaan käytöstä tai scene suljetaan.
    private void OnDisable()
    {
        if (webcamTexture != null)
        {
            webcamTexture.Stop();

            if (webcamPreview != null)
                webcamPreview.texture = null;

            Destroy(webcamTexture);
            webcamTexture = null;
        }

        cameraReady = false;
    }
}