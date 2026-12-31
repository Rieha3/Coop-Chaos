# HeadTracking – käyttöönottajan ohje

**31.12.2026 | HeadTracking v1.0.0 | Kehittäjä: Timo**

Ohje Unity-projektin rakentajalle. HeadTracking ohjaa kameran perspektiiviä yhden henkilön pään liikkeiden perusteella tavallisella webkameralla. Tekninen kuvaus ja täydet Inspector-asetukset: [README.md](README.md). Lisenssit: [ThirdPartyNotices.md](ThirdPartyNotices.md).

## 1. Tarvittavat tiedostot

Testattu Windows 11 / Unity 6000.6.11f1 / URP 17.6.0 Editorissa. Muut alustat ja itsenäinen build eivät ole vielä varmennettuja.

| Tiedosto tai kansio | Tehtävä |
|---|---|
| `C:\UnityPackages\HeadTracking_Reusable_v1.0.0.unitypackage` | Omat komponentit, prefab ja testiscenet |
| `C:\UnityPackages\MediaPipe_0.16.3\com.github.homuler.mediapipe` | Erillinen MediaPipe-riippuvuus, noin 388 MB |

Polut ovat kehityskoneen esimerkkejä. Pyydä paketit kehittäjältä, jos ne eivät ole saatavilla. Pelkkä UnityPackage ei riitä. Säilytä riippuvuuden .meta- ja lisenssitiedostot.

## 2. Asennus

1. Tallenna kohdeprojekti ja tarkista versionhallinnan tila. Tee oma testibranch. Sulje Unity ja muut Unity-projektit.
2. Kopioi koko `com.github.homuler.mediapipe` kohdeprojektin `Packages`-kansioon. Älä korvaa manifest.jsonia tai muita paketteja.
3. Avaa kohdeprojekti Unity Hubista. Odota kääntymistä ja tarkista Console.
4. Valitse Assets → Import Package → Custom Package ja avaa HeadTracking_Reusable_v1.0.0.unitypackage. Valitse kaikki paketin tiedostot ja Import.
5. Tarkista, että `Assets/HeadTracking` sisältää Scripts-, Prefabs-, Scenes- ja Documentation-kansiot eikä Consolessa ole uusia punaisia virheitä.
6. Avaa `Assets/HeadTracking/Scenes/HeadTrackingPrefabTest.unity`. Käynnistä Play ja klikkaa Game-näkymää. Katso kameraan neutraalissa asennossa. Kolmen kuution perspektiivin pitäisi muuttua pään liikkuessa.
7. Poistu Play-modesta. Kameran merkkivalon pitäisi sammua.

MediaPipe Samples- ja Tutorial-tiedostoja ei tarvita. Älä muuta projektin Input Handling- tai muita globaaleja asetuksia automaattisesti.

## 3. Lisää HeadTracking omaan sceneen

1. Poistu Play-modesta. Avaa oma testiscene.
2. Raahaa `Assets/HeadTracking/Prefabs/HeadTracking.prefab` Hierarchyn juuritasolle.
3. Tarkista HeadTrackingRunnerin Face Landmarker Model: `Packages/com.github.homuler.mediapipe/PackageResources/MediaPipe/face_landmarker_v2.bytes` (TextAsset). Tarkista Head Tracking Controller -viittaus saman juuren komponenttiin.
4. Lisää `Assets/HeadTracking/Scripts/HeadPerspectiveController.cs` kohdekameraan Add Component -toiminnolla. Raahaa HeadTracking-juuri sen Head Tracking Controller -kenttään.
5. Poista käytöstä muut samaa kameran Transformia ohjaavat scriptit ja vanhat webcam-testerit. Älä Apply Overrides jaettuihin prefabeihin ilman lupaa.
6. Tallenna ja testaa Play-modessa. Prefab käynnistää kameran automaattisesti, kun se aktivoidaan. Pelaajalle tarkoitetussa toteutuksessa pidä juuri aluksi pois käytöstä ja aktivoi se vain käyttäjän valinnasta.

DebugCanvasin voi sammuttaa erikseen ilman seurannan sammuttamista. Se käyttää samaa kamerakuvaa, ei toista kamerayhteyttä.

## 4. Säätäminen ja kalibrointi

| Komponentti / kenttä | Lähtöarvo | Vaikutus |
|---|---:|---|
| Runner / Camera Index | 0 | Kameralaitteen valinta |
| Runner / Camera Width, Height | 640, 480 | Pyydetty resoluutio |
| Runner / Camera FPS | 30 | Pyydetty kuvataajuus |
| Runner / Max Tracking FPS | 30 | Laskennan yläraja; 0 = rajaton |
| Runner / Use Async Readback | true | Vähentää synkronista kuvansiirtoa |
| Controller / Smoothing | 8 | Suurempi = nopeampi vaste |
| Controller / Position Dead Zone | 0.3 | Pienten sijaintimuutosten suodatus |
| Controller / Rotation Dead Zone | 1 | Pienten kulmamuutosten suodatus |
| Controller / Tracking Loss Grace Period | 0.3 | Lyhyen katkoksen asennon pito, s |
| Controller / Tracking Timeout | 0.5 | Hiljaisen tulosvirran aikaraja, s |

Ensimmäinen hyväksytty asento kalibroidaan automaattisesti. Uudelleenkalibrointi: Play-modessa katso neutraalisti kameraan, avaa HeadTrackingController-komponentin kontekstivalikko ja valitse **Calibrate Head Position**. Seurannan on oltava aktiivinen. Kalibrointia ei tallenneta pysyvästi.

### Kameran perspektiivi

| HeadPerspectiveController | Oletus |
|---|---:|
| Horizontal Sensitivity | 0.1 |
| Vertical Sensitivity | 0.1 |
| Depth Sensitivity | 0.05 |
| Yaw Sensitivity | 0.2 |
| Pitch Sensitivity | 0.2 |
| Roll Sensitivity | 0.5 |
| Max Horizontal Movement | 3 |
| Max Vertical Movement | 2 |
| Max Depth Movement | 2 |
| Max Rotation | 20 |

Herkkyys 0 poistaa kyseisen liikesuunnan. Liikerajat ovat Unity-yksiköissä ja kulmarajat asteina per akseli. Kokeile yhtä muutosta kerrallaan. Play-modessa tehdyt Inspector-muutokset eivät normaalisti säily: kirjaa haluamasi arvot ja aseta ne uudelleen Edit-modessa. Muut suodatusasetukset kuvataan READMEssä.

## 5. CO-OP Chaos: hiiri- ja naamaseurannan vaihtaminen

Tämä osuus koskee projektikohtaista toteutusta, ei yleispakettia. Testattu paikallisessa `Timppa-HeadTracking`-branchissa, `HeadTrackingTestScene`-scenessä. Varsinaista MainMenuSceneä ei ole vielä integroitu.

LoginCameraan on lisätty MousePerspectiveController, HeadPerspectiveController ja MenuPerspectiveController. Ensimmäinen ja viimeinen löytyvät `Assets/HeadTrackingTesting/Scripts`-kansiosta. HeadTracking-prefab on scenen juuritasolla. Vanha HeadTrackingDebugCanvas/WebcamTester on pois käytöstä.

MenuPerspectiveControllerin Inspectorissa aseta:

| Kenttä | Viittaus |
|---|---|
| Perspective Mode | Mouse Tracking |
| Mouse Perspective Controller | LoginCameran MousePerspectiveController |
| Head Perspective Controller | LoginCameran HeadPerspectiveController |
| Head Tracking Object | Uusi HeadTracking-juuri |

Alkutilassa MousePerspectiveController päällä, HeadPerspectiveController ja HeadTracking-juuri pois. Manageri vaihtaa tilat; älä muuta komponenttien rasteja käsin Play-modessa.

- **Off:** kamera neutraalissa asennossa, webkamera pois.
- **Mouse Tracking:** hiiri ohjaa perspektiiviä, webkamera pois.
- **Head Tracking:** pää ohjaa perspektiiviä, webkamera käynnissä.

Vaihda Perspective Mode -kenttää Play-modessa. Klikkaa Game-näkymää jokaisen vaihdon jälkeen. Testaa Mouse → Head → Off → Mouse → Head ja lopuksi Play-modesta poistuminen. Tarkista kameran merkkivalo ja Console. Tämä testi läpäistiin 12/12.

Tuleva Settings-valikko voi kutsua `SetMode(int)` arvoilla 0, 1, 2 tai enum-ylikuormaa. Valinnan pysyvä tallennus, kameran puuttuessa automaattinen paluu hiiriseurantaan ja MainMenuScene-integraatio ovat vielä tekemättä. Piilota uuden prefabin debug-preview pelaajanäkymässä. Älä julkaise MediaPipe-riippuvuutta tiimin GitHubiin ilman yhteistä päätöstä.

## 6. Vianetsintä

| Oire | Tarkista ensin |
|---|---|
| Hiiri ei liikuta kameraa | Game-näkymän fokus, oikea scene ja aktiivinen ohjain |
| Inspector näyttää ristiriitaisia arvoja | Inspectorin lukitus, oikea GameObject ja projekti |
| Kamera ei käynnisty | HeadTracking-juuren aktiivisuus, kameraindeksi, käyttöoikeudet, muut kameraohjelmat, Console |
| Kamera toimii mutta perspektiivi ei | Submitted Frames, IsTracking, IsCalibrated ja Controller-viittaus |
| Liike nykii | Preview, valaistus, kasvojen näkyvyys, autofocus, Readback Errors, Tracking FPS |
| Kamera ei sammu | Toinen aktiivinen Runner tai vanha WebcamTester; tarkista Play-moden päättyminen |
| Importin jälkeen uGUI CS0535 | Katso README:n tunnettu Library-uudelleenluontimenettely; älä alenna paketteja sokkona |

Runtime-statuskentät ovat havaintoja varten, älä muuta niiden rasteja käsin. Tracking FPS mittaa tunnistettuja callbackeja, ei välttämättä yksilöllisiä kamerakuvia. Jos tulokset pysähtyvät vaihtaessasi toiseen sovellukseen, tarkista fokus ennen koodin korjaamista. Pidä vain yksi Unity-projekti auki kerrallaan.

## 7. Käyttöönoton tarkistuslista

- [ ] Kamera käynnistyy vain halutussa tilassa ja sammuu poistuttaessa.
- [ ] X-, Y- ja Z-liike sekä kallistus toimivat.
- [ ] Lyhyet tunnistuskatkokset eivät aiheuta suurta hyppyä; pitkä katkos palauttaa neutraaliin.
- [ ] Manuaalinen kalibrointi toimii.
- [ ] Vain yksi perspektiiviohjain ja yksi webcam-omistaja aktiivisena.
- [ ] Ei uusia punaisia Console-virheitä.
- [ ] Pelaajan kameravalinta, yksityisyysinformaatio ja kohdealustan build testattu ennen julkaisua.

Oma moduuli ei tallenna kamerakuvia tiedostoon eikä lähetä niitä verkkoon; ulkoisten kirjastojen verkkokäyttäytymistä ei ole auditoitu. Kameraton ympäristö, pitkäkestoinen resurssikäyttö ja mobiilialustat vaativat lisätestejä. Perspektiiviefekti ei ole silmänliikeseurantaa eikä matemaattista off-axis-projektiota.
