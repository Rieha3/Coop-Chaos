using UnityEngine;
using TMPro;

/// <summary>
/// Yhdistää Menu Perspective -dropdownin
/// SettingsManagerin perspektiiviasetukseen.
/// </summary>
public class MenuPerspectiveDropdownUI : MonoBehaviour
{
    [SerializeField]
    private TMP_Dropdown dropdown;

    /// <summary>
    /// Päivittää käyttöliittymän ja rekisteröi
    /// tarvittavat tapahtumakuuntelijat.
    /// </summary>
    private void OnEnable()
    {
        if (dropdown == null)
            return;

        RefreshSelection();

        dropdown.onValueChanged.AddListener(OnDropdownChanged);

        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.OnMenuPerspectiveChanged
                += OnPerspectiveChanged;

            SettingsManager.Instance.OnSettingsReset
                += RefreshSelection;
        }
    }

    /// <summary>
    /// Poistaa tapahtumakuuntelijat,
    /// kun käyttöliittymä suljetaan.
    /// </summary>
    private void OnDisable()
    {
        if (dropdown != null)
        {
            dropdown.onValueChanged.RemoveListener(OnDropdownChanged);
        }

        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.OnMenuPerspectiveChanged
                -= OnPerspectiveChanged;

            SettingsManager.Instance.OnSettingsReset
                -= RefreshSelection;
        }
    }

    /// <summary>
    /// Hakee nykyisen asetuksen SettingsManagerista.
    /// </summary>
    private void RefreshSelection()
    {
        if (SettingsManager.Instance == null || dropdown == null)
            return;

        OnPerspectiveChanged(
            SettingsManager.Instance.GetMenuPerspective());
    }

    /// <summary>
    /// Päivittää dropdownin ilman uuden
    /// muutostapahtuman aiheuttamista.
    /// </summary>
    private void OnPerspectiveChanged(
        MenuPerspectiveController.PerspectiveMode mode)
    {
        if (dropdown == null)
            return;

        dropdown.SetValueWithoutNotify((int)mode);
        dropdown.RefreshShownValue();
    }

    /// <summary>
    /// Välittää pelaajan tekemän valinnan
    /// SettingsManagerille.
    /// </summary>
    private void OnDropdownChanged(int index)
    {
        if (SettingsManager.Instance == null)
            return;

        if (index < 0 || index > 2)
            return;

        SettingsManager.Instance.SetMenuPerspective(
            (MenuPerspectiveController.PerspectiveMode)index);
    }
}