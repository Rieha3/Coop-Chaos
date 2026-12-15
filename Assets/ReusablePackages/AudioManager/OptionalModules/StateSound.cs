using UnityEngine;
using UnityEngine.Audio;
using System.Collections.Generic;

public enum StateSoundMode
{
    OneShot,          // soi kerran, esim. Jump, Landing, Vault-aloitus (voi halutessa katketa tilasta poistuttaessa)
    LoopWhileInState  // soi niin kauan kuin tilassa ollaan, esim. Fly, Zipline
}

public class StateSound : StateMachineBehaviour
{
    [Header("Tila")]
    public StateSoundMode mode = StateSoundMode.OneShot;

    [Header("OneShot – käyttää olemassa olevaa AudioManageria")]
    [Tooltip("Täytyy vastata AudioManagerin SFX-listan audioNamea.")]
    public string audioName;

    [Tooltip("Päällä: ääni pysäytetään, kun animaatiotila loppuu (esim. Slide). " +
             "Pois: ääni soi loppuun asti, vaikka tila loppuisi.")]
    public bool stopOnStateExit = false;

    [Tooltip("Kuinka kauan äänen häivytys kestää sekunteina, kun se pysäytetään tilasta poistuttaessa. " +
             "0 = ääni katkeaa heti. Toimii vain, kun Stop On State Exit on päällä.")]
    [Min(0f)] public float stopFadeTime = 0.1f;

    [Header("Loop – määritellään suoraan tässä, AudioManageria ei tarvita")]
    public AudioClip[] loopClips;
    public AudioMixerGroup loopMixerGroup;
    [Range(0f, 1f)] public float loopVolume = 1f;
    [Range(0.1f, 3f)] public float loopPitch = 1f;
    [Range(0f, 1f)] public float loopSpatialBlend = 1f;
    public float loopMinDistance = 1f;
    public float loopMaxDistance = 50f;
    [Header("3D Sound Settings")]
    public AudioRolloffMode rolloffMode = AudioRolloffMode.Logarithmic;

    public float dopplerLevel = 1f;
    public float spread = 0f;

    public AnimationCurve customRolloffCurve =
        AnimationCurve.Linear(0f, 1f, 1f, 0f);

    // Jokainen (Animator, tämä StateSound) -pari saa oman merkinnän.
    // Näin esim. monta lintua tai monta loop-tilaa samassa Animatorissa ei sekoitu keskenään.
    private static readonly Dictionary<(EntityId, EntityId), AudioSource> loopSources =
        new Dictionary<(EntityId, EntityId), AudioSource>();

    private static readonly Dictionary<(EntityId, EntityId), (AudioSource source, AudioClip clip)> activeOneShots =
        new Dictionary<(EntityId, EntityId), (AudioSource source, AudioClip clip)>();

    private (EntityId, EntityId) MakeKey(Animator animator)
    {
        return (animator.GetEntityId(), GetEntityId());
    }

    public override void OnStateEnter(Animator animator, AnimatorStateInfo info, int layer)
    {
        if (mode == StateSoundMode.OneShot)
        {
            PlayOneShot(animator);
        }
        else
        {
            StartLoop(animator);
        }
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo info, int layer)
    {
        if (mode == StateSoundMode.LoopWhileInState)
        {
            StopLoop(animator);
        }
        else if (stopOnStateExit)
        {
            StopOneShot(animator, stopFadeTime);
        }
    }

    // ---------- ONESHOT ----------

    private void PlayOneShot(Animator animator)
    {
        if (AudioManager.Instance == null || string.IsNullOrEmpty(audioName))
        {
            return;
        }

        // Jos edellinen ääni tästä tilasta soi vielä, katkaistaan se ennen uutta
        if (stopOnStateExit)
        {
            StopOneShot(animator, 0f);
        }

        AudioSource source = AudioManager.Instance.PlaySFXAttached(audioName, animator.transform);

        // Muistetaan ääni vain, jos se pitää pysäyttää tilasta poistuttaessa
        if (stopOnStateExit && source != null)
        {
            activeOneShots[MakeKey(animator)] = (source, source.clip);
        }
    }

    private void StopOneShot(Animator animator, float fadeTime)
    {
        (EntityId, EntityId) key = MakeKey(animator);

        if (!activeOneShots.TryGetValue(key, out (AudioSource source, AudioClip clip) active))
        {
            return;
        }

        activeOneShots.Remove(key);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopSFXSource(active.source, active.clip, fadeTime);
        }
    }

    // ---------- LOOP ----------

    private void StartLoop(Animator animator)
    {
        if (loopClips == null || loopClips.Length == 0) return;

        (EntityId, EntityId) key = MakeKey(animator);

        // Jokaisella loop-tilalla on OMA AudioSource. Näin kaksi loop-tilaa peräkkäin
        // (Unity kutsuu uuden tilan Enteriä ennen vanhan tilan Exitiä) ei katkaise toistensa ääntä.
        if (!loopSources.TryGetValue(key, out AudioSource source) || source == null)
        {
            source = animator.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            loopSources[key] = source;
        }

        if (source.isPlaying) return; // jo soimassa, ei aloiteta uudestaan

        source.clip = loopClips[Random.Range(0, loopClips.Length)];
        source.volume = loopVolume;
        source.pitch = loopPitch;
        source.loop = true;

        source.spatialBlend = loopSpatialBlend;
        source.minDistance = loopMinDistance;
        source.maxDistance = loopMaxDistance;

        source.rolloffMode = rolloffMode;
        source.dopplerLevel = dopplerLevel;
        source.spread = spread;

        if (rolloffMode == AudioRolloffMode.Custom)
        {
            source.SetCustomCurve(
                AudioSourceCurveType.CustomRolloff,
                customRolloffCurve);
        }

        source.outputAudioMixerGroup = loopMixerGroup;
        source.Play();
    }

    private void StopLoop(Animator animator)
    {
        if (loopSources.TryGetValue(MakeKey(animator), out AudioSource source) && source != null)
        {
            source.Stop();
        }
    }
}