using UnityEngine;
using TMPro;

public class DisplayModeDropdownUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Dropdown dropdown;

    // Näyttötilat samassa järjestyksessä kuin
    // Dropdownin vaihtoehdot.
    private readonly FullScreenMode[] displayModes =
    {
        FullScreenMode.ExclusiveFullScreen,
        FullScreenMode.FullScreenWindow,
        FullScreenMode.Windowed
    };

    /// <summary>
    /// Päivittää käyttöliittymän ja rekisteröi
    /// tapahtumakuuntelijat välilehteä avattaessa.
    /// </summary>
    private void OnEnable()
    {
        if (dropdown == null)
            return;

        RefreshSelection();

        dropdown.onValueChanged.AddListener(OnDisplayModeChanged);

        if (SettingsManager.Instance != null)
            SettingsManager.Instance.OnSettingsReset += RefreshSelection;
    }

    /// <summary>
    /// Poistaa tapahtumakuuntelijat
    /// välilehteä suljettaessa.
    /// </summary>
    private void OnDisable()
    {
        if (dropdown != null)
            dropdown.onValueChanged.RemoveListener(OnDisplayModeChanged);

        if (SettingsManager.Instance != null)
            SettingsManager.Instance.OnSettingsReset -= RefreshSelection;
    }

    /// <summary>
    /// Päivittää Dropdownin vastaamaan SettingsManagerin
    /// nykyistä arvoa muuttamatta itse asetusta.
    /// </summary>
    private void RefreshSelection()
    {
        if (SettingsManager.Instance == null)
            return;

        FullScreenMode currentMode =
            SettingsManager.Instance.GetDisplayMode();

        for (int i = 0; i < displayModes.Length; i++)
        {
            if (displayModes[i] == currentMode)
            {
                dropdown.SetValueWithoutNotify(i);
                dropdown.RefreshShownValue();
                return;
            }
        }
    }

    /// <summary>
    /// Välittää käyttäjän valitseman näyttötilan
    /// SettingsManagerille.
    /// </summary>
    private void OnDisplayModeChanged(int index)
    {
        if (SettingsManager.Instance == null)
            return;

        if (index < 0 || index >= displayModes.Length)
            return;

        SettingsManager.Instance.SetDisplayMode(
            displayModes[index]);
    }
}