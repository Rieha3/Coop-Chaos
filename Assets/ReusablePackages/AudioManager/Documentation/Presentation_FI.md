# AudioManager 1.0.0 — Esittely

## Puhe (noin 45–60 sekuntia)
Olen kehittänyt modulaarisen ja uudelleenkäytettävän AudioManager-järjestelmän Unity-peliprojekteihin.

Järjestelmä hyödyntää Singleton-suunnittelumallia ja dynaamista Object Poolingia, jolloin äänilähteitä voidaan kierrättää tehokkaasti.

Kehitin Playback ID -mekanismin, joka estää vanhoja coroutineja muuttamasta uudelleenkäytettyjen äänilähteiden uusia toistokertoja.

Järjestelmä tukee kolmiulotteista tilaääntä, liikkuvien peliobjektien seuraamista, automaattisia scenekohtaisia äänimaisemia ja musiikin häivytyksiä.

Valinnaisilla moduuleilla ääniä voidaan kytkeä animaatioihin, käyttöliittymään ja pelitapahtumiin. Erillinen maastontunnistusmoduuli mahdollistaa myös maastotyypin mukaan vaihtuvan äänimaiseman.

Kokonaisuus on erotettu alkuperäisestä pelistä uudelleenkäytettäväksi Unity-paketiksi.

## Tekninen sanasto — osaa selittää omin sanoin
| Termi | Mitä se tarkoittaa minun järjestelmässäni? |
|---|---|
| Singleton | Yksi aktiivinen AudioManager, jota muut scriptit voivat käyttää Instance-viittauksella. |
| Object Pooling | Digitaalista kierrätystä: samoja AudioSourceja käytetään uudelleen. |
| Dynamic Pooling | Jos vapaita lähteitä ei ole, pooli kasvaa automaattisesti. |
| Reservation | Äänilähde varataan jo ennen viivästetyn äänen alkamista. |
| Playback ID | Jokaisen poolatun toistokerran tunniste; vanha coroutine ei saa käsitellä uutta varausta. |
| Coroutine | Toiminto, joka voi jatkua useiden framejen ajan, esimerkiksi äänen häivytys. |
| Dictionary | Avain–arvo-tietorakenne; yhdistää esimerkiksi äänilähteen sen Playback ID:hen. |
| Spatial Audio | Äänen sijainti ja etäisyys vaikuttavat sen kuulumiseen. |
| AudioMixer | Keskitetty äänten ryhmittely, voimakkuussäätö ja efektit. |
| Event-driven programming | Scene-latauksen tapahtuma käynnistää automaattisen äänimaiseman valinnan. |
| Modularity | Valinnaiset moduulit voidaan ottaa käyttöön tarpeen mukaan. |
| API | Julkiset metodit, joilla muu pelikoodi käyttää äänijärjestelmää. |
| Encapsulation | Sisäinen poolaus ja varauslogiikka piilotetaan yksinkertaisten metodien taakse. |
| Dependency | Riippuvuus toisesta komponentista tai tiedostosta; vanhan pelin erityisriippuvuudet poistettiin. |
| DontDestroyOnLoad | AudioManager säilyy scenevaihdoksissa. |

## Jos opettaja kysyy vaikeinta teknistä ongelmaa
Kun ääni pysäytetään ja sama AudioSource otetaan heti uudelleen käyttöön, vanha coroutine voi olla vielä käynnissä. Ratkaisin tämän antamalla jokaiselle poolatulle toistokerralle oman Playback ID:n. Coroutine tarkistaa tunnisteen ennen kuin se muuttaa tai vapauttaa lähteen. Näin vanha toiminto ei sotke uutta varausta.

## Muista rajaus
Playback ID suojaa järjestelmän sisäisiä coroutineja, ei kaikkia vanhentuneita ulkoisia AudioSource-viittauksia. Maastomoduuli tunnistaa maaston ja ilmoittaa muutoksesta; se ei itsessään soita ääntä. Puhdas tuontitesti on vielä tekemättä dokumentin laatimishetkellä.
