# Tempulli i Humbur

**Ishujt e agimit**: lojë vrapimi pa fund (endless runner) mbi ishuj që notojnë mbi re në agim, e bërë me **Unity 6 (6000.6.7f1, URP)** dhe **Blender**.

## Si hapet
1. Instalo Unity **6000.6.7f1** nga Unity Hub.
2. Unity Hub → **Add** → zgjidh këtë dosje.
3. Hape projektin (herën e parë zgjat disa minuta, Unity krijon dosjen `Library`).
4. Menuja **Tempulli → Ndërto skenën e lojës**, pastaj **Play**.

## Kontrollet
- ← → / A D: anohu majtas-djathtas, kthehu në kthesa
- ↑ / W / Space: kërce
- ↓ / S: rrëshqit
- Në telefon: rrëshqit gishtin, anoje telefonin

## Dosjet
- `Assets/Scripts` – loja (lojtari, shtegu, kamera, animacionet)
- `Assets/Editor` – ndërtimi i skenës dhe importi i Artës
- `Assets/Models` – Arta (`arta.fbx`) dhe natyra
- `Assets/Shaders`, `Assets/VFX` – Shader Graph dhe VFX Graph
- `Blender` – skedarët burimorë të Blender dhe skriptet që i krijojnë

## Paketat
URP, Shader Graph, VFX Graph, ProBuilder, Animation Rigging, Cinemachine, Input System.

## Identiteti vizual: "Ishujt e agimit"
Bota e parë (`Game.unity`) merr vetë temën `BotaTema.Agimi()` kur nis loja (`BotaAplikuesi`, pa rindërtuar skenën):
- qiell agimi vjollcë-rozë, re rozë, gur i zbehtë perle, bimë bruz, grimca drite të kaltër në ajër;
- fenerë drite të kaltër në vend të pishtarëve të zjarrit, pengesa me buzë të kaltra që shkëlqejnë, detaje argjendi në vend të arit;
- **kristale drite** (të kaltra, që rrotullohen) në vend të monedhave të arta, në të gjitha botët;
- Arta me rroba bruz dhe koral;
- kamera më e lartë dhe më larg (pamje 3/4, sheh më shumë përpara) që anohet butë kur Arta ndërron korsi (`CameraFollow.pamjaERe`, `anim`);
- HUD dhe menu prej "xhami" indigo me buzë drite të kaltër dhe butona koral; titulli te `GameManager.Titulli`.
Vlerat e temës janë te `BotaTema.Agimi()`; për pamjen e vjetër të kamerës hiq `pamjaERe` te Main Camera.

## Fuqitë
Dalin si objekte që shkëlqejnë mbi shteg (në pjesët pa pengesa):
- **Magnet** (i kuq, 10 s): kristalet afër vijnë vetë te Arta.
- **Mburojë** (e kaltër): të shpëton një herë nga përplasja (flluskë drite rreth Artës).
- **Vrap i shpejtë** (i verdhë-gjelbër, 5 s): ~1.8x më shpejt, pengesat thyhen, kthesat merren vetë.

## Lodhja dhe strehët
- Shiriti **FRYMA** (poshtë majtas) zbrazet ndërsa Arta vrapon: më shpejt me shpejtësi të madhe dhe nëpër ujë, pak me çdo kërcim.
- Nën vijën e bardhë Arta **lodhet**: ngadalësohet, i del avull nga goja, zemra rreh, skajet e ekranit skuqen dhe rojtari afrohet.
  Kur fryma mbaron krejt dhe Arta nuk pushon (~4.5 s), rojtari e kap.
- **Strehët** (kthinë guri me rreth drite jeshile dhe diamant që noton sipër) dalin anash shtegut çdo ~150–220 m; kristalet të çojnë drejt tyre.
  Anohu në atë korsi kur je e lodhur: Arta ulet brenda, fshihet, merr frymë dhe rojtari humb gjurmët. Del vetë kur mbushet fryma, ose me ↑ / ← →.
- Lodhja nuk vepron në vagon, me autopilot, në testet dhe në demo. Vlerat (`kohaPlot`, `pragu`, `kohaRraskapitje`) janë te `Lodhja.cs`.

## Patinat (Mali i akullit)
Në botën e akullit Arta mbath çizme patinazhi të bardha me teh argjendi (`Patinat.cs`, ngjiten te kockat e këmbëve):
gjurmë akulli pas tehut, ashkla akulli dhe gërvishtje teh në çdo shtytje, rrëshqitje anash më e butë.
Në tokë Arta nuk vrapon: bën **patinazh** me pozë të ndërtuar me kod (muskujt Humanoid): trup i përkulur, këmbët shtyjnë
me radhë anash-mbrapa, krahët lëkunden për ekuilibër, legeni kalon mbi këmbën që rrëshqet. Kërcimi, rrëshqitja dhe kthesat
përdorin animacionet e zakonshme. Vlerat (`hapiHz`, `perkulja`, `gjunjet`, `shtytjaJashte`, `krahet`) rregullohen te `Patinat`. Strehët atje kanë çati akulli me kristale që varen.

## Portalet dhe botët
Menuja **Tempulli → Ndërto botët** krijon `Bota_Nata`, `Bota_Akulli`, `Bota_Vullkani`, `Bota_Varri` dhe `Bota_Dimri` (dhe i shton te Build Settings); nëse mungojnë, ndërtohen vetë kur Unity hapet.
Pastaj, pas çdo ~500 m del një portal; ngjyra e vorbullës tregon ku të çon
(rozë = ishujt e agimit, vjollcë = kopshti i natës, e kaltër = akulli, portokalli = vullkani, e gjelbër = varri i faraonit, blu e çelët = festa e dimrit).
Portali i parë i çdo vrapi të çon te festa e dimrit. Pikët, distanca, kristalet dhe matësi i fuqisë ruhen.
Temat janë te `Assets/Botet/Tema_*.asset` (mund t'i ndryshosh në Inspector dhe ta ndërtosh sërish botën).

## Portalet me zgjedhje dhe sfidat
- Kur del portali, dalin deri në **tri portale krah për krah** (majtas, mes, djathtas), secili për një botë tjetër; emri i botës duket mbi secilin. Anohu te ai që do.
- **Runat** (sfida A): ~90 m para portalit dalin runa guri të kaltra. Vorbulla rritet me çdo runë; portali hapet vetëm kur i mbledh **të gjitha** (HUD-i lart tregon p.sh. 3/5). Përndryshe portalet mbyllen dhe vazhdon në të njëjtën botë.
- **Tuneli i shpejtësisë** (sfida D): pas çdo portali, bota e re nis me një tunel harqesh drite (6 segmente) ku Arta vrapon 1.6x më shpejt me pengesa të shpeshta. Nëse e kalon: **+30 kristale** dhe matësi i fuqisë mbushet.
- Me autopilot, testet dhe demo portalet mbeten të hapura. Vlerat janë te `Sfidat.cs` dhe `TrackSpawner` (`runaPerTeVendosur`, `tunelSegmente`).

## Moti dhe nata (`Moti.cs`)
- Pas ~40–60 s vrap dhe pastaj çdo 35–60 s vjen një ngjarje moti që zgjat ~25 s (hyn e del butë):
  - **Stuhi**: qiell i errët, shi (borë në botët e ftohta), vetëtima e bubullima; **era e shtyn Artën anash**, mbaje drejt me ← →. Shigjeta poshtë tregon erën.
  - **Mjegull**: shihet vetëm ~50 m përpara.
  - **Nata**: errësirë, Arta ndez një fener që ndriçon shtegun.
- Në varrin e faraonit (brenda) vjen vetëm mjegulla. Me autopilot/teste moti nuk ndryshon.

## Grafika
- Pasqyrime në kohë reale (`Pasqyrimet.cs`): akulli, uji, ari dhe patinat pasqyrojnë rrethinën (vetëm te cilësia "E lartë").
- Hije më të mprehta te cilësia e lartë: 4 kaskada, hartë hijesh 4096, distancë 70 m (`PC_RPAsset`).

## Matësi i fuqisë dhe detyrat
- 40 kristale e mbushin matësin (lart majtas); fuqia e zgjedhur në menu ndizet me **E/Shift**, me dy prekje ose duke prekur emblemën.
- Shiriti i detyrave lart në mes ("Mblidh 50 kristale", "Merr 15 kthesa"...) jep gjysmë matësi si shpërblim.
- **Esc/P** ose butoni poshtë djathtas: pauzë.

## Testimi
- Menuja ka **Autopilot (test)** dhe **Testo animacionet**; raportet shkruhen te Console dhe `Logs/tempulli_testi_animacioneve.txt`, këputjet te `Logs/tempulli_keputjet.txt`, ngecjet te `Logs/tempulli_ngecjet.txt`.
