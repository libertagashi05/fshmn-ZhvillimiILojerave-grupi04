# Tempulli i Humbur

Lojë vrapimi pa fund (endless runner), e frymëzuar nga Temple Run 2 (shih **Frymëzimi nga Temple Run** më poshtë), e bërë me **Unity 6 (6000.6.7f1, URP)** dhe **Blender**.

**▶ Luaje online: https://tempulliihumbur.github.io** (Chrome, Edge ose Firefox; ngarkimi i parë 10–15 s)

**Grupi 04:** Liberta Gashi, Elmond Vishi, Yllza Ibrahimi – lënda Zhvillimi i Lojërave.

| Dokumenti | Çfarë ka |
|---|---|
| `DETYRAT.md` | menaxhimi i detyrave (kanban: për t'u bërë / në punë / kryer, me përgjegjësit) |
| `MESIMET.md` | problemet dhe mësimet, përfshirë hostimin në web |
| `RENDERING.md` | review dhe optimizimi i rendering-ut, matjet e FPS-ve |
| `KTHIMI.md` | si kthehet loja si më parë (çelësat dhe tag-et e git-it) |

## Si hapet
1. Instalo Unity **6000.6.7f1** nga Unity Hub.
2. Unity Hub → **Add** → zgjidh këtë dosje.
3. Hape projektin (herën e parë zgjat disa minuta, Unity krijon dosjen `Library`).
4. Menuja **Tempulli → Ndërto skenën e lojës**, pastaj **Play**.

## Kontrollet
- ← → / A D: anohu majtas-djathtas, kthehu në kthesa
- ↑ / W / Space: kërce
- ↓ / S: rrëshqit
- E / Shift: fuqia (kur matësi është plot) · Q: Harku i Diellit · Esc / P: pauzë
- Në telefon: rrëshqit gishtin, anoje telefonin

## Dosjet
- `Assets/Scripts` – loja (lojtari, shtegu, kamera, animacionet)
- `Assets/Editor` – ndërtimi i skenës dhe importi i Artës
- `Assets/Models` – Arta (`arta.fbx`) dhe natyra
- `Assets/Shaders`, `Assets/VFX` – Shader Graph dhe VFX Graph
- `Blender` – skedarët burimorë të Blender dhe skriptet që i krijojnë

## Paketat
URP, Shader Graph, VFX Graph, ProBuilder, Animation Rigging, Cinemachine, Input System.

## Fuqitë
Dalin si objekte që shkëlqejnë mbi shteg (në pjesët pa pengesa):
- **Magnet** (i kuq, 10 s): monedhat afër vijnë vetë te Arta.
- **Mburojë** (e kaltër): të shpëton një herë nga përplasja (flluskë drite rreth Artës).
- **Vrap i shpejtë** (i verdhë-gjelbër, 5 s): ~1.8x më shpejt, pengesat thyhen, kthesat merren vetë.

## Portalet dhe botët
Menuja **Tempulli → Ndërto botët** krijon `Bota_Nata`, `Bota_Akulli`, `Bota_Vullkani`, `Bota_Varri`, `Bota_Prishtina` dhe `Bota_Dimri` (dhe i shton te Build Settings); nëse mungojnë, ndërtohen vetë kur Unity hapet.
Pastaj, pas çdo ~500 m del një portal; ngjyra e vorbullës tregon ku të çon
(e artë = tempulli, vjollcë = nata, e kaltër = akulli, portokalli = vullkani, e gjelbër = varri i faraonit, blu e çelët = festa e dimrit).
Portali i parë i çdo vrapi të çon në Prishtinë. Pikët, distanca, monedhat dhe matësi i fuqisë ruhen.
Temat janë te `Assets/Botet/Tema_*.asset` (mund t'i ndryshosh në Inspector dhe ta ndërtosh sërish botën).

## Matësi i fuqisë dhe detyrat
- 40 monedha e mbushin matësin (lart majtas; me identitetin e ri poshtë majtas); fuqia e zgjedhur në menu ndizet me **E/Shift**, me dy prekje ose duke prekur emblemën.
- Shiriti i detyrave lart në mes (me identitetin e ri: kartë majtas nën pikët) ("Mblidh 50 monedha", "Merr 15 kthesa"...) jep gjysmë matësi si shpërblim.
- **Esc/P** ose butoni poshtë djathtas: pauzë.

## Testimi
- Menuja ka **Autopilot (test)** dhe **Testo animacionet**; raportet shkruhen te Console dhe `Logs/tempulli_testi_animacioneve.txt`, këputjet te `Logs/tempulli_keputjet.txt`, ngecjet te `Logs/tempulli_ngecjet.txt`.

## Prishtina dhe qentë endacakë
Portali i parë të çon në **rrugët e Prishtinës**: asfalt me vija, trotuare, pallate me ballkone e dyqane, makina të parkuara,
kosha dhe kontejnerë mbeturinash, si dhe **Biblioteka Kombëtare** e stilizuar (kube me kupola dhe rrjetë metalike).
Pengesat kanë të njëjtën madhësi si në tempull, por pamje qyteti: grumbuj berllogu (kërce), tabela të rrëzuara dhe barriera punimesh (rrëshqit), kontejnerë (ndërro korsi).
- Në vend të rojtarit prej guri të ndjekin **tre qen endacakë**. Ata lehin dhe afrohen kur pengohesh.
- **Qentë sulmojnë:** herë pas here njëri vrapon anash trotuarit, ulet duke hungëritur dhe hidhet në korsinë tënde
  (paralajmërim: "QENI SULMON! KËRCE OSE NDËRRO KORSI" dhe shenjë e kuqe). Kafshimi = pengim; i dyti radhazi = të kapën qentë.
- Ndjekësi ndryshon sipas botës: tempulli → rojtari prej guri, Prishtina → qentë, Vullkani → Dragoi.
- Në botët e borës Arta bëhet **Arta e Ngricës** (flokë të bardha, rroba dimri).

## Tempulli zgjohet (dega `zgjimi`)
Tempulli është i gjallë dhe zgjohet sa më larg vrapon Arta:

| Shkalla | Distanca | Çfarë ndodh |
|---|---|---|
| 0 Gjumi | 0–500 m | vrap i zakonshëm |
| 1 Tempulli lëviz | ~500 m | urat shemben pas Artës, statujat rojtare hedhin gurë në korsi |
| 2 Dragoi zgjohet | ~1000 m | Dragoi fluturon pas Artës, afrohet me çdo pengim, djeg korsi |
| 3 Zemërimi | ~2000 m | boss-i: Dragoi del përpara për 26 s; rrëzo 3 statujat e arta |

Pas boss-it cikli rifillon nga shkalla 1, më i vështirë. Gjithashtu:
- **Kontrolle të drejta:** buffer 0,15 s, coyote 0,1 s, hitbox-e 15% më të vogla dhe theks i dukshëm i pengesave.
  Prekja e lehtë anash të pengon, nuk të vret.
- **AFËR! dhe shumëzuesi ×1–×5:** kalim shumë pranë pengesës. Jep pikë shtesë, slow-motion të shkurtër dhe ngre shumëzuesin.
- **Degëzimet:**
  - e sigurt;
  - e rrezikshme: monedha ×2, mbush fuqinë;
  - sekrete: hapet pas 3 AFËR radhazi.
- **Tutoriali** i nisjes së parë (prekje ose tastierë), **muzika** që shpejtohet dhe ndryshon me shkallën, butoni **Pa zë**.

Çdo veçori ka çelësin e vet te menuja **Cilësimet (test)**. Me të gjithë JO, loja sillet si më parë.
Vlerat (distancat, kohët, shpejtësitë, bonuset) janë te `Assets/Resources/ZgjimiCilesimet.asset`.
Kodi i ri është te `Assets/Scripts/Zgjimi/`. Si kthehet loja si më parë: shih `KTHIMI.md`.

## Harku i Diellit
Armë e lashtë kundër Dragoit (pjesë e çelësit **Dragoi**):
- Gjatë vrapit dalin **3 copa harku** që ndriçojnë (më shpesh në rrugën e rrezikshme dhe në atë sekrete); merren duke kaluar mbi to.
- Me 3 copa, kur Dragoi shihet: **Q** ose butoni me hark (djathtas në ekran) → Arta nxjerr harkun, e tend dhe gjuan një shigjetë drite.
- Gjatë ndjekjes Dragoi **trembet dhe largohet për 20 s**; gjatë boss-it goditja vlen sa një statujë e rrëzuar.
- Kodi: `Assets/Scripts/Zgjimi/HarkuDiellit.cs` (poza me IK te `ArtaRig.cs`).

## Identiteti i ri (Faza 8)
Profesori vërejti që pamja i ngjante shumë Temple Run 2 për ta hostuar lojën. Me çelësin **Identiteti i ri** (Cilësimet (test)):

| Para (si Temple Run 2) | Pas (identiteti ynë) |
|---|---|
| Panele guri me buzë ari | Panele të kuqe të errëta dhe të zeza, me breza gjeometrikë rombesh e trekëndëshash |
| Pikët lart djathtas, matësi i fuqisë lart majtas me shirit vertikal | Pikët lart majtas, shumëzuesi pranë tyre; fuqia poshtë majtas (afër gishtit) me shirit horizontal |
| Shirit druri i varur me litarë lart në mes, që lëkundet | Kartë detyre që hyn nga e majta, nën pikët |
| Emblemë guri e rrumbullakët | Emblemë me "diell" të gdhendur (dhëmbë okër) |
| Monedha ari | Monedha argjendi, me yll me 8 rreze (në HUD dhe në shteg) |
| "Festa e dimrit": dhurata, karamele, fjongo, girlanda me llamba | "Pylli i dimrit": litarë me akullore, dru zjarri, grumbuj gurësh shenje, fenerë pa fjongo |
| "Varri i faraonit" | "Kripta e lashtë" |
| Nata, Vullkani dhe Varri shumë të errëta | Ambient dhe mjegull më të çelëta, ekspozim më i lartë dhe fener para Artës: pengesat shihen edhe në telefon e projektor |
| Kulshedra | Dragoi (vetëm emri në ekran; kodi mbetet `Kulshedra.cs`) |
| Vagoni mbi shina në minierë | **Disku i lashtë**: disk guri që fluturon mbi një kanal drite, me simbole që rrotullohen; Arta qëndron mbi të si mbi dërrasë |
| Teposhtja e akullit me shpejtësi fikse | Akull më real: shpejtohet gradualisht teposhtë dhe frenon butë në fund, më pak kapje anash, borë buzëve, çarje në akull dhe spërkatje bore pas këmbëve |

Kodi: `Assets/Scripts/Zgjimi/Identiteti.cs` dhe lidhjet e shënuara me `// IDENTITETI` (`grep -rn IDENTITETI Assets/Scripts`).

## Frymëzimi nga Temple Run

| Marrë si ide | Çfarë ndryshuam | Krejt e jona |
|---|---|---|
| Vrapi pa fund me kthesa, kërcim dhe rrëshqitje | Hitbox-e 15% më të vogla, buffer dhe coyote, prekja e lehtë anash = pengim | Shkallët e zgjimit të tempullit (gjumi → zemërimi) dhe cikli që rifillon më i vështirë |
| Përbindëshi që të ndjek nga pas | Dragoi afrohet me çdo pengim dhe largohet pa pengime. Gërhitja, skajet e kuqe dhe hija tregojnë sa afër është | Dragoi që zgjohet bashkë me tempullin dhe boss-i me 3 statuja rrëzimi |
| Monedhat dhe matësi i fuqisë | Shumëzuesi ×1–×5 nga vargjet e monedhave dhe AFËR. Tingulli i monedhës ngjitet gjatë vargut | "AFËR!" me slow-motion dhe rruga sekrete që hapet vetëm me 3 AFËR radhazi |
| Pirunët me dy rrugë | Shenja të qarta në ekran dhe profile rreziku/shpërblimi | Urat që shemben pas Artës dhe statujat që kthejnë kokën dhe hedhin gurë |
| HUD-i (pikët, matësi i fuqisë, shiriti i detyrave) | Rivendosur dhe ristiluar (Identiteti i ri) | Brezat gjeometrikë dhe "dielli" i emblemës |
| Bota festive e dimrit | Pa dhurata, karamele, fjongo dhe llamba | "Pylli i dimrit" me gurë shenje, dru zjarri dhe akullore |
| Monedhat e arit | Monedha argjendi | Monedha me yll me 8 rreze |
| Pengesat dhe vdekja | Çdo sulm paralajmëron ≥ 1 s (dritë, rreth i kuq, tingull), që vdekja të ndihet gabim i lojtarit | Portalet në botë të ndryshme, litari, vagoni dhe akulli (para zgjimit) |

**Të drejtat:** *Temple Run* dhe *Temple Run 2* janë lojëra të Imangi Studios; nga to morëm vetëm idetë e zhanrit, asnjë model, teksturë, tingull apo kod.
Asetet e huaja: Arta nga "Realistic Female Adventurer" (RenderHub, falas, e përpunuar në Blender), animacionet nga Mixamo (Adobe).
Gjithçka tjetër (shtegu, botët, Prishtina, qentë, Dragoi, HUD-i, zërat e krijuar me kod) është bërë nga grupi.
