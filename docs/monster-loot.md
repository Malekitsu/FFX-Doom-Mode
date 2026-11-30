# Monster loot map (vanilla game data)

Extracted on 2026-11-29 from the current Steam version: loot from the monster files (`battle/mon/_mXXX/mXXX.bin`, the block Fahrenheit calls `ChrLoot`), English names from `new_uspc/battle/kernel/monster1-3.bin`. Areas come from `MonsterDatabase.cs` (matched by name, then HP), so they are approximate.

- Items show `common / rare` when they differ. Percentages = chance byte / 255.
- AP = `normal (overkill)`. Gear = equipment drop chance.
- Monster files with no guil, AP or items (unused copies) are left out.
- The mod changes some loot at runtime (e.g. the Kilika Ochu drops 3 Fortune Spheres) and chests through `takara.bin`; this map is the game's own data.

## BaajTemple

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| **Klikk** (boss) | 1500 | 50 | 5 (7) | Ability Sphere x2 (100%) |  | Ability Sphere x4 | Grenade / Grenade x2 (100%) | Potion |  |
| **Geosgaeno** (boss) | 32767 | 1000 | 4200 (6300) | Power Sphere x2 (100%) |  | Power Sphere x4 | Water Gem / Water Gem x2 (100%) | Water Gem x4 | 100% |

## CidShip

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| **Tros** (boss) | 2200 | 100 | 8 (12) | Power Sphere x2 (100%) |  | Power Sphere x4 | Grenade / Grenade x3 (100%) | Potion |  |
| **Oblitzerator** (boss) | 6000 | 580 | 36 (54) | Elixir / Elixir x2 (100%) |  | Elixir x2 / Elixir x4 | Potion (100%) | Potion | 100% |

## Besaid

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| Condor | 95 | 12 | 2 (4) | Speed Sphere (100%) |  | Speed Sphere x2 | Phoenix Down / Smoke Bomb (100%) | Smoke Bomb x3 | 5% |
| Dingo | 125 | 16 | 2 (4) | Power Sphere (100%) |  | Power Sphere x2 | Potion / Sleeping Powder (100%) | Sleeping Powder x4 | 5% |
| Water Flan | 315 | 18 | 2 (4) | Mana Sphere (100%) |  | Mana Sphere x2 | Fish Scale / Dragon Scale (100%) | Water Gem x2 | 5% |
| Water Flan | 320 | 18 | 2 (4) | Mana Sphere (100%) |  | Mana Sphere x2 | Fish Scale / Dragon Scale (100%) | Water Gem x2 | 5% |

## ShipLiki

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| **Sinscale** (boss) | 200 | 22 | 2 (3) | Power Sphere (100%) |  | Power Sphere x2 | Potion (100%) | Potion x10 |  |
| **Sin** (boss) | 2000 | 100 | 10 (15) | Mana Sphere (100%) |  | Mana Sphere x2 | Potion (100%) | Potion | 100% |

## Kilika

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| Killer Bee | 110 | 23 | 9 (18) | Speed Sphere (100%) |  | Speed Sphere x2 | Antidote / Poison Fang (100%) | Poison Fang | 5% |
| Dinonix | 140 | 27 | 9 (18) | Speed Sphere / Power Sphere (100%) |  | Speed Sphere x2 / Power Sphere x2 | Soft / Petrify Grenade (100%) | Petrify Grenade x2 | 5% |
| Bite Bug (also: Moonflow) | 200 | 62 | 40 (80) | Speed Sphere (100%) |  | Speed Sphere x2 | Antidote / Poison Fang (100%) | Poison Fang x2 | 5% |
| Yellow Element | 300 | 33 | 9 (18) | Mana Sphere (100%) |  | Mana Sphere x2 | Electro Marble / Lightning Marble (100%) | Lightning Marble x6 | 5% |
| Ragora | 780 | 48 | 20 (40) | Mana Sphere (100%) |  | Mana Sphere x2 | Antidote / Remedy (100%) | Remedy x8 | 6% |
| **Sinspawn Geneaux** (boss) | 3000 | 300 | 48 (72) | Power Sphere x2 / Power Sphere x3 (100%) |  | Power Sphere x4 / Power Sphere x6 | Potion (100%) | Potion | 100% |
| **Lord Ochu** (boss) | 4649 | 420 | 40 (60) | MP Sphere / HP Sphere (100%) |  | MP Sphere x2 / HP Sphere x2 | Potion (100%) | Remedy x80 | 100% |

## Luca

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| **Garuda** (boss) | 1400 | 30 | 8 (12) | Power Sphere (100%) |  | Power Sphere x2 | Smoke Bomb / Smoke Bomb x2 (100%) | Potion | 100% |
| **Garuda** (boss) | 1800 | 0 | 28 (42) | Power Sphere (100%) |  | Power Sphere x2 | Potion (100%) | Potion | 100% |

## MiihenHighroad

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| Floating Eye | 140 | 44 | 21 (42) | Speed Sphere (100%) |  | Speed Sphere x2 | Echo Screen / Musk (100%) | Musk | 5% |
| Mi’ihen Fang | 160 | 33 | 20 (40) | Power Sphere (100%) |  | Power Sphere x2 | Potion / Sleeping Powder (100%) | Sleeping Powder x5 | 5% |
| Ipiria | 180 | 46 | 24 (48) | Speed Sphere / Power Sphere (100%) |  | Speed Sphere x2 / Power Sphere x2 | Soft / Petrify Grenade (100%) | Petrify Grenade x3 | 5% |
| Raldo | 240 | 42 | 20 (40) | Power Sphere (100%) |  | Power Sphere x2 | Potion / Hypello Potion (100%) | Hypello Potion x10 | 5% |
| Vouivre | 255 | 60 | 24 (48) | Power Sphere (100%) |  | Power Sphere x2 | Potion / Silver Hourglass (100%) | Silver Hourglass x10 | 5% |
| Vouivre | 255 | 50 | 14 (21) | Power Sphere (100%) |  | Power Sphere x2 | Potion (100%) | Potion | 5% |
| White Element | 390 | 48 | 20 (40) | Mana Sphere (100%) |  | Mana Sphere x2 | Antarctic Wind / Antarctic Wind x2 (100%) | Arctic Wind x7 | 5% |
| Bomb | 850 | 70 | 22 (44) | Power Sphere (100%) |  | Power Sphere x2 | Bomb Fragment x2 / Bomb Fragment x3 (100%) | Bomb Core x16 | 16% |
| **Dual Horn** (boss) | 1875 | 105 | 42 (63) | Ability Sphere (100%) |  | Ability Sphere x2 | Potion / Hi Potion (100%) | Hi Potion x60 | 50% |
| **Chocobo Eater** (boss) | 10000 | 970 | 90 (135) | Lv.1 Key Sphere x2 (100%) |  | Lv.1 Key Sphere x4 | Potion (100%) | Potion | 100% |

## MushroomRock

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| Gandarewa | 148 | 62 | 32 (64) | Mana Sphere (100%) |  | Mana Sphere x2 | Electro Marble / Electro Marble x2 (100%) | Lightning Marble x3 | 5% |
| Raptor | 200 | 48 | 32 (64) | Speed Sphere / Power Sphere (100%) |  | Speed Sphere x2 / Power Sphere x2 | Soft / Petrify Grenade (100%) | Petrify Grenade x3 | 5% |
| Lamashtu | 275 | 72 | 32 (64) | Power Sphere (100%) |  | Power Sphere x2 | Potion / Silver Hourglass (100%) | Silver Hourglass x10 | 5% |
| Red Element | 450 | 55 | 32 (64) | Mana Sphere (100%) |  | Mana Sphere x2 | Bomb Fragment / Bomb Fragment x2 (100%) | Bomb Core x8 | 5% |
| Thunder Flan | 450 | 50 | 24 (48) | Mana Sphere (100%) |  | Mana Sphere x2 | Electro Marble / Electro Marble x2 (100%) | Lightning Marble x8 | 5% |
| Funguar | 540 | 42 | 44 (88) | Mana Sphere (100%) |  | Mana Sphere x2 | Silence Grenade / Ether (100%) | Turbo Ether x2 | 5% |
| Garuda | 4000 | 140 | 170 (255) | Power Sphere / Power Sphere x2 (100%) |  | Power Sphere x2 / Power Sphere x4 | Smoke Bomb / Smoke Bomb x2 (100%) | Smoke Bomb x99 | 50% |
| **Sinspawn Gui** (boss) | 12000 | 1000 | 400 (600) | Lv.1 Key Sphere x3 (100%) |  | Lv.1 Key Sphere x6 | Potion (100%) | Potion | 100% |

## Moonflow

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| Garm | 240 | 88 | 48 (96) | Power Sphere (100%) |  | Power Sphere x2 | Hi Potion / Sleeping Powder (100%) | Sleeping Powder x7 | 5% |
| Bunyip (also: MushroomRock) | 400 | 97 | 48 (96) | Power Sphere (100%) |  | Power Sphere x2 | Hi Potion / Hypello Potion (100%) | Hypello Potion x16 | 5% |
| Snow Flan | 600 | 93 | 48 (96) | Mana Sphere (100%) |  | Mana Sphere x2 | Antarctic Wind x2 (100%) | Arctic Wind x10 | 5% |
| **Extractor** (boss) | 4000 | 2400 | 660 (990) | Mega Phoenix / Mega Phoenix x2 (100%) |  | Mega Phoenix x2 / Mega Phoenix x4 | Potion (100%) | Potion | 100% |
| **Ochu** (boss) | 7200 | 520 | 180 (270) | Power Sphere / Mana Sphere x2 (100%) |  | Power Sphere x2 / Mana Sphere x4 | Remedy / Remedy x2 (100%) | Remedy x70 | 50% |

## ThunderPlains

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| Aerouge | 200 | 144 | 92 (184) | Mana Sphere (100%) |  | Mana Sphere x2 | Electro Marble / Lightning Marble (100%) | Lightning Marble x4 | 5% |
| Buer | 230 | 132 | 92 (184) | Speed Sphere (100%) |  | Speed Sphere x2 | Hi Potion / Musk (100%) | Musk x2 | 5% |
| Melusine | 265 | 108 | 92 (184) | Speed Sphere / Power Sphere (100%) |  | Speed Sphere x2 / Power Sphere x2 | Soft / Petrify Grenade (100%) | Petrify Grenade x4 | 5% |
| Kusariqqu | 445 | 112 | 92 (184) | Power Sphere (100%) |  | Power Sphere x2 | Hi Potion / Silver Hourglass (100%) | Silver Hourglass x20 | 5% |
| Qactuar | 500 | 1500 | 350 (525) | Speed Sphere / Speed Sphere x2 (100%) |  | Speed Sphere x2 / Speed Sphere x4 | Chocobo Feather (100%) | Potion | 100% |
| Larva | 1498 | 330 | 262 (393) | Ability Sphere (100%) |  | Ability Sphere x2 | Lunar Curtain / Lunar Curtain x2 (100%) | Shining Thorn x10 | 24% |
| Iron Giant | 3600 | 600 | 800 (1200) | Power Sphere x2 / Power Sphere x3 (100%) |  | Power Sphere x4 / Power Sphere x6 | Light Curtain (100%) | Stamina Tonic | 31% |

## MacalaniaForest

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| Evil Eye (also: MacalaniaLake) | 310 | 205 | 300 (600) | Speed Sphere (100%) |  | Speed Sphere x2 | Hi Potion / Musk (100%) | Musk x3 | 5% |
| Wasp | 360 | 142 | 240 (480) | Speed Sphere (100%) |  | Speed Sphere x2 | Hi Potion / Poison Fang (100%) | Poison Fang x3 | 5% |
| Iguion (also: MacalaniaLake) | 370 | 138 | 240 (480) | Speed Sphere / Power Sphere (100%) |  | Speed Sphere x2 / Power Sphere x2 | Soft / Petrify Grenade (100%) | Petrify Grenade x5 | 5% |
| Bat Eye | 380 | 320 | 240 (480) | Speed Sphere (100%) |  | Speed Sphere x2 | Hi Potion / Silence Grenade x2 (100%) | Silence Grenade x12 | 5% |
| Snow Wolf (also: MacalaniaLake) | 400 | 192 | 300 (600) | Power Sphere (100%) |  | Power Sphere x2 | Sleeping Powder / Sleeping Powder x2 (100%) | Sleeping Powder x11 | 5% |
| Murussu (also: MacalaniaLake) | 580 | 165 | 240 (480) | Power Sphere (100%) |  | Power Sphere x2 | Hi Potion / Hypello Potion (100%) | Hypello Potion x24 | 5% |
| Mafdet (also: MacalaniaLake) | 710 | 172 | 300 (600) | Power Sphere (100%) |  | Power Sphere x2 | Hi Potion / Hypello Potion (100%) | Hypello Potion x28 | 5% |
| Blue Element (also: MacalaniaLake) | 1500 | 180 | 240 (480) | Mana Sphere (100%) |  | Mana Sphere x2 | Fish Scale x2 / Fish Scale x3 (100%) | Water Gem x9 | 5% |
| Xiphos | 2700 | 220 | 520 (780) | Ability Sphere / Ability Sphere x2 (100%) |  | Ability Sphere x2 / Ability Sphere x4 | Hi Potion / Mega Potion (100%) | Megalixir | 50% |
| Chimera | 5250 | 970 | 1220 (1830) | Ability Sphere / Ability Sphere x2 (100%) |  | Ability Sphere x2 / Ability Sphere x4 | Arctic Wind / Lightning Marble (100%) | Mana Tablet x10 | 24% |
| **Spherimorph** (boss) | 12000 | 4000 | 3240 (4860) | Lv.2 Key Sphere (100%) |  | Lv.2 Key Sphere x2 | Ether / Turbo Ether (100%) | Potion | 100% |

## MacalaniaLake

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| **Crawler** (boss) | 16000 | 7000 | 4400 (6600) | Elixir / Elixir x2 (100%) |  | Elixir x2 / Elixir x4 | Lunar Curtain / Lunar Curtain x2 (100%) | Potion | 100% |
| **Wendigo** (boss) | 18000 | 3000 | 2000 (3000) | Power Sphere / Power Sphere x2 (100%) |  | Power Sphere x2 / Power Sphere x4 | Hi Potion / X Potion (100%) | Potion | 50% |

## MacalaniaTemple

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| **Guado Guardian** (boss) | 2000 | 300 | 290 (435) | Ability Sphere (100%) |  | Ability Sphere x2 | Hi Potion / Ether (100%) | Ether x10 | 100% |
| **Guado Guardian** (boss) | 2600 | 380 | 540 (1080) | Ability Sphere (100%) |  | Ability Sphere x2 | Hi Potion / X Potion x2 (100%) | X Potion x30 | 5% |
| **Seymour** (boss) | 6000 | 5000 | 2000 (3000) | Blk Magic Sphere / Special Sphere (100%) |  | Blk Magic Sphere x2 / Special Sphere x2 | Turbo Ether / Elixir (100%) | Potion | 100% |
| **Anima** (boss) | 18000 | 3000 | 2500 (3750) | Ability Sphere (100%) |  | Ability Sphere x2 | Silence Grenade x3 / Farplane Shadow (100%) | Potion | 100% |

## Bikanel

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| Alcyone | 430 | 240 | 310 (620) | Speed Sphere (100%) | Albhed Potion (100%) | Speed Sphere x2 + Albhed Potion x2 | Smoke Bomb / Smoke Bomb x2 (100%) | Mega Phoenix x2 | 5% |
| Sand Wolf | 450 | 225 | 310 (620) | Power Sphere (100%) | Albhed Potion (100%) | Power Sphere x2 + Albhed Potion x2 | Sleeping Powder x2 (100%) | Sleeping Powder x12 | 5% |
| Mushussu | 680 | 270 | 310 (620) | Power Sphere (100%) | Albhed Potion (100%) | Power Sphere x2 + Albhed Potion x2 | Hi Potion / Silver Hourglass (100%) | Gold Hourglass x5 | 5% |
| Cactuar | 800 | 1500 | 8000 (12000) | Speed Sphere x2 / Speed Sphere x3 (100%) |  | Speed Sphere x4 / Speed Sphere x6 | Chocobo Feather / Chocobo Wing (100%) | Potion | 100% |
| Zu | 18000 | 1200 | 1200 (1800) | Power Sphere / Power Sphere x2 (100%) | Albhed Potion x2 / Albhed Potion x3 (100%) | Power Sphere x2 / Power Sphere x4 + Albhed Potion x4 / Albhed Potion x6 | Smoke Bomb x3 / Smoke Bomb x4 (100%) | Skill Sphere x2 | 50% |
| Sand Worm | 45000 | 1000 | 2000 (3000) | Ability Sphere x2 / Lv.1 Key Sphere (100%) |  (100%) | Ability Sphere x4 / Lv.1 Key Sphere x2 | Shadow Gem x2 / Stamina Spring x2 (100%) | Winning Formula x15 | 50% |

## Bevelle

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| YAT-99 | 2700 | 1300 | 1870 (2805) | Phoenix Down / Mega Phoenix (100%) |  | Phoenix Down x2 / Mega Phoenix x2 | Remedy / Ether (100%) | Ether x10 | 12% |
| YKT-63 | 4200 | 1300 | 1870 (2805) | Hi Potion / Mega Potion (100%) |  | Hi Potion x2 / Mega Potion x2 | Remedy / Ether (100%) | Elixir x8 | 12% |
| **Seymour Natus** (boss) | 36000 | 3500 | 6300 (9450) | Lv.2 Key Sphere x2 (100%) |  | Lv.2 Key Sphere x4 | Tetra Elemental x2 / Tetra Elemental x3 (100%) | Potion | 100% |

## CalmLands

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| Nebiros | 700 | 320 | 480 (960) | Mana Sphere (100%) |  | Mana Sphere x2 | Poison Fang / Poison Fang x2 (100%) | Poison Fang x6 | 5% |
| Skoll | 1000 | 420 | 480 (960) | Power Sphere (100%) |  | Power Sphere x2 | Dream Powder / Dream Powder x2 (100%) | Dream Powder x12 | 5% |
| Flame Flan | 1500 | 448 | 480 (960) | Mana Sphere (100%) |  | Mana Sphere x2 | Fire Gem / Fire Gem x2 (100%) | Fire Gem x10 | 5% |
| Shred | 1950 | 368 | 480 (960) | Speed Sphere (100%) |  | Speed Sphere x2 | Hypello Potion / Hypello Potion x2 (100%) | Hypello Potion x50 | 5% |
| Anacondaur | 5800 | 750 | 1380 (2070) | Power Sphere (100%) |  | Power Sphere x2 | Petrify Grenade / Petrify Grenade x2 (100%) | Healing Water x16 | 24% |
| Ogre | 9400 | 980 | 1080 (1620) | Power Sphere (100%) |  | Power Sphere x2 | Stamina Spring / Stamina Spring x2 (100%) | Stamina Spring x50 | 50% |
| Chimera Brain | 9800 | 1000 | 1200 (1800) | Ability Sphere / Ability Sphere x2 (100%) |  | Ability Sphere x2 / Ability Sphere x4 | Ice Gem / Lightning Gem x2 (100%) | Lv.4 Key Sphere x2 | 24% |
| Malboro | 27000 | 1500 | 2200 (3300) | Mana Sphere x2 (100%) |  | Mana Sphere x4 | Remedy (100%) | Wings To Discovery x4 | 50% |
| **Defender X** (boss) | 64000 | 3500 | 6600 (9900) | Lv.2 Key Sphere / Lv.2 Key Sphere x2 (100%) |  | Lv.2 Key Sphere x2 / Lv.2 Key Sphere x4 | Lunar Curtain x4 (100%) | Potion | 24% |

## MtGagazet

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| Splasher | 600 | 200 | 440 (880) | Power Sphere (100%) |  | Power Sphere x2 | Grenade / Frag Grenade (100%) | Dragon Scale x12 | 5% |
| Bandersnatch | 1800 | 880 | 820 (1640) | Power Sphere (100%) |  | Power Sphere x2 | Dream Powder x2 / Dream Powder x3 (100%) | Dream Powder x20 | 5% |
| Ahriman | 2800 | 650 | 2200 (4400) | Speed Sphere (100%) |  | Speed Sphere x2 | Musk x2 / Musk x3 (100%) | Farplane Wind x6 | 5% |
| Grat | 4000 | 520 | 980 (1960) | Mana Sphere (100%) |  | Mana Sphere x2 | Antidote x4 / Remedy x3 (100%) | Remedy x40 | 6% |
| Achelous | 5100 | 420 | 730 (1095) | Power Sphere (100%) |  | Power Sphere x2 | Water Gem x2 / Healing Spring (100%) | Healing Spring x16 | 24% |
| Grenade | 7500 | 540 | 1350 (2700) | Power Sphere (100%) |  | Power Sphere x2 | Fire Gem x2 / Fire Gem x3 (100%) | Shining Gem x12 | 16% |
| Grendel | 9500 | 730 | 2600 (3900) | Ability Sphere / Ability Sphere x2 (100%) |  | Ability Sphere x2 / Ability Sphere x4 | Hi Potion / Mega Potion (100%) | Mega Potion x60 | 50% |
| **Biran Ronso** (boss) | 9999 | 1500 | 4500 (6750) | Return Sphere / Friend Sphere (100%) |  | Return Sphere x2 / Friend Sphere x2 | Lv.3 Key Sphere / Lv.3 Key Sphere x2 (100%) | Potion | 100% |
| Maelspike | 10000 | 330 | 600 (900) | Mana Sphere (100%) |  | Mana Sphere x2 | Water Gem x2 / Water Gem x3 (100%) | Attribute Sphere | 24% |
| Dark Flan | 12800 | 1080 | 3750 (7500) | Mana Sphere / Mana Sphere x2 (100%) |  | Mana Sphere x2 / Mana Sphere x4 | Star Curtain / Star Curtain x2 (100%) | Wht Magic Sphere x2 | 50% |
| Bashura | 17000 | 730 | 1860 (2790) | Power Sphere / Power Sphere x2 (100%) |  | Power Sphere x2 / Power Sphere x4 | Soul Spring / Soul Spring x2 (100%) | Stamina Spring x80 | 50% |
| Behemoth | 23000 | 1350 | 6540 (9810) | Power Sphere (100%) |  | Power Sphere x2 | Ether / Mana Tablet (100%) | Lv.2 Key Sphere x30 | 50% |
| Mandragora | 31000 | 1200 | 6230 (9345) | Mana Sphere (100%) |  | Mana Sphere x2 | Remedy x2 / Remedy x3 (100%) | Return Sphere x24 | 50% |
| **Seymour Flux** (boss) | 70000 | 6000 | 10000 (15000) | Lv.4 Key Sphere (100%) |  | Lv.4 Key Sphere x2 | Elixir (100%) | Potion | 100% |

## ZanarkandRuins

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| Fallen Monk | 3300 | 540 | 1200 (2400) | Ability Sphere (100%) |  | Ability Sphere x2 | Candle Of Life x2 / Purifying Salt (100%) | Potion | 5% |
| Defender Z | 42300 | 2400 | 6000 (9000) | Lv.2 Key Sphere / Lv.3 Key Sphere (100%) |  | Lv.2 Key Sphere x2 / Lv.3 Key Sphere x2 | Lunar Curtain x2 (100%) | Designer Wallet x5 | 24% |

## InsideSin

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| Exoray | 7400 | 840 | 2400 (4800) | Mana Sphere (100%) |  | Mana Sphere x2 | Silence Grenade x3 / Ether (100%) | Turbo Ether x30 | 5% |
| Wraith | 22222 | 1070 | 3100 (6200) | Mana Sphere / Mana Sphere x2 (100%) |  | Mana Sphere x2 / Mana Sphere x4 | Farplane Shadow / Farplane Wind (100%) | Farplane Wind x60 | 16% |
| Demonolith | 45000 | 1470 | 11000 (16500) | Mana Sphere / Lv.3 Key Sphere (100%) |  | Mana Sphere x2 / Lv.3 Key Sphere x2 | Petrify Grenade x2 (100%) | Lv.3 Key Sphere x40 | 50% |
| Adamantoise (also: OmegaRuins) | 54400 | 2200 | 12500 (18750) | Power Sphere x2 / Power Sphere x4 (100%) |  | Power Sphere x4 / Power Sphere x8 | Healing Water / Stamina Tablet (100%) | Special Sphere x6 | 50% |
| **Braska’s Final Aeon** (boss) | 60000 | 0 | 0 (0) |  |  |  | Turbo Ether / Elixir (100%) |  |  |
| Great Malboro (also: OmegaRuins) | 64000 | 1900 | 21000 (31500) | Mana Sphere (100%) |  | Mana Sphere x2 | Remedy / Mana Tonic (100%) | Wings To Discovery x8 | 50% |
| Behemoth King | 67500 | 1850 | 16800 (25200) | Power Sphere / Lv.3 Key Sphere (100%) |  | Power Sphere x2 / Lv.3 Key Sphere x2 | Healing Spring / Twin Stars x2 (100%) | Three Stars x14 | 50% |
| Barbatos | 95000 | 1550 | 17500 (26250) | Power Sphere / Return Sphere (100%) |  | Power Sphere x2 / Return Sphere x2 | Star Curtain / Blessed Gem (100%) | Teleport Sphere x20 | 50% |

## OmegaRuins

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| Black Element | 7600 | 1040 | 3150 (6300) | Mana Sphere / Return Sphere (100%) |  | Mana Sphere x2 / Return Sphere x2 | Hi Potion / Shining Gem x4 (100%) | Blk Magic Sphere x2 | 50% |
| Spirit | 10000 | 1300 | 4300 (8600) | Mana Sphere / Friend Sphere (100%) |  | Mana Sphere x2 / Friend Sphere x2 | Stamina Spring / Stamina Spring x2 (100%) | Twin Stars x10 | 5% |
| Halma | 13000 | 1030 | 5300 (10600) | Power Sphere / Power Sphere x2 (100%) |  | Power Sphere x2 / Power Sphere x4 | Hypello Potion x3 / Shadow Gem x2 (100%) | Supreme Gem x20 | 5% |
| Machea | 18000 | 1450 | 8300 (12450) | Mana Sphere / Lv.3 Key Sphere (100%) |  | Mana Sphere x2 / Lv.3 Key Sphere x2 | Hi Potion x2 / Stamina Tonic (100%) | Chocobo Wing x60 | 50% |
| Master Tonberry | 48000 | 2400 | 20000 (30000) | Power Sphere / Teleport Sphere (100%) |  | Power Sphere x2 / Teleport Sphere x2 | Mana Spring / Tetra Elemental (100%) | Pendulum x3 | 50% |
| Varuna | 56000 | 1780 | 19500 (29250) | Mana Sphere / Lv.2 Key Sphere (100%) |  | Mana Sphere x2 / Lv.2 Key Sphere x2 | Farplane Wind / Shining Gem (100%) | Megalixir x20 | 50% |

## (area not in MonsterDatabase.cs)

| Monster | HP | Guil | AP | Drop | Drop 2 | Overkill drop | Steal | Bribe | Gear |
|---|---:|---:|---:|---|---|---|---|---|---:|
| Piranha | 50 | 2 | 1 (2) | Power Sphere / Ability Sphere (80%) |  | Power Sphere x2 / Ability Sphere x2 | Grenade / Grenade x2 (100%) | Water Gem |  |
| Sinscale | 100 | 24 | 2 (3) | Mana Sphere (100%) |  | Mana Sphere x2 | Potion (100%) | Potion |  |
| Piranha | 100 | 3 | 1 (2) | Mana Sphere / Ability Sphere (80%) |  | Mana Sphere x2 / Ability Sphere x2 | Grenade / Grenade x2 (100%) | Water Gem |  |
| Piranha | 150 | 5 | 1 (2) | Speed Sphere / Ability Sphere (80%) |  | Speed Sphere x2 / Ability Sphere x2 | Grenade / Grenade x2 (100%) | Water Gem x2 |  |
| Sahagin Chief | 170 | 20 | 2 (3) | Power Sphere (100%) |  | Power Sphere x2 | Potion (100%) | Potion |  |
| Simurgh | 200 | 73 | 48 (96) | Speed Sphere (100%) |  | Speed Sphere x2 | Smoke Bomb / Smoke Bomb x2 (100%) | Smoke Bomb x5 | 5% |
| Splasher | 200 | 100 | 140 (280) | Power Sphere (100%) |  | Power Sphere x2 | Grenade / Frag Grenade (100%) | Dragon Scale x4 | 5% |
| Worker | 300 | 85 | 7 (10) | Hi Potion / X Potion (100%) |  | Hi Potion x2 / X Potion x2 | Potion (100%) | Potion | 5% |
| Sahagin | 380 | 200 | 560 (1120) | Power Sphere (100%) |  | Power Sphere x2 | Fish Scale x2 / Dragon Scale (100%) | Water Gem x3 | 5% |
| Splasher | 400 | 140 | 300 (600) | Power Sphere (100%) |  | Power Sphere x2 | Grenade / Frag Grenade (100%) | Dragon Scale x8 | 5% |
| Evil Eye | 430 | 280 | 480 (960) | Speed Sphere (100%) |  | Speed Sphere x2 | Musk / Musk x2 (100%) | Musk x4 | 5% |
| Geneaux’s Tentacle | 450 | 30 | 5 (7) | Ability Sphere (100%) |  | Ability Sphere x2 | Potion (100%) | Potion |  |
| Ragora | 520 | 48 | 20 (40) | Mana Sphere (100%) |  | Mana Sphere x2 | Antidote / Remedy (100%) | Remedy x8 | 6% |
| Cave Iguion | 550 | 300 | 240 (480) | Speed Sphere / Power Sphere (100%) |  | Speed Sphere x2 / Power Sphere x2 | Soft / Petrify Grenade (100%) | Petrify Grenade x6 | 5% |
| ??? | 750 | 100 | 3 (4) | Ability Sphere x2 (100%) |  | Ability Sphere x4 | Potion (100%) | Potion | 100% |
| Arm | 800 | 300 | 37 (55) | Speed Sphere (100%) |  | Speed Sphere x2 | Potion (100%) | Potion | 12% |
| Swamp Mafdet | 850 | 290 | 240 (480) | Power Sphere (100%) |  | Power Sphere x2 | Hi Potion / Hypello Potion (100%) | Hypello Potion x33 | 5% |
| Imp | 880 | 610 | 770 (1540) | Mana Sphere (100%) |  | Mana Sphere x2 | Lightning Gem / Lightning Gem x2 (100%) | Lv.1 Key Sphere x4 | 5% |
| Yowie | 900 | 480 | 810 (1620) | Speed Sphere / Power Sphere (100%) |  | Speed Sphere x2 / Power Sphere x2 | Soft / Petrify Grenade (100%) | Petrify Grenade x12 | 5% |
| Negator | 1000 | 300 | 220 (330) | Potion / Hi Potion (100%) |  | Potion x2 / Hi Potion x2 | Hi Potion / Hi Potion x2 (100%) | Potion | 16% |
| Guado Guardian | 1200 | 480 | 290 (580) | Ability Sphere (100%) |  | Ability Sphere x2 | Hi Potion / X Potion (100%) | Potion | 5% |
| Gold Element | 1200 | 107 | 92 (184) | Mana Sphere (100%) |  | Mana Sphere x2 | Electro Marble / Electro Marble x2 (100%) | Lightning Marble x20 | 5% |
| Mech Guard | 1280 | 600 | 310 (465) | Hi Potion (100%) |  | Hi Potion x2 | Grenade x2 / Grenade x3 (100%) | Grenade x50 | 5% |
| Ice Flan | 1350 | 188 | 300 (600) | Mana Sphere (100%) |  | Mana Sphere x2 | Arctic Wind / Arctic Wind x2 (100%) | Ice Gem x9 | 5% |
| Sahagin | 1380 | 180 | 200 (400) | Power Sphere (100%) |  | Power Sphere x2 | Fish Scale x2 / Dragon Scale x2 (100%) | Water Gem x8 | 5% |
| Warrior Monk | 1400 | 460 | 420 (840) | Ability Sphere (100%) |  | Ability Sphere x2 | Hi Potion x2 / Purifying Salt (100%) | Candle Of Life x8 | 5% |
| Phlegyas | 1680 | 410 | 650 (975) | Power Sphere (100%) |  | Power Sphere x2 | Dragon Scale x2 / Water Gem (100%) | Healing Spring x6 | 24% |
| Dark Element | 1800 | 520 | 810 (1620) | Mana Sphere (100%) |  | Mana Sphere x2 | Shining Thorn / Shining Thorn x2 (100%) | Return Sphere x3 | 5% |
| Sinspawn Echuilles | 2000 | 115 | 12 (18) | Ability Sphere x2 (100%) |  | Ability Sphere x4 | Potion (100%) | Potion | 100% |
| Nidhogg | 2000 | 602 | 810 (1620) | Power Sphere (100%) |  | Power Sphere x2 | Hi Potion / Gold Hourglass (100%) | Gold Hourglass x12 | 5% |
| Aqua Flan | 2025 | 340 | 240 (480) | Mana Sphere (100%) |  | Mana Sphere x2 | Fish Scale x2 / Dragon Scale x2 (100%) | Water Gem x15 | 5% |
| Basilisk | 2025 | 125 | 140 (210) | Ability Sphere / Ability Sphere x2 (100%) |  | Ability Sphere x2 / Ability Sphere x4 | Petrify Grenade (100%) | Petrify Grenade x24 | 24% |
| Bomb | 2200 | 470 | 620 (1240) | Power Sphere (100%) |  | Power Sphere x2 | Bomb Core x2 / Bomb Core x3 (100%) | Fire Gem x14 | 5% |
| Maze Larva | 2222 | 620 | 1850 (2775) | Ability Sphere (100%) |  | Ability Sphere x2 | Fish Scale x2 / Dragon Scale x2 (100%) | Water Gem x14 | 24% |
| Mech Scouter | 2750 | 215 | 530 (795) | Hi Potion / Mega Potion (100%) |  | Hi Potion x2 / Mega Potion x2 | Grenade x3 (100%) | Door To Tomorrow | 5% |
| Mech Scouter | 2750 | 384 | 480 (720) | Hi Potion / Mega Potion (100%) |  | Hi Potion x2 / Mega Potion x2 | Grenade x3 / Grenade x4 (100%) | Door To Tomorrow | 5% |
| Mech Gunner | 2800 | 800 | 540 (810) | Hi Potion x2 (100%) |  | Hi Potion x4 | Albhed Potion / Albhed Potion x2 (100%) | Albhed Potion x40 | 24% |
| Remora | 3000 | 535 | 830 (1245) | Mana Sphere (100%) |  | Mana Sphere x2 | Dragon Scale / Dragon Scale x2 (100%) | Water Gem x20 | 24% |
| YAT-97 | 3700 | 1080 | 3200 (4800) | Phoenix Down x2 / Mega Phoenix (100%) |  | Phoenix Down x4 / Mega Phoenix x2 | Holy Water x3 / Ether x2 (100%) | Ether x16 | 12% |
| Mech Leader | 3700 | 530 | 830 (1245) | Hi Potion / Mega Potion (100%) |  | Hi Potion x2 / Mega Potion x2 | Grenade x2 / Frag Grenade x2 (100%) | Door To Tomorrow x2 | 5% |
| Dual Horn | 3795 | 520 | 820 (1230) | Ability Sphere (100%) |  | Ability Sphere x2 | Hi Potion / Mega Potion (100%) | Mega Potion x25 | 24% |
| Head | 4000 | 200 | 48 (72) | Mana Sphere (100%) |  | Mana Sphere x2 | Potion (100%) | Potion | 12% |
| Thorn | 4080 | 530 | 830 (1660) | Mana Sphere (100%) |  | Mana Sphere x2 | Silence Grenade x2 / Ether (100%) | Turbo Ether x16 | 5% |
| Octopus | 4500 | 220 | 700 (1050) | Mana Sphere (100%) |  | Mana Sphere x2 | Dragon Scale x2 / Water Gem x2 (100%) | Healing Spring x20 | 50% |
| Mech Hunter | 5500 | 673 | 820 (1230) | Phoenix Down / Mega Phoenix (100%) |  | Phoenix Down x2 / Mega Phoenix x2 | Albhed Potion / Albhed Potion x2 (100%) | Albhed Potion x60 | 24% |
| Coeurl | 6000 | 1100 | 1300 (1950) | Mana Sphere / Mana Sphere x2 (100%) |  | Mana Sphere x2 / Mana Sphere x4 | Mana Spring (100%) | Friend Sphere x2 | 24% |
| YKT-11 | 6200 | 1080 | 3200 (4800) | Hi Potion x2 / Mega Potion (100%) |  | Hi Potion x4 / Mega Potion x2 | Holy Water x3 / Ether x2 (100%) | Elixir x12 | 12% |
| Floating Death | 6700 | 1265 | 7100 (14200) | Mana Sphere x2 / Mana Sphere x3 (100%) |  | Mana Sphere x4 / Mana Sphere x6 | Musk x4 / Musk x5 (100%) | Gamblers Spirit x10 | 5% |
| Zaurus | 7850 | 950 | 5000 (10000) | Speed Sphere / Speed Sphere x2 (100%) |  | Speed Sphere x2 / Speed Sphere x4 | Petrify Grenade x2 / Petrify Grenade x3 (100%) | Rename Card x10 | 5% |
| Mech Defender | 8700 | 880 | 950 (1425) | Phoenix Down / Mega Phoenix (100%) |  | Phoenix Down x2 / Mega Phoenix x2 | Albhed Potion x2 / Albhed Potion x3 (100%) | Albhed Potion x99 | 24% |
| Epaaj | 8700 | 950 | 970 (1455) | Ability Sphere / Ability Sphere x2 (100%) |  | Ability Sphere x2 / Ability Sphere x4 | Hi Potion / Hi Potion x2 (100%) | Farplane Wind x25 | 50% |
| Valaha | 8700 | 720 | 1320 (1980) | Ability Sphere (100%) |  | Ability Sphere x2 | Hi Potion / Hi Potion x2 (100%) | X Potion x60 | 50% |
| Chimera | 9000 | 980 | 2000 (3000) | Ability Sphere / Ability Sphere x2 (100%) |  | Ability Sphere x2 / Ability Sphere x4 | Arctic Wind x3 / Lightning Marble x3 (100%) | Underdogs Secret x15 | 24% |
| Ghost | 9999 | 810 | 1450 (2175) | Mana Sphere (100%) |  | Mana Sphere x2 | Phoenix Down x2 / Farplane Shadow (100%) | Mega Phoenix x38 | 24% |
| Yenke Ronso | 9999 | 1500 | 4500 (6750) | Return Sphere / Friend Sphere (100%) |  | Return Sphere x2 / Friend Sphere x2 | Lv.3 Key Sphere / Lv.3 Key Sphere x2 (100%) | Potion | 100% |
| Defender | 12000 | 1300 | 2700 (4050) | Power Sphere x2 (100%) |  | Power Sphere x4 | Lunar Curtain / Lunar Curtain x2 (100%) | Stamina Tablet x20 | 24% |
| Zu | 12000 | 1200 | 1200 (1800) | Power Sphere / Power Sphere x2 (100%) | Albhed Potion x2 (100%) | Power Sphere x2 / Power Sphere x4 | Smoke Bomb x3 / Smoke Bomb x4 (100%) | Skill Sphere x2 | 100% |
| Sandragora | 12750 | 336 | 540 (1080) | Mana Sphere (100%) | Albhed Potion x2 (100%) | Mana Sphere x2 + Albhed Potion x4 | Remedy x2 / Musk x10 (100%) | Remedy x99 | 6% |
| Master Coeurl | 13000 | 2030 | 6500 (9750) | Lv.1 Key Sphere / Friend Sphere (100%) |  | Lv.1 Key Sphere x2 / Friend Sphere x2 | Farplane Shadow x2 / Farplane Shadow x4 (100%) | Warp Sphere | 24% |
| Tonberry | 13500 | 2000 | 6500 (9750) | Power Sphere / Lv.2 Key Sphere (100%) |  | Power Sphere x2 / Lv.2 Key Sphere x2 | Hi Potion / Farplane Shadow (100%) | Amulet x2 | 50% |
| Evrae Altana | 16384 | 3000 | 5800 (8700) | Blk Magic Sphere (100%) |  | Blk Magic Sphere x2 | Water Gem x2 / Healing Spring (100%) | Potion | 100% |
| Sinspawn Genais | 20000 | 10000 | 1800 (2700) | Return Sphere (100%) |  | Return Sphere x2 | Star Curtain / Shining Gem (100%) | Potion | 100% |
| Puroboros | 20000 | 970 | 3200 (6400) | Mana Sphere / Lv.1 Key Sphere (100%) |  | Mana Sphere x2 / Lv.1 Key Sphere x2 | Fire Gem x3 / Fire Gem x4 (100%) | Shining Gem x36 | 5% |
| Evrae | 32000 | 2600 | 5400 (8100) | Blk Magic Sphere (100%) |  | Blk Magic Sphere x2 | Water Gem / Water Gem x2 (100%) | Potion | 100% |
| Gemini | 36000 | 1111 | 7800 (11700) | Power Sphere / Power Sphere x2 (100%) |  | Power Sphere x2 / Power Sphere x4 | Light Curtain / Light Curtain x2 (100%) | Mana Tonic x10 | 31% |
| Gemini | 36000 | 1111 | 7800 (11700) | Power Sphere / Power Sphere x2 (100%) |  | Power Sphere x2 / Power Sphere x4 | Light Curtain / Light Curtain x2 (100%) | Stamina Tonic x10 | 31% |
| Sin | 36000 | 10000 | 18000 (27000) | MP Sphere (100%) |  | MP Sphere x2 | Stamina Spring x3 / Stamina Spring x4 (100%) | Potion | 100% |
| Sanctuary Keeper | 40000 | 6500 | 11000 (16500) | Return Sphere (100%) |  | Return Sphere x2 | Turbo Ether / Turbo Ether x2 (100%) | Potion | 100% |
| Mimic | 40000 | 50000 | 0 (0) |  |  |  |  |  |  |
| Spectral Keeper | 52000 | 7000 | 12000 (18000) | Lv.4 Key Sphere (100%) |  | Lv.4 Key Sphere x2 | Ether / Turbo Ether (100%) | Potion | 100% |
| Mimic | 60000 | 50000 | 0 (0) |  |  |  |  |  |  |
| Right Fin | 65000 | 10000 | 17000 (25500) | Lv.3 Key Sphere (100%) |  | Lv.3 Key Sphere x2 | X Potion / Shining Gem (100%) | Potion | 100% |
| Left Fin | 65000 | 10000 | 16000 (24000) | HP Sphere (100%) |  | HP Sphere x2 | Mega Potion / Supreme Gem (100%) | Potion | 100% |
| Seymour Omnis | 80000 | 12000 | 24000 (36000) | Lv.3 Key Sphere / Lv.3 Key Sphere x2 (100%) |  | Lv.3 Key Sphere x2 / Lv.3 Key Sphere x4 | Shining Gem / Supreme Gem (100%) | Potion | 100% |
| Land Worm | 80000 | 2200 | 22000 (33000) | Power Sphere / Lv.4 Key Sphere (100%) |  | Power Sphere x2 / Lv.4 Key Sphere x2 | Stamina Spring (100%) | Dark Matter x2 | 50% |
| Vidatu | 95000 | 0 | 10000 (10000) | MP Sphere / Dark Matter (100%) |  | MP Sphere x2 / Dark Matter x2 | Lightning Gem x4 / Mana Tonic (100%) |  | 100% |
| Sleep Sprout | 98000 | 0 | 10000 (10000) | Teleport Sphere / Dark Matter (100%) |  | Teleport Sphere x2 / Dark Matter x2 | Poison Fang x4 / Farplane Wind (100%) |  | 100% |
| Ultima Weapon | 99999 | 20000 | 40000 (50000) | Lv.3 Key Sphere x3 (100%) |  | Lv.3 Key Sphere x6 | Door To Tomorrow x10 / Door To Tomorrow x20 (100%) | Pendulum x99 | 100% |
| Cactuar King | 100000 | 0 | 8000 (8000) | Blessed Gem x3 / Dark Matter (100%) |  | Blessed Gem x6 / Dark Matter x2 | Chocobo Wing x2 / Designer Wallet (100%) |  | 100% |
| Pteryx | 100000 | 0 | 10000 (10000) | Evasion Sphere / Dark Matter (100%) |  | Evasion Sphere x2 / Dark Matter x2 | Smoke Bomb x4 / Candle Of Life (100%) |  | 100% |
| Chimerageist | 120000 | 0 | 8000 (8000) | Return Sphere / Dark Matter (100%) |  | Return Sphere x2 / Dark Matter x2 | Mana Spring x2 / Stamina Spring x2 (100%) |  | 100% |
| Yunalesca | 132000 | 9000 | 14000 (21000) | Lv.3 Key Sphere (100%) |  | Lv.3 Key Sphere x2 | Stamina Tablet / Farplane Wind (100%) | Potion | 100% |
| Sin | 140000 | 12000 | 20000 (30000) | Lv.3 Key Sphere (100%) |  | Lv.3 Key Sphere x2 | Ether / Supreme Gem (100%) | Potion | 100% |
| One-Eye | 150000 | 0 | 10000 (10000) | Magic Def Sphere / Dark Matter (100%) |  | Magic Def Sphere x2 / Dark Matter x2 | Lunar Curtain x3 / Blessed Gem (100%) |  | 100% |
| Espada | 280000 | 0 | 8000 (8000) | Rename Card / Dark Matter (100%) |  | Rename Card x2 / Dark Matter x2 | Farplane Shadow x4 / Farplane Wind (100%) |  | 100% |
| Stratoavis | 320000 | 0 | 8000 (8000) | Amulet x2 / Dark Matter (100%) |  | Amulet x4 / Dark Matter x2 | Smoke Bomb x3 / Stamina Spring x2 (100%) |  | 100% |
| Coeurlregina | 380000 | 0 | 8000 (8000) | Shining Gem x3 / Dark Matter (100%) |  | Shining Gem x6 / Dark Matter x2 | Farplane Wind x2 / Blessed Gem (100%) |  | 100% |
| Abaddon | 380000 | 0 | 8000 (8000) | Mana Tablet / Dark Matter (100%) |  | Mana Tablet x2 / Dark Matter x2 | Purifying Salt x3 / Shining Gem (100%) |  | 100% |
| Kottos | 440000 | 0 | 8000 (8000) | Healing Spring x20 / Dark Matter (100%) |  | Healing Spring x40 / Dark Matter x2 | Stamina Spring x4 / Soul Spring x2 (100%) |  | 100% |
| Abyss Worm | 480000 | 0 | 8000 (8000) | Stamina Tonic / Dark Matter (100%) |  | Stamina Tonic x2 / Dark Matter x2 | Shadow Gem x4 / Stamina Tablet (100%) |  | 100% |
| Don Tonberry | 480000 | 0 | 8000 (8000) | Farplane Wind x3 / Dark Matter (100%) |  | Farplane Wind x6 / Dark Matter x2 | Candle Of Life x2 / Designer Wallet (100%) |  | 100% |
| Bomb King | 480000 | 0 | 10000 (10000) | Door To Tomorrow / Dark Matter (100%) |  | Door To Tomorrow x2 / Dark Matter x2 | Fire Gem x4 / Shining Gem (100%) |  | 100% |
| Right Arm | 500000 | 0 | 10000 (12000) | Dark Matter / Master Sphere (100%) |  | Dark Matter / Master Sphere | Elixir (100%) |  |  |
| Left Arm | 500000 | 0 | 10000 (12000) | Dark Matter / Master Sphere (100%) |  | Dark Matter / Master Sphere | Elixir (100%) |  |  |
| Jormungand | 520000 | 0 | 8000 (8000) | Supreme Gem x2 / Dark Matter (100%) |  | Supreme Gem x4 / Dark Matter x2 | Petrify Grenade x4 / Three Stars (100%) |  | 100% |
| Catoblepas | 550000 | 0 | 8000 (8000) | Three Stars / Dark Matter (100%) |  | Three Stars x2 / Dark Matter x2 | Healing Spring x3 / Stamina Tonic (100%) |  | 100% |
| Hornet | 620000 | 0 | 10000 (10000) | Accuracy Sphere / Dark Matter (100%) |  | Accuracy Sphere x2 / Dark Matter x2 | Poison Fang x4 / Purifying Salt x2 (100%) |  | 100% |
| Vorban | 630000 | 0 | 8000 (8000) | Friend Sphere / Dark Matter (100%) |  | Friend Sphere x2 / Dark Matter x2 | Healing Spring x2 / Stamina Tablet (100%) |  | 100% |
| Malboro Menace | 640000 | 0 | 8000 (8000) | Mana Tonic x2 / Dark Matter (100%) |  | Mana Tonic x4 / Dark Matter x2 | Remedy x4 / Mana Spring x2 (100%) |  | 100% |
| Ornitholestes | 800000 | 0 | 10000 (10000) | Gamblers Spirit x2 / Dark Matter (100%) |  | Gamblers Spirit x4 / Dark Matter x2 | Rename Card / Chocobo Wing (100%) |  | 100% |
| Dark Valefor | 800000 | 0 | 10000 (15000) | Dark Matter / Master Sphere (100%) |  | Dark Matter x2 / Master Sphere x2 | X Potion x2 / Elixir (100%) |  | 100% |
| Fenrir | 850000 | 0 | 10000 (10000) | Agility Sphere / Dark Matter (100%) |  | Agility Sphere x2 / Dark Matter x2 | Chocobo Feather x2 / Chocobo Wing (100%) |  | 100% |
| Tanket | 900000 | 0 | 10000 (10000) | Defense Sphere / Dark Matter (100%) |  | Defense Sphere x2 / Dark Matter x2 | Light Curtain x4 / Lunar Curtain x4 (100%) |  | 100% |
| Omega Weapon | 999999 | 30000 | 50000 (60000) | Lv.4 Key Sphere x3 (100%) |  | Lv.4 Key Sphere x6 | Gamblers Spirit x30 (100%) | Potion x99 | 100% |
| Dark Shiva | 1100000 | 0 | 20000 (30000) | Dark Matter / Master Sphere (100%) |  | Dark Matter x2 / Master Sphere x2 | Mana Tablet x2 / Elixir (100%) |  | 100% |
| Fafnir | 1100000 | 0 | 10000 (8000) | Light Curtain x20 / Dark Matter (100%) |  | Light Curtain x40 / Dark Matter x2 | Gold Hourglass x2 / Stamina Spring x2 (100%) |  | 100% |
| Juggernaut | 1200000 | 0 | 8000 (8000) | Strength Sphere / Dark Matter (100%) |  | Strength Sphere x2 / Dark Matter x2 | Lunar Curtain x4 / Shining Gem (100%) |  | 100% |
| Dark Ixion | 1200000 | 0 | 20000 (30000) | Dark Matter / Master Sphere (100%) |  | Dark Matter x2 / Master Sphere x2 | Stamina Tablet x2 / Elixir (100%) |  | 100% |
| Earth Eater | 1300000 | 0 | 50000 (50000) | Fortune Sphere / Dark Matter (100%) |  | Fortune Sphere x2 / Dark Matter x2 | Gamblers Spirit / Lv.1 Key Sphere (100%) |  | 100% |
| Nega Elemental | 1300000 | 0 | 10000 (10000) | Twin Stars x2 / Dark Matter (100%) |  | Twin Stars x4 / Dark Matter x2 | Star Curtain x4 / Twin Stars (100%) |  | 100% |
| Jumbo Flan | 1300000 | 0 | 10000 (10000) | Magic Sphere / Dark Matter (100%) |  | Magic Sphere x2 / Dark Matter x2 | Lunar Curtain x4 / Mana Tablet (100%) |  | 100% |
| Dark Ifrit | 1400000 | 0 | 20000 (30000) | Dark Matter / Master Sphere (100%) |  | Dark Matter x2 / Master Sphere x2 | Mega Phoenix x2 / Elixir (100%) |  | 100% |
| Greater Sphere | 1500000 | 0 | 50000 (50000) | Luck Sphere / Dark Matter (100%) |  | Luck Sphere x2 / Dark Matter x2 | Gamblers Spirit / Return Sphere (100%) |  | 100% |
| Dark Yojimbo | 1600000 | 0 | 8000 (10000) | Dark Matter / Master Sphere (100%) |  | Dark Matter x2 / Master Sphere x2 | Stamina Tonic x2 / Elixir (100%) |  | 100% |
| Shinryu | 2000000 | 0 | 50000 (50000) | Wings To Discovery / Dark Matter (100%) |  | Wings To Discovery x2 / Dark Matter x2 | Gamblers Spirit / Three Stars (100%) |  | 100% |
| Dark Mindy | 2000000 | 0 | 10000 (12000) | Dark Matter / Master Sphere (100%) |  | Dark Matter x2 / Master Sphere x2 | Teleport Sphere / Elixir (100%) |  | 100% |
| Ironclad | 2000000 | 0 | 10000 (10000) | HP Sphere / Dark Matter (100%) |  | HP Sphere x2 / Dark Matter x2 | Light Curtain x4 / Stamina Tablet (100%) |  | 100% |
| Catastrophe | 2200000 | 0 | 50000 (50000) | Designer Wallet / Dark Matter (100%) |  | Designer Wallet x2 / Dark Matter x2 | Gamblers Spirit / Lv.2 Key Sphere (100%) |  | 100% |
| Dark Sandy | 2500000 | 0 | 10000 (12000) | Dark Matter / Master Sphere (100%) |  | Dark Matter x2 / Master Sphere x2 | Friend Sphere / Elixir (100%) |  | 100% |
| Th’uban | 3000000 | 0 | 50000 (50000) | Underdogs Secret / Dark Matter (100%) |  | Underdogs Secret x2 / Dark Matter x2 | Gamblers Spirit / Teleport Sphere (100%) |  | 100% |
| Dark Cindy | 3000000 | 0 | 10000 (12000) | Dark Matter / Master Sphere (100%) |  | Dark Matter x2 / Master Sphere x2 | Return Sphere / Elixir (100%) |  | 100% |
| Dark Bahamut | 4000000 | 0 | 30000 (40000) | Dark Matter / Master Sphere (100%) |  | Dark Matter x2 / Master Sphere x2 | Twin Stars x2 / Elixir (100%) |  | 100% |
| Neslug | 4000000 | 0 | 50000 (50000) | Pendulum / Dark Matter (100%) |  | Pendulum x2 / Dark Matter x2 | Gamblers Spirit / Friend Sphere (100%) |  | 100% |
| Ultima Buster | 5000000 | 0 | 50000 (50000) | Winning Formula / Dark Matter (100%) |  | Winning Formula x2 / Dark Matter x2 | Gamblers Spirit / Lv.3 Key Sphere (100%) |  | 100% |
| Dark Anima | 8000000 | 0 | 30000 (40000) | Dark Matter / Master Sphere (100%) |  | Dark Matter x2 / Master Sphere x2 | Three Stars x2 / Elixir (100%) |  | 100% |
| Nemesis | 10000000 | 0 | 55000 (55000) | Warp Sphere / Dark Matter (100%) |  | Warp Sphere x2 / Dark Matter x2 | Lv.4 Key Sphere / Warp Sphere (100%) |  | 100% |
| Penance | 12000000 | 0 | 60000 (65000) | Master Sphere x3 (100%) |  | Master Sphere x6 | Elixir / Megalixir x2 (100%) |  | 100% |
