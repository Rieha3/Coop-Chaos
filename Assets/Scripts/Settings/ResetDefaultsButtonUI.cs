using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ResetDefaultsButtonUI : MonoBehaviour
{
    private Button button;

    /// <summary>
    /// Hakee painikkeen Button-komponentin.
    /// </summary>
    private void Awake()
    {
        button = GetComponent<Button>();
    }

    /// <summary>
    /// Rekisteröi painikkeen tapahtumakuuntelijan.
    /// </summary>
    private void OnEnable()
    {
        button.onClick.AddListener(ResetDefaults);
    }

    /// <summary>
    /// Poistaa tapahtumakuuntelijan.
    /// </summary>
    private void OnDisable()
    {
        button.onClick.RemoveListener(ResetDefaults);
    }

    /// <summary>
    /// Pyytää SettingsManageria palauttamaan
    /// kaikki pelaaja-asetukset oletusarvoihin.
    /// </summary>
    private void ResetDefaults()
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.ResetDefaults();
        }
        else
        {
            Debug.LogWarning("SettingsManager not found.");
        }
    }
}
