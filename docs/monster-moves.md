# Mosse dei mostri che fanno danno

Ogni mossa che lo script AI di un mostro può usare e che toglie HP, con la formula del gioco che ne decide il danno.
I dati completi, una riga per zona, mostro e mossa, sono in `monster-moves.csv`.

- **Mosse**: i comandi che lo script dentro il file di ogni mostro esegue. Dice quali mosse un mostro può usare, non
  quanto spesso né in quali condizioni.
- **Formula e power**: dalle tabelle dei comandi della mod (`command.bin`, `monmagic1.bin`, `monmagic2.bin`).
- **Danno**: un colpo su Tidus al livello di riferimento della zona, con l'equipaggiamento del benchmark (vedi
  `tidus-benchmark.md`). Forza, Magia e Agilità dei mostri da `src/MonsterStats.cs`.
- **% HP**: la quota degli HP di Tidus tolta da un uso della mossa, con tutti i colpi su di lui.
- **c**: quella quota per turno di Wakka, divisa per l'obiettivo `p` della zona.
- Fuori le mosse che lo script usa solo su un mostro del suo lato (per esempio Mortibsorption su Seymour, i Guided
  Missiles di Cid su Evrae). Resta Flare di Seymour Flux: lo lancia su se stesso con Reflect e arriva sul party.
- Solo le zone della storia: niente Arena. Tutto letto dai file, non visto in gioco.

## Formule di danno

Lette nel codice del gioco (FFX.exe 0x389BF0). Ogni comando ha una formula e un `power`. Le formule da 1 a 4 hanno
anche la variazione casuale ±6%. Su ogni danno agli HP la mod applica poi il moltiplicatore degli elite e le abilità
dell'equipaggiamento (Damage Taken).

| Formula | Danno | Scala con | Difesa del bersaglio | Mosse dei mostri | Esempi |
|---|---|---|---|---|---|
| 1 | `(Str³/32 + 30) × power/16` | Forza del mostro | Difesa | 388 | Spines, Attack, KO Punch, Stone Punch, GNAW… |
| 2 | `(Str³/32 + 30) × power/16` | Forza del mostro | nessuna | 9 | Gastric Juice, Double Reaper, Full-Auto |
| 3 | `(Mag²/6 + power) × power/4` | Magia del mostro | Difesa Magica | 283 | Water, Energy Ray, Sonic Wave, Blender, Thunder… |
| 4 | `(Mag²/6 + power) × power/4` | Magia del mostro | nessuna | 8 | Camisade, Razzia, Aqua Breath, Flame Ball, Oblivion |
| 5 | `HP attuali × power/16` | HP attuali del bersaglio | nessuna | 23 | Demi, Half HP, Earthquake, Thwack, RUSH… |
| 6 | `power × 50` | niente | nessuna | 13 | Self-Destruct, 1000 Needles, 10000 Needles, Voodoo, Zanmato |
| 7 | `(Mag + power)/2 × power` (cura) | Magia | — | — | — |
| 8 | `HP massimi × power/16` | HP massimi del bersaglio | nessuna | 9 | Mega-Graviton, Tera-Graviton, Attack, Absorb, Giga-Graviton |
| 9 | `power × 50`, con la variazione casuale ±6% | niente | nessuna | 2 | Desperado, Photon Wings |
| 10 | `MP massimi × power/16` | MP massimi del bersaglio | nessuna | — | — |
| 11 | un valore del turno del bersaglio `× power/16` | turno del bersaglio | nessuna | — | — |
| 12 | `MP attuali × power/16` | MP attuali del bersaglio | nessuna | — | — |
| 13 | l'attesa del bersaglio `× power/16` (Haste, Slow, Delay) | turno del bersaglio | nessuna | — | — |
| 14 | `(Str³/32 + 30) × power/16`, senza variazione casuale | Forza del mostro | nessuna | — | — |
| 15 | `(Mag³/32 + 30) × power/16`; la mod la dimezza sul party | Magia del mostro | nessuna | 19 | Energy Blast, Delta Attack, Thor’s Hammer, Pain, Diamond Dust… |
| 16 | `HP massimi di chi la usa × power/10` | HP massimi di chi la usa | nessuna | 1 | Regurgitate |
| 17 | `(Str³/32 + 30) × power/16 × (HP% + 10)/110`: più forte a HP pieni | Forza e HP di chi la usa | nessuna | — | — |
| 18 | `(Str³/32 + 30) × power/16 × (MP% + 10)/110` | Forza e MP di chi la usa | nessuna | — | — |
| 19 | `(Str³/32 + 30) × power/16 × (130 − HP%)/60`: più forte a HP bassi | Forza e HP di chi la usa | nessuna | — | — |
| 20 | `(Mag³/32 + 30) × power/16`, senza variazione casuale | Magia del mostro | nessuna | — | — |
| 21 | un valore globale `/ 10` (non so quale) | un contatore del gioco | nessuna | — | — |
| 22 | `uccisioni del personaggio colpito × power` | nemici uccisi dal bersaglio | nessuna | 2 | Karma |
| 23 | `power × 9999` | niente | nessuna | — | — |

- "Mosse dei mostri" conta le righe del csv (zona × mostro × mossa) che usano quella formula.
- Formule 1 e 3 sul party: la mod usa `× 0.9875^Difesa` al posto della riduzione del gioco. Le altre formule non
  leggono nessuna difesa.
- Le formule 17, 18 e 19 nel csv sono calcolate con chi le usa a HP e MP pieni.

## Mosse che non scalano né con Forza né con Magia

Il danno non dipende dalle stat del mostro: cambiare Forza o Magia non le muove. Si regolano solo dal `power` del
comando (o cambiando formula).

| Mossa | Formula | power | Danno | Mostro | Zona | % HP di Tidus | c |
|---|---|---|---|---|---|---|---|
| 1000 Needles | 6 | 20 | 1.000 fisso | Qactuar | Thunder Plains | 57% | 1,41 |
| 10000 Needles | 6 | 200 | 10.000 fisso | Cactuar | Bikanel | 372% | 9,85 |
| Desperado | 9 | 10 | 500 fisso (±6%) | Mortibody (boss part) | Bevelle | 15% | 0,38 |
| Photon Wings | 9 | 20 | 1.000 fisso (±6%) | Sanctuary Keeper (boss) | Gagazet | 24% | 0,61 |
| Self-Destruct | 6 | 12 | 600 fisso | Bomb | Mi'ihen | 63% | 1,60 |
| Self-Destruct | 6 | 12 | 600 fisso | Bomb | Mushroom Rock | 50% | 1,18 |
| Self-Destruct | 6 | 20 | 1.000 fisso | Bomb | Home | 33% | 0,51 |
| Self-Destruct | 6 | 20 | 1.000 fisso | Bomb | Airship | 33% | 0,51 |
| Self-Destruct | 6 | 12 | 600 fisso | Grenade | Gagazet | 15% | 0,25 |
| Self-Destruct | 6 | 50 | 2.500 fisso | Puroboros | Omega Ruins | 39% | 0,67 |
| Voodoo | 6 | 200 | 10.000 fisso | Tonberry | Calm Lands | 268% | 4,27 |
| Voodoo | 6 | 200 | 10.000 fisso | Master Tonberry | Omega Ruins | 156% | 2,29 |
| Zanmato | 6 | 200 | 10.000 fisso | Yojimbo (boss) | Calm Lands | 268% | 7,04 |
| Zanmato | 6 | 200 | 10.000 fisso | Yojimbo (aeon) | Remiem Temple | 243% | 5,99 |
| Zanmato | 6 | 200 | 10.000 fisso | (no name) (scripted) | Inside Sin | 175% | — |
| Blast Punch | 5 | 8 | 50% degli HP attuali | Defender X (boss) | Calm Lands | 43% | 0,86 |
| Blast Punch | 5 | 8 | 50% degli HP attuali | Defender Z | Zanarkand Dome | 41% | 0,50 |
| Blast Punch | 5 | 8 | 50% degli HP attuali | Defender Z | Omega Ruins | 40% | 0,49 |
| Demi | 5 | 4 | 25% degli HP attuali | Sinspawn Ammes (boss) | Dream Zanarkand | 25% | 1,13 |
| Demi | 5 | 4 | 25% degli HP attuali | Sinspawn Gui (boss) | Mushroom Rock | 24% | 0,86 |
| Demi | 5 | 4 | 25% degli HP attuali | Anima (aeon) | Remiem Temple | 21% | 0,32 |
| Demi | 5 | 4 | 25% degli HP attuali | Cindy (aeon) | Remiem Temple | 21% | 0,32 |
| Demi | 5 | 4 | 25% degli HP attuali | Dark Flan | Gagazet | 21% | 0,29 |
| Demi | 5 | 4 | 25% degli HP attuali | Dark Flan | Zanarkand Ruins | 21% | 0,26 |
| Demi | 5 | 4 | 25% degli HP attuali | Varuna | Inside Sin | 20% | 0,37 |
| Demi | 5 | 4 | 25% degli HP attuali | Black Element | Omega Ruins | 20% | 0,28 |
| Demi | 5 | 4 | 25% degli HP attuali | Varuna | Omega Ruins | 20% | 0,33 |
| Demi | 5 | 4 | 25% degli HP attuali | Omega Weapon (boss) | Omega Ruins | 20% | 0,40 |
| Earthquake | 5 | 8 | 50% degli HP attuali | Lord Ochu (boss) | Kilika | 49% | 3,59 |
| Gravija | 5 | 12 | 75% degli HP attuali | Left Fin (boss) | Sin | 60% | 0,95 |
| Gravija | 5 | 12 | 75% degli HP attuali | Right Fin (boss) | Sin | 60% | 0,95 |
| Gravija | 5 | 12 | 75% degli HP attuali | Sin (boss) | Sin | 60% | 0,95 |
| Gravija | 5 | 12 | 75% degli HP attuali | Yu Yevon (boss) | Inside Sin | 60% | 1,42 |
| Half HP | 5 | 8 | 50% degli HP attuali | Geosgaeno (boss) | Baaj Temple | 50% | 5,75 |
| Press | 5 | 8 | 50% degli HP attuali | Spherimorph (boss) | Macalania Forest | 46% | 1,42 |
| RUSH | 5 | 4 | 25% degli HP attuali | Chimera | Macalania Forest | 23% | 0,39 |
| RUSH | 5 | 4 | 25% degli HP attuali | Chimera | Home | 22% | 0,31 |
| Thwack | 5 | 3 | 18,8% degli HP attuali | Chocobo Eater (boss) | Mi'ihen | 18% | 0,83 |
| Absorb | 8 | 8 | 50% degli HP massimi | Spectral Keeper (boss) | Zanarkand Dome | 41% | 0,82 |
| Absorb | 8 | 8 | 50% degli HP massimi | Yunalesca (boss) | Zanarkand Dome | 41% | 0,87 |
| Attack | 8 | 16 | 100% degli HP massimi | Circle (scripted) | Zanarkand Dome | 82% | — |
| Giga-Graviton | 8 | 16 | 100% degli HP massimi | Sin (boss) | Sin | 80% | 1,59 |
| Mega-Graviton | 8 | 7 | 43,8% degli HP massimi | Dark Cindy (superboss) | Mushroom Rock | 42% | 4,90 |
| Mega-Graviton | 8 | 7 | 43,8% degli HP massimi | Dark Mindy (superboss) | Mushroom Rock | 42% | 4,90 |
| Mega-Graviton | 8 | 7 | 43,8% degli HP massimi | Dark Sandy (superboss) | Mushroom Rock | 42% | 4,90 |
| Mega-Graviton | 8 | 7 | 43,8% degli HP massimi | Dark Anima (superboss) | Gagazet | 37% | 1,92 |
| Tera-Graviton | 8 | 12 | 75% degli HP massimi | Left Arm (superboss) | Airship | 66% | 4,25 |
| Regurgitate | 16 | 10 | 49.150 (HP massimi del mostro × 1,0) | Geosgaeno (boss) | Baaj Temple | 9.750% | 1.124,71 |
| Karma | 22 | 10 | uccisioni × 10 | Tonberry | Calm Lands | — | — |
| Karma | 22 | 10 | uccisioni × 10 | Master Tonberry | Omega Ruins | — | — |

## Tutte le mosse

Una riga per comando. "Usata da" elenca i mostri (nelle zone della storia) il cui script la esegue.

| Mossa | Comando | Formula | Tipo | power | Colpi | Rank | Elemento | Usata da |
|---|---|---|---|---|---|---|---|---|
| Aerospark | 0x60D8 | 1 | Str vs Def | 16 | 1 | 3 | — | (no name) |
| Aerospark | 0x4064 | 1 | Str vs Def | 22 | 1 | 3 | — | Ixion |
| Aerospark | 0x4110 | 1 | Str vs Def | 40 | 1 | 3 | — | Dark Ixion |
| Aerospark | 0x4116 | 1 | Str vs Def | 40 | 1 | 3 | — | Dark Ixion |
| Assault | 0x603D | 1 | Str vs Def | 16 | 1 | 3 | — | Sinscale |
| Assault | 0x60AA | 1 | Str vs Def | 32 | 1 | 3 | — | Crawler |
| Attack | 0x405C | 1 | Str vs Def | 8 | 1 | 3 | — | Wing |
| Attack | 0x4000 | 1 | Str vs Def | 16 | 1 | 3 | — | Piranha, Condor, Dingo, Garuda, Phlegyas, Dinonix e altri 34 |
| Attack | 0x4026 | 1 | Str vs Def | 16 | 1 | 3 | — | Iron Giant, Gemini |
| Attack | 0x4036 | 1 | Str vs Def | 16 | 1 | 3 | — | Ochu, Mandragora |
| Attack | 0x4055 | 1 | Str vs Def | 16 | 1 | 3 | — | Epaaj, Machea |
| Attack | 0x407F | 1 | Str vs Def | 16 | 1 | 3 | — | Fist, Iguion, Wendigo, Mech Guard, Mech Gunner, Mushussu e altri 33 |
| Attack | 0x4097 | 1 | Str vs Def | 16 | 1 | 3 | — | Garuda, Condor, Zu |
| Attack | 0x4098 | 1 | Str vs Def | 16 | 1 | 3 | — | Simurgh, Alcyone |
| Attack | 0x409A | 1 | Str vs Def | 16 | 1 | 3 | — | Raldo, Vouivre, Bunyip, Lamashtu, Kusariqqu, Murussu e altri 1 |
| Attack | 0x409B | 1 | Str vs Def | 16 | 1 | 3 | — | Mushussu, Nidhogg, Shred, Halma |
| Attack | 0x409C | 1 | Str vs Def | 16 | 1 | 3 | — | Raldo |
| Attack | 0x409E | 1 | Str vs Def | 16 | 1 | 3 | — | Dingo, Mi'ihen Fang, Garm, Snow Wolf, Sand Wolf |
| Attack | 0x409F | 1 | Str vs Def | 16 | 1 | 3 | — | Skoll, Bandersnatch |
| Attack | 0x40A0 | 1 | Str vs Def | 16 | 1 | 3 | — | Dinonix, Ipiria, Raptor, Melusine |
| Attack | 0x40A1 | 1 | Str vs Def | 16 | 1 | 3 | — | Iguion, Yowie, Zaurus |
| Attack | 0x40A7 | 1 | Str vs Def | 16 | 1 | 3 | — | Splasher |
| Attack | 0x40AE | 1 | Str vs Def | 16 | 1 | 3 | — | Anima |
| Attack | 0x40DF | 1 | Str vs Def | 16 | 1 | 3 | — | Zu |
| Attack | 0x40EC | 1 | Str vs Def | 16 | 1 | 3 | — | Defender X |
| Attack | 0x40EE | 1 | Str vs Def | 16 | 1 | 3 | — | Octopus |
| Attack | 0x410F | 1 | Str vs Def | 16 | 1 | 3 | — | Dark Ifrit, Dark Bahamut, Master Tonberry, Omega Weapon |
| Attack | 0x4114 | 1 | Str vs Def | 16 | 1 | 3 | — | Dark Ixion |
| Attack | 0x4115 | 1 | Str vs Def | 16 | 1 | 3 | — | Dark Ixion |
| Attack | 0x4119 | 1 | Str vs Def | 16 | 1 | 1 | — | Dark Shiva |
| Attack | 0x411C | 1 | Str vs Def | 16 | 1 | 3 | — | Dark Anima |
| Attack | 0x6000 | 1 | Str vs Def | 16 | 1 | 3 | — | Sinscale, Klikk, Sahagin, Tros, Kimahri, Geneaux's Tentacle e altri 10 |
| Attack | 0x4062 | 1 | Str vs Def | 20 | 1 | 3 | — | Dark Valefor, Fist, Wendigo, Octopus, Ogre, Tonberry e altri 3 |
| Attack | 0x4080 | 1 | Str vs Def | 24 | 1 | 3 | — | Wendigo, Ogre, Bashura |
| Attack | 0x604E | 1 | Str vs Def | 24 | 1 | 3 | — | Spectral Keeper |
| Attack | 0x4127 | 1 | Str vs Def | 36 | 1 | 3 | — | Dark Sandy, Right Arm |
| Attack All | 0x6047 | 1 | Str vs Def | 32 | 1 | 3 | — | Spectral Keeper |
| Berserk Tail | 0x6045 | 1 | Str vs Def | 16 | 1 | 3 | — | Spectral Keeper |
| Blade Blitz | 0x6089 | 1 | Str vs Def | 16 | 1 | 3 | — | Braska's Final Aeon |
| Blades | 0x4050 | 1 | Str vs Def | 36 | 1 | 3 | — | Epaaj, Machea |
| Blind Ball | 0x600E | 1 | Str vs Def | 10 | 1 | 3 | — | Oblitzerator |
| Blitzball Rush | 0x600C | 1 | Str vs Def | 4 | 10 | 3 | — | Oblitzerator |
| Body Splash | 0x406C | 1 | Str vs Def | 13 | 1 | 3 | — | Barbatos |
| Bulldoze | 0x60A5 | 1 | Str vs Def | 16 | 1 | 3 | — | Biran Ronso, Yenke Ronso |
| Camisade | 0x30E5 | 1 | Str vs Def | 21 | 1 | 5 | — | Cindy |
| Camisade | 0x40DB | 1 | Str vs Def | 21 | 1 | 3 | — | Cindy |
| Claw | 0x4072 | 1 | Str vs Def | 16 | 1 | 3 | — | Demonolith |
| Crawl | 0x401A | 1 | Str vs Def | 10 | 1 | 3 | — | Zu |
| Cross Cleave | 0x6074 | 1 | Str vs Def | 52 | 1 | 3 | — | Seymour Flux |
| Daigoro | 0x410B | 1 | Str vs Def | 8 | 1 | 3 | — | Sinscale |
| Daigoro | 0x40B1 | 1 | Str vs Def | 20 | 1 | 3 | — | Koma Inu |
| Delta Attack | 0x40DD | 1 | Str vs Def | 10 | 6 | 3 | — | Cindy |
| Depth Charges | 0x6025 | 1 | Str vs Def | 16 | 1 | 3 | — | Extractor |
| Dispelling Slap | 0x607C | 1 | Str vs Def | 16 | 1 | 0 | — | Yunalesca |
| Doze Ball | 0x600D | 1 | Str vs Def | 7 | 1 | 3 | — | Oblitzerator |
| Drain Touch | 0x605C | 1 | Str vs Def | 16 | 1 | 3 | — | Sinspawn Echuilles |
| Earthquake | 0x4068 | 1 | Str vs Def | 12 | 1 | 3 | — | Adamantoise |
| Extra 44 | 0x412B | 1 | Str vs Def | 36 | 1 | 3 | — | Dark Cindy, Left Arm |
| Fist of Fury | 0x601B | 1 | Str vs Def | 32 | 1 | 3 | — | Chocobo Eater |
| GNAW | 0x4052 | 1 | Str vs Def | 16 | 1 | 3 | — | Piranha |
| GNAW | 0x40A8 | 1 | Str vs Def | 16 | 1 | 3 | — | Splasher |
| Gatling Gun | 0x6022 | 1 | Str vs Def | 4 | 8 | 3 | — | Crawler |
| Gore | 0x4024 | 1 | Str vs Def | 25 | 1 | 3 | — | Dual Horn, Valaha, Grendel |
| Haymaker | 0x4035 | 1 | Str vs Def | 30 | 1 | 3 | — | Defender, Defender X, Defender Z |
| Heave | 0x4066 | 1 | Str vs Def | 28 | 1 | 3 | — | Behemoth, Behemoth King |
| Heavenly Strike | 0x60DA | 1 | Str vs Def | 17 | 1 | 3 | — | (no name) |
| Heavenly Strike | 0x4095 | 1 | Str vs Def | 30 | 1 | 3 | — | Shiva |
| Heavenly Strike | 0x40AC | 1 | Str vs Def | 30 | 1 | 3 | — | Shiva |
| Heavenly Strike | 0x4117 | 1 | Str vs Def | 32 | 1 | 2 | — | Dark Shiva |
| Hellbiter | 0x6080 | 1 | Str vs Def | 16 | 1 | 3 | — | Yunalesca |
| Hellbiter | 0x60D1 | 1 | Str vs Def | 16 | 1 | 3 | — | Yunalesca |
| Immolation | 0x411F | 1 | Str vs Def | 32 | 1 | 3 | — | Penance |
| Impulse | 0x411B | 1 | Str vs Def | 8 | 1 | 3 | — | Dark Bahamut |
| Impulse | 0x60DC | 1 | Str vs Def | 16 | 1 | 3 | — | (no name) |
| Impulse | 0x40AD | 1 | Str vs Def | 25 | 1 | 3 | — | Sword |
| Jecht Bomber | 0x6087 | 1 | Str vs Def | 24 | 1 | 3 | — | Braska's Final Aeon |
| Jecht Bomber | 0x60C8 | 1 | Str vs Def | 24 | 1 | 3 | — | Braska's Final Aeon |
| Jump | 0x3068 | 1 | Str vs Def | 32 | 1 | 3 | — | Kimahri |
| KO Punch | 0x6033 | 1 | Str vs Def | 16 | 1 | 3 | — | Geosgaeno |
| Kozuka | 0x60E0 | 1 | Str vs Def | 14 | 1 | 3 | — | (no name) |
| Kozuka | 0x4082 | 1 | Str vs Def | 16 | 1 | 3 | — | Yojimbo |
| Kozuka | 0x4107 | 1 | Str vs Def | 16 | 1 | 3 | — | Dark Yojimbo |
| Lance of Atrophy | 0x6078 | 1 | Str vs Def | 16 | 1 | 3 | — | Seymour Flux |
| Leaping Swing | 0x4028 | 1 | Str vs Def | 25 | 1 | 3 | — | Gemini |
| Left-Arm Strike | 0x60C6 | 1 | Str vs Def | 16 | 1 | 3 | — | Braska's Final Aeon |
| Left-Arm Strike 2 | 0x60C7 | 1 | Str vs Def | 16 | 1 | 3 | — | Braska's Final Aeon |
| Meteor | 0x4069 | 1 | Str vs Def | 45 | 1 | 3 | — | Behemoth King |
| Meteor Strike | 0x60D6 | 1 | Str vs Def | 17 | 1 | 3 | — | (no name) |
| Munch | 0x4056 | 1 | Str vs Def | 32 | 1 | 3 | — | Great Malboro |
| Mute Ball | 0x600F | 1 | Str vs Def | 7 | 1 | 3 | — | Oblitzerator |
| Nautilus Charge | 0x605A | 1 | Str vs Def | 48 | 1 | 3 | — | Tros |
| Obliteration | 0x4120 | 1 | Str vs Def | 24 | 1 | 3 | — | Penance |
| Oblivion | 0x60DF | 1 | Str vs Def | 4 | 16 | 3 | — | Anima, (no name) |
| Passado | 0x40DC | 1 | Str vs Def | 2 | 15 | 3 | — | Mindy |
| Passado | 0x60E5 | 1 | Str vs Def | 2 | 15 | 3 | — | Mindy |
| Passado | 0x4102 | 1 | Str vs Def | 4 | 15 | 3 | — | Dark Mindy |
| Poison Claw | 0x6034 | 1 | Str vs Def | 16 | 1 | 3 | — | Lord Ochu |
| Poison Dart | 0x400D | 1 | Str vs Def | 16 | 1 | 3 | — | Killer Bee, Bite Bug, Wasp, Nebiros |
| RUSH | 0x4043 | 1 | Str vs Def | 16 | 1 | 3 | fire | Bomb, Ifrit, Grenade, Puroboros |
| Ram | 0x6092 | 1 | Str vs Def | 28 | 1 | 3 | — | Left Fin, Right Fin |
| Razzia | 0x30E7 | 1 | Str vs Def | 21 | 1 | 5 | — | Sandy |
| Razzia | 0x40DA | 1 | Str vs Def | 21 | 1 | 3 | — | Sandy |
| Reaper | 0x4027 | 1 | Str vs Def | 13 | 1 | 3 | — | Iron Giant, Gemini |
| Rifle | 0x4011 | 1 | Str vs Def | 16 | 1 | 3 | — | Warrior Monk |
| Rifle | 0x4012 | 1 | Str vs Def | 16 | 1 | 3 | — | Fallen Monk |
| Rush | 0x4030 | 1 | Str vs Def | 24 | 1 | 3 | — | Remora, Maelspike |
| Seed Burst | 0x4004 | 1 | Str vs Def | 9 | 1 | 3 | — | Sandragora, Grat |
| Seed Cannon | 0x4003 | 1 | Str vs Def | 16 | 1 | 3 | — | Ragora, Grat |
| Self-Destruct | 0x4009 | 1 | Str vs Def | 30 | 1 | 3 | — | Splasher |
| Shattering Claw | 0x6076 | 1 | Str vs Def | 16 | 1 | 3 | — | Mortibody |
| Single | 0x401F | 1 | Str vs Def | 16 | 1 | 3 | — | YAT-99, YAT-97 |
| Smack | 0x6093 | 1 | Str vs Def | 34 | 1 | 3 | — | Left Fin, Right Fin |
| Sonic Boom | 0x400C | 1 | Str vs Def | 8 | 1 | 3 | — | Garuda |
| Sonic Boom | 0x601E | 1 | Str vs Def | 12 | 1 | 3 | — | Garuda |
| Sonic Boom | 0x4016 | 1 | Str vs Def | 13 | 1 | 3 | — | Zu |
| Sonic Wings | 0x405D | 1 | Str vs Def | 8 | 1 | 3 | — | Dark Valefor, Wing |
| Sonic Wings | 0x60D3 | 1 | Str vs Def | 16 | 1 | 3 | — | (no name) |
| Spines | 0x600A | 1 | Str vs Def | 40 | 1 | 3 | — | Sinscale |
| Staccato | 0x6006 | 1 | Str vs Def | 16 | 1 | 3 | — | Sinspawn Geneaux |
| Stone Punch | 0x6032 | 1 | Str vs Def | 16 | 1 | 3 | — | Geosgaeno |
| Swooping Scythe | 0x605B | 1 | Str vs Def | 8 | 1 | 3 | — | Evrae |
| Tail | 0x406A | 1 | Str vs Def | 23 | 1 | 3 | — | Behemoth King |
| Tail Sweep | 0x6044 | 1 | Str vs Def | 12 | 1 | 3 | — | Sanctuary Keeper |
| Tentacles | 0x6016 | 1 | Str vs Def | 24 | 1 | 3 | — | Tros |
| Thrashing | 0x6098 | 1 | Str vs Def | 32 | 1 | 3 | — | Sinspawn Genais |
| Triumphant Grasp | 0x6085 | 1 | Str vs Def | 12 | 2 | 3 | — | Braska's Final Aeon |
| Triumphant Grasp | 0x60C9 | 1 | Str vs Def | 14 | 2 | 3 | — | Braska's Final Aeon |
| Ultimate Jecht Shot | 0x6086 | 1 | Str vs Def | 22 | 1 | 3 | — | Braska's Final Aeon |
| Wakizashi | 0x60E1 | 1 | Str vs Def | 14 | 1 | 3 | — | (no name) |
| Wakizashi | 0x4083 | 1 | Str vs Def | 28 | 1 | 3 | — | Yojimbo |
| Wakizashi | 0x4109 | 1 | Str vs Def | 28 | 1 | 3 | — | Dark Yojimbo |
| Zanmato | 0x410A | 1 | Str vs Def | 250 | 1 | 3 | — | Dark Yojimbo |
| Double Reaper | 0x4058 | 2 | Str, no Def | 32 | 1 | 3 | — | Gemini |
| Full-Auto | 0x4057 | 2 | Str, no Def | 10 | 1 | 3 | — | Great Malboro |
| Gastric Juice | 0x4054 | 2 | Str, no Def | 16 | 1 | 3 | — | Malboro, Great Malboro |
| All | 0x4020 | 3 | Mag vs MDef | 16 | 1 | 3 | — | YAT-99, YAT-97 |
| Aqua Breath | 0x60A3 | 3 | Mag vs MDef | 16 | 1 | 3 | water | Yenke Ronso |
| Aqua Shooter | 0x6024 | 3 | Mag vs MDef | 16 | 1 | 3 | water | Extractor |
| Blender | 0x600B | 3 | Mag vs MDef | 10 | 1 | 3 | water | Sinspawn Echuilles |
| Blizzaga | 0x304A | 3 | Mag vs MDef | 42 | 1 | 3 | ice | Seymour, Shiva, Mindy, Varuna, Wraith, Seymour Omnis e altri 1 |
| Blizzara | 0x3046 | 3 | Mag vs MDef | 24 | 1 | 3 | ice | Guado Guardian, Ice Flan, Seymour, Coeurl, Dark Element, Ghost e altri 4 |
| Blizzard | 0x3041 | 3 | Mag vs MDef | 12 | 1 | 3 | ice | White Element, Chocobo Eater, Snow Flan, Spherimorph, Guado Guardian, Biran Ronso |
| Blizzard | 0x603A | 3 | Mag vs MDef | 16 | 1 | 3 | ice | Spherimorph, Mortibody, Sin |
| Breath | 0x401B | 3 | Mag vs MDef | 18 | 1 | 3 | fire | Vouivre |
| Breath | 0x401C | 3 | Mag vs MDef | 18 | 1 | 3 | ice | Lamashtu |
| Breath | 0x401D | 3 | Mag vs MDef | 18 | 1 | 3 | thunder | Kusariqqu |
| Breath | 0x401E | 3 | Mag vs MDef | 19 | 1 | 3 | fire | Mushussu, Nidhogg |
| Breath | 0x406B | 3 | Mag vs MDef | 34 | 1 | 3 | fire | Adamantoise |
| Command 182 | 0x60AC | 3 | Mag vs MDef | 36 | 1 | 3 | fire | Seymour, Seymour Natus |
| Command 184 | 0x60AE | 3 | Mag vs MDef | 36 | 1 | 3 | ice | Seymour, Seymour Natus |
| Command 186 | 0x60B0 | 3 | Mag vs MDef | 36 | 1 | 3 | thunder | Seymour, Seymour Natus |
| Command 188 | 0x60B2 | 3 | Mag vs MDef | 36 | 1 | 3 | water | Seymour, Seymour Natus |
| Core Energy | 0x4022 | 3 | Mag vs MDef | 44 | 1 | 3 | — | Omega Weapon, Ultima Weapon |
| Curse | 0x607B | 3 | Mag vs MDef | 16 | 1 | 3 | — | Yu Pagoda |
| Diamond Dust | 0x4096 | 3 | Mag vs MDef | 40 | 1 | 3 | ice | Shiva |
| Drain | 0x3050 | 3 | Mag vs MDef | 20 | 1 | 2 | — | Coeurl, Dark Element, Cindy, Dark Flan, Master Coeurl |
| Earthquake | 0x402A | 3 | Mag vs MDef | 22 | 1 | 3 | — | Mandragora |
| Earthquake | 0x4008 | 3 | Mag vs MDef | 28 | 1 | 3 | — | Sand Worm, Land Worm |
| Electrocute | 0x4029 | 3 | Mag vs MDef | 32 | 1 | 3 | thunder | Mech Leader |
| Emblem of Fate | 0x403A | 3 | Mag vs MDef | 34 | 1 | 3 | — | Varuna |
| Energy Blast | 0x40A6 | 3 | Mag vs MDef | 40 | 1 | 3 | — | Wing |
| Energy Ray | 0x403D | 3 | Mag vs MDef | 26 | 1 | 3 | — | Dark Valefor, Wing |
| Fira | 0x3045 | 3 | Mag vs MDef | 24 | 1 | 3 | fire | Fist, Ifrit, Seymour, Guado Guardian, Dark Element, Ghost e altri 5 |
| Firaga | 0x3049 | 3 | Mag vs MDef | 42 | 1 | 3 | fire | Seymour, Flame Flan, Mindy, Exoray, Varuna, Wraith e altri 2 |
| Fire | 0x3042 | 3 | Mag vs MDef | 12 | 1 | 3 | fire | Bomb, Funguar, Red Element, Spherimorph |
| Fire | 0x6039 | 3 | Mag vs MDef | 16 | 1 | 3 | fire | Spherimorph, Mortibody, Sin |
| Fire Breath | 0x60A2 | 3 | Mag vs MDef | 16 | 1 | 3 | fire | Yenke Ronso |
| Flame Ball | 0x4046 | 3 | Mag vs MDef | 19 | 1 | 3 | fire | Valaha |
| Flamethrower | 0x4013 | 3 | Mag vs MDef | 22 | 1 | 3 | fire | Warrior Monk, Fallen Monk |
| Flare | 0x3052 | 3 | Mag vs MDef | 60 | 1 | 5 | — | Seymour Natus, Mindy, Dark Flan, Behemoth King, Black Element |
| Flare | 0x6079 | 3 | Mag vs MDef | 80 | 1 | 3 | — | Seymour Flux |
| Gaze | 0x400A | 3 | Mag vs MDef | 12 | 1 | 3 | — | Floating Eye, Buer, Bat Eye |
| Gaze | 0x4099 | 3 | Mag vs MDef | 12 | 1 | 3 | — | Evil Eye, Ahriman, Floating Death |
| Gaze | 0x609D | 3 | Mag vs MDef | 20 | 1 | 3 | — | Sin |
| Gaze | 0x609E | 3 | Mag vs MDef | 20 | 1 | 3 | — | Sin |
| Gaze | 0x609F | 3 | Mag vs MDef | 20 | 1 | 3 | — | Sin |
| Gaze | 0x60A0 | 3 | Mag vs MDef | 50 | 1 | 3 | — | Sin |
| Hellfire | 0x405E | 3 | Mag vs MDef | 70 | 1 | 3 | fire | Fist, Ifrit |
| Hellfire | 0x40E6 | 3 | Mag vs MDef | 70 | 1 | 3 | fire | Fist |
| Holy | 0x303F | 3 | Mag vs MDef | 100 | 1 | 4 | holy | Cindy, Ultima Weapon |
| Jecht Beam | 0x6084 | 3 | Mag vs MDef | 8 | 1 | 3 | — | Braska's Final Aeon |
| Jecht Beam | 0x608A | 3 | Mag vs MDef | 8 | 1 | 3 | — | Braska's Final Aeon |
| Maelstrom | 0x402F | 3 | Mag vs MDef | 32 | 1 | 3 | — | Remora, Maelspike |
| Mana Beam | 0x6021 | 3 | Mag vs MDef | 36 | 1 | 3 | — | Crawler |
| Mana Breath | 0x6043 | 3 | Mag vs MDef | 48 | 1 | 3 | — | Sanctuary Keeper |
| Mega Flare | 0x405F | 3 | Mag vs MDef | 44 | 1 | 3 | — | Sword |
| Megiddo Flame | 0x404E | 3 | Mag vs MDef | 35 | 1 | 3 | fire | Chimera, Chimera Brain |
| Meteor Strike | 0x4089 | 3 | Mag vs MDef | 28 | 1 | 3 | — | Fist |
| Mind Blast | 0x6081 | 3 | Mag vs MDef | 16 | 1 | 3 | — | Yunalesca |
| Mind Blast | 0x60F6 | 3 | Mag vs MDef | 16 | 1 | 3 | — | Yunalesca |
| Mortar | 0x406D | 3 | Mag vs MDef | 28 | 1 | 3 | — | Barbatos |
| Multi-Blizzara | 0x60AD | 3 | Mag vs MDef | 36 | 1 | 3 | ice | Seymour, Seymour Natus |
| Multi-Fira | 0x60AB | 3 | Mag vs MDef | 36 | 1 | 3 | fire | Seymour, Seymour Natus |
| Multi-Thundara | 0x60AF | 3 | Mag vs MDef | 36 | 1 | 3 | thunder | Seymour, Seymour Natus |
| Multi-Watera | 0x60B1 | 3 | Mag vs MDef | 36 | 1 | 3 | water | Seymour, Seymour Natus |
| Nova | 0x4067 | 3 | Mag vs MDef | 60 | 1 | 3 | — | Omega Weapon |
| Oblivion | 0x40B0 | 3 | Mag vs MDef | 6 | 16 | 3 | — | Anima |
| Pain | 0x40AF | 3 | Mag vs MDef | 20 | 1 | 3 | — | Anima |
| Photon Spray | 0x6063 | 3 | Mag vs MDef | 3 | 8 | 3 | — | Evrae |
| Photon Spray | 0x604B | 3 | Mag vs MDef | 4 | 8 | 3 | — | Evrae Altana |
| Photon Spray | 0x606B | 3 | Mag vs MDef | 4 | 8 | 3 | — | Evrae Altana |
| Poison Breath | 0x6061 | 3 | Mag vs MDef | 36 | 1 | 3 | — | Evrae |
| Poison Mist | 0x4051 | 3 | Mag vs MDef | 12 | 1 | 3 | — | Spirit |
| Self-Destruct | 0x40E9 | 3 | Mag vs MDef | 50 | 1 | 3 | — | Magic Urn |
| Shimmering Rain | 0x4023 | 3 | Mag vs MDef | 30 | 1 | 3 | — | Omega Weapon, Ultima Weapon |
| Sigh | 0x6004 | 3 | Mag vs MDef | 16 | 1 | 3 | — | Sinspawn Geneaux |
| Sigh | 0x6096 | 3 | Mag vs MDef | 24 | 1 | 3 | — | Sinspawn Genais |
| Sonic Tail | 0x4039 | 3 | Mag vs MDef | 17 | 1 | 3 | — | Anacondaur |
| Sonic Wave | 0x4021 | 3 | Mag vs MDef | 14 | 1 | 3 | — | Phlegyas, Achelous |
| Stone Gaze | 0x604C | 3 | Mag vs MDef | 16 | 1 | 3 | — | Evrae Altana |
| Thor’s Hammer | 0x4065 | 3 | Mag vs MDef | 40 | 1 | 3 | thunder | Ixion |
| Thor’s Hammer | 0x40E7 | 3 | Mag vs MDef | 40 | 1 | 3 | thunder | Ixion |
| Thundaga | 0x304B | 3 | Mag vs MDef | 42 | 1 | 3 | thunder | Seymour, Chimera Brain, Imp, Mindy, Behemoth King, Varuna e altri 4 |
| Thundaja | 0x4113 | 3 | Mag vs MDef | 200 | 1 | 3 | — | Dark Ixion |
| Thundara | 0x3047 | 3 | Mag vs MDef | 24 | 1 | 3 | thunder | Aerouge, Larva, Chimera, Guado Guardian, Seymour, Chimera Brain e altri 8 |
| Thunder | 0x3043 | 3 | Mag vs MDef | 12 | 1 | 3 | thunder | Yellow Element, Thunder Flan, Gandarewa, Sinspawn Gui, Gold Element, Spherimorph e altri 2 |
| Thunder | 0x603B | 3 | Mag vs MDef | 16 | 1 | 3 | thunder | Spherimorph, Mortibody, Sin |
| Total Annihilation | 0x6075 | 3 | Mag vs MDef | 44 | 5 | 3 | — | Seymour Flux |
| Ultima | 0x60F0 | 3 | Mag vs MDef | 64 | 1 | 3 | — | Seymour Omnis |
| Ultima | 0x3053 | 3 | Mag vs MDef | 70 | 1 | 6 | — | Mindy, Yu Yevon, Omega Weapon |
| Ultrasonics | 0x400B | 3 | Mag vs MDef | 18 | 1 | 3 | — | Ahriman, Floating Death |
| Venom | 0x6005 | 3 | Mag vs MDef | 16 | 1 | 3 | — | Sinspawn Geneaux |
| Venom | 0x6031 | 3 | Mag vs MDef | 24 | 1 | 3 | — | Sinspawn Gui |
| Venom | 0x6097 | 3 | Mag vs MDef | 32 | 1 | 3 | — | Sinspawn Genais |
| Water | 0x3044 | 3 | Mag vs MDef | 12 | 1 | 3 | water | Water Flan, Lord Ochu, Sinspawn Geneaux, Spherimorph |
| Water | 0x603C | 3 | Mag vs MDef | 16 | 1 | 3 | water | Spherimorph, Mortibody, Sin |
| Water Spurt | 0x4015 | 3 | Mag vs MDef | 22 | 1 | 3 | water | Sahagin |
| Watera | 0x3048 | 3 | Mag vs MDef | 24 | 1 | 3 | water | Blue Element, Seymour, Aqua Flan, Maze Larva, Dark Element, Ghost e altri 3 |
| Waterga | 0x304C | 3 | Mag vs MDef | 42 | 1 | 3 | water | Seymour, Mindy, Sinspawn Genais, Varuna, Wraith, Seymour Omnis |
| Wrong! | 0x4087 | 3 | Mag vs MDef | 30 | 1 | 3 | — | Magic Urn |
| Aqua Breath | 0x404D | 4 | Mag, no MDef | 17 | 1 | 3 | water | Chimera, Chimera Brain |
| Camisade | 0x4101 | 4 | Mag, no MDef | 100 | 1 | 3 | — | Dark Cindy |
| Flame Ball | 0x4047 | 4 | Mag, no MDef | 19 | 1 | 3 | fire | Grendel |
| Oblivion | 0x411E | 4 | Mag, no MDef | 2 | 16 | 3 | — | Dark Anima |
| Razzia | 0x4100 | 4 | Mag, no MDef | 100 | 1 | 3 | — | Dark Sandy |
| Blast Punch | 0x4034 | 5 | % current HP | 8 | 1 | 3 | — | Defender X, Defender Z |
| Demi | 0x304E | 5 | % current HP | 4 | 1 | 3 | — | Sinspawn Ammes, Sinspawn Gui, Anima, Cindy, Dark Flan, Varuna e altri 2 |
| Earthquake | 0x604A | 5 | % current HP | 8 | 1 | 3 | — | Lord Ochu |
| Gravija | 0x6083 | 5 | % current HP | 12 | 1 | 0 | — | Yu Yevon |
| Gravija | 0x6090 | 5 | % current HP | 12 | 1 | 3 | — | Left Fin |
| Gravija | 0x6094 | 5 | % current HP | 12 | 1 | 3 | — | Sin |
| Gravija | 0x60B6 | 5 | % current HP | 12 | 1 | 3 | — | Right Fin |
| Half HP | 0x6037 | 5 | % current HP | 8 | 1 | 3 | — | Geosgaeno |
| Press | 0x603F | 5 | % current HP | 8 | 1 | 3 | — | Spherimorph |
| RUSH | 0x4059 | 5 | % current HP | 4 | 1 | 3 | — | Chimera |
| Thwack | 0x6010 | 5 | % current HP | 3 | 1 | 3 | — | Chocobo Eater |
| 1000 Needles | 0x4031 | 6 | fixed | 20 | 1 | 3 | — | Qactuar |
| 10000 Needles | 0x4032 | 6 | fixed | 200 | 1 | 3 | — | Cactuar |
| Self-Destruct | 0x4042 | 6 | fixed | 12 | 1 | 3 | fire | Bomb, Grenade |
| Self-Destruct | 0x404A | 6 | fixed | 20 | 1 | 3 | fire | Bomb |
| Self-Destruct | 0x4049 | 6 | fixed | 50 | 1 | 3 | fire | Puroboros |
| Voodoo | 0x4061 | 6 | fixed | 200 | 1 | 3 | — | Tonberry, Master Tonberry |
| Zanmato | 0x4085 | 6 | fixed | 200 | 1 | 3 | — | Yojimbo |
| Zanmato | 0x60E2 | 6 | fixed | 200 | 1 | 3 | — | (no name) |
| Absorb | 0x606D | 8 | % max HP | 8 | 1 | 3 | — | Spectral Keeper, Yunalesca |
| Attack | 0x6048 | 8 | % max HP | 16 | 1 | 3 | — | Circle |
| Giga-Graviton | 0x609C | 8 | % max HP | 16 | 1 | 3 | — | Sin |
| Mega-Graviton | 0x4105 | 8 | % max HP | 7 | 1 | 3 | — | Dark Cindy, Dark Mindy, Dark Sandy, Dark Anima |
| Tera-Graviton | 0x4129 | 8 | % max HP | 12 | 1 | 3 | — | Left Arm |
| Desperado | 0x605E | 9 | fixed +-6% | 10 | 1 | 3 | — | Mortibody |
| Photon Wings | 0x6042 | 9 | fixed +-6% | 20 | 1 | 3 | — | Sanctuary Keeper |
| Delta Attack | 0x60E6 | 15 | Mag cubed, no MDef | 10 | 6 | 3 | — | Cindy |
| Delta Attack | 0x4106 | 15 | Mag cubed, no MDef | 80 | 6 | 3 | — | Dark Cindy |
| Diamond Dust | 0x4118 | 15 | Mag cubed, no MDef | 3 | 1 | 3 | — | Dark Shiva |
| Diamond Dust | 0x60DB | 15 | Mag cubed, no MDef | 60 | 1 | 3 | ice | (no name) |
| Energy Blast | 0x4128 | 15 | Mag cubed, no MDef | 4 | 1 | 3 | — | Dark Valefor |
| Energy Blast | 0x60D4 | 15 | Mag cubed, no MDef | 48 | 1 | 3 | — | (no name) |
| Energy Ray | 0x60D5 | 15 | Mag cubed, no MDef | 55 | 1 | 3 | — | (no name) |
| Hellfire | 0x410C | 15 | Mag cubed, no MDef | 3 | 1 | 3 | — | Dark Ifrit |
| Hellfire | 0x410D | 15 | Mag cubed, no MDef | 3 | 1 | 3 | — | Dark Ifrit |
| Hellfire | 0x60D7 | 15 | Mag cubed, no MDef | 58 | 1 | 3 | fire | (no name) |
| Judgment Day | 0x4121 | 15 | Mag cubed, no MDef | 240 | 1 | 3 | — | Penance |
| Mega Flare | 0x411A | 15 | Mag cubed, no MDef | 2 | 1 | 3 | — | Dark Bahamut |
| Mega Flare | 0x60DD | 15 | Mag cubed, no MDef | 65 | 1 | 3 | — | (no name) |
| Meteor Strike | 0x410E | 15 | Mag cubed, no MDef | 2 | 1 | 3 | — | Dark Ifrit |
| Pain | 0x60DE | 15 | Mag cubed, no MDef | 28 | 1 | 3 | — | Anima, (no name) |
| Thor’s Hammer | 0x4111 | 15 | Mag cubed, no MDef | 3 | 1 | 3 | — | Dark Ixion |
| Thor’s Hammer | 0x4112 | 15 | Mag cubed, no MDef | 3 | 1 | 3 | — | Dark Ixion |
| Thor’s Hammer | 0x60D9 | 15 | Mag cubed, no MDef | 60 | 1 | 3 | thunder | (no name) |
| Regurgitate | 0x602F | 16 | user max HP | 10 | 1 | 3 | — | Geosgaeno |
| Karma | 0x4060 | 22 | kills x power | 10 | 1 | 3 | — | Tonberry, Master Tonberry |

## Colonne del csv

`area`, `name`, `role` (normal, boss, boss part, aeon, superboss, scripted), `file`, `str`, `mag`, `agi`: la riga del
mostro in `src/MonsterStats.cs`. `move`, `command`, `formula`, `kind`, `power`, `hits`, `rank`, `element`, `class`
(physical / magical), `random_targets`, `target_flags`: il comando. `damage`: un colpo su Tidus. `pct_hp`: % dei suoi
HP per un uso (tutti i colpi). `c`: vuoto per i mostri con Agilità 1–2 e quando il danno non è un numero.
