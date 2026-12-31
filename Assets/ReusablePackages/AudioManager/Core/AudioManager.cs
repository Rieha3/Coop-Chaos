using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;



/// <summary>
/// Keskitetty audiojärjestelmä.
///
/// Hallitsee:
/// - Music (mukaan lukien fade in / fade out)
/// - UI
/// - SFX
/// - Ambient
///
/// Kaikki äänten asetukset määritellään AudioEntryissä.
/// Pelin muu koodi käyttää vain AudioManageria, esim:
/// AudioManager.Instance.PlaySFX("Jump");
///
/// </summary>
public class AudioManager : MonoBehaviour
{
    // ---------------------------------------------------------
    // SINGLETON
    // ---------------------------------------------------------

    public static AudioManager Instance { get; private set; }
    // Main AudioMixer used to control the volume of
    // Music, Ambient, SFX and UI audio groups.
    public AudioMixer mainAudioMixer;



    // ---------------------------------------------------------
    // MUSIC
    // ---------------------------------------------------------

    [Header("MUSIC SOURCE")]
    public AudioSource musicSource;

    [Header("MUSIC")]
    public AudioEntry[] music;

    [Header("SCENE MUSIC")]
    [Tooltip("Scenen nimi -> musiikin nimi. Musiikki vaihtuu automaattisesti, kun kyseinen scene latautuu. Jos scene ei ole listassa, edellinen musiikki jatkuu.")]
    public SceneMusicEntry[] sceneMusic;

    [Header("SCENE AMBIENT")]
    [Tooltip("Scenen nimi -> ympäristöäänet. Kun kyseinen scene latautuu, listaamattomat ambientit pysäytetään ja listatut käynnistetään. Tyhjä lista pysäyttää kaikki ambientit. Jos scene ei ole listassa, ambientit jatkavat entisellään.")]
    public SceneAmbientEntry[] sceneAmbient;

    [Header("FADE SETTINGS")]
    [Tooltip("Oletuskesto musiikin fade in/out -efektille sekunteina.")]
    [SerializeField]
    private float defaultMusicFadeDuration = 2f;

    // Pitää kirjaa käynnissä olevasta fade-coroutinesta, jotta
    // kaksi fadea (esim. FadeIn ja FadeOut) ei voi pyöriä yhtä aikaa
    // ja aiheuttaa volumen "tärinää".
    private Coroutine activeMusicFadeCoroutine;


    // ---------------------------------------------------------
    // UI
    // ---------------------------------------------------------

    [Header("UI SOURCE")]
    public AudioSource uiSource;

    [Header("UI SOUNDS")]
    public AudioEntry[] uiSoundEffects;


    // ---------------------------------------------------------
    // SFX
    // ---------------------------------------------------------

    [Header("SOUND EFFECTS")]
    public AudioEntry[] soundEffects;

    [Tooltip("Kuinka monta AudioSourcea luodaan valmiiksi SFX-poolliin. Nosta (esim. 24), jos scenessä toistetaan paljon samanaikaisia ääniä.")]
    [Min(0)]  //estää käyttäjävirheen negatiivinen arvo
    public int initialSfxPoolSize = 12;

    private readonly List<AudioSource> sfxPool = new List<AudioSource>();
    // Keeps track of SFX AudioSources that are reserved but may not yet
    // be playing, for example while waiting for PlayDelayed().
    private readonly Dictionary<AudioSource, ulong> reservedSfxSources =
        new Dictionary<AudioSource, ulong>();

    // ---------------------------------------------------------
    // AMBIENT
    // ---------------------------------------------------------

    [Header("AMBIENT")]
    public AudioEntry[] ambient;

    [Tooltip("Kuinka monta AudioSourcea luodaan valmiiksi Ambient-poolliin.")]
    [Min(0)]  //estää käyttäjävirheen negatiivinen arvo
    public int initialAmbientPoolSize = 6;

    private readonly List<AudioSource> ambientPool = new List<AudioSource>();
    // Keeps track of Ambient AudioSources that are reserved but may not yet
    // be playing, for example while waiting for PlayDelayed().
    private readonly Dictionary<AudioSource, ulong> reservedAmbientSources =
        new Dictionary<AudioSource, ulong>();


    // Jokainen poolin käyttökerta saa uuden tunnisteen.
    private ulong nextPlaybackId;

    // Tarkistaa, kuuluuko varaus edelleen juuri tälle toistokerralle.
    private static bool OwnsPlayback(Dictionary<AudioSource, ulong> reservations,
        AudioSource source, ulong playbackId)
    {
        return source != null && reservations.TryGetValue(source, out ulong currentId)
            && currentId == playbackId;
    }

    private readonly Dictionary<string, AudioSource> activeAmbientSources =
        new Dictionary<string, AudioSource>();



    // ======== METHODS ======== //
    //
    // 1.   private void    Awake()
    //      private void    OnSceneLoaded(Scene scene, LoadSceneMode mode)
    //      private void    ApplySceneMusic(string sceneName)
    //      private void    ApplySceneAmbient(string sceneName)
    //      private void    OnDestroy()
    // 2.   private void    InitializeAudioPools()
    // 3.   private         AudioSource CreatePooledSource(List<AudioSource> pool, string sourceName)
    // 3.1  private AudioSource GetAvailableSource(List<AudioSource> pool, string poolName)
    // 4.   public void     PlayMusic(string audioName)
    // 4.1  public void     StopMusic()
    // 4.2  public void     SetMusicVolume / SetAmbientVolume / SetSFXVolume / SetUIVolume(float volume)
    // 5.   public void     FadeInMusic(string audioName)
    // 6.   public void     FadeInMusic(string audioName, float duration)
    // 7.   private IEnumerator FadeInMusicRoutine(string audioName, float duration)
    // 8.   public void     FadeOutMusic()
    // 8.1  public void     FadeOutMusic(float duration)
    // 9.   private IEnumerator FadeOutMusicRoutine(float duration)
    // 10.  public void     PlayUI(string audioName)
    // 11.  public void     PlaySFX(string audioName)
    // 11.1 public void     PlaySFXAtPosition(string audioName, Vector3 position)
    // 11.1.1 public AudioSource PlaySFXAttached(string audioName, Transform target)
    // 11.2 private void    PlaySFXInternal(string audioName, Vector3? worldPosition)    
    // 11.2.1 private AudioSource PlaySFXAttachedInternal(string audioName, Transform target)
    // 11.2.2 private IEnumerator FollowSfxTarget(AudioSource source, Transform target, float delay, ulong playbackId)
    // 12.  private IEnumerator ReleaseSfxSourceWhenFinished(AudioSource source, float delay, ulong playbackId)
    // 13.  public void     StopAllSFX()
    // 13.1 public void     StopSFXSource(AudioSource source, AudioClip expectedClip, float fadeTime = 0f)
    // 13.2 private IEnumerator FadeOutAndStopSfx(AudioSource source, AudioClip expectedClip, float duration, ulong playbackId)
    // 14.  public void     PlayAmbient(string audioName)
    // 14.1 private IEnumerator ReleaseAmbientSourceWhenFinished(string audioName, AudioSource source, float delay, ulong playbackId)
    // 15.  public void     StopAmbient(string audioName)
    // 16.  public void     StopAllAmbient()
    // 17.  private AudioEntry FindEntry(AudioEntry[] entries, string audioName)
    // 18.  private bool    HasClips(AudioEntry entry, string audioName)
    // 18.1 private void    OnValidate()
    // 18.2 private void    ValidateEntries(AudioEntry[] entries)
    //
    // ======== METHODS ======== //

    // 1 //
    // Awake()
    //
    // TARKOITUS:
    // Alustaa AudioManagerin Singleton-instanssin ja AudioSource-poolit.
    // Unity kutsuu metodia automaattisesti objektin alustuksen yhteydessä.
    //
    // TOIMINTA:
    // - Tarkistaa, onko AudioManager.Instance jo olemassa.
    // - Jos ei ole, asettaa tämän objektin aktiiviseksi instanssiksi.
    // - Säilyttää objektin scenevaihtojen yli DontDestroyOnLoad-metodilla.
    // - Alustaa SFX- ja Ambient-poolit InitializeAudioPools-metodilla.
    // - Rekisteröi OnSceneLoaded-metodin kuuntelemaan sceneLoaded-tapahtumaa.
    // - Jos instanssi on jo olemassa, tuhoaa ylimääräisen AudioManagerin.
    //
    // KÄYTETYT MUUTTUJAT:
    // Instance  = Staattinen viittaus aktiiviseen AudioManageriin.
    // gameObject = GameObject, johon tämä AudioManager-komponentti kuuluu.
    //
    // METODIYHTEYDET:
    // Unity -> Awake()
    // Awake() -> DontDestroyOnLoad(gameObject)
    // Awake() -> InitializeAudioPools()
    // Awake() -> SceneManager.sceneLoaded += OnSceneLoaded
    // Awake() -> Destroy(gameObject), jos instanssi on jo olemassa.
    //
    // PALAUTUSARVO:
    // void — ei palauta arvoa.

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Alustetaan AudioSource-poolit ennen scenekohtaisten
            // äänten automaattista käynnistämistä.
            InitializeAudioPools();

            // Kuunnellaan scenen vaihtumista, jotta scenekohtainen musiikki
            // ja ympäristöäänet voidaan käynnistää automaattisesti.
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }
    // Kutsutaan automaattisesti aina, kun uusi scene on latautunut.
    // Hoitaa scenekohtaisen musiikin ja ympäristöäänet.

    // 1.1 OnSceneLoaded(Scene scene, LoadSceneMode mode)
    //
    // TARKOITUS:
    // Käsittelee uuden scenen latautumisen ja käynnistää
    // kyseiselle scenelle määritellyn musiikin ja ympäristöäänet.
    //
    // TOIMINTA:
    // - Unity kutsuu metodia SceneManager.sceneLoaded-tapahtuman kautta.
    // - Välittää ladatun scenen nimen ApplySceneMusic-metodille.
    // - Välittää saman scenen nimen ApplySceneAmbient-metodille.
    // - Ei itse käynnistä tai pysäytä ääniä.
    //
    // PARAMETRIT:
    // scene = Ladattu Unity Scene -olio.
    //         Sen scene.name sisältää ladatun scenen nimen.
    //
    // mode = LoadSceneMode-arvo, joka kertoo lataustavan
    //        (Single tai Additive).
    //        Parametria ei käytetä tämän metodin sisällä.
    //
    // KÄYTETYT MUUTTUJAT:
    // scene.name = Ladatun scenen nimi, jonka perusteella
    //              musiikki ja ambient-äänet valitaan.
    //
    // METODIYHTEYDET:
    // SceneManager.sceneLoaded -> OnSceneLoaded()
    // OnSceneLoaded() -> ApplySceneMusic(scene.name)
    // OnSceneLoaded() -> ApplySceneAmbient(scene.name)
    //
    // Awake() rekisteröi tämän metodin sceneLoaded-tapahtumaan.
    // OnDestroy() poistaa tapahtumarekisteröinnin.
    //
    // PALAUTUSARVO:
    // void — ei palauta arvoa.

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplySceneMusic(scene.name);
        ApplySceneAmbient(scene.name);



    }

    // Etsii sceneMusic-listasta scenen nimeä vastaavan musiikin ja soittaa sen.
    // 1.2 ApplySceneMusic(string sceneName)
    //
    // TARKOITUS:
    // Valitsee ja käynnistää ladatulle scenelle määritellyn musiikin
    // AudioManagerin sceneMusic-listan perusteella.
    //
    // TOIMINTA:
    // - Tarkistaa, että sceneMusic-lista ja musicSource ovat olemassa.
    // - Käy sceneMusic-listan SceneMusicEntry-alkiot läpi järjestyksessä.
    // - Vertaa jokaisen alkion sceneName-arvoa parametrina saatuun nimeen.
    // - Kun vastaava scene löytyy, kutsuu PlayMusic(entry.musicName).
    // - Lopettaa etsinnän ensimmäiseen vastaavaan alkioon.
    // - Jos sceneä ei löydy listasta, ei tee mitään.
    //   Tällöin aiemmin soiva musiikki saa jatkua.
    //
    // PARAMETRIT:
    // sceneName = Ladatun scenen nimi (string).
    //             Saadaan OnSceneLoaded-metodilta scene.name-arvona.
    //
    // KÄYTETYT MUUTTUJAT:
    // sceneMusic = SceneMusicEntry[]-taulukko, jossa määritellään
    //              scenejen ja musiikkien väliset yhteydet.
    //
    // musicSource = AudioSource, jonka olemassaolo tarkistetaan
    //               ennen musiikin valitsemista.
    //
    // entry = Käsiteltävä SceneMusicEntry-olio.
    //
    // entry.sceneName = Scenen nimi, johon määritys kuuluu.
    //
    // entry.musicName = AudioEntry-äänen nimi, joka välitetään
    //                   PlayMusic-metodille.
    //
    // METODIYHTEYDET:
    // OnSceneLoaded(scene, mode)
    //     -> ApplySceneMusic(scene.name)
    //         -> PlayMusic(entry.musicName)
    //
    // PlayMusic() etsii varsinaisen AudioEntryn music-taulukosta
    // ja huolehtii musiikin toistamisesta musicSource-komponentilla.
    //
    // HUOMIOITAVAA:
    // - Ensimmäinen vastaava sceneMusic-alkio ratkaisee musiikkivalinnan.
    // - Metodi ei itse pysäytä edellistä musiikkia.
    // - PlayMusic() ei aloita samaa AudioClippiä uudelleen,
    //   jos kyseinen äänileike on jo toistossa.
    // - Jos sceneMusic tai musicSource on null, metodi poistuu heti.
    //
    // PALAUTUSARVO:
    // void — ei palauta arvoa.
    private void ApplySceneMusic(string sceneName)
    {
        if (sceneMusic == null || musicSource == null)
        {
            return;
        }

        foreach (SceneMusicEntry entry in sceneMusic)
        {
            if (entry != null && entry.sceneName == sceneName)
            {
                PlayMusic(entry.musicName);
                return;
            }
        }
    }



    // 1.3 ApplySceneAmbient(string sceneName)
    //
    // Etsii sceneAmbient-listasta scenen nimeä vastaavat ympäristöäänet.
    // Pysäyttää ambientit, jotka eivät kuulu uuteen sceneen, ja käynnistää
    // listatut. Jo soivaa ambienttia ei käynnistetä uudelleen.
    // TARKOITUS:
    // Hallitsee scenekohtaisia ympäristöääniä (Ambient).
    // Varmistaa, että ladatussa scenessä soivat ne ambient-äänet,
    // jotka kyseiselle scenelle on määritelty sceneAmbient-listassa.
    //
    // TOIMINTA:
    // - Tarkistaa, että sceneAmbient-taulukko on olemassa.
    // - Etsii ensimmäisen SceneAmbientEntry-alkion, jonka
    //   sceneName vastaa parametrina saatua scenen nimeä.
    // - Lukee alkion ambientNames-taulukosta halutut ympäristöäänet.
    // - Jos ambientNames on null, käyttää tyhjää taulukkoa.
    // - Kopioi aktiivisten ambient-äänten nimet erilliseen listaan.
    // - Pysäyttää StopAmbient-metodilla ne äänet, joita
    //   uuden scenen ambientNames-taulukossa ei ole.
    // - Käy halutut ambient-nimet läpi ja kutsuu PlayAmbient-metodia.
    // - Ohittaa null- ja tyhjät ääninimet.
    // - Lopettaa käsittelyn ensimmäisen vastaavan scenemäärityksen jälkeen.
    // - Jos sceneä ei löydy, nykyiset ambient-äänet jätetään ennalleen.
    //
    // PARAMETRIT:
    // sceneName = Ladatun scenen nimi (string).
    //             Saadaan OnSceneLoaded-metodilta scene.name-arvona.
    //
    // KÄYTETYT MUUTTUJAT:
    // sceneAmbient = SceneAmbientEntry[]-taulukko, joka sisältää
    //                scenekohtaiset ambient-määritykset.
    //
    // entry = Käsiteltävä SceneAmbientEntry-olio.
    //
    // entry.sceneName = Scenen nimi, johon määritys kuuluu.
    //
    // entry.ambientNames = string[]-taulukko, joka sisältää
    //                      scenessä haluttujen ambient-äänten nimet.
    //
    // wanted = Haluttujen ambient-äänten nimitaulukko.
    //          Jos entry.ambientNames on null, käytetään tyhjää taulukkoa.
    //
    // activeAmbientSources = Dictionary<string, AudioSource>,
    //                        joka sisältää aktiivisten ambient-äänten
    //                        nimet ja niille varatut AudioSourcet.
    //
    // playingNames = Kopio aktiivisten ambient-äänten nimistä.
    //                Kopio tarvitaan, koska StopAmbient()
    //                muuttaa activeAmbientSources-sanakirjaa.
    //
    // playingName = Yksittäisen aktiivisen ambient-äänen nimi.
    //
    // ambientName = Yksittäisen käynnistettävän ambient-äänen nimi.
    //
    // METODIYHTEYDET:
    // OnSceneLoaded(scene, mode)
    //     -> ApplySceneAmbient(scene.name)
    //         -> StopAmbient(playingName)
    //         -> PlayAmbient(ambientName)
    //
    // StopAmbient() pysäyttää nimetyn ympäristöäänen ja
    // poistaa sen aktiivisten äänten sanakirjasta.
    //
    // PlayAmbient() etsii äänen ambient-taulukosta,
    // varaa AudioSourcen ja käynnistää äänen tarvittaessa.
    // Jo aktiivisena olevaa samannimistä ambient-ääntä
    // ei käynnistetä uudelleen.
    //
    // HUOMIOITAVAA:
    // - Jos scenen ambientNames on tyhjä, kaikki aktiiviset
    //   ambient-äänet pysäytetään.
    // - Jos sceneä ei ole sceneAmbient-listassa,
    //   aiemmin käynnistetyt ambient-äänet saavat jatkua.
    // - Jos samalle scenelle on useita määrityksiä,
    //   vain ensimmäistä vastaavaa käytetään.
    // - Metodi ei pysäytä musiikkia eikä SFX- tai UI-ääniä.
    // - Metodi ei itse luo AudioSourceja.
    //
    // PALAUTUSARVO:
    // void — ei palauta arvoa.
    private void ApplySceneAmbient(string sceneName)
    {
        if (sceneAmbient == null)
        {
            return;
        }

        foreach (SceneAmbientEntry entry in sceneAmbient)
        {
            if (entry == null || entry.sceneName != sceneName)
            {
                continue;
            }

            string[] wanted = entry.ambientNames ?? new string[0];

            // Pysäytetään ambientit, joita uusi scene ei halua.
            // Kopioidaan avaimet ensin, koska StopAmbient muokkaa sanakirjaa.
            List<string> playingNames =
                new List<string>(activeAmbientSources.Keys);

            foreach (string playingName in playingNames)
            {
                if (System.Array.IndexOf(wanted, playingName) < 0)
                {
                    StopAmbient(playingName);
                }
            }

            // Käynnistetään uuden scenen ambientit.
            foreach (string ambientName in wanted)
            {
                if (!string.IsNullOrEmpty(ambientName))
                {
                    PlayAmbient(ambientName);
                }

            }

            return;
        }
    }



    // 1.4 OnDestroy()
    //
    // Poistetaan kuuntelija, kun AudioManager tuhoutuu.
    // Tuplakappale (joka tuhoaa itsensä Awakessa) ei ole koskaan
    // tilannut kuuntelijaa, joten se ei saa poistaa oikean managerin tilausta.
    // TARKOITUS:
    // Poistaa AudioManagerin rekisteröimän sceneLoaded-tapahtumakuuntelijan,
    // kun aktiivinen AudioManager tuhoutuu.
    //
    // TOIMINTA:
    // - Unity kutsuu metodia automaattisesti, kun AudioManagerin
    //   GameObject tai komponentti tuhotaan.
    // - Tarkistaa, onko tuhottava AudioManager aktiivinen Singleton-instanssi.
    // - Jos Instance == this, poistaa OnSceneLoaded-metodin
    //   SceneManager.sceneLoaded-tapahtuman kuuntelijoista.
    // - Jos tuhottava objekti on ylimääräinen AudioManager-instanssi,
    //   tapahtumarekisteröintiin ei kosketa.
    //
    // PARAMETRIT:
    // Ei parametreja.
    //
    // KÄYTETYT MUUTTUJAT:
    // Instance = Staattinen viittaus aktiiviseen AudioManageriin.
    //
    // this = Viittaus siihen AudioManager-instanssiin,
    //        jonka OnDestroy-metodia Unity parhaillaan suorittaa.
    //
    // METODIYHTEYDET:
    // Unity -> OnDestroy()
    //
    // Awake()
    //     -> SceneManager.sceneLoaded += OnSceneLoaded
    //
    // OnDestroy()
    //     -> SceneManager.sceneLoaded -= OnSceneLoaded
    //
    // Awake() rekisteröi OnSceneLoaded-metodin tapahtumakuuntelijaksi.
    // OnDestroy() poistaa saman rekisteröinnin.
    //
    // HUOMIOITAVAA:
    // - Estää tuhoutuneeseen AudioManageriin jäävän tapahtumaviittauksen.
    // - Instance == this -tarkistus suojaa varsinaisen AudioManagerin
    //   rekisteröintiä silloin, kun ylimääräinen instanssi tuhotaan.
    // - Metodi ei pysäytä ääniä erillisillä Stop-metodikutsuilla.
    // - Metodi ei aseta Instance-muuttujaa null-arvoon.
    //
    // PALAUTUSARVO:
    // void — ei palauta arvoa.

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    // ---------------------------------------------------------
    // INITIALIZATION
    // ---------------------------------------------------------

    // 2 //   
    // InitializeAudioPools()
    //
    // TARKOITUS:
    // Alustaa AudioManagerin SFX- ja Ambient-AudioSource-poolit.
    // Tarkistaa samalla, että musiikin ja käyttöliittymän
    // toistamiseen tarvittavat AudioSourcet on määritelty.
    //
    // TOIMINTA:
    // - Awake() kutsuu tätä metodia aktiiviselle Singleton-instanssille
    //   ennen sceneLoaded-tapahtuman tilaamista.
    // - Tarkistaa, onko musicSource määritelty.
    // - Jos musicSource puuttuu, kirjoittaa virheen Consoleen.
    // - Tarkistaa, onko uiSource määritelty.
    // - Jos uiSource puuttuu, kirjoittaa virheen Consoleen.
    // - Luo initialSfxPoolSize-määrän AudioSourceja SFX-pooliin.
    // - Luo initialAmbientPoolSize-määrän AudioSourceja Ambient-pooliin.
    // - Käyttää molempien poolien luomiseen CreatePooledSource-metodia.
    //
    // PARAMETRIT:
    // Ei parametreja.
    //
    // KÄYTETYT MUUTTUJAT:
    // musicSource = AudioSource, jolla toistetaan musiikkia.
    //
    // uiSource = AudioSource, jolla toistetaan käyttöliittymän ääniä.
    //
    // initialSfxPoolSize = SFX-pooliin aluksi luotavien
    //                      AudioSource-komponenttien lukumäärä.
    //                      Oletusarvo on 12.
    //
    // initialAmbientPoolSize = Ambient-pooliin aluksi luotavien
    //                          AudioSource-komponenttien lukumäärä.
    //                          Oletusarvo on 6.
    //
    // sfxPool = List<AudioSource>, johon SFX-lähteet tallennetaan.
    //
    // ambientPool = List<AudioSource>, johon Ambient-lähteet tallennetaan.
    //
    // i = for-silmukan laskurimuuttuja, jota käytetään
    //     luotavien AudioSourcejen määrän ja nimien muodostamiseen.
    //
    // METODIYHTEYDET:
    // Awake() -> InitializeAudioPools()
    //
    // InitializeAudioPools()
    //     -> Debug.LogError(), jos musicSource tai uiSource puuttuu.
    //
    // InitializeAudioPools()
    //     -> CreatePooledSource(sfxPool, "SFX_Pooled_{i}")
    //         -> Luo uuden SFX-AudioSourcen ja lisää sen sfxPool-listaan.
    //
    // InitializeAudioPools()
    //     -> CreatePooledSource(ambientPool, "Ambient_Pooled_{i}")
    //         -> Luo uuden Ambient-AudioSourcen ja lisää sen ambientPool-listaan.
    //
    // Myöhemmin PlaySFXInternal(), PlaySFXAttachedInternal()
    // ja PlayAmbient() käyttävät GetAvailableSource-metodia
    // saadakseen käyttöönsä pooliin luodun AudioSourcen.
    //
    // HUOMIOITAVAA:
    // - InitializeAudioPools() kutsutaan kerran aktiivisen instanssin Awake-metodissa.
    // - Poolit ovat valmiina ennen ensimmäistä sceneLoaded-käsittelyä.
    // - Puuttuvista musicSource- ja uiSource-viittauksista
    //   ilmoitetaan, mutta alustus jatkuu silti.
    // - Poolit sisältävät aluksi vapaita AudioSourceja.
    // - Jos poolin kaikki lähteet ovat myöhemmin varattuja,
    //   GetAvailableSource() voi luoda lisää lähteitä.
    // - InitializeAudioPools() ei käynnistä musiikkia, SFX-ääniä tai ambient-ääniä.
    // - Awake() tilaa sceneLoaded-tapahtuman alustuksen jälkeen.
    //   OnSceneLoaded() käsittelee scenekohtaiset äänet.
    //
    // PALAUTUSARVO:
    // void — ei palauta arvoa.

    private void InitializeAudioPools()
    {
        if (musicSource == null)
        {
            Debug.LogError("AudioManager: Music Source puuttuu.");
        }

        if (uiSource == null)
        {
            Debug.LogError("AudioManager: UI Source puuttuu.");
        }

        for (int i = 0; i < initialSfxPoolSize; i++)
        {
            CreatePooledSource(sfxPool, $"SFX_Pooled_{i}");
        }

        for (int i = 0; i < initialAmbientPoolSize; i++)
        {
            CreatePooledSource(ambientPool, $"Ambient_Pooled_{i}");
        }
    }


    // ---------------------------------------------------------
    // POOL
    // ---------------------------------------------------------

    // 3 //
    // CreatePooledSource(List<AudioSource> pool, string sourceName)
    //
    // TARKOITUS:
    // Luo uuden AudioSource-komponentin sisältävän GameObjectin,
    // lisää sen annettuun AudioSource-pooliin ja palauttaa
    // viittauksen luotuun AudioSourceen.
    //
    // TOIMINTA:
    // - Luo uuden GameObjectin parametrina saadulla nimellä.
    // - Asettaa uuden objektin AudioManagerin lapsiobjektiksi.
    // - Asettaa objektin paikallisen sijainnin nollaksi.
    // - Lisää objektiin AudioSource-komponentin.
    // - Asettaa AudioSourcen playOnAwake-arvoksi false,
    //   jotta ääni ei käynnisty automaattisesti.
    // - Lisää AudioSourcen parametrina saatuun pool-listaan.
    // - Palauttaa luodun AudioSourcen kutsuvalle metodille.
    //
    // PARAMETRIT:
    // pool = List<AudioSource>, johon uusi AudioSource lisätään.
    //        Käytössä joko sfxPool tai ambientPool.
    //
    // sourceName = string, joka annetaan uuden GameObjectin nimeksi.
    //              Esimerkiksi "SFX_Pooled_0" tai "Ambient_Pooled_0".
    //
    // KÄYTETYT MUUTTUJAT:
    // obj = Uusi GameObject, johon AudioSource lisätään.
    //
    // source = Luotu AudioSource-komponentti.
    //
    // transform = AudioManager-objektin Transform, jonka
    //             lapsiobjektiksi uusi GameObject asetetaan.
    //
    // Vector3.zero = Paikallinen sijainti (0, 0, 0)
    //                suhteessa AudioManageriin.
    //
    // METODIYHTEYDET:
    // InitializeAudioPools()
    //     -> CreatePooledSource(sfxPool, sourceName)
    //     -> CreatePooledSource(ambientPool, sourceName)
    //
    // GetAvailableSource()
    //     -> CreatePooledSource(pool, sourceName)
    //        silloin, kun poolista ei löydy vapaata AudioSourcea.
    //
    // CreatePooledSource()
    //     -> new GameObject(sourceName)
    //     -> obj.transform.SetParent(transform)
    //     -> obj.AddComponent<AudioSource>()
    //     -> pool.Add(source)
    //
    // HUOMIOITAVAA:
    // - Metodi ei käynnistä äänen toistoa.
    // - Metodi ei itse päätä, käytetäänkö SFX- vai Ambient-poolia.
    //   Kutsuva metodi määrää kohdepoolin parametrilla.
    // - Luotu AudioSource kuuluu AudioManagerin lapsiobjekteihin.
    // - AudioSource voidaan myöhemmin siirtää haluttuun
    //   maailmankoordinaatistossa olevaan sijaintiin.
    // - Metodi ei tarkista, onko poolissa jo vapaita AudioSourceja.
    //   Tämä tarkistus kuuluu GetAvailableSource-metodille.
    // - Metodi ei määrittele AudioClipiä, äänenvoimakkuutta,
    //   pitch-arvoa tai AudioMixerGroupia.
    //
    // PALAUTUSARVO:
    // AudioSource = Viittaus juuri luotuun AudioSource-komponenttiin.

    private AudioSource CreatePooledSource(List<AudioSource> pool, string sourceName)
    {
        GameObject obj = new GameObject(sourceName);
        obj.transform.SetParent(transform);

        // Start the pooled AudioSource at the AudioManager's position.
        // Individual 3D sounds can move it to their required world position later.
        obj.transform.localPosition = Vector3.zero;

        AudioSource source = obj.AddComponent<AudioSource>();
        source.playOnAwake = false;

        pool.Add(source);

        return source;
    }

    // 3.1 //
    // GetAvailableSource(List<AudioSource> pool, string poolName)
    //
    // TARKOITUS:
    // Etsii annetusta AudioSource-poolista vapaan äänilähteen.
    // Jos kaikki lähteet ovat käytössä tai varattuina,
    // luo uuden AudioSourcen ja palauttaa sen kutsujalle.
    //
    // TOIMINTA:
    // - Käy parametrina saadun pool-listan läpi.
    // - Tarkistaa jokaisesta AudioSourcesta kolme ehtoa:
    //   1. source.isPlaying == false: ääntä ei parhaillaan toisteta.
    //   2. Lähde ei kuulu reservedSfxSources-joukkoon.
    //   3. Lähde ei kuulu reservedAmbientSources-joukkoon.
    // - Palauttaa ensimmäisen AudioSourcen, joka täyttää kaikki ehdot.
    // - Jos vapaata lähdettä ei löydy, ilmoittaa poolin täyttymisestä
    //   Unityn Consoleen Debug.Log-metodilla.
    // - Kutsuu CreatePooledSource-metodia uuden lähteen luomiseksi.
    // - Palauttaa uuden AudioSourcen kutsujalle.
    //
    // PARAMETRIT:
    // pool = List<AudioSource>, josta vapaata lähdettä etsitään.
    //        Käytössä joko sfxPool tai ambientPool.
    //
    // poolName = string, jota käytetään Console-ilmoituksessa
    //            ja tarvittaessa uuden GameObjectin nimessä.
    //            Esimerkiksi "SFX" tai "Ambient".
    //
    // KÄYTETYT MUUTTUJAT:
    // source = Käsiteltävä AudioSource pool-listassa.
    //
    // source.isPlaying = Kertoo, toistaako AudioSource parhaillaan ääntä.
    //
    // reservedSfxSources = Dictionary<AudioSource, ulong>, joka sisältää
    //                      SFX-käyttöön varatut AudioSourcet.
    //
    // reservedAmbientSources = Dictionary<AudioSource, ulong>, joka sisältää
    //                          Ambient-käyttöön varatut AudioSourcet.
    //
    // pool.Count = Poolissa olevien AudioSourcejen lukumäärä.
    //              Käytetään uuden lähteen nimen muodostamiseen.
    //
    // METODIYHTEYDET:
    // PlaySFXInternal()
    //     -> GetAvailableSource(sfxPool, "SFX")
    //
    // PlaySFXAttachedInternal()
    //     -> GetAvailableSource(sfxPool, "SFX")
    //
    // PlayAmbient()
    //     -> GetAvailableSource(ambientPool, "Ambient")
    //
    // GetAvailableSource()
    //     -> CreatePooledSource(pool, sourceName)
    //        jos vapaata AudioSourcea ei löydy.
    //
    // CreatePooledSource() lisää uuden AudioSourcen samaan
    // pool-listaan ja palauttaa viittauksen siihen.
    //
    // HUOMIOITAVAA:
    // - Pelkkä isPlaying == false ei riitä osoittamaan lähdettä vapaaksi.
    //   Ääni voi olla varattu esimerkiksi PlayDelayed-käynnistystä varten.
    // - Molemmat varausjoukot tarkistetaan poolin tyypistä riippumatta.
    // - Metodi ei itse lisää palautettua lähdettä varausjoukkoon.
    //   Varaaminen tehdään äänen käynnistävässä metodissa.
    // - Poolin koko voi kasvaa automaattisesti tarpeen mukaan.
    // - Metodi ei pysäytä eikä keskeytä jo soivia ääniä.
    // - Metodi ei käynnistä äänen toistoa.
    //
    // PALAUTUSARVO:
    // AudioSource = Ensimmäinen vapaa AudioSource tai
    //               tarvittaessa juuri luotu uusi AudioSource.

    private AudioSource GetAvailableSource(List<AudioSource> pool, string poolName)
    {
        foreach (AudioSource source in pool)
        {
            if (!source.isPlaying &&
             !reservedSfxSources.ContainsKey(source) &&
             !reservedAmbientSources.ContainsKey(source))
            {
                return source;
            }
        }

        Debug.Log($"AudioManager: {poolName} pool täynnä. Luodaan uusi AudioSource.");

        return CreatePooledSource(pool, $"{poolName}_Extra_{pool.Count}");
    }


    // ---------------------------------------------------------
    // MUSIC - normaali soitto ilman fadea
    // ---------------------------------------------------------
    // 4 //
    //  PlayMusic(string audioName)
    //
    // TARKOITUS:
    // Käynnistää nimellä määritellyn musiikin AudioManagerin
    // musicSource-komponentilla ilman fade-efektiä.
    //
    // TOIMINTA:
    // - Etsii music-taulukosta audioName-parametria vastaavan AudioEntryn.
    // - Tarkistaa, että AudioEntry löytyy ja sisältää AudioClippejä.
    // - Valitsee satunnaisesti yhden AudioClipin entry.clips-taulukosta.
    // - Jos täsmälleen sama AudioClip on jo toistossa,
    //   poistuu metodista käynnistämättä musiikkia uudelleen.
    //   Mahdollinen käynnissä oleva fade saa tällöin jatkua.
    // - Muussa tapauksessa keskeyttää mahdollisen fade-coroutinen
    //   ja asettaa activeMusicFadeCoroutine-viittauksen null-arvoon.
    // - Asettaa valitun AudioClipin musicSource.clip-muuttujaan.
    // - Asettaa äänenvoimakkuuden AudioEntryn volume-arvosta.
    // - Asettaa pitch-arvon joko kiinteästi tai satunnaisesti.
    // - Asettaa musiikin loop-asetuksen.
    // - Määrittää AudioMixerGroupin, jonka kautta musiikki toistetaan.
    // - Käynnistää musiikin heti tai määritellyn viiveen jälkeen.
    //
    // PARAMETRIT:
    // audioName = string, jolla haluttu AudioEntry tunnistetaan
    //             music-taulukosta.
    //
    // KÄYTETYT MUUTTUJAT:
    // music = AudioEntry[]-taulukko, joka sisältää musiikkimääritykset.
    //
    // entry = FindEntry-metodin palauttama AudioEntry.
    //
    // entry.clips = AudioClip[]-taulukko, josta toistettava leike arvotaan.
    //
    // clip = Satunnaisesti valittu AudioClip.
    //
    // musicSource = AudioSource, jolla musiikki toistetaan.
    //
    // activeMusicFadeCoroutine = Käynnissä olevan musiikin fade-coroutine.
    //
    // entry.volume = Musiikin AudioSource-kohtainen äänenvoimakkuus.
    //
    // entry.useRandomPitch = Määrittää, käytetäänkö satunnaista pitch-arvoa.
    //
    // entry.minPitch = Satunnaisen pitch-arvon alaraja.
    //
    // entry.maxPitch = Satunnaisen pitch-arvon yläraja.
    //
    // entry.pitch = Kiinteä pitch-arvo, jos satunnaisuutta ei käytetä.
    //
    // entry.loop = Määrittää, toistetaanko musiikkia jatkuvasti.
    //
    // entry.mixerGroup = AudioMixerGroup, johon musiikin ääni ohjataan.
    //
    // entry.delay = Musiikin käynnistysviive sekunteina.
    //
    // METODIYHTEYDET:
    // ApplySceneMusic(sceneName)
    //     -> PlayMusic(entry.musicName)
    //
    // PlayMusic(audioName)
    //     -> FindEntry(music, audioName)
    //     -> HasClips(entry, audioName)
    //     -> Random.Range(0, entry.clips.Length)
    //     -> StopCoroutine(activeMusicFadeCoroutine)
    //        jos uusi toisto käynnistetään ja fade-viittaus on olemassa
    //     -> Random.Range(entry.minPitch, entry.maxPitch)
    //        vain jos entry.useRandomPitch == true
    //     -> musicSource.PlayDelayed(entry.delay)
    //        jos käynnistysviive on suurempi kuin nolla
    //     -> musicSource.Play()
    //        jos käynnistysviivettä ei ole.
    //
    // Metodia voidaan kutsua myös muista pelin skripteistä:
    //
    // AudioManager.Instance.PlayMusic("MainMenuTheme");
    //
    // HUOMIOITAVAA:
    // - Metodi käyttää yhtä musicSource-komponenttia.
    // - Uuden musiikin käynnistäminen korvaa aiemman musiikkileikkeen.
    // - Jos sama AudioClip on jo soimassa, sitä ei käynnistetä alusta.
    // - Jos AudioEntry sisältää useita AudioClippejä,
    //   toistettava leike valitaan satunnaisesti jokaisella kutsulla.
    // - Metodi ei käynnistä uutta fade-efektiä.
    // - Uuden toiston käynnistyessä vanha fade ei enää voi
    //   muuttaa uuden musiikin volume-arvoa tai pysäyttää sitä.
    // - Musiikin äänenvoimakkuuteen vaikuttavat sekä
    //   musicSource.volume että käytössä olevan AudioMixerGroupin taso.
    // - Jos AudioEntryä tai sen AudioClippejä ei löydy,
    //   metodi poistuu käynnistämättä musiikkia.
    //
    // PALAUTUSARVO:
    // void — ei palauta arvoa.

    public void PlayMusic(string audioName)
    {
        AudioEntry entry = FindEntry(music, audioName);

        if (entry == null || !HasClips(entry, audioName))
        {
            return;
        }

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];
        // If this exact music clip is already playing,
        // do not restart it from the beginning.
        if (musicSource.isPlaying && musicSource.clip == clip)
        {
            return;
        }

        // Keskeytetään vanhaan musiikkiin liittyvä fade,
        // jotta se ei vaikuta seuraavaksi käynnistettävään musiikkiin.
        if (activeMusicFadeCoroutine != null)
        {
            StopCoroutine(activeMusicFadeCoroutine);
            activeMusicFadeCoroutine = null;
        }
        musicSource.clip = clip;
        musicSource.volume = entry.volume;

        musicSource.pitch = entry.useRandomPitch
            ? Random.Range(entry.minPitch, entry.maxPitch)
            : entry.pitch;

        musicSource.loop = entry.loop;
        musicSource.outputAudioMixerGroup = entry.mixerGroup;

        if (entry.delay > 0f)
        {
            musicSource.PlayDelayed(entry.delay);
        }
        else
        {
            musicSource.Play();
        }
    }

    // 4.1 //
    // Keskeyttää mahdollisen faden ja pysäyttää musiikin välittömästi.
    // Palauttaa AudioSourcen volumen täyteen.
    //
    // StopMusic()
    //
    // TARKOITUS:
    // Pysäyttää AudioManagerin musicSource-komponentilla
    // toistettavan musiikin välittömästi ilman fade out -efektiä.
    // Estää myös vanhaa fade-coroutinea vaikuttamasta myöhempään toistoon.
    //
    // TOIMINTA:
    // - Jos activeMusicFadeCoroutine ei ole null, keskeyttää sen
    //   StopCoroutine-metodilla ja nollaa viittauksen.
    // - Kutsuu musicSource.Stop()-metodia.
    // - Pysäyttää parhaillaan soivan musiikin.
    // - Asettaa musicSource.volume-arvoksi 1f.
    // - Palauttaa siten AudioSourcen äänenvoimakkuuden täyteen
    //   mahdollista myöhempää musiikin toistoa varten.
    //
    // PARAMETRIT:
    // Ei parametreja.
    //
    // KÄYTETYT MUUTTUJAT:
    // musicSource = AudioSource, jolla AudioManager toistaa musiikkia.
    //
    // activeMusicFadeCoroutine = Viittaus musiikin fade-coroutineen.
    //                            Keskeytyksen jälkeen arvo on null.
    //
    // musicSource.volume = AudioSourcen äänenvoimakkuus välillä 0–1.
    //                      Metodi asettaa arvoksi 1f.
    //
    // METODIYHTEYDET:
    // Muu pelin koodi
    //     -> AudioManager.Instance.StopMusic()
    //
    // StopMusic()
    //     -> StopCoroutine(activeMusicFadeCoroutine), jos viittaus on olemassa
    //     -> musicSource.Stop()
    //
    // PlayMusic() ja FadeInMusicRoutine() käyttävät samaa
    // musicSource-komponenttia musiikin toistamiseen.
    //
    // FadeOutMusicRoutine() pysäyttää musiikin myös,
    // mutta tekee sen asteittaisen äänenvoimakkuuden
    // pienentämisen jälkeen.
    //
    // HUOMIOITAVAA:
    // - Musiikki pysähtyy välittömästi.
    // - Metodi ei käynnistä coroutinea, vaan keskeyttää mahdollisen vanhan faden.
    // - Metodi ei muuta AudioMixerin äänenvoimakkuutta.
    // - musicSource.volume = 1f ei tarkoita, että seuraava
    //   musiikki välttämättä soi täydellä voimakkuudella.
    //   PlayMusic() asettaa äänenvoimakkuuden AudioEntryn mukaan.
    // - Keskeytetty FadeInMusicRoutine tai FadeOutMusicRoutine
    //   ei enää muuta äänenvoimakkuutta tai pysäytä myöhempää toistoa.
    // - Metodi ei vaikuta SFX-, Ambient- tai UI-ääniin.
    //
    // PALAUTUSARVO:
    // void — ei palauta arvoa.

    public void StopMusic()
    {
        // Keskeytetään mahdollinen käynnissä oleva fade.
        if (activeMusicFadeCoroutine != null)
        {
            StopCoroutine(activeMusicFadeCoroutine);
            activeMusicFadeCoroutine = null;
        }

        // Pysäytetään musiikki välittömästi.
        musicSource.Stop();

        // Palautetaan AudioSourcen äänenvoimakkuus.
        musicSource.volume = 1f;
    }

    /// <summary>
    /// Sets the Master mixer volume.
    /// Controls the overall volume of all audio channels.
    ///
    /// The volume value is expected to be between 0 and 1.
    /// The linear value is converted to decibels.
    /// </summary>
    public void SetMasterVolume(float volume)
    {
        // Prevent invalid volume values.
        volume = Mathf.Clamp01(volume);

        // Convert linear volume to decibels.
        // Zero volume corresponds to -80 dB.
        float decibels =
            Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f;

        // Apply the volume to the Master mixer group.
        mainAudioMixer.SetFloat("masterVolume", decibels);
    }
    
    // 4.2 //
    /// <summary>
    /// Sets the Music mixer volume.
    ///
    /// The slider value is expected to be between 0 and 1.
    /// AudioMixer volume uses decibels, so the linear slider value
    /// is converted to a logarithmic decibel value.
    /// </summary>
    public void SetMusicVolume(float volume)
    {
        float decibels = Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f;

        mainAudioMixer.SetFloat("musicVolume", decibels);
    }

    /// <summary>
    /// Sets the Ambient mixer volume.
    ///
    /// The slider value is expected to be between 0 and 1.
    /// The value is converted to decibels for the AudioMixer.
    /// </summary>
    public void SetAmbientVolume(float volume)
    {
        float decibels = Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f;

        mainAudioMixer.SetFloat("ambientVolume", decibels);
    }

    /// <summary>
    /// Sets the SFX mixer volume.
    ///
    /// The slider value is expected to be between 0 and 1.
    /// The value is converted to decibels for the AudioMixer.
    /// </summary>
    public void SetSFXVolume(float volume)
    {
        float decibels = Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f;

        mainAudioMixer.SetFloat("sfxVolume", decibels);
    }

    /// <summary>
    /// Sets the UI mixer volume.
    ///
    /// The slider value is expected to be between 0 and 1.
    /// The value is converted to decibels for the AudioMixer.
    /// </summary>
    public void SetUIVolume(float volume)
    {
        float decibels = Mathf.Log10(Mathf.Max(volume, 0.0001f)) * 20f;

        mainAudioMixer.SetFloat("uiVolume", decibels);
    }

    // ---------------------------------------------------------
    // MUSIC - fade in / fade out
    // ---------------------------------------------------------

    // 5 //
    public void FadeInMusic(string audioName)
    {
        FadeInMusic(audioName, defaultMusicFadeDuration);
    }

    // 6 //
    // Käynnistää musiikin pehmeästi voimistuen. Jos toinen fade
    // (in tai out) on jo käynnissä, se keskeytetään ensin, jotta
    // vain yksi fade vaikuttaa volumeen kerrallaan.
    public void FadeInMusic(string audioName, float duration)
    {
        if (activeMusicFadeCoroutine != null)
        {
            StopCoroutine(activeMusicFadeCoroutine);
        }

        activeMusicFadeCoroutine =
            StartCoroutine(FadeInMusicRoutine(audioName, duration));
    }

    // 7 //
    private IEnumerator FadeInMusicRoutine(string audioName, float duration)
    {
        AudioEntry entry = FindEntry(music, audioName);

        if (entry == null || !HasClips(entry, audioName))
        {
            activeMusicFadeCoroutine = null;
            yield break;
        }

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];

        musicSource.clip = clip;
        musicSource.loop = entry.loop;

        musicSource.pitch = entry.useRandomPitch
            ? Random.Range(entry.minPitch, entry.maxPitch)
            : entry.pitch;

        musicSource.outputAudioMixerGroup = entry.mixerGroup;

        float targetVolume = entry.volume;
        // If the fade duration is zero or negative,
        // use the target volume immediately instead of calculating a fade.
        if (duration <= 0f)
        {
            musicSource.volume = targetVolume;

            if (entry.delay > 0f)
            {
                musicSource.PlayDelayed(entry.delay);
            }
            else
            {
                musicSource.Play();
            }

            activeMusicFadeCoroutine = null;
            yield break;
        }
        musicSource.volume = 0f;

        if (entry.delay > 0f)
        {
            musicSource.PlayDelayed(entry.delay);
        }
        else
        {
            musicSource.Play();
        }

        // Wait for the delayed start before beginning the fade.
        // This ensures that the fade starts when the music actually starts.
        if (entry.delay > 0f)
        {
            yield return new WaitForSeconds(entry.delay);
        }

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            musicSource.volume = Mathf.Lerp(0f, targetVolume, timer / duration);
            yield return null;
        }

        musicSource.volume = targetVolume;

        // Fade on valmis, ei enää käynnissä olevaa coroutinea.
        activeMusicFadeCoroutine = null;
    }

    // 8 //
    public void FadeOutMusic()
    {
        FadeOutMusic(defaultMusicFadeDuration);
    }

    // 8.1 //
    // Hiljentää musiikin pehmeästi ja pysäyttää sen lopuksi.
    // Sama suojaus kuin FadeInissä: keskeyttää edellisen fadein/outin.
    public void FadeOutMusic(float duration)
    {
        if (activeMusicFadeCoroutine != null)
        {
            StopCoroutine(activeMusicFadeCoroutine);
        }

        activeMusicFadeCoroutine = StartCoroutine(FadeOutMusicRoutine(duration));
    }

    // 9 //
    private IEnumerator FadeOutMusicRoutine(float duration)
    {
        // If the fade duration is zero or negative,
        // stop the music immediately instead of calculating a fade.
        if (duration <= 0f)
        {
            musicSource.volume = 0f;
            musicSource.Stop();

            activeMusicFadeCoroutine = null;
            yield break;
        }

        float startVolume = musicSource.volume;
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            musicSource.volume = Mathf.Lerp(startVolume, 0f, timer / duration);
            yield return null;
        }

        musicSource.volume = 0f;
        musicSource.Stop();

        activeMusicFadeCoroutine = null;
    }


    // ---------------------------------------------------------
    // UI
    // ---------------------------------------------------------

    // 10 //
    public void PlayUI(string audioName)
    {
        AudioEntry entry = FindEntry(uiSoundEffects, audioName);

        if (entry == null || !HasClips(entry, audioName))
        {
            return;
        }

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];

        uiSource.pitch = entry.useRandomPitch
            ? Random.Range(entry.minPitch, entry.maxPitch)
            : entry.pitch;

        // Route this UI sound through the AudioMixerGroup
        // assigned to its AudioEntry.
        uiSource.outputAudioMixerGroup = entry.mixerGroup;

        // UI sounds do not need to overlap.
        // A new UI sound replaces any UI sound currently playing.
        uiSource.clip = clip;
        uiSource.volume = entry.volume;
        uiSource.Play();
    }


    // ---------------------------------------------------------
    // SFX
    // ---------------------------------------------------------

    // 11 //
    // Soittaa SFX-äänen AudioManagerin omasta sijainnista.
    public void PlaySFX(string audioName)
    {
        PlaySFXInternal(audioName, null);
    }

    // 11.1 //
    // Soittaa SFX-äänen annetusta sijainnista (3D-ääni).
    //
    public void PlaySFXAtPosition(string audioName, Vector3 position)
    {
        PlaySFXInternal(audioName, position);
    }

    // 11.1.1 //
    /// <summary>
    /// Plays an SFX that follows a Transform while the sound is active.
    /// Useful for moving sound sources such as vehicles, animals or projectiles.
    ///
    /// </summary>
    public AudioSource PlaySFXAttached(string audioName, Transform target)
    {
        return PlaySFXAttachedInternal(audioName, target);
    }

    // 11.2 //
    private void PlaySFXInternal(string audioName, Vector3? worldPosition)
    {
        AudioEntry entry = FindEntry(soundEffects, audioName);

        if (entry == null || !HasClips(entry, audioName))
        {
            return;
        }

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];

        AudioSource source = GetAvailableSource(sfxPool, "SFX");
        // Reserve this AudioSource immediately.
        // This prevents the pool from giving the same source to another
        // sound while this one is waiting for a delayed start.
        ulong playbackId = ++nextPlaybackId;
        reservedSfxSources[source] = playbackId;
        source.transform.position = worldPosition ?? transform.position;



        source.clip = clip;
        source.volume = entry.volume;

        source.pitch = entry.useRandomPitch
            ? Random.Range(entry.minPitch, entry.maxPitch)
            : entry.pitch;

        source.loop = entry.loop;
        source.spatialBlend = entry.spatialBlend;
        source.minDistance = entry.minDistance;
        source.maxDistance = entry.maxDistance;
        source.outputAudioMixerGroup = entry.mixerGroup;

        if (entry.delay > 0f)
        {
            source.PlayDelayed(entry.delay);
        }
        else
        {
            source.Play();
        }
        // Keep this AudioSource reserved until both the possible delay
        // and the actual playback have finished.
        StartCoroutine(
            ReleaseSfxSourceWhenFinished(source, entry.delay, playbackId)
        );

    }

    // 11.2.1 //
    /// <summary>
    /// Prepares an SFX for playback from a moving Transform.
    /// The AudioSource will later be kept at the target's position
    /// for as long as the sound is active.
    /// </summary>
    private AudioSource PlaySFXAttachedInternal(string audioName, Transform target)
    {
        if (target == null)
        {
            Debug.LogWarning(
                $"AudioManager: Cannot play '{audioName}' because the target Transform is null."
            );

            return null;
        }

        AudioEntry entry = FindEntry(soundEffects, audioName);

        if (entry == null || !HasClips(entry, audioName))
        {
            return null;
        }

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];

        AudioSource source = GetAvailableSource(sfxPool, "SFX");

        // Reserve this AudioSource immediately so that another SFX
        // cannot use it while this attached sound is active.
        ulong playbackId = ++nextPlaybackId;
        reservedSfxSources[source] = playbackId;

        // Start the AudioSource at the target's current world position.
        source.transform.position = target.position;


        source.clip = clip;
        source.volume = entry.volume;

        source.pitch = entry.useRandomPitch
            ? Random.Range(entry.minPitch, entry.maxPitch)
            : entry.pitch;

        source.loop = entry.loop;
        source.spatialBlend = entry.spatialBlend;
        source.minDistance = entry.minDistance;
        source.maxDistance = entry.maxDistance;
        source.outputAudioMixerGroup = entry.mixerGroup;

        // Start playback immediately or after the configured delay.
        if (entry.delay > 0f)
        {
            source.PlayDelayed(entry.delay);
        }
        else
        {
            source.Play();
        }

        // Keep the AudioSource at the moving target's position
        // while the sound is active.
        StartCoroutine(
            FollowSfxTarget(source, target, entry.delay, playbackId)
        );

        // Palautetaan soiva AudioSource, jotta kutsuja voi pysäyttää äänen
        // myöhemmin (StopSFXSource), esim. kun animaatiotila loppuu.

        return source;
    }

    // 11.2.2 //
    /// <summary>
    /// Keeps a pooled SFX AudioSource at the position of a moving target
    /// while waiting for a possible delay and while the sound is playing.
    ///
    /// When playback has finished or the target is destroyed, the AudioSource
    /// is released back to the SFX pool if its playback ID still matches.
    /// </summary>
    private IEnumerator FollowSfxTarget(AudioSource source, Transform target,
        float delay, ulong playbackId)
    {
        float delayTimer = 0f;
        // Tarkistetaan omistajuus ennen jokaista sijainti- tai pysäytysmuutosta.
        while (OwnsPlayback(reservedSfxSources, source, playbackId))
        {
            if (target == null)
            {
                source.Stop();
                reservedSfxSources.Remove(source);
                yield break;
            }
            if (delayTimer >= delay && !source.isPlaying)
                break;

            source.transform.position = target.position;
            delayTimer += Time.deltaTime;
            yield return null;
        }
        // Vanha coroutine ei saa vapauttaa uutta varausta.
        if (OwnsPlayback(reservedSfxSources, source, playbackId))
            reservedSfxSources.Remove(source);
    }

    // 12 //
    /// <summary>
    /// Keeps an SFX AudioSource reserved while it is waiting for a delayed
    /// start and while the sound itself is playing.
    ///
    /// When both the delay and playback have finished, the AudioSource
    /// is released back to the pool for reuse.
    /// </summary>
    private IEnumerator ReleaseSfxSourceWhenFinished(AudioSource source,
        float delay, ulong playbackId)
    {
        float delayTimer = 0f;
        while (OwnsPlayback(reservedSfxSources, source, playbackId) && delayTimer < delay)
        {
            delayTimer += Time.deltaTime;
            yield return null;
        }
        // Odotetaan vain oman toistokerran päättymistä.
        yield return new WaitWhile(() => OwnsPlayback(reservedSfxSources, source, playbackId)
            && source.isPlaying);
        if (OwnsPlayback(reservedSfxSources, source, playbackId))
            reservedSfxSources.Remove(source);
    }

    // 13 //
    // Pysäyttää kaikki tällä hetkellä soivat SFX-äänet kerralla.
    // Hyödyllinen esim. pause-tilanteessa.
    public void StopAllSFX()
    {
        foreach (AudioSource source in sfxPool)
        {
            if (source != null)
            {
                source.Stop();
            }
        }

        // All SFX AudioSources have now been stopped.
        // Removing the reservations also tells delayed SFX coroutines
        // that their playback has been cancelled.
        reservedSfxSources.Clear();
    }

    // 13.1 //
    /// <summary>
    /// Pysäyttää yhden PlaySFXAttached-kutsun palauttaman äänen, valinnaisesti häivyttäen.
    ///
    /// expectedClip suojaa tilanteelta, jossa ääni on ehtinyt loppua itsestään ja
    /// poolin AudioSource on jo annettu eri clipille. Sama clip ei yksin tunnista
    /// toistokertaa: vanha ulkoinen AudioSource-viittaus voi osua uuteen toistoon.
    /// Fade-coroutine tarkistaa lisäksi käynnistyshetken Playback ID:n.
    /// </summary>
    public void StopSFXSource(AudioSource source, AudioClip expectedClip, float fadeTime = 0f)
    {
        if (source == null)
        {
            return;
        }

        // Ääni on jo loppunut tai lähde soittaa nyt jotain muuta.
        if (!reservedSfxSources.TryGetValue(source, out ulong playbackId) || source.clip != expectedClip)
        {
            return;
        }

        if (fadeTime <= 0f)
        {
            source.Stop();
            reservedSfxSources.Remove(source);
            return;
        }

        StartCoroutine(FadeOutAndStopSfx(source, expectedClip, fadeTime, playbackId));
    }

    // 13.2 //
    private IEnumerator FadeOutAndStopSfx(AudioSource source, AudioClip expectedClip,
        float duration, ulong playbackId)
    {
        float startVolume = source.volume;
        float timer = 0f;
        while (timer < duration)
        {
            // Vain alkuperäisen toistokerran äänenvoimakkuutta saa muuttaa.
            if (!OwnsPlayback(reservedSfxSources, source, playbackId) || source.clip != expectedClip)
                yield break;
            timer += Time.unscaledDeltaTime;
            source.volume = Mathf.Lerp(startVolume, 0f, timer / duration);
            yield return null;
        }
        if (OwnsPlayback(reservedSfxSources, source, playbackId) && source.clip == expectedClip)
        {
            source.Stop();
            reservedSfxSources.Remove(source);
        }
    }


    // ---------------------------------------------------------
    // AMBIENT
    // ---------------------------------------------------------
    // 14 //
    public void PlayAmbient(string audioName)
    {
        if (activeAmbientSources.TryGetValue(audioName, out AudioSource existingSource))
        {
            if (existingSource != null &&
        (existingSource.isPlaying ||
        reservedAmbientSources.ContainsKey(existingSource)))
            {
                return;
            }

            activeAmbientSources.Remove(audioName);
        }

        AudioEntry entry = FindEntry(ambient, audioName);

        if (entry == null || !HasClips(entry, audioName))
        {
            return;
        }

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];

        AudioSource source = GetAvailableSource(ambientPool, "Ambient");

        // Reserve this AudioSource immediately.
        // This prevents another Ambient sound from reusing it
        // while it is waiting for a delayed start.
        ulong playbackId = ++nextPlaybackId;
        reservedAmbientSources[source] = playbackId;

        source.clip = clip;
        source.volume = entry.volume;

        source.pitch = entry.useRandomPitch
            ? Random.Range(entry.minPitch, entry.maxPitch)
            : entry.pitch;

        source.loop = entry.loop;
        source.spatialBlend = entry.spatialBlend;
        source.minDistance = entry.minDistance;
        source.maxDistance = entry.maxDistance;
        source.outputAudioMixerGroup = entry.mixerGroup;

        if (entry.delay > 0f)
        {
            source.PlayDelayed(entry.delay);
        }
        else
        {
            source.Play();
        }

        // Keep this AudioSource reserved until both the possible delay
        // and the actual playback have finished.
        StartCoroutine(
        ReleaseAmbientSourceWhenFinished(audioName, source, entry.delay, playbackId)
        );

        activeAmbientSources[audioName] = source;
    }

    // 14.1 //
    /// <summary>
    /// Releases an Ambient AudioSource back to the pool
    /// after its possible delay and playback have finished.
    /// Looping Ambient sounds remain reserved until they are stopped.
    /// </summary>
    private IEnumerator ReleaseAmbientSourceWhenFinished(string audioName,
        AudioSource source, float delay, ulong playbackId)
    {
        float delayTimer = 0f;
        while (OwnsPlayback(reservedAmbientSources, source, playbackId) && delayTimer < delay)
        {
            delayTimer += Time.deltaTime;
            yield return null;
        }
        yield return new WaitWhile(() => OwnsPlayback(reservedAmbientSources, source, playbackId)
            && source.isPlaying);
        // Myös samannimisen ambientin uusi toisto on suojattu.
        if (!OwnsPlayback(reservedAmbientSources, source, playbackId))
            yield break;
        reservedAmbientSources.Remove(source);
        if (activeAmbientSources.TryGetValue(audioName, out AudioSource activeSource)
            && activeSource == source)
            activeAmbientSources.Remove(audioName);
    }

    // 15 //
    public void StopAmbient(string audioName)
    {
        if (activeAmbientSources.TryGetValue(audioName, out AudioSource source))
        {
            if (source != null)
            {
                source.Stop();

                // The Ambient sound was stopped manually,
                // so its AudioSource no longer needs to stay reserved.
                reservedAmbientSources.Remove(source);
            }

            activeAmbientSources.Remove(audioName);
        }
    }

    // 16 //
    // Pysäyttää kaikki Ambient-äänet kerralla, esim. scenen
    // vaihtuessa tai pause-tilanteessa.
    public void StopAllAmbient()
    {
        foreach (AudioSource source in ambientPool)
        {
            if (source != null)
            {
                source.Stop();
            }
        }

        // All Ambient sounds have been stopped,
        // so none of their AudioSources need to remain reserved.
        reservedAmbientSources.Clear();

        activeAmbientSources.Clear();
    }


    // ---------------------------------------------------------
    // HELPERS
    // ---------------------------------------------------------
    // 17 //
    private AudioEntry FindEntry(AudioEntry[] entries, string audioName)
    {
        AudioEntry entry = System.Array.Find(entries, e => e.audioName == audioName);

        if (entry == null)
        {
            Debug.LogWarning($"AudioManager: Ääntä '{audioName}' ei löytynyt.");
        }

        return entry;
    }

    // 18 //
    private bool HasClips(AudioEntry entry, string audioName)
    {
        if (entry.clips == null || entry.clips.Length == 0)
        {
            Debug.LogWarning($"AudioManager: Äänellä '{audioName}' ei ole AudioClippejä.");
            return false;
        }

        return true;
    }

    // 18.1 //
    /// <summary>
    /// Unity calls this automatically in the Editor when values
    /// are changed in the Inspector.
    /// </summary>
    private void OnValidate()
    {
        ValidateEntries(music);
        ValidateEntries(soundEffects);
        ValidateEntries(ambient);
        ValidateEntries(uiSoundEffects);
    }

    // 18.2 //
    /// <summary>
    /// Validates the settings of every AudioEntry in the given array.
    /// </summary>
    private void ValidateEntries(AudioEntry[] entries)
    {
        if (entries == null)
        {
            return;
        }

        foreach (AudioEntry entry in entries)
        {
            if (entry == null)
            {
                continue;
            }

            // Minimum pitch cannot be greater than maximum pitch.
            if (entry.minPitch > entry.maxPitch)
            {
                entry.maxPitch = entry.minPitch;
            }

            // Maximum 3D distance cannot be smaller than minimum distance.
            if (entry.maxDistance < entry.minDistance)
            {
                entry.maxDistance = entry.minDistance;
            }
        }
    }



}


/// <summary>
/// Yhdistää scenen nimen musiikin nimeen.
/// Käytetään AudioManagerin sceneMusic-listassa.
/// </summary>
[System.Serializable]
public class SceneMusicEntry
{
    public string sceneName;
    public string musicName;
}


/// <summary>
/// Yhdistää scenen nimen ympäristöääniin.
/// Käytetään AudioManagerin sceneAmbient-listassa.
/// </summary>
[System.Serializable]
public class SceneAmbientEntry
{
    public string sceneName;
    public string[] ambientNames;
}