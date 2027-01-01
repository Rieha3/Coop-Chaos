
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Experimental.Rendering;
using System.Collections;
using Mediapipe.Tasks.Core;
using Mediapipe.Tasks.Vision.Core;
using Mediapipe.Unity.Experimental;
using Mediapipe.Tasks.Vision.FaceLandmarker;

public class HeadTrackingRunner : MonoBehaviour
{
    [Header("MediaPipe Model")]

    // MediaPipen kasvojentunnistusmalli.
    [SerializeField] private TextAsset faceLandmarkerModel;

    [Header("Webcam Settings")]

    [Tooltip("Index of the webcam device.")]
    [SerializeField, Min(0)] private int cameraIndex = 0;

    // Webkameralta pyydettävä resoluutio ja kuvataajuus.
    [SerializeField] private int cameraWidth = 640;
    [SerializeField] private int cameraHeight = 480;
    [SerializeField] private int cameraFPS = 30;

    // Webkameran todellinen toimintatila.
    [SerializeField] private bool isWebcamRunning;

    // Käytössä oleva webkamera.
    [SerializeField] private string activeCameraName;

    // Webkameran tuottama kuvatekstuuri.
    private WebCamTexture webcamTexture;

    // Tarjoaa olemassa olevan kamerakuvan muille
    // komponenteille käynnistämättä toista webkameraa.
    public WebCamTexture WebcamTexture => webcamTexture;

    /// <summary>
    /// Head Trackingin käynnistymisen mahdolliset virhesyyt.
    /// </summary>
    public enum StartupFailure
    {
        NoWebcamFound,
        InvalidCameraIndex,
        WebcamTimeout,
        InitializationFailed
    }

    /// <summary>
    /// Ilmoittaa muille järjestelmille Head Trackingin
    /// käynnistymisen epäonnistumisesta.
    /// </summary>
    public event Action<StartupFailure> OnStartupFailed;

    // Odottaa virhetapahtuman turvallista välittämistä.
    private StartupFailure? pendingStartupFailure;

    [Header("Runtime Status")]

    // Ilmaisee, onko tunnistusmoottori alustettu.
    [SerializeField] private bool isInitialized;

    [Header("Tracking Performance")]

    [Tooltip("Maximum tracking FPS. 0 = unlimited.")]
    [SerializeField, Min(0)] private int maxTrackingFPS = 30;

    // Testausta varten laskettavien kuvien kokonaismäärä.
    [SerializeField] private int submittedFrames;

    [Header("Tracking Controller")]

    [SerializeField]
    private HeadTrackingController headTrackingController;

    // Uudelleenkäytettävä kuvankäsittelyresurssi.
    private TextureFrame textureFrame;

    [SerializeField] private bool useAsyncReadback = true;
    [SerializeField] private int readbackErrors;
    private RenderTexture readbackTexture;
    private AsyncGPUReadbackRequest pendingRequest;
    private bool readbackPending;
    private double captureTime;
    private int captureRotation;

    // Kuvankäsittelyn ajoitus.
    private double nextTrackingTime;
    private long lastTimestamp = -1;

    // Varsinainen MediaPipe-tunnistusmoottori.
    private FaceLandmarker faceLandmarker;

    /// <summary>
    /// Välittää uudet webkamerakuvat MediaPipelle
    /// määritellyn FPS-rajoituksen mukaisesti.
    /// </summary>
    private void Update()
    {
        // Välitetään käynnistysvirhe turvallisesti Update-metodissa.
        // Vastaanottaja voi tällöin sammuttaa koko HeadTracking-objektin
        // keskeyttämättä sen käynnissä olevaa alustusta.
        if (pendingStartupFailure.HasValue)
        {
            StartupFailure failure = pendingStartupFailure.Value;
            pendingStartupFailure = null;

            OnStartupFailed?.Invoke(failure);
            return;
        }

        // Varmistetaan kaikkien tarvittavien osien toiminta.
        if (!isInitialized ||
            !isWebcamRunning ||
            webcamTexture == null ||
            textureFrame == null)
            return;

        // Valmistunut GPU-luku käsitellään ennen uuden kuvan vastaanottoa.
        // Kerrallaan sallitaan vain yksi keskeneräinen lukupyyntö.
        if (readbackPending)
        {
            if (!pendingRequest.done)
                return;

            readbackPending = false;
            if (pendingRequest.hasError)
            {
                readbackErrors++;
                useAsyncReadback = false;
                Debug.LogWarning("Head Tracking: Async readback failed; using synchronous copy.");
                return;
            }

            // TextureFrame omistaa tämän CPU-tekstuurin.
            var cpuTexture = (Texture2D)textureFrame.texture;
            cpuTexture.LoadRawTextureData(pendingRequest.GetData<byte>());
            cpuTexture.Apply(false, false);
            SubmitFrame(captureTime, captureRotation);
        }

        // Ei käsitellä samaa kamerakuvaa uudelleen.
        if (!webcamTexture.didUpdateThisFrame)
            return;

        double currentTime = Time.realtimeSinceStartupAsDouble;

        // Rajoitetaan laskentataajuutta.
        if (maxTrackingFPS > 0)
        {
            if (currentTime < nextTrackingTime)
                return;

            double interval = 1.0 / maxTrackingFPS;

            nextTrackingTime = Math.Max(
                nextTrackingTime + interval,
                currentTime
            );
        }

        // Asynkroninen GPU -> CPU -kopiointi. Kuvan aikaleima ja
        // rotaatio tallennetaan kuvaushetkellä, ei lukupyynnön valmistuessa.
        if (useAsyncReadback && SystemInfo.supportsAsyncGPUReadback)
        {
            if (readbackTexture == null)
            {
                var format = GraphicsFormatUtility.GetGraphicsFormat(TextureFormat.RGBA32, true);
                readbackTexture = new RenderTexture(textureFrame.width, textureFrame.height, 0, format);
                if (!readbackTexture.Create())
                {
                    Destroy(readbackTexture);
                    readbackTexture = null;
                    useAsyncReadback = false;
                    Debug.LogWarning("Head Tracking: RenderTexture creation failed; using synchronous copy.");
                    return;
                }
            }

            bool flip = webcamTexture.videoVerticallyMirrored;
            var previous = RenderTexture.active;
            try
            {
                Graphics.Blit(webcamTexture, readbackTexture,
                    new Vector2(1f, flip ? -1f : 1f),
                    new Vector2(0f, flip ? 1f : 0f));
            }
            finally
            {
                RenderTexture.active = previous;
            }

            captureTime = currentTime;
            captureRotation = webcamTexture.videoRotationAngle;
            pendingRequest = AsyncGPUReadback.Request(readbackTexture, 0, TextureFormat.RGBA32);
            readbackPending = true;
            return;
        }

        // Synkroninen varatapa ja vertailutesti.
        textureFrame.ReadTextureOnCPU(
            webcamTexture,
            false,
            webcamTexture.videoVerticallyMirrored
        );

        SubmitFrame(currentTime, webcamTexture.videoRotationAngle);
    }

    /// <summary>
    /// Lähettää valmiin CPU-kuvan MediaPipen tunnistusmoottorille.
    /// </summary>
    private void SubmitFrame(double currentTime, int rotation)
    {
        // Muodostetaan MediaPipen käyttämä kuva.
        using var image = textureFrame.BuildCPUImage();

        // MediaPipe edellyttää kasvavia aikaleimoja.
        long timestamp = Math.Max(
            (long)(currentTime * 1000),
            lastTimestamp + 1
        );

        lastTimestamp = timestamp;

        // Huomioidaan kamerakuvan rotaatio.
        var imageOptions = new ImageProcessingOptions(
            rotationDegrees: rotation
        );

        // Lähetetään kuva asynkroniseen kasvojentunnistukseen.
        faceLandmarker.DetectAsync(
            image,
            timestamp,
            imageOptions
        );

        submittedFrames++;
    }

    private void OnEnable()
    {
        // Poistetaan mahdollinen edellisen käynnistyskerran virhe.
        pendingStartupFailure = null;

        InitializeFaceLandmarker();

        // Käynnistetään kamera vain onnistuneen alustuksen jälkeen.
        if (isInitialized)
        {
            StartCoroutine(StartWebcam());
        }
        else
        {
            pendingStartupFailure = StartupFailure.InitializationFailed;
        }
    }


    /// <summary>
    /// Alustaa MediaPipen tunnistusmoottorin suoraan
    /// Inspectorissa annetusta mallitiedostosta.
    /// </summary>
    private void InitializeFaceLandmarker()
    {
        if (isInitialized)
            return;

        if (faceLandmarkerModel == null)
        {
            Debug.LogError("Face Landmarker model is missing.");
            return;
        }

        try
        {
            // Ladataan malli suoraan tavutaulukosta.
            // Erillistä AssetLoaderia ei tarvita.
            var baseOptions = new BaseOptions(
                delegateCase: BaseOptions.Delegate.CPU,
                modelAssetBuffer: faceLandmarkerModel.bytes
            );

            // Määritellään tunnistusmoottorin asetukset.
            var options = new FaceLandmarkerOptions(
                baseOptions,
                runningMode: RunningMode.LIVE_STREAM,
                numFaces: 1,
                minFaceDetectionConfidence: 0.5f,
                minFacePresenceConfidence: 0.5f,
                minTrackingConfidence: 0.5f,
                outputFaceBlendshapes: false,
                outputFaceTransformationMatrixes: true,
                resultCallback: OnFaceLandmarkResult
            );

            // Luodaan varsinainen tunnistusmoottori.
            faceLandmarker =
                FaceLandmarker.CreateFromOptions(options);

            isInitialized = true;

            Debug.Log("Head Tracking: FaceLandmarker initialized.");
        }
        catch (Exception exception)
        {
            isInitialized = false;
            Debug.LogException(exception);
        }
    }



    /// <summary>
    /// Vastaanottaa MediaPipen tunnistustulokset ja
    /// välittää pään sijainnin ja asennon kontrollerille.
    /// Metodia voidaan kutsua taustasäikeestä.
    /// </summary>
    private void OnFaceLandmarkResult(
        FaceLandmarkerResult result,
        Mediapipe.Image image,
        long timestamp)
    {
        if (ReferenceEquals(headTrackingController, null))
            return;

        // Haetaan tunnistettujen kasvojen muunnosmatriisit.
        var matrices = result.facialTransformationMatrixes;

        // Tarkistetaan, tunnistettiinko kasvot.
        bool detected = matrices != null && matrices.Count > 0;

        // Välitetään ensimmäisen henkilön muunnosmatriisi
        // ja tieto tunnistuksen onnistumisesta.
        headTrackingController.ReceiveTrackingData(
            detected ? matrices[0] : default,
            detected
        );
    }


    /// <summary>
    /// Vapauttaa MediaPipen tunnistusmoottorin resurssit.
    /// </summary>
    private void OnDisable()
    {
        // Ei välitetä vanhoja virheitä seuraavalla käynnistyskerralla.
        pendingStartupFailure = null;
        
        // Pysäytetään käynnissä olevat coroutinet.
        StopAllCoroutines();

        // Odotetaan vain sammutettaessa, ettei GPU käytä vapautettua tekstuuria.
        if (readbackPending)
        {
            pendingRequest.WaitForCompletion();
            readbackPending = false;
        }
        if (readbackTexture != null)
        {
            readbackTexture.Release();
            Destroy(readbackTexture);
            readbackTexture = null;
        }

        // Vapautetaan webkamera.
        StopWebcam();

        // Vapautetaan MediaPipe-tunnistusmoottori.
        try
        {
            faceLandmarker?.Close();
        }
        finally
        {
            faceLandmarker = null;
            isInitialized = false;

            textureFrame?.Dispose();
            textureFrame = null;
        }
    }

    /// <summary>
    /// Valitsee ja käynnistää webkameran.
    /// Odottaa, kunnes kamera tuottaa käyttökelpoista kuvaa.
    /// </summary>
    private IEnumerator StartWebcam()
    {
        var devices = WebCamTexture.devices;

        // Tarkistetaan, että webkameroita on saatavilla.
        if (devices.Length == 0)
        {
            Debug.LogWarning("Head Tracking: No webcam found.");

            pendingStartupFailure = StartupFailure.NoWebcamFound;

            yield break;
        }

        // Tulostetaan käytettävissä olevat kamerat.
        for (int i = 0; i < devices.Length; i++)
        {
            Debug.Log($"Webcam {i}: {devices[i].name}");
        }

        // Varmistetaan kameran indeksin kelvollisuus.
        if (cameraIndex < 0 || cameraIndex >= devices.Length)
        {
            Debug.LogWarning("Head Tracking: Invalid camera index.");

            pendingStartupFailure = StartupFailure.InvalidCameraIndex;

            yield break;
        }

        activeCameraName = devices[cameraIndex].name;

        webcamTexture = new WebCamTexture(
            activeCameraName,
            cameraWidth,
            cameraHeight,
            cameraFPS
        );

        webcamTexture.Play();

        // Annetaan kameralle enintään 10 sekuntia
        // aikaa käynnistyä.
        float timeout = Time.realtimeSinceStartup + 10f;

        while (webcamTexture.width <= 16 ||
            !webcamTexture.didUpdateThisFrame)
        {
            if (Time.realtimeSinceStartup >= timeout)
            {
                Debug.LogWarning("Head Tracking: Webcam timeout.");
                StopWebcam();

                pendingStartupFailure = StartupFailure.WebcamTimeout;

                yield break;
            }

            yield return null;
        }

        isWebcamRunning = true;

        Debug.Log(
            $"Head Tracking: Webcam started: " +
            $"{activeCameraName}, " +
            $"{webcamTexture.width}x{webcamTexture.height}"
        );

        // Luodaan kuvankäsittelyresurssi kameran
        // todellisen resoluution perusteella.
        textureFrame = new TextureFrame(
            webcamTexture.width,
            webcamTexture.height,
            TextureFormat.RGBA32
        );

        readbackErrors = 0;
        submittedFrames = 0;
        lastTimestamp = -1;
        nextTrackingTime = Time.realtimeSinceStartupAsDouble;
    }

    /// <summary>
    /// Sammuttaa webkameran ja vapauttaa sen resurssit.
    /// </summary>
    private void StopWebcam()
    {
        if (webcamTexture != null)
        {
            webcamTexture.Stop();
            Destroy(webcamTexture);
            webcamTexture = null;
        }

        isWebcamRunning = false;
        activeCameraName = string.Empty;
    }
}