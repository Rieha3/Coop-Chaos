using UnityEngine;

public class HeadTrackingController : MonoBehaviour
{
    [Header("Runtime Debug Information")]

    [SerializeField] private bool isTracking;

    [SerializeField] private float positionX;
    [SerializeField] private float positionY;
    [SerializeField] private float positionZ;

    [SerializeField] private float yaw;
    [SerializeField] private float pitch;
    [SerializeField] private float roll;

    [Header("Tracking Settings")]

    [SerializeField] private float trackingTimeout = 0.5f;

    [Header("Tracking Stability")]

    [SerializeField, Min(0f)] private float trackingLossGracePeriod = 0.3f;
    [SerializeField, Min(0f)] private float maxPositionJump = 5f;
    [SerializeField, Min(0f)] private float maxRotationJump = 20f;
    [SerializeField, Min(0.1f)] private float reacquisitionSmoothing = 3f;
    [SerializeField, Min(0f)] private float reacquisitionDuration = 0.5f;
    [SerializeField, Min(2)] private int jumpConfirmationFrames = 3;

    [SerializeField] private bool isHoldingPose;
    [SerializeField] private bool isReacquiring;
    [SerializeField] private int rejectedSamples;

    [Header("Calibration")]

    [SerializeField] private bool isCalibrated;

    [SerializeField] private Vector3 calibratedPosition;
    [SerializeField] private Vector3 calibratedRotation;

    [Header("Smoothing Settings")]

    [SerializeField, Min(0.1f)]
    private float smoothing = 8f;

    [SerializeField, Min(0f)]
    private float positionDeadZone = 0.3f;

    [SerializeField, Min(0f)]
    private float rotationDeadZone = 1f;

    [Header("Smoothed Output")]

    [SerializeField] private Vector3 smoothedPosition;
    [SerializeField] private Vector3 smoothedRotation;

    [Header("Performance Monitoring")]

    [SerializeField] private float trackingFPS;

    // Vastaanotettujen onnistuneiden seurantatulosten määrä.
    private int trackingFrameCount;

    // Mittausjakson kulunut aika.
    private float trackingMeasurementTime;

    // Julkinen rajapinta muille komponenteille.
    // Arvoja voidaan lukea, mutta ei muuttaa ulkopuolelta.
    public Vector3 SmoothedPosition => smoothedPosition;
    public Vector3 SmoothedRotation => smoothedRotation;
    public bool IsTracking => isTracking;
    public bool IsCalibrated => isCalibrated;

    // Käyttäjän neutraali pään sijainti ja asento.
    private Vector3 neutralPosition;
    private Quaternion neutralRotation;

    // Viimeisin MediaPipelta saatu pään asento.
    private Vector3 currentPosition;
    private Quaternion currentRotation;

    // Säieturvallinen tiedonsiirto MediaPipelta.
    private readonly object dataLock = new object();

    private Matrix4x4 latestMatrix;
    private bool hasFace;
    private bool newDataAvailable;

    private float lastTrackingTime;
    private float lastAcceptedTime;
    private float reacquisitionUntil;
    private bool hasAcceptedPose;
    private int consecutiveJumps;
    private Vector3 candidatePosition;
    private Quaternion candidateRotation;

    // Hylätään yksittäiset suuret hypyt. Useampi keskenään
    // johdonmukainen mittaus hyväksytään uutena asentona.
    private bool AcceptPose(Vector3 position, Quaternion rotation)
    {
        if (!hasAcceptedPose || Time.unscaledTime - lastAcceptedTime > trackingTimeout)
        {
            consecutiveJumps = 0;
            return true;
        }

        if (!IsLargeJump(currentPosition, currentRotation, position, rotation))
        {
            consecutiveJumps = 0;
            return true;
        }

        if (consecutiveJumps == 0 ||
            IsLargeJump(candidatePosition, candidateRotation, position, rotation))
            consecutiveJumps = 1;
        else
            consecutiveJumps++;

        candidatePosition = position;
        candidateRotation = rotation;

        if (consecutiveJumps >= Mathf.Max(2, jumpConfirmationFrames))
        {
            consecutiveJumps = 0;
            return true;
        }

        rejectedSamples++;
        return false;
    }

    // Nolla poistaa kyseisen hyppyrajan käytöstä.
    private bool IsLargeJump(Vector3 a, Quaternion ar, Vector3 b, Quaternion br)
    {
        return (maxPositionJump > 0f && Vector3.Distance(a, b) > maxPositionJump) ||
               (maxRotationJump > 0f && Quaternion.Angle(ar, br) > maxRotationJump);
    }

    // MediaPipen callback kutsuu tätä metodia.
    // Tässä ei käsitellä Unityn peliobjekteja.
    public void ReceiveTrackingData(Matrix4x4 matrix, bool detected)
    {
        lock (dataLock)
        {
            latestMatrix = matrix;
            hasFace = detected;
            newDataAvailable = true;

            // Lasketaan jokainen onnistunut kasvojen seurantatulos.
            if (detected)
            {
                trackingFrameCount++;
            }
        }
    }

    // Käsitellään vastaanotettu tieto Unityn pääsäikeessä.
    private void Update()
    {
        Matrix4x4 matrix;
        bool detected;
        bool received;

        lock (dataLock)
        {
            matrix = latestMatrix;
            detected = hasFace;
            received = newDataAvailable;

            newDataAvailable = false;
        }

        float now = Time.unscaledTime;
        bool wasTracking = isTracking;

        if (received)
        {
            if (detected)
            {
                lastTrackingTime = now;
                Vector3 position = matrix.GetColumn(3);
                Quaternion rotation = matrix.rotation;

                if (AcceptPose(position, rotation))
                {
                    // Palautuva seuranta pehmennetään määräajaksi.
                    if (hasAcceptedPose && (!wasTracking || isHoldingPose ||
                        now - lastAcceptedTime > trackingTimeout))
                        reacquisitionUntil = now + reacquisitionDuration;

                    currentPosition = position;
                    currentRotation = rotation;
                    hasAcceptedPose = true;
                    lastAcceptedTime = now;
                    isTracking = true;

                    positionX = position.x;
                    positionY = position.y;
                    positionZ = position.z;
                    Vector3 angles = rotation.eulerAngles;
                    pitch = NormalizeAngle(angles.x);
                    yaw = NormalizeAngle(angles.y);
                    roll = NormalizeAngle(angles.z);

                    if (!isCalibrated)
                        Calibrate();

                    calibratedPosition = currentPosition - neutralPosition;
                    Quaternion relativeRotation = Quaternion.Inverse(neutralRotation) * currentRotation;
                    Vector3 relativeAngles = relativeRotation.eulerAngles;
                    calibratedRotation = new Vector3(
                        NormalizeAngle(relativeAngles.x),
                        NormalizeAngle(relativeAngles.y),
                        NormalizeAngle(relativeAngles.z));
                }
                else
                {
                    // Hylätty mittaus ei muuta hyväksyttyä asentoa.
                    isTracking = false;
                }
            }
            else
            {
                isTracking = false;
                consecutiveJumps = 0;
            }
        }

        // Havaitaan myös tulosvirran hiljentyminen.
        if (now - lastTrackingTime > trackingTimeout)
            isTracking = false;

        // Lyhyen katkoksen aikana jäädytetään näkyvä perspektiivi.
        // Aika lasketaan viimeisestä hyväksytystä mittauksesta.
        isHoldingPose = hasAcceptedPose && !isTracking &&
            now - lastAcceptedTime <= trackingLossGracePeriod;
        isReacquiring = isTracking && now < reacquisitionUntil;

        if (isHoldingPose)
        {
            UpdateTrackingFPS();
            return;
        }

        // Pitkän katkoksen jälkeen palataan pehmeästi neutraaliin.
        Vector3 targetPosition = isTracking && isCalibrated
            ? ApplyDeadZone(calibratedPosition, positionDeadZone)
            : Vector3.zero;
        Vector3 targetRotation = isTracking && isCalibrated
            ? ApplyDeadZone(calibratedRotation, rotationDeadZone)
            : Vector3.zero;

        float activeSmoothing = isReacquiring || !isTracking
            ? reacquisitionSmoothing : smoothing;
        float blend = 1f - Mathf.Exp(-activeSmoothing * Time.unscaledDeltaTime);

        // Pehmennetään sijainti.
        smoothedPosition = Vector3.Lerp(
            smoothedPosition, targetPosition, blend);

        // Pehmennetään rotaatio huomioiden kulmien kiertyminen.
        smoothedRotation = new Vector3(
            Mathf.LerpAngle(smoothedRotation.x, targetRotation.x, blend),
            Mathf.LerpAngle(smoothedRotation.y, targetRotation.y, blend),
            Mathf.LerpAngle(smoothedRotation.z, targetRotation.z, blend)
        );

        UpdateTrackingFPS();
    }

    // Määrittelee käyttäjän nykyisen pään asennon
    // neutraaliksi lähtöasennoksi.
    [ContextMenu("Calibrate Head Position")]
    public void Calibrate()
    {
        if (!isTracking)
            return;

        neutralPosition = currentPosition;
        neutralRotation = currentRotation;

        isCalibrated = true;

        calibratedPosition = Vector3.zero;
        calibratedRotation = Vector3.zero;
    }

    // Suodatetaan pienet mittausvaihtelut jokaiselta akselilta.
    private Vector3 ApplyDeadZone(Vector3 value, float threshold)
    {
        return new Vector3(
            ApplyDeadZone(value.x, threshold),
            ApplyDeadZone(value.y, threshold),
            ApplyDeadZone(value.z, threshold)
        );
    }

    // Poistetaan kuollut alue ilman äkillistä hyppäystä
    // raja-arvon ylittyessä.
    private float ApplyDeadZone(float value, float threshold)
    {
        return Mathf.Sign(value) *
            Mathf.Max(0f, Mathf.Abs(value) - threshold);
    }

    // Muunnetaan kulma välille -180...180 astetta.
    private float NormalizeAngle(float angle)
    {
        return Mathf.DeltaAngle(0f, angle);
    }

    // Päivitetään seurantataajuus noin kerran sekunnissa.
    private void UpdateTrackingFPS()
    {
        trackingMeasurementTime += Time.unscaledDeltaTime;

        if (trackingMeasurementTime >= 1f)
        {
            lock (dataLock)
            {
                trackingFPS =
                    trackingFrameCount / trackingMeasurementTime;

                trackingFrameCount = 0;
            }

            trackingMeasurementTime = 0f;
        }
    }
}