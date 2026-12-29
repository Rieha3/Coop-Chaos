using UnityEngine;
using UnityEngine.InputSystem;

public class MousePerspectiveController : MonoBehaviour
{
    [Header("Camera Movement")]

    [SerializeField, Range(0f, 10f)]
    private float horizontalMovement = 2f;

    [SerializeField, Range(0f, 5f)]
    private float verticalMovement = 0.8f;

    [Header("Camera Rotation")]

    [SerializeField, Range(0f, 20f)]
    private float horizontalRotation = 5f;

    [SerializeField, Range(0f, 20f)]
    private float verticalRotation = 3f;

    [Header("Smoothing")]

    [SerializeField, Range(1f, 20f)]
    private float smoothing = 5f;

    private Vector3 initialPosition;
    private Quaternion initialRotation;

    // Tallennetaan kameran alkuperäinen asento.
    private void OnEnable()
    {
        initialPosition = transform.localPosition;
        initialRotation = transform.localRotation;
    }

    private void LateUpdate()
    {
        Vector2 input = Vector2.zero;

        // Luetaan hiiren sijainti uudella Input Systemillä.
        if (Mouse.current != null && Application.isFocused)
        {
            Vector2 mousePosition =
                Mouse.current.position.ReadValue();

            // Muunnetaan hiiren sijainti välille -1...1.
            // Ruudun keskikohta vastaa arvoa 0.
            input.x = Mathf.Clamp(
                mousePosition.x / Screen.width * 2f - 1f,
                -1f, 1f);

            input.y = Mathf.Clamp(
                mousePosition.y / Screen.height * 2f - 1f,
                -1f, 1f);
        }

        // Lasketaan kameran tavoitesijainti.
        Vector3 targetPosition = initialPosition +
            new Vector3(
                input.x * horizontalMovement,
                input.y * verticalMovement,
                0f);

        // Lasketaan kameran tavoiterotaatio.
        Quaternion targetRotation = initialRotation *
            Quaternion.Euler(
                -input.y * verticalRotation,
                input.x * horizontalRotation,
                0f);

        // Ruudunpäivitysnopeudesta riippumaton pehmennys.
        float blend = 1f - Mathf.Exp(
            -smoothing * Time.unscaledDeltaTime);

        transform.localPosition = Vector3.Lerp(
            transform.localPosition,
            targetPosition,
            blend);

        transform.localRotation = Quaternion.Slerp(
            transform.localRotation,
            targetRotation,
            blend);
    }

    // Palautetaan alkuperäinen kameran asento,
    // kun komponentti poistetaan käytöstä.
    private void OnDisable()
    {
        transform.localPosition = initialPosition;
        transform.localRotation = initialRotation;
    }
}