using UnityEngine;

public class HeadPerspectiveController : MonoBehaviour
{
    [Header("References")]

    [SerializeField]
    private HeadTrackingController headTrackingController;

    [Header("Position Sensitivity")]

    [SerializeField] private float horizontalSensitivity = 0.1f;
    [SerializeField] private float verticalSensitivity = 0.1f;
    [SerializeField] private float depthSensitivity = 0.05f;

    [Header("Rotation Sensitivity")]

    [SerializeField] private float yawSensitivity = 0.2f;
    [SerializeField] private float pitchSensitivity = 0.2f;
    [SerializeField] private float rollSensitivity = 0.5f;

    [Header("Movement Limits")]

    [SerializeField] private float maxHorizontalMovement = 3f;
    [SerializeField] private float maxVerticalMovement = 2f;
    [SerializeField] private float maxDepthMovement = 2f;
    [SerializeField] private float maxRotation = 20f;

    // Kameran alkuperäinen sijainti ja rotaatio.
    private Vector3 initialPosition;
    private Quaternion initialRotation;

    // Tallennetaan kameran lähtöasento.
    private void OnEnable()
    {
        initialPosition = transform.localPosition;
        initialRotation = transform.localRotation;
    }

    // Liikutetaan kameraa seurantatietojen perusteella
    // sen jälkeen, kun HeadTrackingController on päivittynyt.
    private void LateUpdate()
    {
        if (headTrackingController == null)
            return;

        Vector3 position =
            headTrackingController.SmoothedPosition;

        Vector3 rotation =
            headTrackingController.SmoothedRotation;

        // Muunnetaan MediaPipen sijaintitiedot
        // Unity-kameran liikkeiksi.
        Vector3 movement = new Vector3(
            Mathf.Clamp(
                position.x * horizontalSensitivity,
                -maxHorizontalMovement,
                maxHorizontalMovement),

            Mathf.Clamp(
                position.y * verticalSensitivity,
                -maxVerticalMovement,
                maxVerticalMovement),

            Mathf.Clamp(
                -position.z * depthSensitivity,
                -maxDepthMovement,
                maxDepthMovement)
        );

        // Muunnetaan pään rotaatio kameran rotaatioksi.
        Vector3 cameraRotation = new Vector3(
            Mathf.Clamp(
                rotation.x * pitchSensitivity,
                -maxRotation, maxRotation),

            Mathf.Clamp(
                rotation.y * yawSensitivity,
                -maxRotation, maxRotation),

            Mathf.Clamp(
                rotation.z * rollSensitivity,
                -maxRotation, maxRotation)
        );

        // Sovelletaan liikkeet suhteessa lähtöasentoon.
        transform.localPosition =
            initialPosition + initialRotation * movement;

        transform.localRotation =
            initialRotation * Quaternion.Euler(cameraRotation);
    }

    // Palautetaan kamera lähtöasentoon,
    // jos komponentti poistetaan käytöstä.
    private void OnDisable()
    {
        transform.localPosition = initialPosition;
        transform.localRotation = initialRotation;
    }
}