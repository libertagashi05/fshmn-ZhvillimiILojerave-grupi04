# Menaxhimi i detyrave – Tempulli i Humbur (Grupi 04)

Tabela kanban e grupit. Çdo detyrë ka përgjegjësin, gjendjen dhe ku shihet rezultati (commit, skedar ose link).
Rregulli: detyra kalon në **Kryer** vetëm pasi provohet (test automatik në Unity ose provë në build-in e web-it).

**Anëtarët:** Elmond Vishi (E) · Liberta Gashi (L) · Yllza Ibrahimi (Y)

## Për t'u bërë

| # | Detyra | Përgjegjës | Prioriteti |
|---|---|---|---|
| T-30 | Bota e Natës: përbindëshi i errësirës "Hija" me pengesa të reja | E | i lartë |
| T-31 | Bora: topa bore si pengesë dhe Arta e Ngricës në skenë | E | mesatar |
| T-32 | Prishtina: kthesat pa kulla tempulli (ndërtesa qyteti), pa pjesë me ujë | E | mesatar |
| T-33 | Matje FPS në web dhe në telefon | Y | mesatar |
| T-34 | Fonti i HUD-it brenda build-it të web-it | L | i ulët |
| T-35 | Fuqia "Kocka" (qentë ndalen për pak kohë) | E | i ulët |
| T-36 | Provë me klasën: 10+ lojtarë njëherësh në linkun e lojës | L, Y | i lartë (para demos) |

## Në punë

| # | Detyra | Përgjegjës | Shënim |
|---|---|---|---|
| T-27 | Verifikimi i rregullimeve B01, B02, B08 (PBT 9) | Y, L | retest PASS nga E, pret verifikimin e dytë |
| T-28 | Bashkimi i degës `zgjimi` në `main` | E | gati, pret push-in |

## Kryer

| # | Detyra | Përgjegjës | Data | Rezultati |
|---|---|---|---|---|
| T-01 | Project Charter dhe analiza (PBT 1–2) | Y | 12 tet | `PBT2-Analiza.md` (historiku i repo-s) |
| T-02 | Krijimi i repo-s dhe struktura | L | 5 tet | repo-ja e grupit |
| T-03 | Arta: modeli, skeleti, klipet (Blender → Unity) | E | 24 tet | `Blender/`, `TempulliArta2.cs` |
| T-04 | Botët dhe portalet (Nata, Akulli, Vullkani, Kripta, Dimri) | E | 10 nën | `TempulliBotet.cs`, `Udhetimi.cs` |
| T-05 | Animacionet Mixamo dhe Animator-i | E | 10 nën | `TempulliMixamo.cs` |
| T-06 | Fuqitë, matësi i fuqisë, detyrat në lojë | E | 24 nën | `MatesiFuqise.cs`, `Detyrat.cs` |
| T-07 | Optimizimi i FPS-ve (DX11, VSync, dritat, HUD) | E | 24 nën | `RENDERING.md` |
| T-08 | PBT 9: 17 teste, Bug Backlog B01–B10 | E, Y, L | 1 dhj | raportet PBT 9 |
| T-09 | README i ri (pa dokumentimin e projektit të kaluar) | E | 1 dhj | `README.md` |
| T-10 | "Tempulli zgjohet" F1–F7: kontrollet, kombo, ngjarjet e botës, Dragoi, degëzimet, boss-i, tutoriali, audio | E | 15 dhj | `Assets/Scripts/Zgjimi/`, `KTHIMI.md` |
| T-11 | Identiteti i ri (HUD, monedhat, botët, pa pamjen e Temple Run 2) | E | 15 dhj | `Identiteti.cs` |
| T-12 | Disku i lashtë dhe akulli real | E | 15 dhj | `Vagoni.cs`, `AkulliEfektet.cs` |
| T-13 | Statujat dhe rruga e rrezikshme më të qarta | E | 15 dhj | `ZgjimiNgjarjet.cs`, `Profilet.cs` |
| T-14 | Dragoi i dukshëm (përpara Artës) | E | 17 dhj | `Kulshedra.cs` |
| T-15 | Harku i Diellit | E | 17 dhj | `HarkuDiellit.cs` |
| T-16 | Bota Prishtina: rrugë, trotuare, pallate, Biblioteka Kombëtare | E | 18–19 dhj | `TrackSpawner.Prishtina.cs` |
| T-17 | Qentë endacakë që ndjekin | E | 18 dhj | `Qente.cs` |
| T-18 | Ndjekësi sipas botës (rojtari, qentë, Dragoi) | E | 18 dhj | `Qente.NeKeteBote`, `Kulshedra.NeKeteBote` |
| T-19 | Arta e Ngricës (rroba dimri) | E | 18 dhj | `ArtaNgrica.cs` |
| T-20 | Build-i WebGL dhe mbrojtja e lojës (pa mjete testi në web) | E | 19 dhj | `Assets/Editor/TempulliWeb.cs` |
| T-21 | Aktivizimi i GitHub Pages | L | 19 dhj | Settings → Pages |
| T-22 | Rregullimi i shader-ave në web (skenat s'dukeshin) | E | 19 dhj | `MESIMET.md` |
| T-23 | Organizata TempulliIHumbur dhe linku i lojës | E | 19 dhj | https://tempulliihumbur.github.io |
| T-24 | Qentë sulmojnë (hidhen në korsi, kafshojnë) | E | 19 dhj | `QenteSulmi.cs` |
| T-25 | Berllok më realist në Prishtinë | E | 19 dhj | `TrackSpawner.Prishtina.cs` |
| T-26 | Mësimet e hostimit, review i rendering-ut, kreditimi i Temple Run | E | 19 dhj | `MESIMET.md`, `RENDERING.md`, `README.md` |
