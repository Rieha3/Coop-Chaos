# HeadTracking – tekninen dokumentaatio

**Dokumenttiversio 1.1 | 31.12.2026 | Kehittäjä: Timo**

Tämä on uudelleenkäytettävän Unity HeadTracking -moduulin tekninen dokumentaatio kehittäjille. Paketti v1.0.0 on testattu Windows Editorissa kolmessa projektissa. Käytännön käyttöönotto-ohje: [UserGuide.md](UserGuide.md). Dokumenttiversio ei ole pakettiversio.

## 1. Tarkoitus ja rajaus

Webkamerasta tunnistetaan yhden henkilön pään kolmiulotteinen sijainti ja rotaatio (6DoF). Kalibroitua ja suodatettua tietoa voidaan käyttää kameran liikuttamiseen, käyttöliittymän efekteihin tai muuhun ohjaukseen. Nykyinen perspektiiviefekti liikuttaa ja kiertää kameraa; se ei toteuta matemaattista off-axis-projektiota eikä silmänliikeseurantaa. Ei tarvitse erillistä syvyyskameraa. Syvyys on mallin arvio, ei varmennettu fyysinen etäisyys.

## 2. Rakenne

```text
Assets/HeadTracking/
  Scripts/
    HeadTrackingRunner.cs
    HeadTrackingController.cs
    HeadPerspectiveController.cs
    HeadTrackingDebugView.cs
  Prefabs/HeadTracking.prefab
  Scenes/HeadTrackingDemo.unity
  Scenes/HeadTrackingPrefabTest.unity
  Documentation/README.md
  Documentation/UserGuide.md
  Documentation/ThirdPartyNotices.md
Packages/com.github.homuler.mediapipe/
```

Kehitysprojekti: `C:\UnityProjects\MediaPipeTesting`. ContextExporter on kehitystyökalu, ei moduulin runtime-riippuvuus. ThirdPartyNotices.md on luotu; alkuperäiset MediaPipe-lisenssit ja notices-tiedostot säilytetään erillisessä riippuvuudessa.

```text
WebCamTexture -> HeadTrackingRunner -> MediaPipe FaceLandmarker
                                      -> ReceiveTrackingData(matrix, detected)
                                      -> HeadTrackingController
                                      -> SmoothedPosition / SmoothedRotation
                                      -> HeadPerspectiveController -> Camera
                                      -> muut mahdolliset kuluttajat
WebCamTexture -> HeadTrackingDebugView -> RawImage (sama kamerayhteys)
```

Prefab-hierarkia:

```text
HeadTracking
  Transform
  HeadTrackingRunner
  HeadTrackingController
  HeadTrackingDebugCanvas
    RectTransform, Canvas, CanvasScaler, GraphicRaycaster
    HeadTrackingDebugView
    WebcamPreview
      RectTransform, CanvasRenderer, RawImage
```

HeadPerspectiveController on erillinen komponentti kohdekamerassa, ei prefabissa. Runnerin controller-viittaus ja debug-näkymän Runner/RawImage-viittaukset ovat prefabin sisäisiä. Kameran controller-viittaus asetetaan scenessä.

## 3. Testattu ympäristö ja riippuvuudet

| Kohde | Versio / tieto |
|---|---|
| OS | Windows 11 |
| Unity | 6000.6.11f1 |
| MediaPipe Unity Plugin | homuler 0.16.3, embedded package |
| URP | 17.6.0 |
| uGUI | 2.6.0 |
| Test Framework | 1.8.0 |
| Input System | 1.20.1 |
| Kamera | Microsoft LifeCam Cinema; OBS Virtual Camera myös luettelossa |

MediaPipe-paketin package.json ilmoittaa Unity 2022.3 ja riippuvuudet uGUI 1.0.0 sekä Test Framework 1.0.0; yllä olevat ovat projektissa tosiasiallisesti ratkaistut versiot. Älä alenna niitä automaattisesti. Embedded package ei näy manifest.jsonin suorana merkintänä, mutta packages-lock.json ilmoittaa source=embedded. URP ja Input System ovat testiympäristön osia; neljä omaa scriptiä eivät suoraan käytä Input Systemiä tai URP-rajapintoja. uGUI tarvitaan debug-näkymään. MediaPipen natiivikirjastot ja malliresurssi tarvitaan.

Alkuperäinen julkaisu: https://github.com/homuler/MediaPipeUnityPlugin/releases (MediaPipeUnity.0.16.3.unitypackage). Pluginin ilmoitettu lisenssi MIT; MediaPipe-projektin Apache 2.0 ja muiden mukana toimitettujen osien lisenssit tarkistettava ennen jakelua. Säilytä lisenssit ja notices-tiedostot. Natiivikirjastojen tietoturvaa ei ole auditoitu.

Malliviittaus (TextAsset): `Packages/com.github.homuler.mediapipe/PackageResources/MediaPipe/face_landmarker_v2.bytes`. Malli annetaan BaseOptionsille byte-taulukkona. Sample AssetLoaderia tai StreamingAssetsResourceManageria ei käytetä omassa Runnerissa.

## 4. Komponenttien toiminta

### HeadTrackingRunner.cs (439 riviä siivouksen jälkeen)

- OnEnable alustaa FaceLandmarker-moottorin CPU-delegaatilla, LIVE_STREAM-tilassa, numFaces=1, detection/presence/tracking confidence 0.5. Blendshapes pois, facial transformation matrices päällä.
- StartWebcam luettelee kamerat, tarkistaa indeksin, käynnistää WebCamTexturen ja odottaa käyttökelpoista kuvaa enintään 10 s. TextureFrame luodaan todellisen resoluution perusteella.
- Update käsittelee valmistuneen GPU-lukupyynnön ennen seuraavaa kuvaa. Vain yksi keskeneräinen pyyntö. Uusi kuva edellyttää didUpdateThisFrame-tietoa ja FPS-rajan sallimaa aikaa.
- Graphics.Blit kopioi kamerakuvan RenderTextureen ja korjaa mahdollisen pystypeilauksen. AsyncGPUReadback siirtää kuvan CPU-tekstuurille; kuvaushetken aikaleima ja rotaatio säilytetään. Jos async ei ole tuettu tai lukeminen/RenderTexture epäonnistuu, käytetään synkronista kopiointia. Virhetilanteessa useAsyncReadback voi muuttua falseksi ajon aikana.
- SubmitFrame rakentaa CPU-kuvan ja kutsuu DetectAsyncia kasvavalla millisekuntiaikaleimalla. MediaPipe voi ohittaa kuvia kuormituksessa. Callback välittää ensimmäisen muunnosmatriisin tai detected=false. Ei Unity-objektien käsittelyä callbackissa.
- OnDisable pysäyttää coroutinet, odottaa keskeneräisen GPU-luvun valmistumisen, vapauttaa RenderTexturen, pysäyttää ja tuhoaa webkameran, sulkee FaceLandmarker-moottorin ja vapauttaa TextureFramen.
- Julkinen `WebCamTexture WebcamTexture` antaa debug-näkymälle olemassa olevan kamerakuvan.

### HeadTrackingController.cs (330 riviä)

ReceiveTrackingData tallentaa viimeisimmän matriisin ja tunnistustilan lock-suojattuun puskuriin. Update lukee tiedot pääsäikeessä. Sijainti = matrix.GetColumn(3), rotaatio = matrix.rotation. Yksittäiset suuret hypyt hylätään; useampi keskenään johdonmukainen mittaus hyväksytään. Hyppyrajat käyttävät Vector3.Distancea ja Quaternion.Anglea. Nolla poistaa kyseisen hyppyrajan käytöstä.

Ensimmäinen hyväksytty asento kalibroidaan automaattisesti. Calibrate() tallentaa nykyisen hyväksytyn sijainnin ja rotaation neutraaliksi, jos IsTracking on true. Sijaintiero lasketaan vähentämällä neutraali sijainti; rotaatio Quaternion.Inverse(neutralRotation) * currentRotation. Kulmat normalisoidaan DeltaAnglella. Kalibrointi perustuu yhteen hyväksyttyyn mittaukseen, ei keskiarvoon. Ei pysyvää kalibrointitallennusta.

Lyhyessä tunnistuskatkoksessa näkyvä asento pidetään, grace period lasketaan viimeisestä hyväksytystä mittauksesta. Pitkässä katkoksessa tavoite on nolla. Tulosten hiljentyminen havaitaan trackingTimeoutilla; jos timeout on grace periodia pidempi, erillistä jäädytysjaksoa ei välttämättä synny hiljaisessa katkoksessa. Palautuva seuranta käyttää määräajan hitaampaa smoothingia. Dead zone vähentää kunkin akselin itseisarvosta kynnyksen, ei aiheuta kynnyskohdassa hyppyä. Eksponentiaalinen blend = 1-exp(-smoothing*unscaledDeltaTime); sijainti Lerp, rotaatio LerpAngle.

Julkiset rajapinnat:

```csharp
public Vector3 SmoothedPosition { get; }
public Vector3 SmoothedRotation { get; }
public bool IsTracking { get; }
public bool IsCalibrated { get; }
public void Calibrate();
public void ReceiveTrackingData(Matrix4x4 matrix, bool detected);
```

Yllä on rajapintakuvaus, ei sellaisenaan kopioitava C#-luokka. SmoothedRotation: x=pitch, y=yaw, z=roll, asteina. Sijainnin yksikkö on MediaPipe-mallin yksikkö; fyysistä senttimetritarkkuutta ei ole varmennettu. IsTracking voi olla false myös hylätyn mittauksen tai lyhyen katkoksen aikana, vaikka näkyvä asento pidetään. TrackingFPS laskee detected=true callbackit noin sekunnin välein, ei yksilöllisiä kamerakuvia eikä hyväksyttyjä asentoja.

### HeadPerspectiveController.cs (102 riviä)

OnEnable tallentaa kohteen paikallisen lähtösijainnin ja rotaation. LateUpdate lukee suodatetut arvot ja muuntaa ne liikkeeksi herkkyyksillä ja akselikohtaisilla rajoilla. Syvyyden etumerkki käännetään. Paikallinen sijainti = initialPosition + initialRotation * movement; rotaatio = initialRotation * Quaternion.Euler(cameraRotation). OnDisable palauttaa lähtöasennon. Ei muuta projectionMatrixia. Älä anna toisen scriptin kirjoittaa samaan Transformiin samanaikaisesti; tarvittaessa erillinen camera rig.

### HeadTrackingDebugView.cs (61 riviä)

Näyttää Runnerin WebCamTexturen RawImagessa. Korjaa UV-peilauksen ja kuvan rotaation; piilottaa kuvan kameran ollessa pois. OnDisable tyhjentää tekstuurin ja piilottaa RawImagen. Ei avaa toista kameraa. DebugCanvas voidaan sammuttaa ilman tunnistuksen sammuttamista.

## 5. Inspector-asetukset

Arvot perustuvat 30.12.2026 ContextExporter-exportteihin scene-instansseista ja lopullisiin scripteihin. Prefab-assetin oletukset asetettiin ennen paketointia; scene override -arvot voivat poiketa niistä. Runtime-kenttiä ei säädetä käsin.

### Runner

| Kenttä | Export | Suositus / merkitys |
|---|---:|---|
| faceLandmarkerModel | face_landmarker_v2 | yllä oleva TextAsset |
| cameraIndex | 0 | valitse laitteen mukaan |
| cameraWidth / Height | 640 / 480 | pyydetty resoluutio |
| cameraFPS | 30 | pyydetty kamerataajuus |
| maxTrackingFPS | 60 | 30 paketoitu oletus; 60 kokeiltavissa; 0 rajaton |
| useAsyncReadback | true | pidä päällä, jos tuettu |
| headTrackingController | HeadTracking | saman juuren Controller |

Runtime: isWebcamRunning, activeCameraName, isInitialized, submittedFrames, readbackErrors. IsInitialized ei yksin tarkoita, että kamera toimii. Suurempi FPS-raja ei lisää kameran todellista kuvataajuutta.

### Controller

| Kenttä | Arvo | Merkitys |
|---|---:|---|
| trackingTimeout | 0.5 | tulosvirran hiljaisuus, s |
| trackingLossGracePeriod | 0.3 | asennon pito, s |
| maxPositionJump | 5 | sijaintihypyn raja mallin yksiköissä |
| maxRotationJump | 20 | rotaatiohypyn raja, astetta |
| reacquisitionSmoothing | 3 | palautumisen ja neutraaliin paluun pehmennys |
| reacquisitionDuration | 0.5 | palautumisen pehmennysjakso, s |
| jumpConfirmationFrames | 3 | johdonmukaisten hyppymittausten määrä |
| smoothing | 8 | normaali pehmennysnopeus |
| positionDeadZone | 0.3 | akselikohtainen sijaintikynnys |
| rotationDeadZone | 1 | akselikohtainen kulmakynnys, astetta |

Runtime: isTracking, positionX/Y/Z, yaw/pitch/roll, isHoldingPose, isReacquiring, rejectedSamples, isCalibrated, calibratedPosition/Rotation, smoothedPosition/Rotation, trackingFPS. Raaka-asentokentät kuvaavat viimeistä hyväksyttyä mittausta.

### PerspectiveController

| Kenttä | Arvo |
|---|---:|
| horizontalSensitivity | 0.1 |
| verticalSensitivity | 0.1 |
| depthSensitivity | 0.05 |
| yawSensitivity | 0.2 |
| pitchSensitivity | 0.2 |
| rollSensitivity | 0.5 |
| maxHorizontalMovement | 3 |
| maxVerticalMovement | 2 |
| maxDepthMovement | 2 |
| maxRotation | 20 |

Liikerajat Unity-yksiköissä, kulmaraja asteina per akseli. headTrackingController = scenen HeadTracking-instanssin Controller. Herkkyydet voidaan nollata yksittäin. Näyttävämpi kokeilu: sijaintiherkkyydet 0.2/0.2/0.1, muut alkuperäiset. Luonnollisempi kokeilu: rotaatioherkkyydet nollaan. Nämä eivät ole lukittuja preset-ominaisuuksia.

### Hierarchy ja debug

Exportissa HeadTracking root position (5,0,4), rotation (0,0,0), scale (2,2,2). Paketoitu prefab normalisoitiin: position (0,0,0), rotation (0,0,0), scale (1,1,1). Siirrettävyystestissä preview toimi. DebugCanvas Screen Space Overlay, sort order 100, CanvasScaler Constant Pixel Size, scale factor 1. WebcamPreview anchor min/max ja pivot (1,1), anchored position (-20,-20), size (320,240). Raycast Target tarkoituksella pois (alkuperäinen asetusohje; varmista Inspectorista). DebugView mirrorHorizontally=true. DebugCanvas ja Runner olivat exportissa aktiivisia.

Testikamera position (0,1,-10), rotation (0,0,0), scale (1,1,1), Perspective FOV 60, near 0.3, far 1000. Nämä eivät ole moduulin pakollisia kamera-asetuksia.

## 6. Asennus toiseen projektiin (testattu Windows Editorissa)

1. Varmista kohdeprojektin Unity-versio, versionhallinnan puhdas tila ja varmuuskopio. Käytä omaa branchia/testisceneä.
2. Asenna yhteensopiva MediaPipe 0.16.3 natiivikirjastoineen ja malliresursseineen. Nykyinen toimiva asennus on embedded package. Kopioi koko `com.github.homuler.mediapipe`-kansio kohdeprojektin Packages-kansioon Unityn ollessa suljettuna, säilyttäen .meta-tiedostot. Tämä menettely on testattu. Tarkkaa minimaalista tiedostojoukkoa ei ole vielä varmennettu. Älä kopioi koko Packages-manifestia kohdeprojektin päälle.
3. Tuo HeadTracking_Reusable_v1.0.0.unitypackage tai Assets/HeadTracking-kansio .meta-tiedostoineen. Älä tuo tarpeettomia MediaPipe Samples/Tutorial -scenejä. UnityPackage ei automaattisesti takaa embedded package -riippuvuuden mukanaoloa. Tarkista GUID-viittaukset ja Console.
4. Raahaa HeadTracking.prefab testisceneen. Tarkista model-, Controller- ja DebugView-viittaukset. Vain yksi aktiivinen kameran omistava Runner.
5. Lisää HeadPerspectiveController kohdekameraan ja aseta Controller-viittaus. Poista käytöstä kilpailevat kameraohjaimet ja webcam-testerit. Älä Apply Overrides jaettuihin projektiprefabeihin ilman lupaa.
6. Tarkista kameraindeksi, aseta suositeltu 30 FPS, käynnistä Play ja katso suoraan kameraan automaattikalibroinnin aikana. Tarvittaessa Controllerin context menu -> Calibrate Head Position.
7. Testaa liike, rotaatio, katkokset, uudelleenkalibrointi, sammutus ja uudelleenkäynnistys. Piilota debug-näkymä tuotantokäytössä. Suunnittele käyttäjän opt-in ennen kameran käynnistämistä; nykyinen prefab käynnistää kameran automaattisesti.
8. Varmista build kohdealustalle erikseen. Tarkista paketin koko ja Git-palvelun tiedostorajat ennen committia; tarvittaessa sovitaan Git LFS tai muu jakelutapa.

## 7. Testit ja tulokset

Käyttäjän suorittamat Editor-testit Windowsissa: kuusi liike-/rotaatioakselia, automaatti- ja manuaalikalibrointi, dead zone ja smoothing, async-readback (nykiminen väheni), lyhyen katkoksen asennon pito, pitkä katkos ja pehmeä palautuminen, suurten hyppyjen suodatus (nykiminen väheni), kameran preview. Runnerin disable/enable toistettu kolmesti, kamera sammuu ja käynnistyy, perspektiivi palautuu, Play-modesta poistuminen sammuttaa kameran. Virheellinen kameraindeksi ja fyysisen kameran irrottaminen eivät aiheuttaneet erroria; OBS Virtual Camera saattoi edelleen olla saatavilla, joten täysin kameraton tilanne ei ole varmistettu.

Prefab-testiscene luotiin Basic URP -pohjasta. Kaikki 7/7: ei erroreita, automaattinen kamera, preview, kalibrointi, perspektiivi, katkosten hallinta, kameran sammutus. Testiobjektit NearCube (-2,0,0) scale 1, MiddleCube (0,0,4) scale 2, FarCube (3,0,10) scale 3. Riippumattomuus alkuperäisestä scenestä ja projektista varmistettu.

Suorituskyky: alkuperäisessä MediaPipe-samplessa havaittiin 85–90 detected callbackia/s ilman rajaa; 30 FPS koettiin riittävän sulavaksi, pienempi taajuus nykiväksi. Tämä ei ole lopullisen Runnerin mitattu suorituskyky. Async-kopiointi vähensi lopullisen Runnerin nykimistä käyttäjän havainnon mukaan. CPU-kuormaa, viivettä ja muistinkulutusta ei ole kontrolloidusti mitattu. Ei väitettä tietystä suorituskykyparannusprosentista.

## 8. Vianetsintä ja kehityshistoria

Pidä vain yksi Unity-projekti auki kerrallaan, erityisesti moninäyttöympäristössä. Varmista projektin nimi ja scene ennen muutoksia. Tarkista ensin testitilanne: Game-näkymän fokus, Play-mode, Inspectorin lukitus, oikea objekti/scripti, viittaukset ja ohjeiden oikeellisuus. MediaPipeTestingissä Run In Background asetettiin päälle, koska fokus pois Unitystä pysäytti kuvavirran. Älä muuta kohdeprojektin globaaleja asetuksia automaattisesti.

- Ei kuvaa: tarkista kameran LED, devices-lista, cameraIndex, käyttöoikeudet ja muut kameraa käyttävät ohjelmat. IsInitialized ja IsWebcamRunning ovat eri tiloja.
- Ei liikettä: tarkista Submitted Frames, IsTracking, IsCalibrated, Controller-viittaus ja kameran LateUpdate-ohjain. Älä klikkaa runtime-statuskenttiä käsin.
- Nykiminen: tarkista preview, kasvojen näkyvyys, valaistus, kameran laatu/autofocus, Readback Errors, FPS ja hylätyt mittaukset. Älä päättele kameran heikkoutta varmaksi syyksi ilman testiä.
- MediaPipe-importissa uGUI 2.6.0 CS0535 maxWidth/maxHeight -virheet poistuivat sulkemalla Unity ja poistamalla vain testiprojektin Library-kansio (uudelleenluonti). Pakettiriippuvuuksien tilapäiset muutokset palautettiin. Älä poista Assets-, Packages- tai ProjectSettings-kansioita.
- Vanhan sample GraphRunner.cs:n GetInstanceID aiheutti CS0619; testiprojektissa kaksi avaintyyppiä muutettiin int -> string ja kutsut GetEntityId().ToString(). Tämä on legacy-samplekorjaus, ei oman moduulin vaatimus; tarkista tiedostopolku ja nykyinen API ennen muutosta.
- Samplet käyttivät vanhaa Input APIa; testiprojektin Active Input Handling asetettiin Both. Oma HeadTracking ei käytä kyseistä APIa. Älä muuta kohdeprojektin asetusta tarpeettomasti.
- FaceLandmarkerRunner.cs on sekä Samples/Scenes/Face Landmark Detection että Tutorial/Tasks -kansioissa. Ne eivät ole oma HeadTrackingRunner.cs. Aiemmat sample-muutokset (blendshapes pois, annotation pois, FPS-raja) olivat kokeiluja; oma moduuli ei käytä niitä.
- Kommentoidun vanhan Runner-version poistamisen jälkeen Inspector antoi MissingReferenceException ja SerializedObjectNotCreatableException. Inspectorin/fokuksen tarkistus, valinnan vaihto ja Consolen tyhjennys riittivät; toiminta testattiin uudelleen. Tarkkaa Editor-virheen syytä ei varmistettu.

## 9. Rajoitteet ja avoimet tarkistukset

- Vain Windows Editor testattu; standalone-build, Android/iOS, kameran käyttöoikeusdialogit, laiteorientaatiot, muut Unity-versiot ja render pipeline -ympäristöt testaamatta.
- Ei monen henkilön seurantaa, ei silmänliikeseurantaa, ei tarkkaa off-axis-projektiota. Kameran näkyvyys ja valaistus vaikuttavat.
- Oma koodi ei lähetä kamerakuvia verkkoon eikä tallenna niitä tiedostoon. Ulkoisten kirjastojen verkkokäyttäytymistä ei ole auditoitu. Tuotannossa kamera opt-in, selkeä sammutus ja yksityisyysinformaatio.
- Controller ei nollaa kaikkea sisäistä tilaansa Runnerin disable/enable-vaihdossa; uudelleenkalibrointi tarvittaessa. Tarkista mahdollinen automaattinen reset tulevissa käyttötapauksissa.
- Image/Packet-omistajuus DetectAsync-kutsun jälkeen ja pitkäkestoisen käytön resurssit kannattaa tarkistaa MediaPipe-version lähdekoodista ennen tuotantojulkaisua. Nykyinen using var image toimii suoritetuissa testeissä; ei todettua virhettä.
- Async-fallbackin pakotettua virhepolkua ja kaikkia kamerattomia tilanteita ei ole erikseen testattu.
- Minimaalinen riippuvuuspaketti ja jakeluoikeuksien lopullinen tarkistus ovat avoimia. Paketoitu prefab ja projektien välinen siirto on testattu.

## 10. Ylläpito- ja kehityskäytännöt

Käytä tätä dokumenttia lähtökohtana, älä korvaa toimivaa toteutusta oletuksilla. Pyydä tarvittaessa neljä nykyistä scriptiä, ContextExporter-exportit sekä kohdeprojektin manifest/lock ja Unity-versio. Erottele scriptin oletusarvo, prefab-assetin arvo, scene override ja runtime-arvo. Käytä täsmällisiä tiedostopolkuja, erityisesti samannimisten sample-scriptien kohdalla. Tee muutokset pienissä testattavissa vaiheissa, säilytä selittävät kommentit, älä jätä kokonaisia vanhoja versioita kommentoituna. Tarkista ensin inhimilliset ja testiympäristön virheet ristiriitaisissa tuloksissa. Älä muuta jaettuja prefabeja tai projektin globaaleja asetuksia ilman lupaa. Älä väitä testaamatonta ominaisuutta testatuksi.

## 11. Paketointi ja CO-OP Chaos -integraatio

### Yleiskäyttöinen paketti

- `C:\UnityPackages\HeadTracking_Reusable_v1.0.0.unitypackage`: neljä omaa scriptiä, prefab, kaksi testisceneä ja paketointihetken dokumentit. Export Package: Include dependencies ja Include all scripts pois.
- `C:\UnityPackages\MediaPipe_0.16.3\com.github.homuler.mediapipe`: erillinen embedded-riippuvuus, noin 388 MB. Säilytä kaikki .meta- ja lisenssitiedostot. Samples/Tutorial eivät kuulu tarvittavaan kokonaisuuteen.
- MediaPipeControlTest: riippuvuus yksin kääntyi; HeadTracking-import 4/4 ja toiminnallinen siirrettävyystesti 10/10 (kamera, preview, kuutiot, X/Y/Z, kallistus, katkos, sammutus, Console).
- CO-OP Chaos: paketin yhteensopivuustesti 6/6 (import, kamera, preview, perspektiivi, sammutus, Console).

### Projektikohtainen integraatio (ei osa yleispakettia)

Projekti CO-OP Chaos, paikallinen branch `Timppa-HeadTracking`, scene `HeadTrackingTestScene`. MainMenuScene ja yhteinen SynthwaveBackground-prefab jätetty muuttamatta. LoginCamera sisältää kolme ohjainta. Vanha WebcamTester/HeadTrackingDebugCanvas on deaktivoitu. Uusi HeadTracking-prefab on juuritasolla, aluksi deaktivoitu; HeadPerspectiveController aluksi pois ja MousePerspectiveController päällä.

`Assets/HeadTrackingTesting/Scripts/MousePerspectiveController.cs`: Input Systemin Mouse.current, normalisoitu ruutukoordinaatti, paikallinen liike ja rotaatio, eksponentiaalinen pehmennys. OnEnable tallentaa lähtöasennon ja OnDisable palauttaa sen. Oletukset: liike 2/0.8, rotaatio 5/3 astetta, smoothing 5. Game-fokus tarvitaan testissä.

`Assets/HeadTrackingTesting/Scripts/MenuPerspectiveController.cs`: valitsee yhden ohjaimen kerrallaan. Start kutsuu ApplyModea, Update tarkkailee Inspector-valinnan muutosta. DisableTracking sammuttaa ensin molemmat perspektiivikomponentit ja sitten HeadTracking-juuren. ApplyMode aktivoi valitun ohjaimen; Head-tilassa ensin juuren ja sitten HeadPerspectiveControllerin. OnDisable sammuttaa seurannan. Oletus MouseTracking. Inspector-viittaukset: mousePerspectiveController ja headPerspectiveController LoginCamerasta, headTrackingObject scenen HeadTracking-juuresta.

Julkinen rajapinta (luokan sisäinen enum):

```csharp
public enum PerspectiveMode { Off = 0, MouseTracking = 1, HeadTracking = 2 }
public PerspectiveMode CurrentMode { get; }
public void SetMode(PerspectiveMode mode);
public void SetMode(int mode);
```

SetMode(int) hylkää arvot 0–2 ulkopuolelta. Nykyinen CurrentMode kertoo valinnan, ei kameran todellista toimintatilaa. SetMode käynnistää valitun tilan uudelleen myös samalla arvolla. Managerin disable/enable ilman tilan vaihtoa ei välttämättä palauta seurantaa, koska alustus on Startissa; tarkista ennen tuotantokäyttöä. Ei vielä automaattista fallbackia tai pysyvää asetustallennusta.

Testi 12/12: Mouse → Head → Off → Mouse → Head, kameran käynnistys/sammutus, ohjainten erillisyys, neutraaliasento Off-tilassa, Play-modesta poistuminen ja Console. Synthwave-efekti hyväksyttiin nykyisillä asetuksilla; uusia herkkyysprofiileja ei testattu.

### Jatkokehitys

Settings VIDEO / Menu Perspective: Off, Mouse Tracking, Head Tracking. Mouse oletuksena; kamera vain käyttäjän valitessa Head Trackingin. Toteutettava asetuksen tallennus ja lataus, kameran puuttuessa fallback hiiriseurantaan, tarvittaessa uudelleenkalibrointi, debug-preview pois pelaajanäkymästä sekä MainMenuScene-integraatio. Testaa myös managerin uudelleenaktivointi ja build. MediaPipe-riippuvuuden julkaiseminen sovitaan tiimin kanssa ennen Push/Publish branch -toimintoa. Dokumentaatiopäivitys ei muuta aiemmin exportattua v1.0.0-pakettia; uusi export tarvitaan, jos päivitetyt dokumentit halutaan siihen mukaan.

## 12. Dokumentin lähdeaineisto

Lopulliset neljä C#-scriptiä, HeadTracking- ja Main Camera -ContextExporter-exportit, MediaPipeTesting Packages/manifest.json, packages-lock.json ja embedded MediaPipe package.json sekä kehittäjän raportoimat testitulokset ja kehityskeskustelu 31.12.2026 asti. Dokumentti kuvaa näiden perusteella nykytilaa; ei itsenäinen lähdekoodin tai buildin auditointi.
