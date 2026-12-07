# Forza dei mostri da un obiettivo di danno (benchmark: Tidus per le resistenze, Wakka per la rapidità)

Serve per decidere la Forza dei mostri partendo da un obiettivo `p` per zona: quale % degli HP di Tidus un mostro deve
togliere per ogni turno di Wakka.

## Formule

`lv` = livello di riferimento della zona: a metà strada tra il livello massimo delle zone prima e quello della zona.

| Cosa | Formula |
|---|---|
| Difesa di Tidus | `24 + 0,38 × lv` |
| HP di Tidus (senza equipaggiamento) | `450 + 25 × lv` |
| Equipaggiamento `g` | `lv / 122,5`, al massimo 1 |
| HP con l'equipaggiamento | `HP × (1 + 0,30 × g)` |
| Danno subito con l'equipaggiamento | `× (1 − 0,20 × g)` |
| HP effettivi | `HP × (1 + 0,30 × g) / ( 0.9875^Difesa × (1 − 0,20 × g) )` |
| Agilità di Wakka | `6,5 + 0,19 × lv` |
| Tick | dall'Agilità, con la curva della mod (vedi sotto) |
| Coefficiente di rapidità `k` | `tick del mostro / tick di Wakka` |
| Danno grezzo di un mostro (attacco normale, Difesa 0) | `Str³/32 + 30` |
| Coefficiente del mostro `c` | quanto il mostro sta sopra o sotto la sua zona (elenco più sotto) |
| Danno grezzo di un colpo | `c × p × k × HP effettivi` |
| **Forza del mostro** | `∛( 32 × (c × p × k × HP effettivi − 30) )` |

- Gli HP effettivi sono il danno grezzo che serve per mandare Tidus KO: mettono HP, Difesa ed equipaggiamento nella
  stessa unità della Forza dei mostri.
- L'equipaggiamento cresce in modo uniforme con il livello, fino a +30% HP e −20% di danno subito dentro Sin (livello
  di riferimento 122,5), e da lì resta uguale. Il set migliore possibile sarebbe −25% danno fisico, −25% danno magico,
  +40% HP e −15% a tutti i danni; i valori usati sono più bassi perché parte degli slot va ad abilità di utilità.
- Il tick è l'attesa tra un turno e il successivo: più è basso, più turni si fanno. Con `c = 1`, un mostro veloce come
  Wakka (`k = 1`) toglie `p` a ogni colpo; uno che fa il doppio dei turni (`k = 0,5`) toglie `p/2` a colpo. Nel tempo
  tolgono la stessa quota.
- `p` dice quanto è pericolosa la zona, `c` quanto quel mostro vale rispetto alla zona: cambiando `p` si muove tutta la
  zona, cambiando `c` un mostro solo.

### Da Agilità a tick

Ai valori qui sotto il tick è quello del gioco; tra un valore e il successivo scende in modo uniforme (`src/ctb.cs`).

| Agilità | 1 | 2 | 3 | 4 | 5 | 7 | 10 | 12 | 15 | 17 | 19 | 23 | 29 | 35 | 44 | 62 | 98 | 170 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Tick | 28 | 26 | 24 | 20 | 16 | 15 | 14 | 13 | 12 | 11 | 10 | 9 | 8 | 7 | 6 | 5 | 4 | 3 |

## Tabella per zona

- Livello massimo: `areaApValues` in `src/patches.cs`.
- Obiettivo `p`: 25% fino a Besaid, 35% a Kilika, 45% a Mi'ihen, poi +2,5% a ogni nuovo livello massimo. Le zone con lo
  stesso livello massimo hanno lo stesso obiettivo; S.S. Liki e Luca stanno a metà tra le zone vicine (30% e 40%).
- "Forza con k = 1": la Forza di un mostro veloce come Wakka con l'obiettivo della zona e `c = 1`.
- "Oggi": i mostri di adesso misurati nella stessa unità.

| Zona | lv max | lv di riferimento | Tidus: Def / HP | Equipaggiamento: HP / danno | HP effettivi senza | HP effettivi | Wakka: Agilità / tick | Obiettivo `p` | Forza con k = 1 | Oggi: % per turno di Wakka (min / mediana / max) |
|---|---|---|---|---|---|---|---|---|---|---|
| Dream Zanarkand | 1 | 0,5 | 24 / 462 | +0,1% / −0,1% | 627 | 628 | 6,6 / 15,2 | **25%** | 16 | — |
| Baaj Temple | 3 | 2 | 25 / 500 | +0,5% / −0,3% | 683 | 688 | 6,9 / 15,1 | **25%** | 17 | — |
| Nave di Cid (Al Bhed) | 3 | 2 | 25 / 500 | +0,5% / −0,3% | 683 | 688 | 6,9 / 15,1 | **25%** | 17 | 13% / 16% / 17% |
| Besaid | 4 | 3,5 | 25 / 538 | +0,9% / −0,6% | 739 | 750 | 7,2 / 14,9 | **25%** | 17 | 12% / 15% / 28% |
| S.S. Liki | 5 | 4,5 | 26 / 562 | +1,1% / −0,7% | 777 | 792 | 7,4 / 14,9 | **30%** | 19 | — |
| Kilika | 10 | 7,5 | 27 / 638 | +1,8% / −1,2% | 894 | 921 | 7,9 / 14,7 | **35%** | 21 | 21% / 34% / 47% |
| Luca | 15 | 12,5 | 29 / 762 | +3,1% / −2,0% | 1.095 | 1.152 | 8,9 / 14,4 | **40%** | 24 | — |
| Mi'ihen | 20 | 17,5 | 31 / 888 | +4,3% / −2,9% | 1.305 | 1.401 | 9,8 / 14,1 | **45%** | 27 | 37% / 44% / 92% |
| Mushroom Rock | 30 | 25 | 34 / 1.075 | +6,1% / −4,1% | 1.638 | 1.813 | 11,2 / 13,4 | **47,5%** | 30 | 32% / 62% / 100% |
| Moonflow | 36 | 33 | 37 / 1.275 | +8,1% / −5,4% | 2.019 | 2.306 | 12,8 / 12,7 | **50%** | 33 | 4% / 63% / 115% |
| Thunder Plains | 46 | 41 | 40 / 1.475 | +10,0% / −6,7% | 2.427 | 2.862 | 14,3 / 12,2 | **52,5%** | 36 | 43% / 56% / 128% |
| Macalania Forest | 54 | 50 | 43 / 1.700 | +12,2% / −8,2% | 2.920 | 3.569 | 16,0 / 11,5 | **55,0%** | 40 | 37% / 55% / 80% |
| Macalania Lake / Temple | 60 | 57 | 46 / 1.875 | +14,0% / −9,3% | 3.330 | 4.184 | 17,3 / 10,8 | **57,5%** | 42 | 60% / 79% / 98% |
| Bikanel | 70 | 65 | 49 / 2.075 | +15,9% / −10,6% | 3.829 | 4.965 | 18,9 / 10,1 | **60%** | 46 | 2% / 79% / 98% |
| Home / Airship | 75 | 72,5 | 52 / 2.262 | +17,8% / −11,8% | 4.327 | 5.780 | 20,3 / 9,7 | **62,5%** | 49 | 93% / 93% / 93% |
| Bevelle | 85 | 80 | 54 / 2.450 | +19,6% / −13,1% | 4.857 | 6.681 | 21,7 / 9,3 | **65%** | 52 | 1% / 38% / 107% |
| Bevelle Temple | 85 | 80 | 54 / 2.450 | +19,6% / −13,1% | 4.857 | 6.681 | 21,7 / 9,3 | **65%** | 52 | 1% / 76% / 130% |
| Calm Lands | 90 | 87,5 | 57 / 2.638 | +21,4% / −14,3% | 5.419 | 7.677 | 23,1 / 9,0 | **67,5%** | 55 | 1% / 66% / 132% |
| Remiem Temple | 100 | 95 | 60 / 2.825 | +23,3% / −15,5% | 6.016 | 8.778 | 24,6 / 8,7 | **70%** | 58 | — |
| Gagazet | 100 | 95 | 60 / 2.825 | +23,3% / −15,5% | 6.016 | 8.778 | 24,6 / 8,7 | **70%** | 58 | 42% / 63% / 142% |
| Zanarkand Ruins | 110 | 105 | 64 / 3.075 | +25,7% / −17,1% | 6.869 | 10.423 | 26,4 / 8,4 | **72,5%** | 62 | 69% / 122% / 174% |
| Zanarkand Dome | 115 | 112,5 | 67 / 3.262 | +27,6% / −18,4% | 7.554 | 11.804 | 27,9 / 8,2 | **75%** | 66 | 0% / 34% / 112% |
| Sin | 130 | 122,5 | 71 / 3.512 | +30,0% / −20,0% | 8.531 | 13.864 | 29,8 / 7,9 | **77,5%** | 70 | — |
| Inside Sin | 130 | 122,5 | 71 / 3.512 | +30,0% / −20,0% | 8.531 | 13.864 | 29,8 / 7,9 | **77,5%** | 70 | 53% / 53% / 157% |
| Omega Ruins | 150 | 140 | 77 / 3.950 | +30,0% / −20,0% | 10.431 | 16.951 | 33,1 / 7,3 | **80%** | 76 | 0% / 84% / 186% |

## Coefficienti dei mostri (`c`)

`c` = danno per turno di Wakka del mostro ÷ `p` della sua zona. Con `c = 1` il mostro vale quanto la zona, con `c = 2`
il doppio. La Forza in `src/MonsterStats.cs` viene da `c` con la formula in alto. Per cambiare un mostro si cambia il suo
`c` e si ricalcola la Forza.

I valori vengono dalla Forza della versione 1.0, tranne quelli in grassetto, decisi a mano il 5/12/2026 (tra parentesi
il valore della 1.0).

### Mostri normali

Mostri fisici (Forza ≥ Magia) delle battaglie casuali. Regole decise a mano: Iron Giant 2,5; Grendel del Gagazet, Land
Worm e YAT-99 del Bevelle Temple 2,0; dalle zone dopo Besaid nessuno sotto 0,6.

| Zona | p | Mostro | Agilità | k | c | Forza |
|---|---|---|---|---|---|---|
| Nave di Cid (Al Bhed) | 25% | Piranha | 7 | 1,00 | 0,68 | 14 |
| Nave di Cid (Al Bhed) | 25% | Piranha | 11 | 0,90 | 0,64 | 13 |
| Nave di Cid (Al Bhed) | 25% | Piranha | 14 | 0,82 | 0,51 | 11 |
| Besaid | 25% | Dingo | 12 | 0,87 | 1,13 | 17 |
| Besaid | 25% | Condor | 13 | 0,85 | 0,99 | 16 |
| Besaid | 25% | Piranha | 7 | 1,00 | 0,62 | 14 |
| Besaid | 25% | Piranha | 11 | 0,90 | 0,58 | 13 |
| Besaid | 25% | Piranha | 14 | 0,83 | 0,46 | 11 |
| Kilika | 35% | Ragora | 10 | 0,95 | 1,33 | 23 |
| Kilika | 35% | Dinonix | 16 | 0,78 | 0,97 | 19 |
| Kilika | 35% | Killer Bee | 10 | 0,95 | **0,60** (0,32) | **17** (13) |
| Mi'ihen | 45% | Dual Horn | 16 | 0,82 | 2,04 | 32 |
| Mi'ihen | 45% | Raldo | 6 | 1,10 | 1,03 | 28 |
| Mi'ihen | 45% | Mi'ihen Fang | 17 | 0,78 | 0,94 | 24 |
| Mi'ihen | 45% | Ipiria | 17 | 0,78 | 0,83 | 23 |
| Mushroom Rock | 47,5% | Dual Horn | 17 | 0,82 | 2,10 | 36 |
| Mushroom Rock | 47,5% | Bunyip | 8 | 1,10 | 1,58 | 36 |
| Mushroom Rock | 47,5% | Ochu | 8 | 1,10 | 1,58 | 36 |
| Mushroom Rock | 47,5% | Raptor | 20 | 0,73 | 1,39 | 30 |
| Mushroom Rock | 47,5% | Garm | 22 | 0,69 | 1,20 | 28 |
| Mushroom Rock | 47,5% | Ipiria | 18 | 0,79 | 0,77 | 25 |
| Mushroom Rock | 47,5% | Simurgh | 24 | 0,66 | 0,72 | 23 |
| Mushroom Rock | 47,5% | Bite Bug | 21 | 0,71 | 0,67 | 23 |
| Moonflow | 50% | Ochu | 18 | 0,82 | 2,30 | 41 |
| Moonflow | 50% | Bunyip | 8 | 1,15 | 1,65 | 41 |
| Moonflow | 50% | Garm | 22 | 0,73 | 1,26 | 32 |
| Moonflow | 50% | Bite Bug | 21 | 0,75 | 0,67 | 26 |
| Thunder Plains | 52,5% | Iron Giant | 30 | 0,64 | **2,50** (3,62) | **42** (48) |
| Thunder Plains | 52,5% | Melusine | 24 | 0,72 | 1,06 | 33 |
| Thunder Plains | 52,5% | Qactuar | 21 | 0,78 | 0,82 | 31 |
| Macalania Forest | 55,0% | Iguion | 28 | 0,71 | 1,46 | 40 |
| Macalania Forest | 55,0% | Murussu | 10 | 1,22 | 1,05 | 43 |
| Macalania Forest | 55,0% | Xiphos | 26 | 0,74 | 0,94 | 35 |
| Macalania Forest | 55,0% | Wasp | 27 | 0,72 | 0,68 | 31 |
| Macalania Lake | 57,5% | Mafdet | 14 | 1,14 | 1,71 | 53 |
| Macalania Lake | 57,5% | Snow Wolf | 32 | 0,69 | 1,05 | 38 |
| Macalania Temple | 57,5% | Mafdet | 14 | 1,14 | 1,71 | 53 |
| Macalania Temple | 57,5% | Snow Wolf | 32 | 0,69 | 1,05 | 38 |
| Bikanel | 60% | Mech Gunner | 10 | 1,39 | 1,64 | 60 |
| Bikanel | 60% | Cactuar | 41 | 0,63 | 1,54 | 45 |
| Bikanel | 60% | Sand Wolf | 39 | 0,65 | 1,48 | 45 |
| Bikanel | 60% | Mech Guard | 17 | 1,09 | 1,14 | 49 |
| Bikanel | 60% | Alcyone | 44 | 0,60 | 0,65 | 33 |
| Home | 62,5% | Dual Horn | 29 | 0,83 | 1,48 | 52 |
| Airship | 62,5% | Dual Horn | 29 | 0,83 | 1,48 | 52 |
| Bevelle | 65% | YKT-63 | 40 | 0,69 | 1,65 | 54 |
| Bevelle | 65% | YAT-99 | 16 | 1,23 | 1,03 | 56 |
| Bevelle | 65% | Octopus | 18 | 1,13 | **0,60** (0,36) | **45** (38) |
| Bevelle | 65% | Sahagin | 32 | 0,80 | **0,60** (0,23) | **40** (29) |
| Bevelle Temple | 65% | YAT-99 | 16 | 1,23 | **2,00** (2,99) | **70** (80) |
| Bevelle Temple | 65% | YKT-63 | 30 | 0,84 | 1,36 | 54 |
| Bevelle Temple | 65% | Cave Iguion | 38 | 0,71 | 1,19 | 49 |
| Bevelle Temple | 65% | Swamp Mafdet | 11 | 1,45 | 1,13 | 61 |
| Calm Lands | 67,5% | Valaha | 44 | 0,67 | 1,96 | 60 |
| Calm Lands | 67,5% | Coeurl | 34 | 0,80 | 1,90 | 63 |
| Calm Lands | 67,5% | Defender | 21 | 1,06 | 1,64 | 66 |
| Calm Lands | 67,5% | Shred | 19 | 1,11 | 1,06 | 58 |
| Calm Lands | 67,5% | Skoll | 53 | 0,61 | 1,03 | 47 |
| Calm Lands | 67,5% | Epaaj | 53 | 0,61 | 1,03 | 47 |
| Calm Lands | 67,5% | Mech Hunter | 15 | 1,34 | 0,98 | 60 |
| Calm Lands | 67,5% | Yowie | 55 | 0,60 | 0,87 | 44 |
| Calm Lands | 67,5% | Mech Scouter | 27 | 0,93 | 0,82 | 50 |
| Calm Lands | 67,5% | Mech Scouter | 27 | 0,93 | 0,82 | 50 |
| Calm Lands | 67,5% | Ogre | 32 | 0,84 | 0,76 | 47 |
| Calm Lands | 67,5% | Nebiros | 42 | 0,69 | **0,60** (0,45) | **41** (37) |
| Gagazet | 70% | Grendel | 62 | 0,57 | **2,00** (3,06) | **61** (70) |
| Gagazet | 70% | Bandersnatch | 64 | 0,57 | 1,50 | 55 |
| Gagazet | 70% | Bashura | 32 | 0,86 | 1,22 | 59 |
| Gagazet | 70% | Mech Defender | 14 | 1,41 | 1,19 | 69 |
| Gagazet | 70% | Splasher | 34 | 0,82 | **0,60** (0,25) | **46** (34) |
| Gagazet | 70% | Grat | 24 | 1,01 | **0,60** (0,56) | **49** (48) |
| Gagazet | 70% | Splasher | 30 | 0,90 | **0,60** (0,43) | **47** (42) |
| Gagazet | 70% | Splasher | 40 | 0,74 | **0,60** (0,13) | **44** (26) |
| Zanarkand Ruins | 72,5% | Grendel | 62 | 0,59 | 2,40 | 70 |
| Zanarkand Ruins | 72,5% | Bashura | 32 | 0,89 | 0,96 | 59 |
| Zanarkand Dome | 75% | Defender Z | 24 | 1,08 | 1,50 | 77 |
| Zanarkand Dome | 75% | YKT-11 | 38 | 0,81 | 0,89 | 59 |
| Inside Sin | 77,5% | Land Worm | 42 | 0,79 | **2,00** (3,06) | **82** (94) |
| Inside Sin | 77,5% | Gemini | 42 | 0,79 | 0,68 | 57 |
| Inside Sin | 77,5% | Gemini | 42 | 0,79 | 0,68 | 57 |
| Omega Ruins | 80% | Mimic | 50 | 0,77 | 2,32 | 92 |
| Omega Ruins | 80% | Halma | 46 | 0,80 | 1,41 | 79 |
| Omega Ruins | 80% | Machea | 78 | 0,62 | 1,22 | 69 |
| Omega Ruins | 80% | Zaurus | 92 | 0,57 | 1,12 | 65 |
| Omega Ruins | 80% | Mimic | 44 | 0,82 | 1,05 | 72 |
| Omega Ruins | 80% | Defender Z | 32 | 1,03 | 1,03 | 77 |
| Omega Ruins | 80% | Gemini | 42 | 0,85 | **0,60** (0,50) | **60** (57) |
| Omega Ruins | 80% | Gemini | 42 | 0,85 | **0,60** (0,50) | **60** (57) |

La piana delle Calm Lands usa righe proprie nella tabella del codice (zona `TestToriyama`), copie di quelle delle Calm
Lands: Nebiros è cambiato in tutte e due.

### Boss

Oggi hanno la Forza della 1.0. (M) = più Magia che Forza: il coefficiente copre solo gli attacchi fisici.

| Zona | p | Mostro | Forza | Magia | Agilità | k | c |
|---|---|---|---|---|---|---|---|
| Dream Zanarkand | 25% | Sinspawn Ammes | 10 | 7 | 11 | 0,89 | 0,44 |
| Baaj Temple | 25% | Geosgaeno (M) | 46 | 56 | 58 | 0,35 | 51,48 |
| Baaj Temple | 25% | Klikk | 19 | 1 | 5 | 1,06 | 1,34 |
| Nave di Cid (Al Bhed) | 25% | Oblitzerator | 23 | 1 | 18 | 0,70 | 3,42 |
| Nave di Cid (Al Bhed) | 25% | Tros | 17 | 1 | 14 | 0,82 | 1,30 |
| Besaid | 25% | Garuda | 17 | 14 | 8 | 0,98 | 1,00 |
| Besaid | 25% | Kimahri | 14 | 11 | 18 | 0,70 | 0,88 |
| S.S. Liki | 30% | Sinspawn Echuilles (M) | 14 | 21 | 6 | 1,04 | 0,47 |
| S.S. Liki | 30% | Sin | 10 | 1 | 7 | 1,01 | 0,26 |
| Kilika | 35% | Lord Ochu (M) | 24 | 32 | 48 | 0,39 | 3,64 |
| Kilika | 35% | Sinspawn Geneaux | 23 | 22 | 17 | 0,75 | 1,70 |
| Luca | 40% | Garuda | 23 | 20 | 13 | 0,88 | 1,01 |
| Mi'ihen | 45% | Chocobo Eater | 37 | 34 | 36 | 0,49 | 5,22 |
| Mushroom Rock | 47,5% | Sinspawn Gui | 42 | 40 | 30 | 0,59 | 4,65 |
| Moonflow | 50% | Extractor | 37 | 30 | 63 | 0,39 | 3,58 |
| Macalania Forest | 55,0% | Spherimorph (M) | 41 | 63 | 37 | 0,59 | 1,89 |
| Macalania Lake | 57,5% | Wendigo | 73 | 2 | 29 | 0,74 | 6,86 |
| Macalania Lake | 57,5% | Crawler (M) | 37 | 73 | 60 | 0,47 | 1,42 |
| Macalania Temple | 57,5% | Anima (M) | 46 | 48 | 120 | 0,34 | 3,74 |
| Macalania Temple | 57,5% | Seymour (M) | 38 | 61 | 96 | 0,37 | 1,94 |
| Bikanel | 60% | Zu (M) | 62 | 79 | 14 | 1,22 | 2,05 |
| Bikanel | 60% | Sandragora | 49 | 2 | 20 | 0,97 | 1,29 |
| Airship | 62,5% | Evrae (M) | 69 | 79 | 34 | 0,74 | 3,85 |
| Bevelle | 65% | Evrae Altana (M) | 65 | 76 | 45 | 0,64 | 3,11 |
| Bevelle | 65% | Seymour Natus | 61 | 44 | 38 | 0,71 | 2,29 |
| Calm Lands | 67,5% | Yojimbo (M) | 56 | 66 | 61 | 0,56 | 1,89 |
| Calm Lands | 67,5% | Defender X | 59 | 9 | 38 | 0,74 | 1,68 |
| Gagazet | 70% | Sanctuary Keeper (M) | 64 | 89 | 64 | 0,57 | 2,37 |
| Gagazet | 70% | Seymour Flux | 52 | 33 | 76 | 0,53 | 1,36 |
| Gagazet | 70% | Biran Ronso (M) | 43 | 67 | 64 | 0,57 | 0,72 |
| Gagazet | 70% | Yenke Ronso (M) | 43 | 67 | 64 | 0,57 | 0,72 |
| Zanarkand Dome | 75% | Spectral Keeper | 62 | 2 | 54 | 0,66 | 1,27 |
| Zanarkand Dome | 75% | Yunalesca (M) | 35 | 67 | 60 | 0,62 | 0,25 |
| Sin | 77,5% | Sin (M) | 52 | 67 | 60 | 0,65 | 0,63 |
| Sin | 77,5% | Sinspawn Genais (M) | 52 | 78 | 50 | 0,72 | 0,57 |
| Sin | 77,5% | Left Fin (M) | 52 | 67 | 40 | 0,82 | 0,50 |
| Sin | 77,5% | Right Fin (M) | 52 | 67 | 40 | 0,82 | 0,50 |
| Sin | 77,5% | Sin (M) | 16 | 67 | 40 | 0,82 | 0,02 |
| Inside Sin | 77,5% | Braska's Final Aeon (M) | 67 | 90 | 88 | 0,54 | 1,61 |
| Inside Sin | 77,5% | Seymour Omnis (M) | 35 | 49 | 80 | 0,57 | 0,22 |
| Inside Sin | 77,5% | Yu Yevon (M) | 16 | 255 | 88 | 0,54 | 0,03 |
| Omega Ruins | 80% | Omega Weapon (M) | 110 | 127 | 76 | 0,63 | 4,87 |
| Omega Ruins | 80% | Ultima Weapon (M) | 86 | 100 | 64 | 0,68 | 2,17 |

### Parti e aiutanti dei boss

Oggi hanno la Forza della 1.0.

| Zona | p | Mostro | Forza | Magia | Agilità | k | c |
|---|---|---|---|---|---|---|---|
| Dream Zanarkand | 25% | Sinscale | 11 | 1 | 10 | 0,92 | 0,49 |
| Dream Zanarkand | 25% | Sinscale | 11 | 1 | 10 | 0,92 | 0,49 |
| S.S. Liki | 30% | Sinscale | 13 | 1 | 14 | 0,83 | 0,50 |
| S.S. Liki | 30% | Sinscale | 15 | 1 | 1 | 1,88 | 0,30 |
| Kilika | 35% | Geneaux's Tentacle | 22 | 1 | 15 | 0,82 | 1,38 |
| Mushroom Rock | 47,5% | Head | 14 | 2 | 45 | 0,44 | 0,30 |
| Mushroom Rock | 47,5% | Arm | 14 | 2 | 1 | 2,09 | 0,06 |
| Macalania Lake | 57,5% | Negator | 17 | 2 | 2 | 2,40 | 0,03 |
| Macalania Temple | 57,5% | Guado Guardian (M) | 22 | 36 | 28 | 0,75 | 0,20 |
| Bevelle | 65% | Mortibody (M) | 45 | 56 | 50 | 0,61 | 1,09 |
| Gagazet | 70% | Mortiorchis (M) | 69 | 89 | 76 | 0,53 | 3,18 |
| Inside Sin | 77,5% | Yu Pagoda (M) | 16 | 44 | 80 | 0,57 | 0,03 |
| Inside Sin | 77,5% | Yu Pagoda (M) | 16 | 44 | 80 | 0,57 | 0,03 |

### Aeon avversari

Quelli di Belgemine e di Isaaru e le Magus Sisters, con i nomi che hanno nella tabella del codice. Oggi hanno la Forza della 1.0.

| Zona | p | Mostro | Forza | Magia | Agilità | k | c |
|---|---|---|---|---|---|---|---|
| Mi'ihen | 45% | Fist (M) | 23 | 36 | 27 | 0,59 | 1,10 |
| Mushroom Rock | 47,5% | Ifrit (M) | 30 | 36 | 18 | 0,79 | 1,29 |
| Moonflow | 50% | Ixion (M) | 22 | 23 | 24 | 0,69 | 0,45 |
| Bevelle Temple | 65% | Sword (M) | 72 | 131 | 54 | 0,58 | 4,61 |
| Bevelle Temple | 65% | Fist (M) | 54 | 72 | 48 | 0,62 | 1,84 |
| Bevelle Temple | 65% | Wing (M) | 52 | 62 | 57 | 0,57 | 1,80 |
| Calm Lands | 67,5% | Shiva (M) | 43 | 60 | 80 | 0,50 | 0,97 |
| Remiem Temple | 70% | Cindy (M) | 100 | 114 | 28 | 0,93 | 5,45 |
| Remiem Temple | 70% | Yojimbo (M) | 71 | 105 | 61 | 0,58 | 3,16 |
| Remiem Temple | 70% | Sandy | 73 | 54 | 46 | 0,67 | 2,94 |
| Remiem Temple | 70% | Anima (M) | 79 | 180 | 28 | 0,93 | 2,69 |
| Remiem Temple | 70% | Sword (M) | 65 | 114 | 38 | 0,76 | 1,84 |
| Remiem Temple | 70% | Fist (M) | 49 | 63 | 34 | 0,82 | 0,74 |
| Remiem Temple | 70% | Ixion (M) | 47 | 69 | 32 | 0,86 | 0,62 |
| Remiem Temple | 70% | Mindy (M) | 45 | 84 | 38 | 0,76 | 0,61 |
| Remiem Temple | 70% | Wing (M) | 43 | 54 | 40 | 0,74 | 0,56 |
| Remiem Temple | 70% | Shiva (M) | 43 | 60 | 40 | 0,74 | 0,56 |

### Lasciati come sono

- **Superboss** (Forza 255, fuori scala): Dark Valefor, Dark Cindy, Dark Sandy, Dark Mindy, Dark Ixion, Dark Shiva, Dark Ifrit, Penance, Right Arm, Left Arm, Dark Yojimbo, Dark Anima, Dark Bahamut.
- **Mostri normali in scontri obbligati, oggetti e segnaposto**: Tanker, Sahagin, Crane, Phlegyas, Kimahri Weapon, Dingo, Water Flan, Condor, Ragora, Vouivre, Worker, Sahagin Chief, Raldo, Belgemine, Bunyip, ???, Cid, Magic Urn, Gate Lock, Isaaru, Sinscale, Mira, Koma Inu, Circle, Mortiphasm, (no name), Cindy, Sandy, Mindy, Nishida.
- **Mostri con Agilità 1–2 delle battaglie casuali**: Rifle, Fire Rifle, Magic Urn, `???`.
- **Mostri magici** (Magia > Forza) delle battaglie casuali: la loro Magia è nella sezione "Magia". E tutta l'Arena.

## Magia

Stesso metodo della Forza, per le magie dei mostri (danno magico contro la Difesa Magica). Livello di riferimento,
equipaggiamento, `p`, `k` e Wakka sono gli stessi. Cambiano la Difesa Magica di Tidus e la formula del danno, che dipende
anche dal `power` della magia.

| Cosa | Formula |
|---|---|
| Difesa Magica di Tidus | `8 + 0,5 × lv`, mai sotto 20 |
| HP effettivi magici | `HP × (1 + 0,30 × g) / ( 0.9875^Difesa Magica × (1 − 0,20 × g) )` |
| Danno grezzo di una magia (Difesa Magica 0) | `(Mag²/6 + power) × power/4` |
| Danno grezzo di un colpo | `c × p × k × HP effettivi magici` |
| **Magia del mostro** | `√( 6 × (4 × c × p × k × HP effettivi magici / power − power) )` |

- `power` è quello della magia più forte del mostro tra quelle che fanno danno: è la sua magia di riferimento, e `c` è
  misurato su quella. Le altre magie dello stesso mostro fanno danno quasi in proporzione al loro `power`.
- Un mostro ha una sola Magia per tutte le sue magie: non si può regolare una magia senza muovere le altre. Per farlo
  bisogna cambiare il `power` della magia, che però vale per tutti i mostri che la usano.
- Una magia fa danno anche con Magia 0: almeno `power²/4` (36 con power 12, 144 con 24, 441 con 42, 900 con 60). Nelle
  prime zone le magie forti superano l'obiettivo da sole.
- Power delle magie comuni: Fire, Blizzard, Thunder, Water 12; le versioni -ra 24; le versioni -ga 42; Flare 60.

### Tabella per zona (magia)

- "Magia con k = 1": la Magia di un mostro veloce come Wakka con l'obiettivo della zona e `c = 1`, per una magia di
  power 12, 24, 42 e 60. `—` = quella magia supera l'obiettivo anche con Magia 0.
- "Oggi": i mostri magici (Magia > Forza) delle battaglie casuali, con la loro magia di riferimento.

| Zona | lv di riferimento | Tidus: MDef / HP | HP effettivi magici senza | HP effettivi magici | Obiettivo `p` | Magia con k = 1: power 12 / 24 / 42 / 60 | Oggi: % per turno di Wakka (min / mediana / max) |
|---|---|---|---|---|---|---|---|
| Dream Zanarkand | 0,5 | 20 / 462 | 595 | 596 | **25%** | 15 / 2 / — / — | — |
| Baaj Temple / Nave di Cid (Al Bhed) | 2 | 20 / 500 | 643 | 648 | **25%** | 16 / 4 / — / — | — |
| Besaid | 3,5 | 20 / 538 | 691 | 701 | **25%** | 17 / 6 / — / — | 35% / 35% / 35% |
| S.S. Liki | 4,5 | 20 / 562 | 723 | 737 | **30%** | 19 / 9 / — / — | — |
| Kilika | 7,5 | 20 / 638 | 820 | 845 | **35%** | 23 / 12 / — / — | 39% / 39% / 39% |
| Luca | 12,5 | 20 / 762 | 981 | 1.032 | **40%** | 27 / 16 / — / — | — |
| Mi'ihen | 17,5 | 20 / 888 | 1.141 | 1.225 | **45%** | 32 / 20 / 8 / — | 36% / 56% / 82% |
| Mushroom Rock | 25 | 20 / 1.075 | 1.391 | 1.539 | **47,5%** | 37 / 24 / 13 / — | 36% / 65% / 83% |
| Moonflow | 33 | 24 / 1.275 | 1.735 | 1.982 | **50%** | 44 / 29 / 18 / 6 | 35% / 56% / 58% |
| Thunder Plains | 41 | 28 / 1.475 | 2.111 | 2.490 | **52,5%** | 50 / 34 / 22 / 13 | 45% / 63% / 132% |
| Macalania Forest | 50 | 33 / 1.700 | 2.575 | 3.147 | **55,0%** | 58 / 40 / 27 / 18 | 111% / 112% / 113% |
| Macalania Lake / Temple | 57 | 36 / 1.875 | 2.968 | 3.729 | **57,5%** | 65 / 45 / 31 / 22 | 50% / 65% / 66% |
| Bikanel | 65 | 40 / 2.075 | 3.454 | 4.479 | **60%** | 73 / 50 / 36 / 27 | 120% / 152% / 185% |
| Home | 72,5 | 44 / 2.262 | 3.947 | 5.272 | **62,5%** | 81 / 56 / 40 / 31 | 18% / 78% / 111% |
| Airship | 72,5 | 44 / 2.262 | 3.947 | 5.272 | **62,5%** | 81 / 56 / 40 / 31 | 18% / 35% / 51% |
| Bevelle | 80 | 48 / 2.450 | 4.481 | 6.164 | **65%** | 89 / 62 / 45 / 35 | 59% / 83% / 105% |
| Bevelle Temple | 80 | 48 / 2.450 | 4.481 | 6.164 | **65%** | 89 / 62 / 45 / 35 | 52% / 64% / 81% |
| Calm Lands | 87,5 | 52 / 2.638 | 5.057 | 7.164 | **67,5%** | 98 / 68 / 50 / 40 | 25% / 54% / 101% |
| Remiem Temple | 95 | 56 / 2.825 | 5.678 | 8.284 | **70%** | 107 / 75 / 55 / 44 | — |
| Gagazet | 95 | 56 / 2.825 | 5.678 | 8.284 | **70%** | 107 / 75 / 55 / 44 | 43% / 101% / 138% |
| Zanarkand Ruins | 105 | 60 / 3.075 | 6.582 | 9.986 | **72,5%** | 120 / 84 / 62 / 50 | 73% / 88% / 111% |
| Zanarkand Dome | 112,5 | 64 / 3.262 | 7.321 | 11.438 | **75%** | 131 / 92 / 68 / 55 | 33% / 41% / 49% |
| Sin | 122,5 | 69 / 3.512 | 8.393 | 13.639 | **77,5%** | 145 / 102 / 76 / 62 | — |
| Inside Sin | 122,5 | 69 / 3.512 | 8.393 | 13.639 | **77,5%** | 145 / 102 / 76 / 62 | 38% / 55% / 264% |
| Omega Ruins | 140 | 78 / 3.950 | 10.537 | 17.122 | **80%** | 165 / 116 / 87 / 72 | 38% / 84% / 115% |

### Coefficienti magici dei mostri normali

Mostri delle battaglie casuali con almeno una magia che fa danno. Valori dalla Magia della versione 1.0: nessuno è
stato cambiato. (F) = ha più Forza che Magia: è già nella lista dei mostri fisici con il suo `c` fisico.

| Zona | p | Mostro | Magia di riferimento | power | Agilità | k | c | Magia |
|---|---|---|---|---|---|---|---|---|
| Besaid | 25% | Water Flan | Water | 12 | 6 | 1,04 | 1,41 | 21 |
| Kilika | 35% | Yellow Element | Thunder | 12 | 6 | 1,06 | 1,12 | 25 |
| Mi'ihen | 45% | Vouivre | Breath | 18 | 8 | 1,04 | 1,83 | 36 |
| Mi'ihen | 45% | Bomb | Fire | 12 | 14 | 0,88 | 1,27 | 34 |
| Mi'ihen | 45% | White Element | Blizzard | 12 | 6 | 1,10 | 1,25 | 38 |
| Mi'ihen | 45% | Floating Eye | Gaze | 12 | 13 | 0,90 | 1,04 | 31 |
| Mi'ihen | 45% | Thunder Flan | Thunder | 12 | 8 | 1,04 | 0,79 | 29 |
| Mushroom Rock | 47,5% | Vouivre | Breath | 18 | 8 | 1,10 | 1,75 | 42 |
| Mushroom Rock | 47,5% | Funguar | Fire | 12 | 6 | 1,16 | 1,64 | 52 |
| Mushroom Rock | 47,5% | Lamashtu | Breath | 18 | 8 | 1,10 | 1,60 | 40 |
| Mushroom Rock | 47,5% | Gandarewa | Thunder | 12 | 13 | 0,95 | 1,58 | 46 |
| Mushroom Rock | 47,5% | Red Element | Fire | 12 | 8 | 1,10 | 1,36 | 46 |
| Mushroom Rock | 47,5% | Bomb | Fire | 12 | 15 | 0,90 | 1,27 | 40 |
| Mushroom Rock | 47,5% | Floating Eye | Gaze | 12 | 14 | 0,92 | 1,01 | 36 |
| Mushroom Rock | 47,5% | Snow Flan | Blizzard | 12 | 10 | 1,05 | 0,99 | 38 |
| Mushroom Rock | 47,5% | Thunder Flan | Thunder | 12 | 8 | 1,10 | 0,77 | 34 |
| Moonflow | 50% | Funguar | Fire | 12 | 6 | 1,22 | 1,15 | 52 |
| Moonflow | 50% | Gandarewa | Thunder | 12 | 13 | 0,99 | 1,11 | 46 |
| Moonflow | 50% | Snow Flan | Blizzard | 12 | 10 | 1,10 | 0,70 | 38 |
| Thunder Plains | 52,5% | Kusariqqu | Breath | 18 | 10 | 1,14 | 2,51 | 70 |
| Thunder Plains | 52,5% | Gold Element | Thunder | 12 | 10 | 1,14 | 1,39 | 64 |
| Thunder Plains | 52,5% | Larva | Thundara | 24 | 14 | 1,01 | 1,21 | 38 |
| Thunder Plains | 52,5% | Aerouge | Thundara | 24 | 15 | 0,98 | 0,91 | 32 |
| Thunder Plains | 52,5% | Buer | Gaze | 12 | 17 | 0,90 | 0,85 | 44 |
| Macalania Forest | 55,0% | Chimera | Megiddo Flame | 35 | 14 | 1,07 | 2,05 | 49 |
| Macalania Forest | 55,0% | Blue Element | Watera | 24 | 14 | 1,07 | 2,02 | 60 |
| Macalania Lake | 57,5% | Evil Eye | Gaze | 12 | 24 | 0,82 | 1,16 | 63 |
| Macalania Lake | 57,5% | Ice Flan | Blizzara | 24 | 14 | 1,14 | 1,12 | 51 |
| Macalania Lake | 57,5% | Guado Guardian | Blizzara / Thundara | 24 | 32 | 0,69 | 0,88 | 34 |
| Macalania Temple | 57,5% | Evil Eye | Gaze | 12 | 24 | 0,82 | 1,16 | 63 |
| Macalania Temple | 57,5% | Ice Flan | Blizzara | 24 | 14 | 1,14 | 1,12 | 51 |
| Macalania Temple | 57,5% | Guado Guardian | Blizzara / Thundara | 24 | 32 | 0,69 | 0,88 | 34 |
| Bikanel | 60% | Mushussu | Breath | 19 | 15 | 1,19 | 3,08 | 111 |
| Bikanel | 60% | Sand Worm | Earthquake | 28 | 14 | 1,22 | 2,00 | 74 |
| Home | 62,5% | Chimera | Megiddo Flame | 35 | 17 | 1,14 | 1,78 | 66 |
| Home | 62,5% | Guado Guardian | Fira | 24 | 34 | 0,74 | 1,69 | 63 |
| Home | 62,5% | Evil Eye | Gaze | 12 | 29 | 0,83 | 0,81 | 66 |
| Home | 62,5% | Bomb | Fire | 12 | 19 | 1,03 | 0,29 | 44 |
| Airship | 62,5% | Evil Eye | Gaze | 12 | 29 | 0,83 | 0,81 | 66 |
| Airship | 62,5% | Bomb | Fire | 12 | 19 | 1,03 | 0,29 | 44 |
| Bevelle | 65% | Remora | Maelstrom | 32 | 20 | 1,05 | 1,62 | 70 |
| Bevelle | 65% | Phlegyas | Sonic Wave | 14 | 22 | 0,99 | 1,28 | 93 |
| Bevelle | 65% | Warrior Monk | Flamethrower | 22 | 31 | 0,82 | 0,91 | 56 |
| Bevelle | 65% | YAT-99 (F) | All | 16 | 16 | 1,23 | 0,38 | 52 |
| Bevelle Temple | 65% | Maze Larva | Watera | 24 | 25 | 0,93 | 1,24 | 67 |
| Bevelle Temple | 65% | Sahagin | Water Spurt | 22 | 27 | 0,89 | 1,18 | 67 |
| Bevelle Temple | 65% | Bat Eye | Gaze | 12 | 29 | 0,86 | 0,99 | 82 |
| Bevelle Temple | 65% | Warrior Monk | Flamethrower | 22 | 31 | 0,82 | 0,91 | 56 |
| Bevelle Temple | 65% | Aqua Flan | Watera | 24 | 16 | 1,23 | 0,81 | 62 |
| Bevelle Temple | 65% | YAT-99 (F) | All | 16 | 16 | 1,23 | 0,57 | 64 |
| Calm Lands | 67,5% | Chimera Brain | Thundaga | 42 | 27 | 0,93 | 1,50 | 60 |
| Calm Lands | 67,5% | Imp | Thundaga | 42 | 46 | 0,66 | 1,36 | 47 |
| Calm Lands | 67,5% | Nidhogg | Breath | 19 | 19 | 1,11 | 1,32 | 94 |
| Calm Lands | 67,5% | Ghost | Fira e altre 3 | 24 | 27 | 0,93 | 0,89 | 62 |
| Calm Lands | 67,5% | Coeurl (F) | Blizzara / Thundara | 24 | 34 | 0,80 | 0,82 | 55 |
| Calm Lands | 67,5% | Anacondaur | Sonic Tail | 17 | 30 | 0,87 | 0,70 | 64 |
| Calm Lands | 67,5% | Dark Element | Fira e altre 3 | 24 | 21 | 1,06 | 0,64 | 56 |
| Calm Lands | 67,5% | Valaha (F) | Flame Ball | 19 | 44 | 0,67 | 0,40 | 39 |
| Calm Lands | 67,5% | Flame Flan | Firaga | 42 | 11 | 1,50 | 0,39 | 37 |
| Calm Lands | 67,5% | Thorn | Fira | 24 | 15 | 1,34 | 0,36 | 47 |
| Gagazet | 70% | Dark Flan | Flare | 60 | 22 | 1,06 | 1,98 | 67 |
| Gagazet | 70% | Achelous | Sonic Wave | 14 | 40 | 0,74 | 1,85 | 116 |
| Gagazet | 70% | Behemoth | Thundara | 24 | 46 | 0,67 | 1,76 | 82 |
| Gagazet | 70% | Nidhogg | Breath | 19 | 20 | 1,12 | 1,52 | 111 |
| Gagazet | 70% | Imp | Thundaga | 42 | 48 | 0,66 | 1,50 | 55 |
| Gagazet | 70% | Ahriman | Ultrasonics | 18 | 48 | 0,66 | 1,40 | 84 |
| Gagazet | 70% | Maelspike | Maelstrom | 32 | 28 | 0,93 | 1,36 | 73 |
| Gagazet | 70% | Mandragora | Earthquake | 22 | 26 | 0,97 | 1,31 | 89 |
| Gagazet | 70% | Mech Leader | Electrocute | 32 | 38 | 0,76 | 1,22 | 62 |
| Gagazet | 70% | Grenade | Fira | 24 | 34 | 0,82 | 0,62 | 53 |
| Zanarkand Ruins | 72,5% | Dark Flan | Flare | 60 | 22 | 1,10 | 1,53 | 67 |
| Zanarkand Ruins | 72,5% | Behemoth | Thundara | 24 | 46 | 0,70 | 1,36 | 82 |
| Zanarkand Ruins | 72,5% | Ahriman | Ultrasonics | 18 | 48 | 0,69 | 1,08 | 84 |
| Zanarkand Ruins | 72,5% | Mandragora | Earthquake | 22 | 26 | 1,01 | 1,01 | 89 |
| Zanarkand Dome | 75% | Fallen Monk | Flamethrower | 22 | 33 | 0,90 | 0,65 | 73 |
| Zanarkand Dome | 75% | YAT-97 | All | 16 | 18 | 1,28 | 0,43 | 84 |
| Inside Sin | 77,5% | Behemoth King | Flare | 60 | 54 | 0,69 | 3,41 | 98 |
| Inside Sin | 77,5% | Varuna | Firaga e altre 3 | 42 | 52 | 0,71 | 1,71 | 84 |
| Inside Sin | 77,5% | Barbatos | Mortar | 28 | 56 | 0,68 | 0,90 | 73 |
| Inside Sin | 77,5% | Land Worm (F) | Earthquake | 28 | 42 | 0,79 | 0,71 | 70 |
| Inside Sin | 77,5% | Wraith | Firaga e altre 3 | 42 | 50 | 0,72 | 0,70 | 53 |
| Inside Sin | 77,5% | Ahriman | Ultrasonics | 18 | 48 | 0,73 | 0,69 | 84 |
| Inside Sin | 77,5% | Adamantoise | Breath | 34 | 30 | 1,00 | 0,67 | 69 |
| Inside Sin | 77,5% | Exoray | Firaga | 42 | 28 | 1,04 | 0,49 | 53 |
| Omega Ruins | 80% | Spirit | Thundaga | 42 | 48 | 0,79 | 1,44 | 93 |
| Omega Ruins | 80% | Master Coeurl | Blizzaga / Thundaga | 42 | 56 | 0,73 | 1,28 | 84 |
| Omega Ruins | 80% | Varuna | Firaga e altre 3 | 42 | 52 | 0,76 | 1,23 | 84 |
| Omega Ruins | 80% | Black Element | Flare | 60 | 40 | 0,88 | 1,18 | 73 |
| Omega Ruins | 80% | Puroboros | Firaga | 42 | 56 | 0,73 | 0,93 | 71 |
| Omega Ruins | 80% | Floating Death | Ultrasonics | 18 | 66 | 0,67 | 0,91 | 105 |
| Omega Ruins | 80% | Wraith | Firaga e altre 3 | 42 | 50 | 0,77 | 0,50 | 53 |
| Omega Ruins | 80% | Adamantoise | Breath | 34 | 30 | 1,07 | 0,48 | 69 |

Tra i mostri magici (senza gli (F)) il `c` va da 0,29 a 3,41, mediana 1,16.

### Coefficienti magici di boss, parti e aeon

La magia più forte tra quelle che lo script del mostro può usare. Per un boss spesso è la mossa speciale di una fase,
non quella che usa di solito.

| Zona | p | Mostro | Magia di riferimento | power | Magia | Agilità | k | c |
|---|---|---|---|---|---|---|---|---|
| S.S. Liki | 30% | Sinspawn Echuilles | Blender | 10 | 21 | 6 | 1,04 | 0,91 |
| Kilika | 35% | Lord Ochu | Water | 12 | 32 | 48 | 0,39 | 4,71 |
| Kilika | 35% | Sinspawn Geneaux | Sigh / Venom | 16 | 22 | 17 | 0,75 | 1,75 |
| Mi'ihen | 45% | Fist (aeon) | Hellfire | 70 | 36 | 27 | 0,59 | 15,31 |
| Mi'ihen | 45% | Chocobo Eater | Blizzard | 12 | 34 | 36 | 0,49 | 2,27 |
| Mushroom Rock | 47,5% | Ifrit (aeon) | Hellfire | 70 | 36 | 18 | 0,79 | 8,72 |
| Mushroom Rock | 47,5% | Sinspawn Gui | Venom | 24 | 40 | 30 | 0,59 | 4,07 |
| Moonflow | 50% | Ixion (aeon) | Thor’s Hammer | 40 | 23 | 24 | 0,69 | 1,87 |
| Moonflow | 50% | Extractor | Aqua Shooter | 16 | 30 | 63 | 0,39 | 1,72 |
| Macalania Forest | 55,0% | Spherimorph | Blizzard e altre 3 | 16 | 63 | 37 | 0,59 | 2,66 |
| Macalania Lake | 57,5% | Crawler | Mana Beam | 36 | 73 | 60 | 0,47 | 8,22 |
| Macalania Temple | 57,5% | Seymour | Blizzaga e altre 3 | 42 | 61 | 96 | 0,37 | 8,66 |
| Macalania Temple | 57,5% | Guado Guardian (parte) | Blizzard / Thunder | 12 | 36 | 28 | 0,75 | 0,42 |
| Airship | 62,5% | Evrae | Poison Breath | 36 | 79 | 34 | 0,74 | 3,97 |
| Bevelle | 65% | Seymour Natus | Flare | 60 | 44 | 38 | 0,71 | 2,00 |
| Bevelle | 65% | Evrae Altana | Stone Gaze | 16 | 76 | 45 | 0,64 | 1,53 |
| Bevelle | 65% | Mortibody (parte) | Blizzard e altre 3 | 16 | 56 | 50 | 0,61 | 0,88 |
| Bevelle Temple | 65% | Sword (aeon) | Mega Flare | 44 | 131 | 54 | 0,58 | 13,66 |
| Bevelle Temple | 65% | Fist (aeon) | Hellfire | 70 | 72 | 48 | 0,62 | 6,58 |
| Bevelle Temple | 65% | Wing (aeon) | Energy Blast | 40 | 62 | 57 | 0,57 | 3,00 |
| Calm Lands | 67,5% | Shiva (aeon) | Blizzaga | 42 | 60 | 80 | 0,50 | 2,78 |
| Remiem Temple | 70% | Cindy (aeon) | Holy | 100 | 114 | 28 | 0,93 | 10,46 |
| Remiem Temple | 70% | Sword (aeon) | Mega Flare | 44 | 114 | 38 | 0,76 | 5,50 |
| Remiem Temple | 70% | Anima (aeon) | Pain | 20 | 180 | 28 | 0,93 | 5,00 |
| Remiem Temple | 70% | Mindy (aeon) | Ultima | 70 | 84 | 38 | 0,76 | 4,93 |
| Remiem Temple | 70% | Fist (aeon) | Hellfire | 70 | 63 | 34 | 0,82 | 2,69 |
| Remiem Temple | 70% | Ixion (aeon) | Thor’s Hammer | 40 | 69 | 32 | 0,86 | 1,68 |
| Remiem Temple | 70% | Shiva (aeon) | Blizzaga | 42 | 60 | 40 | 0,74 | 1,58 |
| Remiem Temple | 70% | Wing (aeon) | Energy Blast | 40 | 54 | 40 | 0,74 | 1,23 |
| Gagazet | 70% | Sanctuary Keeper | Mana Breath | 48 | 89 | 64 | 0,57 | 5,01 |
| Gagazet | 70% | Seymour Flux | Flare | 80 | 33 | 76 | 0,53 | 1,71 |
| Gagazet | 70% | Yenke Ronso | Fire Breath / Aqua Breath | 16 | 67 | 64 | 0,57 | 0,93 |
| Gagazet | 70% | Biran Ronso | Thunder / Blizzard | 12 | 67 | 64 | 0,57 | 0,70 |
| Zanarkand Dome | 75% | Yunalesca | Mind Blast | 16 | 67 | 60 | 0,62 | 0,57 |
| Sin | 77,5% | Sinspawn Genais | Waterga | 42 | 78 | 50 | 0,72 | 1,46 |
| Sin | 77,5% | Sin | Gaze | 50 | 67 | 60 | 0,65 | 1,45 |
| Sin | 77,5% | Sin | Fire e altre 3 | 16 | 67 | 40 | 0,82 | 0,35 |
| Inside Sin | 77,5% | Yu Yevon | Ultima | 70 | 255 | 88 | 0,54 | 33,23 |
| Inside Sin | 77,5% | Seymour Omnis | Ultima | 64 | 49 | 80 | 0,57 | 1,23 |
| Inside Sin | 77,5% | Braska's Final Aeon | Jecht Beam | 8 | 90 | 88 | 0,54 | 0,47 |
| Inside Sin | 77,5% | Yu Pagoda (parte) | Curse | 16 | 44 | 80 | 0,57 | 0,22 |
| Inside Sin | 77,5% | Yu Pagoda (parte) | Curse | 16 | 44 | 80 | 0,57 | 0,22 |
| Omega Ruins | 80% | Omega Weapon | Ultima | 70 | 127 | 76 | 0,63 | 5,59 |
| Omega Ruins | 80% | Ultima Weapon | Holy | 100 | 100 | 64 | 0,68 | 4,77 |

### Magia > Forza ma nessuna magia che fa danno

Mostri delle battaglie casuali con più Magia che Forza, ma senza magie che fanno danno nella loro lista: la loro Magia
non decide il danno. Garuda, Basilisk, Zu, Warrior Monk (la variante con il fucile), Malboro, Tonberry, Fallen Monk (la variante con il fucile), Great Malboro, Demonolith, Master Tonberry, Mimic.

### Come sono fatti i numeri (magia)

- **Formula del danno**: letta dal codice del gioco (FFX.exe 0x389DB2, formula 3). La mod applica la Difesa Magica
  del party come `0.9875^Difesa Magica`, come per la Difesa (`src/patches.cs`).
- **Difesa Magica di Tidus**: stesso percorso della Difesa. Base 20; il primo nodo arriva al livello 29, per questo
  la retta ha un minimo a 20. Errore massimo 4 punti (5% sugli HP effettivi). Oltre il livello 96 è estrapolazione.
- **Magie dei mostri**: dallo script AI dentro il file di ogni mostro: i comandi che lo script esegue, con power e
  formula dalle tabelle dei comandi della mod. Contano solo le magie con formula 3 e power sopra 0. Lo script dice
  quali magie un mostro può usare; quanto spesso e in quali condizioni non è stato letto.
- Il file di ogni mostro ha anche una lista di comandi, ma non è affidabile: per Black Element è vuota, e ad altri
  dà magie che lo script non usa mai (Ultrasonics a Floating Eye, Buer ed Evil Eye; Earthquake a Ochu).
- **Non contati**: Shell, Focus, le difese elementali e i Nul, le magie che colpiscono tutto il party, il rank delle
  magie (Flare ha rank 5: dopo, il mostro aspetta di più), i danni in % degli HP (Demi) e le altre formule.
- Tutto calcolato leggendo i file, non giocando.

## Come sono fatti i numeri

- **Livello di riferimento**: due zone con lo stesso livello massimo hanno lo stesso livello di riferimento (per
  esempio Macalania Lake e Temple: tra 54 e 60).
- **Tidus**: la griglia Expert della mod, da dove parte a Haste → Slow → Slowga → Hastega → Quick Hit, per la strada più
  corta con i lock chiusi. Sono 96 livelli (1 livello per nodo) e attiva ogni nodo di Difesa e di HP che incontra.
  Stat base della mod: Difesa 26, HP 520.
- **Wakka**: stesso metodo, da dove parte a tutte le sue abilità fino a Triple Foul (91 livelli). Agilità base 7.
  È il personaggio con la rapidità nel mezzo: tra il 91% e il 95% della media del party.
- **Rette**: adattate ai livelli del percorso e arrotondate. Sugli HP effettivi di Tidus senza equipaggiamento l'errore
  è al massimo del 10% a ogni livello massimo di zona (fino al 25% prima del livello 10); sul tick di Wakka al massimo
  dell'8%.
- **Oltre la fine dei percorsi** (dal livello 91–96) è estrapolazione: le rette suppongono lo stesso ritmo di crescita.
- **Equipaggiamento**: è un'ipotesi, non una misura. La crescita uniforme con il livello segue i tier dei drop
  (`src/GearDrops.cs`), che salgono in modo quasi regolare da 0 a Besaid a 4 dentro Sin.
- **Oggi**: i mostri delle battaglie casuali in `src/MonsterStats.cs`, solo fisici (Forza ≥ Magia), solo attacco
  normale (potenza 16). Il minimo vicino allo 0% viene da mostri con Agilità 1–2 (Rifle, Fire Rifle, Magic Urn, `???`).
- **Non contati**: Protect, Cheer, Haste e Slow, variazione casuale ±6%, critici, deviazioni dal percorso, attacchi
  con potenza diversa da 16 o con un rank diverso da quello di un attacco normale.
- **Gli HP del percorso sono più bassi di quelli di una partita vera**: a livello 90 il percorso dà 2.720 HP senza
  equipaggiamento; nel save a livello 88 Tidus ne aveva 4.312, per le deviazioni verso i nodi HP. La Difesa invece
  coincide (62 contro 60).
- Tutto calcolato leggendo i file della mod, non giocando.
