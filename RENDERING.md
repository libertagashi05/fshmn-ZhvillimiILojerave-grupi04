# Review dhe optimizimi i rendering-ut

Ky dokument i përgjigjet vërejtjes së profesorit (15 dhjetor 2026): "review + optimizim i rendering-ut".

## Mjedisi
- Unity 6000.6.7f1, URP. Dy asete: `PC_RPAsset` (Forward+, për Windows) dhe `Mobile_RPAsset` (Forward, për WebGL dhe telefon).
- Laptopi i matjeve: NVIDIA GeForce RTX 4050 Laptop + AMD Ryzen 7 7435HS, 1920×1080, 144 Hz.
- Matja: autopilot 25 s pas 4–5 s ngrohje (`TempulliFpsMatesi`); ngecje = frame > 25 ms, me pjesët e Profiler-it. Skedarët e plotë: `Logs/tempulli_fps_*.txt`, përmbledhja `Logs/tempulli_fps_raport.txt`.

## Çfarë gjetëm
- Në frame-t e ngadalta (45–130 ms) skriptet dhe animacioni zinin vetëm 1–4 ms dhe GPU-ja 1,5–2 ms.
- Koha humbiste te **pritja e shfaqjes së frame-it me DirectX 12** (`WaitForLastPresentation`, `WaitForGfxCommandsFromMainThread`: 40–190 ms).
- Nuk ishin HUD-i (IMGUI), fizika, GC apo ndërtimi i shtegut (< 0,5 ms).

## Para / pas (build, botët Game dhe Bota_Dimri)

| Matja | FPS mesatare | p99 (ms) | max (ms) | frame > 33 ms |
|---|---|---|---|---|
| Build Game, DX12 (para) | 110,5 | 63,2 | 774 | 88 |
| Build Game, DX11 (pas) | 143,6 | 7,1 | 60,8 | 1 |
| Build Bota_Dimri, DX11 (pas) | 143,6 | 7,1 | 16,0 | 0 |

143,6 FPS është kufiri i monitorit 144 Hz. Trekëndësha: Game ~0,42 M, Bota_Dimri ~1,57 M; GPU vetëm 2 ms edhe në Dimër.

## Optimizimet
1. **DirectX 11 i pari** në Windows (DX12 rezervë).
2. **VSync i zgjuar:** në monitorë ≥ 90 Hz që loja s'i arrin, VSync fiket dhe kufiri bëhet ritmi i monitorit (`Cilesia.KontrolloVSync`).
3. **Dritat:** vetëm 8/6/4 dritat më të afërta përpara (E lartë/Mesme/E ulët), me zbehje të butë (`DritatAfer.cs`); pishtarët dhe fenerët pa `Update` të vetin.
4. **Mesh-et e shtegut bashkohen sipas materialit** kur ndërtohet çdo pjesë (`TrackSpawner.Advance`): shumë më pak draw call.
5. **Nivelet e grafikës** (menuja: Auto / E ulët / Mesme / E lartë, `Cilesia.cs`): kopje e asetit URP me MSAA, render scale (0,75 në E ulët), HDR, distancën dhe rezolucionin e hijeve, kaskadat, mipmap-et, LOD bias, skin me 2/4 kocka, anti-aliasing (FXAA/SMAA), bloom dhe VFX Graph fiken në E ulët. "Auto" zgjedh nivelin sipas kartës grafike.
6. **Ngarkimi i botëve:** `LoadSceneAsync` gjatë errësimit të portalit; shtegu ndërtohet 70 m në nisje dhe pjesa tjetër një copë për frame.
7. **HUD:** `fontSize` fiks (zmadhim me `GUI.matrix`), `useGUILayout = false`, pa string-je të reja në çdo frame.
8. **GC:** Incremental GC; `Physics.*NonAlloc`, buffer-a statikë, grimcat me `Emit` (pa `Instantiate`).
9. **Efektet e reja pa drita reale:** sytë e statujave, zjarri, rrathët e paralajmërimit dhe shenjat e qenve përdorin shader-in unlit `Tempulli/Theksi`; hijet e Dragoit janë disqe, jo hije reale.
10. **Objektet krijohen një herë** (statuja, gurë, qeni sulmues, segmentet e Dragoit) dhe pastaj vetëm fshihen/shfaqen.

## Rendering në web (WebGL)
- Në build-in e parë për web shihej vetëm qielli: shader-i `URP/Lit` kishte **0 variante** `ForwardLit`, sepse prefiltrimi i asetit `PC` (vetëm Forward+) përzihej me asetin `Mobile` të WebGL-së. Zgjidhja dhe detajet: `MESIMET.md`, "Hostimi në web". Tani: 112 variante, skenat duken.
- WebGL përdor asetin `Mobile` (Forward, pa Forward+), kartën grafike e njeh loja vetë dhe zgjedh "Mesme" në laptopët e zakonshëm.
- VFX Graph (pluhuri, mjegulla) s'punon në WebGL; loja e fik pa gabim.
- Gzip + Decompression Fallback (GitHub Pages s'dërgon header-in gzip).

## Ku mund të përmirësohet më tej
- Matje FPS në web dhe në telefon (deri tani të matura: Editor dhe build për Windows).
- Fonti i HUD-it brenda build-it (tani përdoret fonti rezervë në web).
- Atlas teksturash për dekorin e Prishtinës (më pak materiale = më pak setpass).
