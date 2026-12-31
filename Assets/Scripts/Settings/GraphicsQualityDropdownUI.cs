using UnityEngine;
using TMPro;

public class GraphicsQualityDropdownUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Dropdown dropdown;

    /// <summary>
    /// Luo grafiikkatasojen vaihtoehdot ja rekisteröi
    /// tapahtumakuuntelijat välilehteä avattaessa.
    /// </summary>
    private void OnEnable()
    {
        if (dropdown == null)
            return;

        PopulateQualityOptions();
        RefreshSelection();

        dropdown.onValueChanged.AddListener(OnQualityChanged);

        if (SettingsManager.Instance != null)
            SettingsManager.Instance.OnSettingsReset += RefreshSelection;
    }

    /// <summary>
    /// Poistaa tapahtumakuuntelijat välilehteä suljettaessa.
    /// </summary>
    private void OnDisable()
    {
        if (dropdown != null)
            dropdown.onValueChanged.RemoveListener(OnQualityChanged);

        if (SettingsManager.Instance != null)
            SettingsManager.Instance.OnSettingsReset -= RefreshSelection;
    }

    /// <summary>
    /// Hakee kaikki projektissa määritellyt grafiikkatasot
    /// automaattisesti Unityn Quality Settings -asetuksista.
    /// </summary>
    private void PopulateQualityOptions()
    {
        dropdown.ClearOptions();

        dropdown.AddOptions(
            new System.Collections.Generic.List<string>(
                QualitySettings.names));
    }

    /// <summary>
    /// Päivittää Dropdownin vastaamaan nykyistä
    /// grafiikka-asetusta ilman muutostapahtumaa.
    /// </summary>
    private void RefreshSelection()
    {
        if (SettingsManager.Instance == null)
            return;

        int currentQuality =
            SettingsManager.Instance.GetGraphicsQuality();

        dropdown.SetValueWithoutNotify(currentQuality);
        dropdown.RefreshShownValue();
    }

    /// <summary>
    /// Välittää käyttäjän valitseman grafiikkatason
    /// SettingsManagerille.
    /// </summary>
    private void OnQualityChanged(int qualityIndex)
    {
        if (SettingsManager.Instance == null)
            return;

        SettingsManager.Instance.SetGraphicsQuality(qualityIndex);
    }
}