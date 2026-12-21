# Botët e lojës

Loja ka 5 botë (tema). Secila është një skedar `BotaTema` te `Assets/Botet/`,
dhe skripti `BotaAplikuesi.cs` i vendos vlerat e saj në skenë: mjegullën,
dritën, qiellin, ngjyrat, grimcat dhe pishtarët.

| Skedari | Emri në lojë | Atmosfera |
|---|---|---|
| Tema_Akulli | Mali i akullit | E ndritshme dhe e ftohtë, me gurë të zbardhur, ujë të kaltër dhe borë që bie. Ka teposhte me akull. |
| Tema_Dimri | Festa e dimrit | Mbrëmje dimri në ngjyra blu të errët, me borë, pishtarë të ngrohtë dhe pengesa që shkëlqejnë. |
| Tema_Nata | Tempulli i natës | Natë vjollcë, mjegull e dendur dhe dritë e dobët hëne. Pishtarë të fortë dhe grimca të verdha që ndriçojnë. |
| Tema_Varri | Varri i faraonit | Brenda një varri, në errësirë të plotë dhe pa qiell. Ndriçohet vetëm nga pishtarët dhe ka pjesë me vagon. |
| Tema_Vullkani | Vullkani | Botë e nxehtë, me flakë dhe shkëndija (materialet `Grimca_Flaka` dhe `Grimca_Shkendijat`). |

## Çfarë cakton secila temë
- **Mjegulla:** ngjyra dhe distanca ku fillon e mbaron (`mjegullaFillim`, `mjegullaFund`)
- **Drita:** ngjyra e ambientit, këndi, ngjyra dhe fuqia e diellit, hijet
- **Qielli:** ngjyra, ekspozimi, atmosfera
- **Efektet e kamerës:** bloom, vinjeta, temperatura, kontrasti, ngopja
- **Ngjyrat e botës:** gurët, bimët, retë, uji
- **Grimcat:** lloji, ngjyra, sasia (p.sh. 260 te Akulli, 45 te Nata)
- **Pishtarët:** sa shpesh dalin (`pishtarCdo`) dhe sa fort ndriçojnë
- **Opsione të veçanta:** `teposhteAkulli`, `brenda`, `vagon`, `dimer`

## Si shtohet një botë e re
1. Kopjo një skedar `Tema_*.asset` (Ctrl+D në Unity) dhe riemërtoje.
2. Ndrysho `emri` dhe ngjyrat te Inspector.
3. Shtoje te lista e botëve që përdor `BotaAplikuesi`.
