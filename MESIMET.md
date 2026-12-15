# Mësimet: "Tempulli zgjohet"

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
