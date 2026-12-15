using UnityEngine;

/// <summary>
/// Yleiskäyttöinen äänen soittaja. Liitä mihin tahansa objektiin ja
/// täytä kentät Inspectorissa. Koodiin ei tarvitse koskea.
/// Äänen pitää olla AudioManager-prefabin oikeassa listassa.
/// </summary>
public class AudioTrigger : MonoBehaviour
{
    public enum SoundType { SFX, Ambient, UI, Music }
    public enum PlayWhen { Manually, OnStart, OnCollision, OnTriggerEnter }

    [Tooltip("Mistä AudioManagerin listasta ääni haetaan.")]
    [SerializeField] private SoundType soundType = SoundType.SFX;

    [Tooltip("Äänen nimi täsmälleen samoin kuin AudioManagerin listassa (Audio Name).")]
    [SerializeField] private string soundName;

    [Tooltip("Milloin ääni soitetaan. Manually = vain Play()-funktiolla, esim. Animation Eventistä.")]
    [SerializeField] private PlayWhen playWhen = PlayWhen.Manually;

    [Tooltip("Jos täytetty, ääni soi vain tällä tagilla varustetulle objektille, esim. Player.")]
    [SerializeField] private string onlyForTag = "";

    [Tooltip("Päällä: ääni soitetaan vain kerran.")]
    [SerializeField] private bool playOnlyOnce = false;

    private bool hasPlayed;

    private void Start()
    {
        if (playWhen == PlayWhen.OnStart)
        {
            Play();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (playWhen == PlayWhen.OnCollision && TagOk(collision.gameObject))
        {
            Play();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (playWhen == PlayWhen.OnTriggerEnter && TagOk(other.gameObject))
        {
            Play();
        }
    }

    private bool TagOk(GameObject other)
    {
        return string.IsNullOrEmpty(onlyForTag) || other.CompareTag(onlyForTag);
    }

    // Tämän voi kutsua myös Animation Eventistä tai napin On Click -listasta.
    public void Play()
    {
        if (playOnlyOnce && hasPlayed) return;

        if (AudioManager.Instance == null)
        {
            Debug.LogWarning("AudioTrigger: AudioManageria ei löytynyt.", this);
            return;
        }

        if (string.IsNullOrEmpty(soundName))
        {
            Debug.LogWarning("AudioTrigger: Sound Name on tyhjä.", this);
            return;
        }

        hasPlayed = true;

        switch (soundType)
        {
            case SoundType.SFX:
                AudioManager.Instance.PlaySFXAtPosition(soundName, transform.position);
                break;
            case SoundType.Ambient:
                AudioManager.Instance.PlayAmbient(soundName);
                break;
            case SoundType.UI:
                AudioManager.Instance.PlayUI(soundName);
                break;
            case SoundType.Music:
                AudioManager.Instance.PlayMusic(soundName);
                break;
        }
    }
}
