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

## Testimi

- **Unity pa fokus e ngadalëson lojën në ~4 FPS.** Projekti ka `runInBackground: 0`, që është e drejtë për WebGL. Testet automatike (`Tempulli > Animacionet > Testi`) tani e ndezin `Application.runInBackground` vetëm gjatë testit dhe e kthejnë pas tij. Cilësimet e projektit nuk ndryshojnë.
- **Testi i parë pas një ndryshimi kodi nisej para kompilimit** dhe dilte bosh. Tani skripti i testeve pret së pari komandën `pershkruaj`, e cila ekzekutohet vetëm pasi Unity ka mbaruar kompilimin.
- **Testi e mbyll Play-in vetë.** Mos ndrysho skripta gjatë një testi në Play: Unity rikompilon dhe testi prishet.
- **Pas vdekjes, "Luaj sërish" kthen gjithmonë te bota e parë (`Game`).** Ndaj matjet e një bote tjetër ruhen veç e veç për secilën botë.
