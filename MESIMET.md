# Mësimet: "Tempulli zgjohet" dhe hostimi

Problemet që dolën gjatë punës dhe si u zgjidhën. Ato për WebGL dhe performancën janë shënuar me **[WebGL]** dhe **[Performanca]**.

## Faza 1: Kontrolle të drejta

- **[WebGL] Shader-i që gjendet vetëm me `Shader.Find` nuk futet në build.** Shader-i i theksit (`Tempulli/Theksi`) lidhet nga asset-i `Resources/ZgjimiCilesimet.asset`. Gjithçka te `Resources` hyn në build, bashkë me referencat e veta, ndaj shader-i del edhe në WebGL. Asset-in e krijon vetë `ZgjimiEditor` kur mungon.
- **Mjegulla e URP zbeh edhe ngjyrën që shkëlqen (emission).** Materiali Lit me emission zhdukej në mjegull. Në Varr mjegulla nis në 18 m, që me 18 m/s është më pak se 1 s paralajmërim. U zgjidh me një shader të thjeshtë unlit pa mjegull. Është vetëm vertex + fragment, pa compute dhe pa drita, ndaj punon në WebGL.
- **Mali i akullit s'kishte theks fare.** Asset-i i temës ishte më i vjetër se fusha `pengesaTheks`, ndaj vlera ishte e zezë (pa theks). Tani botët me mjegull të dendur (nis më afër se 40 m) marrin një theks portokalli-kuq.
- **Ngushtimi i hitbox-it hapi një kalim anash.** Trungu, porta dhe rrënja zënë gjithë gjerësinë e shtegut. Kur u ngushtuan 15% edhe anash, Arta kalonte pranë tyre në buzë të shtegut. Tani pengesat më të gjera se 4 m ngushtohen vetëm në lartësi dhe thellësi. Muret e kthesave dhe hyrja sekrete nuk preken fare.
- **Modeli i PBT 10 mbetet i saktë.** Hitbox-et vetëm zvogëlohen: rrënja bëhet më e ulët dhe porta ngrihet më lart. Ndaj çdo kombinim që modeli e quan "i mundshëm" mbetet i mundshëm. Testet: 21/21.
- **Input System është i vetmi sistem hyrjeje (`activeInputHandler: 1`).** `Input.touchSupported` (sistemi i vjetër) hedh gabim. Për të ditur nëse ka prekje përdoret `Touchscreen.current`.
- **Në telefon çdo prekje në menu e niste lojën,** edhe prekja mbi një buton. Butoni "Cilësimet (test)" dhe paneli i tij përjashtohen (`ZgjimiPaneli.PrekjeEPanelit`).
- **Rifillimi me prekje mund të ndodhte dy herë:** një herë nga prekja kudo, një herë nga butoni "LUAJ SËRISH". Prekjet mbi butonat e panelit "TË KAPI!" nuk numërohen.
- **Buffer-i matet në kohë reale (`unscaledDeltaTime`).** Përndryshe slow-motion-i i Fazës 2 do ta zgjaste buffer-in.

## Faza 2: Kombo

- **[Performanca] Grimcat pa Instantiate.** Shpërthimet e "AFËR!" dhe të shumëzuesit dalin nga një Particle System i vetëm, me `Emit(EmitParams)`. Asnjë objekt nuk krijohet gjatë lojës.
- **Slow-motion-i nuk ngatërrohet me pauzën.** `Time.timeScale` kthehet në 1 vetëm nëse është ende vlera jonë. Nëse në atë kohë lojtari ka bërë pauzë, loja mbetet në pauzë.
- **[WebGL] Zërat krijohen me kod** (`ZgjimiZerat`), si te `SoundFX`. Kështu s'ka skedarë audio për të ngarkuar. Përdoret `System.Random`, që `Random`-i i Unity-t (i cili ndërton shtegun) të mbetet i njëjtë me çelësat fikur.

## Faza 3–6: Tempulli zgjohet, Kulshedra, degëzimet, boss-i

- **Kontrolli "a ka vend" ishte shumë i rreptë:** në 150 s nuk ndodhi asnjë ngjarje.
  - Rrezja e parë e dyshemesë nisej te Arta dhe godiste vetë Artën.
  - Statuja kërkonte 30 m pa asnjë pengesë.
  - Tani dyshemeja kontrollohet nga 2 m përpara. Pengesat kontrollohen vetëm aty ku bie guri ose zjarri, me ±3 m hapësirë.
  - Testet numërojnë pse refuzohet një ngjarje: kthesa, litari, dyshemeja apo pengesa.
- **Asnjë sulm njëherësh me një tjetër.** Të gjitha ngjarjet (ura, statuja, zjarri, sulmet e boss-it) kalojnë nga `ZgjimiNgjarjet.Rezervo`. Gjatë boss-it ngjarjet e Fazës 3 pushojnë.
- **Paralajmërimi ≥ 1 s.** Guri, zjarri dhe vala vendosen aty ku do të jetë Arta pas `paralajmerimi + 0,15` s, me shpejtësinë e tanishme. Pengesa (collider-i) ndizet vetëm kur sulmi "bie". Përjashtim bën vala, që duket që në fillim.
- **Rojtari dhe Kulshedra ndjekin gjurmën e Artës.** Kulshedra e ruan gjurmën në një unazë me 240 pika (pa `List.Add`/`RemoveAt` në çdo frame), që të mos presë kthesat.
- **[WebGL] Materialet e reja kopjohen nga materialet ekzistuese të shtegut** (`new Material(stoneDark)`) ose përdorin shader-in e theksit nga `Resources`. `Shader.Find` mbetet vetëm rezervë, sepse shader-at që s'përdoren askund hiqen nga build-i.
- **[WebGL] Pa drita të reja.** Sytë, zjarri dhe rrathët e paralajmërimit përdorin shader-in unlit me shkëlqim. Hija e Kulshedrës është një disk i errët, jo hije reale.
- **[Performanca] Gjithçka krijohet një herë, kur duhet** (statujat, gurët, vala, segmentet e Kulshedrës) dhe pastaj vetëm fshihet ose shfaqet. `Physics.*NonAlloc` dhe buffer-a statikë.
- **Autopiloti i testeve njeh pengesat nga emri** ("Blloku" = ndërro korsi, "Rrenja" = kërce, "Porta" = rrëshqit). Pengesat e reja marrin të njëjtat parashtesa, që testet të mos vdesin për shkak të autopilotit.
- **Mos shkruaj skedarë te `Assets` gjatë një testi në Play.** Unity rikompilon, del nga Play dhe testi del 13 s në vend të 90 s.

## Faza 7: Tutoriali dhe zëri

- **Prekje apo tastierë?** Në WebGL në telefon `Application.isMobilePlatform` është e vërtetë. Në kompjuter me ekran me prekje (pa mi) shikohet `Touchscreen.current`.
- **[Performanca] Muzika shpejtohet me `pitch`,** jo me klip të ri. Shtresa e tensionit është një klip 4 s në lak, që hyn dhe del butë me volumin.
- **Butonat e HUD-it lexohen drejtpërdrejt nga Input System,** si butoni i pauzës, sepse IMGUI nuk e merr gjithmonë prekjen në telefon.

## Testimi

- **Unity pa fokus e ngadalëson lojën në ~4 FPS.** Projekti ka `runInBackground: 0`, që është e drejtë për WebGL. Testet automatike (`Tempulli > Animacionet > Testi`) tani e ndezin `Application.runInBackground` vetëm gjatë testit dhe e kthejnë pas tij. Cilësimet e projektit nuk ndryshojnë.
- **Testi i parë pas një ndryshimi kodi nisej para kompilimit** dhe dilte bosh. Tani skripti i testeve pret së pari komandën `pershkruaj`, e cila ekzekutohet vetëm pasi Unity ka mbaruar kompilimin.
- **Testi e mbyll Play-in vetë.** Mos ndrysho skripta gjatë një testi në Play: Unity rikompilon dhe testi prishet.
- **Pas vdekjes, "Luaj sërish" kthen gjithmonë te bota e parë (`Game`).** Ndaj matjet e një bote tjetër ruhen veç e veç për secilën botë.

## Faza 8: Identiteti i ri

- **Origjinaliteti nuk është vetëm mekanikë.** Mekanikat e zhanrit (vrap, kërcim, kthesa) janë të përbashkëta; ajo që e bënte lojën "Temple Run" ishte pamja: paneli prej guri me buzë ari, emblema e fuqisë lart majtas, shiriti prej druri i varur dhe bota festive. Për hostimin ndryshuam pikërisht këto.
- **Motivi i qilimit nuk shtrihet me 9-slice.** `GUIStyle.border` e shtrin pjesën e mesme të buzës, ndaj rombet do të zgjateshin. Brezat vizatohen veç me `GUI.DrawTextureWithTexCoords` dhe teksturë `Repeat`, që motivi të përsëritet.
- **Brezat qëndrojnë mbi buzë (gjysma jashtë panelit),** përndryshe mbulonin tekstin e pikëve dhe të detyrës.
- **Akulloret: rrotullim 180°, jo shkallë negative.** Mesh-et e dekorit bashkohen sipas materialit; me shkallë negative trekëndëshat kthehen së prapthi.
- **Git LFS në makinë pa git-lfs** i tregon `.fbx` si të ndryshuara. Commit-et bëhen vetëm me skedarët e emëruar (`git add <skedari>`), jo me `git add -A`.

## Hostimi në web (19 dhjetor 2026)

Loja: **https://tempulliihumbur.github.io**, e hostuar falas me GitHub Pages.

- **Loja punonte në Unity, por në web shihej vetëm qielli.** Rruga, tempulli dhe Arta mungonin. Në `Logs/Editor.log` u pa që shader-i `Universal Render Pipeline/Lit` kishte **0 variante** për pasin `ForwardLit` ("After scriptable stripping: 0").
  - **Shkaku:** dy asete URP që nuk përputheshin. WebGL përdor nivelin `Mobile` (renderer Forward). Filtrimi i keyword-eve gjatë build-it merrte edhe të dhënat e asetit `PC`, që ka renderer Forward+ dhe "vetëm Forward+". URP pastaj hoqi variantet Forward+, sepse WebGL s'i përdor, dhe s'mbeti asnjë.
  - **Zgjidhja:** prefiltrimi i `PC_RPAsset` u bë si ai i `Mobile_RPAsset`. Pas kësaj `ForwardLit` ka 112 variante.
  - **Provuam edhe** të fiknim "Strip Unused Variants". Kjo i fut të gjitha variantet dhe build-i do zgjaste orë të tëra, ndaj u anulua.
  - **Mësimi:** gjithmonë provo **build-in e hostuar**, jo vetëm Editor-in. Kontrollo te `Editor.log` numrin e varianteve të shader-ave kryesorë.
- **GitHub Pages nuk dërgon header-in `Content-Encoding: gzip`** për skedarët `.unityweb`. Build-i përdor **Gzip + Decompression Fallback**, pra loja i dekompreson vetë. Punon kudo, vetëm se nisja është pak më e ngadaltë.
- **Madhësia:** build-i ka ~48 MB, nga të cilat skedari kryesor `WebGL.data.unityweb` ka 39 MB. Ngarkimi i parë zgjat 10–15 s; herën tjetër loja hapet nga cache e browser-it. Faqja e GitHub-it pranon deri në 25 MB për skedar, ndaj loja s'mund të ngarkohet me "Upload files": duhet git push.
- **Push nga një makinë pa të drejta shkrimi bllokohet (403).** Build-i bëhet në degën `gh-pages` me indeks të përkohshëm (`GIT_INDEX_FILE`, `--work-tree=Builds/WebGL`) dhe skedarin `.nojekyll`, pastaj `git push grupi gh-pages` nga laptopi.
- **Linku me emrin e lojës:** adresa `emri.github.io` vjen nga emri i llogarisë ose i organizatës, jo nga repo-ja. U krijua organizata **TempulliIHumbur** dhe në të repo-ja `tempulliihumbur.github.io`. Ajo ka vetëm një GitHub Action (`.github/workflows/publiko.yml`) që merr degën `gh-pages` nga repo-ja e projektit dhe e publikon (Pages → Source: GitHub Actions). Kështu loja s'kopjohet dy herë me dorë. Pas çdo build-i: `git push grupi gh-pages`, pastaj **Actions → Publiko lojen → Run workflow**.
- **Shumë lojtarë njëherësh:** faqja është statike dhe loja ekzekutohet krejt në browser-in e secilit, pa server loje. 50 lojtarë njëherësh = 50 shkarkime nga CDN-ja e GitHub-it (~2.4 GB, nën kufirin ~100 GB/muaj). Ngadalësimi i vetëm mund të vijë nga Wi-Fi i përbashkët në klasë, ndaj linku duhet hapur disa minuta para demos.
- **Lojtarët e jashtëm s'mund ta ndryshojnë lojën:** skedarët ndryshohen vetëm me push nga anëtarët e grupit. Mjetet e testit (Autopilot, Cilësimet (test), Testo animacionet) dhe butoni "Dil" hiqen nga build-i për web (`#if UNITY_EDITOR || DEVELOPMENT_BUILD`).
- **Browser-i mban versionin e vjetër:** pas një përditësimi, kush e ka hapur lojën më parë duhet të bëjë **Ctrl+Shift+R**.
- **Paralajmërime që mbeten (s'e prishin lojën):** VFX Graph s'punon në WebGL (pluhuri/mjegulla fiken vetë), fonti "Palatino Linotype" s'është në build (përdoret fonti rezervë) dhe leja e akselerometrit kërkohet vetëm në telefon.
