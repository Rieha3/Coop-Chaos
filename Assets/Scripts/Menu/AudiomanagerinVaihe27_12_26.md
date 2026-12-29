Mitäs kaikkia muita vaiheita AudioManagerin siirrossa AavikkoRotasta Coop-Chaos peliin vielä on?
Huomenta Timo!

Olemme itse asiassa jo tehneet AudioManagerin siirtämisen työläimmän osuuden. Nyt jäljellä on pääasiassa pelikohtainen käyttöönotto ja integraatio, eikä enää varsinaisen AudioManagerin kehittäminen.

ASSETS > ReusablePackages > AudioManager

1. AudioManagerin siirto – tilanne nyt
AavikkoRotan audiojärjestelmän inventointi

Pelikohtaisten riippuvuuksien poistaminen

Uudelleenkäytettävän audiojärjestelmän rakentaminen

Toiminnallisuuksien testaaminen

Havaittujen ohjelmointivirheiden korjaaminen

Valinnaisten moduulien testaaminen

Tekninen dokumentaatio ja esittely

Paketointi – AudioManager v1.0.0

Importointi CO-OP Chaokseen

AudioManagerin sijoittaminen LoginSceneen

Käynnistyksen ja poolien toiminnan varmistaminen

2. Jäljellä olevat työvaiheet
Jäljellä olevien töiden seuranta

0/10

1. Pelikohtaisten äänitiedostojen inventointi

Selvitetään, mitä musiikkeja, tehosteääniä, ympäristöääniä ja UI-ääniä projektissa jo on.

2. AudioManagerin konfigurointi

Lisätään äänet oikeisiin kategorioihin, määritellään nimet, Mixer Groupit, voimakkuudet ja muut asetukset.

3. Scenekohtainen musiikki ja ympäristöäänet

Määritellään LoginScenen, MainMenun ja varsinaisten peliscenejen äänimaisemat.

4. Scenevaihtojen testaaminen

Varmistetaan Singletonin säilyminen, musiikin vaihtuminen ja ympäristöäänien oikea toiminta.

5. Käyttöliittymän äänet

Otetaan MenuButtonSounds käyttöön Teron valikoissa muuttamatta yhteistä MenuButton-prefabia.

6. Pelitoimintojen äänet

Kytketään SFX-äänet pelitapahtumiin yhteistyössä muiden koodareiden kanssa.

7. Settings-integraatio

Kytketään Master-, Music-, SFX-, Ambient- ja UI-äänenvoimakkuuksien säätimet AudioMixeriin sovitussa laajuudessa.

8. Ääniasetusten tallentaminen

Varmistetaan, että käyttäjän valitsemat äänenvoimakkuudet säilyvät pelin uudelleenkäynnistyksessä.

9. Pause-toiminnallisuuden suunnittelu

Selvitetään, miten äänet käyttäytyvät pausella sekä paikallisessa että mahdollisessa verkkopelissä.

10. Lopullinen integraatiotestaus

Testataan kokonaisuus oikeassa pelissä ja buildatussa versiossa sekä päivitetään tarvittaessa dokumentaatio.
3. Valinnaiset moduulit
Näitä ei tarvitse ottaa käyttöön väkisin. Ne ovat nyt muidenkin pelinkehittäjien käytettävissä tarpeen mukaan.

Moduuli

Käyttötarkoitus

AudioTrigger

Äänet törmäyksistä ja pelitapahtumista

MenuButtonSounds

Valikkojen valinta- ja painallusäänet

StateSound

Animaatiotiloihin sidotut äänet

TerrainSound

Maastotyyppien tunnistaminen

4. Arvio jäljellä olevasta työmäärästä
Työvaihe

Arvio

AudioManagerin peruskäyttöönoton viimeistely

30–60 min

Valikkoäänet

15–45 min

Settingsin audiopuolen integraatio

30–90 min

Pause-audio, mikäli tarvitaan

30–90 min

Lopullinen testaus

30–60 min

Arviot eivät sisällä varsinaisen Settings-valikon rakentamista, uusien äänitiedostojen tuottamista tai kaikkien pelitapahtumien äänellistämistä.

AudioManagerin siirto itsessään on siis lähes valmis. Koko pelin audiojärjestelmän käyttöönotto on eri asia, ja se etenee osittain muun pelinkehityksen mukana.

Ehdotan, että viimeistelemme ensin AudioManagerin peruskäyttöönoton ja siirrymme sen jälkeen Settings-valikon rakentamiseen.