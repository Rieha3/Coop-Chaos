using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Yhden äänen kaikki asetukset.
/// Tätä käytetään Music-, SFX-, UI- ja Ambient-listoissa.
/// </summary>
[System.Serializable]
public class AudioEntry
{
    // ---------------------------------------------------------
    // IDENTIFICATION
    // ---------------------------------------------------------

    [Tooltip("Äänen yksilöllinen nimi/ID, esimerkiksi BirdFlock.")]
    public string audioName;

    // ---------------------------------------------------------
    // MIXER GROUP
    // ---------------------------------------------------------

    [Tooltip("Mihin Mixer Groupiin tämä ääni kuuluu.")]
    public AudioMixerGroup mixerGroup;

    // ---------------------------------------------------------
    // AUDIO CLIPS
    // ---------------------------------------------------------

    [Tooltip("Yksi tai useampi vaihtoehtoinen AudioClip.")]
    public AudioClip[] clips;

    // ---------------------------------------------------------
    // VOLUME
    // ---------------------------------------------------------

    [Range(0f, 1f)]
    [Tooltip("Äänen voimakkuus.")]
    public float volume = 1f;

    // ---------------------------------------------------------
    // PITCH
    // ---------------------------------------------------------

    [Range(0.1f, 3f)]
    [Tooltip("Perus pitch.")]
    public float pitch = 1f;

    // ---------------------------------------------------------
    // RANDOM PITCH
    // ---------------------------------------------------------

    [Tooltip("Käytetäänkö satunnaista pitchiä.")]
    public bool useRandomPitch = false;

    [Range(0.1f, 3f)]
    public float minPitch = 0.95f;

    [Range(0.1f, 3f)]
    public float maxPitch = 1.05f;

    // ---------------------------------------------------------
    // DELAY
    // ---------------------------------------------------------

    [Range(0f, 10f)]
    [Tooltip("Viive ennen äänen käynnistymistä.")]
    public float delay = 0f;

    // ---------------------------------------------------------
    // LOOP
    // ---------------------------------------------------------

    [Tooltip("Toistetaanko ääntä jatkuvasti.")]
    public bool loop = false;

    // ---------------------------------------------------------
    // 2D / 3D AUDIO
    // ---------------------------------------------------------

    [Range(0f, 1f)]
    [Tooltip("0 = 2D, 1 = 3D.")]
    public float spatialBlend = 0f;

    [Min(0f)]
    public float minDistance = 1f;

    [Min(0.01f)]
    public float maxDistance = 50f;


}