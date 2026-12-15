# Kthimi: si e kthen lojën si para "Tempulli zgjohet"

Ka tri mënyra, nga më e lehta te më e plota.

## a) Fik çelësat (pa prekur kodin)

Në menunë e lojës shtyp **Cilësimet (test)** (lart djathtas, mbi panelin e menusë).
- **Të gjitha JO**: loja sillet si para zgjimit.
- Mund të fikësh vetëm një veçori, p.sh. **Dragoi: JO**.

Zgjedhja ruhet në PlayerPrefs (`Zgjimi_<Emri>`) dhe vlen edhe për build-in (WebGL).
Në Editor: **Tempulli → Zgjimi → Zgjidh cilësimet** hap `Assets/Resources/ZgjimiCilesimet.asset`. Aty janë vlerat parazgjedhëse dhe të gjitha numrat (distancat, kohët, shpejtësitë, bonuset).

Varësitë:
- Dragoi (në kod: Kulshedra) del vetëm kur **TempulliZgjohet** është PO, sepse shkalla 2 vjen prej tij.
- Boss-i kërkon edhe **TempulliZgjohet**, edhe **Dragoi**.
- Rruga sekrete "pas 3 AFËR" kërkon **Kombo**. Pa të, del rastësisht si më parë.

## b) Hiq vetëm një veçori me `git revert`

Çdo fazë është një commit më vete në degën `zgjimi`.

Si e heq një fazë:
1. `git checkout zgjimi`
2. `git revert <commit>`

Kur heq disa faza, nis nga më e reja, sepse fazat e mëvonshme përdorin kodin e të mëparshmeve.

| Commit | Çfarë sjell |
|---|---|
| `4797a59` | Cilësimet (ZgjimiCilesimet) dhe paneli "Cilësimet (test)" |
| `966f5f6` | F1 Kontrollet: buffer, coyote, hitbox −15%, prekja e lehtë = pengim, theks pa mjegull, prek për të rifilluar |
| `223ac7e` | Testet: opsionet `skena=` dhe `zgjimi=` |
| `d6be3cd` | ZgjimiSistemet (sistemet regjistrohen vetë), cilësimet sipas fazave, zërat me kod |
| `fe58b28` | F2 Kombo: "AFËR!" dhe shumëzuesi ×1–×5 |
| `9c6db01` | Testet: matjet e kombos |
| `7a2a8cb` | F3 Tempulli zgjohet: shkallët, urat që shemben, statujat rojtare |
| `7c7c982` | F4 Kulshedra: ndjekja, kapja pas dy pengimesh, zjarri në korsi |
| `a6cb74b` | F5 Degëzimet: sekreti pas 3 AFËR, rruga e rrezikshme mbush fuqinë, shenjat |
| `40e2653` | F6 Boss-i: Kulshedra përpara, tri sulme, 3 statuja, shpërblimi |
| `24c69e3` | F7 Tutoriali, zëri i ri (muzika me shpejtësinë, shtresa e tensionit, "Pa zë") dhe dokumentet |

| `249f84b` | F8 Identiteti i ri: HUD i ri dhe vendosje tjetër, Pylli i dimrit, monedhat argjendi |
| `7a874f7` | F8b Botët e errëta më të ndritshme (Nata, Vullkani, Kripta) dhe fener para Artës; emrat Pylli i dimrit, Kripta e lashtë |
| `ddb354c` | Emri në ekran: Kulshedra → Dragoi |
| `001c50b` | F8c Disku i lashtë (në vend të vagonit) dhe akulli më real |

Shembull: për të hequr vetëm boss-in, `git revert 40e2653`.
Për identitetin e ri ka edhe tag-un `para-identitetit` (gjendja menjëherë para tij) dhe kopjen `Kopje_rezerve/2026-12-15_para_identitetit/`.

## c) Kthehu te loja e vjetër me git

- `git checkout main`: dega kryesore. Asnjë commit i zgjimit nuk është futur aty.
- `git checkout para-zgjimit`: tag-u në gjendjen e saktë para zgjimit (`69f3e30`).
- Kopja e plotë e `Assets`, `Packages` dhe `ProjectSettings` para zgjimit:
  `Kopje_rezerve/2026-12-15_para_zgjimit/`.

Për t'u kthyer te zgjimi: `git checkout zgjimi`.

Hook-et në skriptet ekzistuese janë të vogla dhe secili është shënuar me `// ZGJIMI:`. Me `grep -rn "ZGJIMI" Assets/Scripts` i gjen të gjithë.

## Testet për secilën fazë

Testet automatike (Unity i hapur) shkruhen te `anim_bej.txt`:

```
testi <sekonda> <emri> zgjimi=1|0 [distanca=0.12] [skena=Bota_X]
```

Rezultati del te `Logs/anim_testi_<emri>.txt`. `distanca=0.12` i sjell shkallët e zgjimit 8× më shpejt, vetëm gjatë testit.

| Faza | Testi automatik | Provo me dorë |
|---|---|---|
| Të gjitha | `testi 90 jo zgjimi=0`: 0 gabime, rreshti "zgjimi" i gjithi 0. PBT 10: 21/21 | Cilësimet → Të gjitha JO, luaj 1 min: si më parë |
| F1 | `testi 120 f1 zgjimi=1 skena=Bota_Nata`: theksi "Tempulli/Theksi" | Shtyp kërcimin pak para uljes: kërcen. Prek cepin e një pengese: pengohesh, nuk vdes. Pas vdekjes: një prekje ose Space rifillon |
| F2 | rreshti "kombo": AFËR > 0, shumëzuesi > ×1 | Kalo pranë një pengese: "AFËR!", slow-motion i shkurtër, ×2 pranë pikëve. Pengohu: kthehet ×1 |
| F3 | rreshti "zgjimi": shkalla max 3, statuja > 0, shembje urash > 0 | Në 500 m: "TEMPULLI ZGJOHET…". Statuja: sytë e kuq dhe rrethi në korsi të paktën 1 s para gurit. Ura: dridhje dhe pluhur, pastaj shtegu pas bie |
| F4 | "Kulshedra shfaqje" > 0, "zjarre" > 0 | Në 1000 m: ulërimë dhe gërhitje. Pengohu: skajet e ekranit skuqen dhe hija afrohet. Dy pengime brenda 7 s: "të kapi Dragoi". Zjarri: shiriti pulson të paktën 1 s |
| F5 | "sekrete", "mbushje rreziku" | Bëj 3 AFËR pa u penguar: "RRUGA SEKRETE U HAP!" dhe piruni i ardhshëm ka portën sekrete. Para çdo pirunit: "◄ E SIGURT / E RREZIKSHME ►" |
| F6 | "boss" > 0, "sulme" > 0 | Në 2000 m: Dragoi përpara, koha dhe 3 rrathë. Prek 3 statujat e arta: "TEMPULLI QETËSOHET… PËR PAK", pikë shpërblim dhe fuqia plot. Pastaj shkalla 1 sërish |
| F8 | — (vetëm pamja) | Cilësimet → "Identiteti i ri: PO". HUD: pikët lart majtas me breza gjeometrikë, fuqia poshtë majtas, detyra si kartë majtas, monedha argjendi. Kalo portalin e parë: "PYLLI I DIMRIT", pa dhurata/karamele/fjongo/llamba. Nata, Vullkani dhe Kripta: shtegu dhe pengesat shihen qartë, me dritë të butë para Artës. Me JO: gjithçka si më parë |
| F7 | "tutoriali hapa" (autopiloti e kapërcen, ndaj 0) | Cilësimet → "Shfaq tutorialin sërish", nis lojën: 5 hapa, rreth 15–20 s, me tekst për prekje ose për tastierë. Butoni me altoparlant mbi pauzën: Pa zë |
