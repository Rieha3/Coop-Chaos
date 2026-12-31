using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ResolutionDropdownUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Dropdown dropdown;

    // Lista yksilöllisistä resoluutioista.
    private readonly List<Vector2Int> resolutions = new();

    /// <summary>
    /// Muodostaa resoluutiolistan välilehteä avattaessa
    /// ja rekisteröi tapahtumakuuntelijat.
    /// </summary>
    private void OnEnable()
    {
        if (dropdown == null)
            return;

        PopulateResolutions();

        dropdown.onValueChanged.AddListener(OnResolutionChanged);

        if (SettingsManager.Instance != null)
            SettingsManager.Instance.OnSettingsReset += PopulateResolutions;
    }

    /// <summary>
    /// Poistaa tapahtumakuuntelijat välilehteä suljettaessa.
    /// </summary>
    private void OnDisable()
    {
        if (dropdown != null)
            dropdown.onValueChanged.RemoveListener(OnResolutionChanged);

        if (SettingsManager.Instance != null)
            SettingsManager.Instance.OnSettingsReset -= PopulateResolutions;
    }

    /// <summary>
    /// Hakee näytön tukemat resoluutiot.
    /// Poistaa eri virkistystaajuuksista johtuvat duplikaatit.
    /// </summary>
    private void PopulateResolutions()
    {
        resolutions.Clear();

        foreach (Resolution resolution in Screen.resolutions)
        {
            Vector2Int size = new Vector2Int(
                resolution.width,
                resolution.height);

            if (!resolutions.Contains(size))
                resolutions.Add(size);
        }

        // Varmistetaan, että nykyinen resoluutio
        // löytyy listasta myös ikkunatilassa.
        Vector2Int currentResolution =
            SettingsManager.Instance != null
                ? SettingsManager.Instance.GetResolution()
                : new Vector2Int(Screen.width, Screen.height);

        if (!resolutions.Contains(currentResolution))
            resolutions.Add(currentResolution);

        // Järjestetään resoluutiot pienimmästä suurimpaan.
        resolutions.Sort((a, b) =>
        {
            int widthComparison = a.x.CompareTo(b.x);

            return widthComparison != 0
                ? widthComparison
                : a.y.CompareTo(b.y);
        });

        List<string> options = new();

        foreach (Vector2Int resolution in resolutions)
        {
            options.Add($"{resolution.x} × {resolution.y}");
        }

        dropdown.ClearOptions();
        dropdown.AddOptions(options);

        RefreshSelection();
    }

    /// <summary>
    /// Päivittää Dropdownin vastaamaan SettingsManagerin arvoa
    /// käynnistämättä uutta resoluution vaihtoa.
    /// </summary>
    private void RefreshSelection()
    {
        if (SettingsManager.Instance == null)
            return;

        Vector2Int currentResolution =
            SettingsManager.Instance.GetResolution();

        int index = resolutions.IndexOf(currentResolution);

        if (index >= 0)
        {
            dropdown.SetValueWithoutNotify(index);
            dropdown.RefreshShownValue();
        }
    }

    /// <summary>
    /// Välittää käyttäjän valitseman resoluution
    /// SettingsManagerille.
    /// </summary>
    private void OnResolutionChanged(int index)
    {
        if (SettingsManager.Instance == null)
            return;

        if (index < 0 || index >= resolutions.Count)
            return;

        Vector2Int resolution = resolutions[index];

        SettingsManager.Instance.SetResolution(
            resolution.x,
            resolution.y);
    }
}
