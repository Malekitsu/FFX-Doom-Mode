# Changelog

## 1.1.0 (not released yet)

### Installation

- The mod now runs on the official Fahrenheit v1.0.0-alpha12, which is included in the archive. It still loads by itself when you start the game from Steam.
- The .NET runtime is no longer included. Install the .NET 10 Runtime (x86) and the Visual C++ Redistributable (x86). If one is missing, a message at startup tells you.
- The mod keeps its own saves, separate from your normal ones. To continue an older game, copy your save files into the mod's save folder.

### Settings

- The mod has a settings file, `settings.ini`, in its folder (`mods\ffx_doom` in the Fahrenheit folder). It is created the first time you start the game with the mod, with every option at its default. Each option is a line ending in `= true` or `= false`. A change applies the next time you start the game. Updates never overwrite the file: they only add their new options at the end.
- **Japanese Voices** (off by default): Japanese voices and sound effects, in the game and in the videos, with the text in your language.
- **Battle Menu Latency Fix** (on by default): the pages of the battle menu respond at once, without their opening wait and slide-in. In the original game each page ignores the buttons for 0.3 to 0.45 seconds after it opens.
- **Restore Formation After Battle** (on by default): after a battle the party goes back to the formation it had before it. Version 1.0 already did this; now you can turn it off.
- **Gear Abilities In Loot Screen** (on by default): the loot screen after a battle lists the abilities of each piece of gear under its name.

### Sphere Grid

- New games always use the Expert Sphere Grid. The game no longer asks you to choose.
- **Return Sphere** now resets the character who uses it. The character goes back to their starting node with only their starting nodes active, and gets back every sphere level spent and every sphere used on the nodes they lose. They also lose the abilities of those nodes. It no longer moves a character to another node.
- **Clear Sphere** now undoes a stat sphere. Use it on any node, anywhere on the grid, that was filled with a Strength, Defense, Magic, Magic Def, Agility, Evasion, Accuracy, Luck, HP or MP Sphere. The node becomes empty again and the sphere returns to your inventory. It no longer works on other nodes.
- The Bribe node is replaced by a Luck +4 node. This applies to new games.
- Four Strength +3 nodes on the side paths around Tidus's route are now Strength +2: the ones to the right of Provoke and of Delay Attack, the one just before Slow, and the one on the side path Tidus shares with Auron. This applies to new games.
- Spent sphere levels are counted up to 255. The game stopped at 101, which also let high-level characters ignore the area level caps.
- Moving along paths a character has already opened costs no sphere levels; only the steps onto new paths cost one level each. The game charged one level for every four steps on opened paths. Move is available even with 0 sphere levels, to walk the opened paths.

Saves from an earlier version: the mod remembers which sphere was used on a node only from this version on. A Clear Sphere cannot undo a stat sphere used before, and a reset gives back the standard sphere for nodes activated before.

### Spheres

- Attribute, Master, Friend, Teleport and Warp Spheres are removed. Wherever the game would give you one, you get a Clear Sphere.
- Special, Skill, Wht Magic and Blk Magic Spheres are limited to 6 of each per playthrough. After that you get an Ability Sphere instead. Spheres returned by a Return Sphere do not count. In a save from an earlier version, the count starts now.

### AP

- The area level caps are applied level by level. One large AP reward can no longer carry a character past the cap.

### Agility

- Agility no longer works in steps. In the original game only certain values made a character faster (for example 44, 62, 98 and 170) and every point in between did nothing. Now every point shortens the wait between turns, for the party and for monsters alike.
- At those values the speed is the same as before, so nobody gets slower. In between you are faster than before: up to a third more turns just below 170.
- Agility above 170 keeps counting: at 255 you get about a quarter more turns than at 170.
- The first turn of a battle and the Delay skills work as before.

### Statuses

- Buffs no longer run out after a set number of turns: Haste, Protect, Shell and Reflect last as in the original game, and so does Slow on monsters. Version 1.0 limited Haste to 5 turns, Protect, Shell and Reflect to 10, and Slow on monsters to 3.
- **Haste** and **Slow** are weaker. Haste divides the wait between turns by 1.5 instead of 2, Slow multiplies it by 1.5 instead of 2. This applies to monsters too, and to the first turn of a battle.
- White magic buffs are quicker to cast: after Protect, Shell, Reflect or Regen your next turn comes sooner than after an attack (rank 2 instead of 3; an attack is 3).
- **Cheer**, **Focus**, **Aim**, **Reflex** and **Luck** work on one party member, **Jinx** on one enemy, once. They no longer stack: on someone who already has it, the command misses, as a spell does (no dodge). A KO no longer removes them.
  - Cheer: +25% to the physical damage they deal, -20% to the physical damage they take.
  - Focus: +25% to the magical damage they deal, -20% to the magical damage they take.
  - Physical is any damage worked out from Strength, magical any damage worked out from Magic: overdrives and the special moves of bosses count too. Damage that is a share of HP (Demi) is neither.
  - Aim: +25 Accuracy. Reflex: +25 Evasion. Each use used to add 10 to the chance to hit, or take 10 off it.
  - Luck: +15 Luck. Jinx: -15 Luck to an enemy, in full even when its Luck is lower. Each use used to add 1 to the chance to hit and to land a critical hit.

### Monsters

- The Sinscales on the S.S. Liki come in five waves of three, each weaker than the one before: 500, 400, 300, 200 and 100 HP, Strength 19 down to 15. After the fifth wave no more come. Their description says so. They give 6, 5, 4, 3 and 2 AP (9, 8, 6, 5 and 3 when overkilled) instead of 2.
- **Elite monsters.** In random battles every monster has a 5% chance to be an elite, bigger and dark red. An elite has 4 times the HP, deals 75% more damage and has 50% more Agility. Harmful statuses have 25 points less chance to land on it: 50% becomes 25%. It gives 4 times the AP, and 1.5 times that when you overkill it; the area level caps still apply. It always drops a piece of gear, one tier above the best its area drops (see Weapons and armor). Bosses and story battles never have elites.
- Sinspawn Ammes has 2,400 HP, as in the original game, instead of 3,600.
- Every monster has at least 10 Luck. Some had 1, among them Sinscales, Sahagins, Magic Urns, Oblitzerator, the Magus Sisters, Nemesis and Yu Yevon: the party now hits and lands critical hits on them a little less often, and they hit a little more often.

### Weapons and armor

- These abilities can no longer be customized: Break Damage Limit, Break HP Limit, Break MP Limit, Evade & Counter, Triple Overdrive, Overdrive → AP, Double AP, Triple AP, Auto-Med, Auto-Phoenix, Ribbon, Distill Power, Distill Mana, Distill Speed and Distill Ability.
- Every character breaks the damage, HP and MP limits without any ability: damage and HP go up to 99,999, MP up to 9,999.
- Critical hits no longer depend on gear. With Attack and the physical skills the party's chance is a fixed 5% plus the difference in Luck, as before. It used to be the weapon's bonus plus the armor's: 3% each on almost every piece, more on some dropped ones. Monsters, Overdrives and the other skills with a bonus of their own are unchanged.
- Gear that comes with Evade & Counter or Triple Overdrive, such as the Celestial Weapons, has Counterattack or Double Overdrive instead.
- Counterattack is customized with 1 Clear Sphere. It needed a Friend Sphere.
- Strength, Magic, Defense and Magic Def +x% no longer change damage by a percent: they add points to the stat. Strength +3%, +5%, +10% and +20% become Strength **+1, +2, +3 and +4**; Magic becomes **+2, +4, +6 and +8**; Defense and Magic Def become **+4, +8, +12 and +16**. Gear you already own gets the new values.
- One MP Cost becomes **Quarter MP Cost**: commands cost a quarter of their MP, rounded up, instead of 1 MP.
- Sensor works for the whole party as long as any party member has it equipped, including the ones in reserve.
- No Encounters only works against weaker enemies: at least one party member must have reached the level cap of the area.
- The elemental defenses no longer halve, cancel or absorb damage. Ward, Proof and Eater are now **-40%**, **-60%** and **-75%** to the damage of that element, and are named that way (for example Fire -40%). Aeons keep their own elemental defenses. A character with more than one defense against the same element (for example Fire -40% and Elements -75%) only gets the strongest: they do not add up.
- Capture, Auto-Med, Auto-Phoenix, Ribbon, the four Distill abilities, Overdrive → AP, Double AP and Triple AP are removed from the gear you buy or find and from monster drops. A piece that had one keeps the slot, empty: for example the Celestial Weapons that had Double AP. Gear you already own keeps them. The Monster Arena still sells its weapons, without Capture.
- Gear dropped by monsters now comes in **tiers**, from 0 to 6. Each area has its own chances of each tier: tier 0 at the start of the game, up to tier 5 in the last areas. Only elites drop tier 6 (see Monsters). The tier decides how many slots and abilities a piece has and which abilities it can get: the weaker abilities drop early and the stronger ones later, and tiers 5 and 6 only give the strongest version of each ability. Auto-Haste drops only at tier 6. The abilities no longer depend on the monster, and a monster no longer always gives the same ability.
- Monsters that seldom drop gear (a chance of 16 in 255, about 6%, or less) now drop it twice as often. The others drop it as before.
- On gear dropped by monsters, Piercing is only for Auron and Kimahri, Strength +x never for Yuna and Lulu, and Magic +x never for Tidus, Auron and Wakka. A weapon dropped for Auron or Kimahri up to tier 4 always has Piercing, in one more slot than its tier gives; at tiers 5 and 6 Piercing is one of the abilities the weapon can draw.
- SOS NulTide, SOS NulFrost, SOS NulShock and SOS NulBlaze become **NulTide**, **NulFrost**, **NulShock** and **NulBlaze**: the character has that Nul from the start of every battle, instead of when HP is low. Monsters drop them at tiers 2 to 4.
- Gear can now have a **5th slot**. Only the best drops have one: 1 piece in 10 at tier 5, 1 in 2 at tier 6. It works like the other four, and Customize fills it once they are full.
- **Brotherhood** grows with the story. Wakka gives it with Strength +1 and five slots, and it gets better each time one of the main bosses falls: Sinspawn Echuilles, Sinspawn Geneaux, Sinspawn Gui, Seymour, Evrae, Seymour Natus, Seymour Flux, Yunalesca and Sin (its head, fought from the airship). Along the way it gains Sensor, then Waterstrike, Icestrike and Lightningstrike one at a time; after Seymour Natus the three become Tetrastrike, and then come Agility and First Strike. At its best, after Sin, it has Strength +5, Drain, Tetrastrike, Agility +25 and First Strike. As in the original game it cannot be customized. It no longer gets the game's own upgrade after the Farplane. In a game already in progress it catches up when the next of these bosses falls. With the game in Japanese, Korean or Chinese it only starts with Strength +1 and does not grow.
- **New abilities**, found only on gear dropped by monsters: they have no recipe. They add up with each other and with the game's abilities.
  - Weapons: **Drain** and **Magic Drain** (recover HP equal to 10% of the physical or magical damage dealt), Strength +5, Magic +10, Agility +5 to +25, Luck +3 to +15, Accuracy +5 to +25, All Stats +1 to +4 (every stat but HP and MP), **Blood Magic** (MP costs are paid with HP: 20 HP per MP) and **Tetrastrike** (adds all four elements to attacks and skills).
  - Armor: HP +40%, MP +40%, Defense +20, Magic Def +20, Evasion +8 to +40, All Stats +1 to +4, Damage Taken -3% to -15%, **SOS NulAll** (all four Nul spells when HP is low), **Unstoppable** (protects against petrification, slow and sleep), **Mind Fortitude** (confusion, berserk and sleep), **Purity** (zombie, poison, silence and darkness), **Mana Shield** (hits that would not kill take MP before HP: 1 MP per 10 damage) and Elements -75% (fire, ice, lightning and water damage).
  - With the game in Japanese, Korean or Chinese these abilities do not exist and never drop.

### Boosters

- The booster that keeps the party's HP and MP full is removed.
- The encounter booster no longer turns random battles off: it switches between normal and double encounters. The other boosters work as before.

### Text

- New names and descriptions for the changed spheres and abilities and for the new abilities, and new descriptions for Cheer, Focus, Aim, Reflex, Luck and Jinx, in English, Italian, French, German and Spanish. Japanese, Korean and Chinese keep the original text.

### Fixes

- The special moves of monsters and bosses that work from Strength or Magic now count as physical or magical attacks, like their normal ones. Many counted as neither, so the defenses that only work against physical or magical attacks did nothing against them, for example Defend and Sentinel, or Power Break and Magic Break on the monster.
- Defense and Magic Def of the party now reduce damage by exactly 0.9875 to the power of the stat, as version 1.0 meant. A calculation error took about 9% more off every hit, so monsters now deal about 10% more damage to the party. Armor Break and Mental Break on a party member now take away all of that stat's reduction.
- Ghost: fixed its HP. A calculation error multiplied it by 0 instead of 0.6.
- Biran and Yenke Ronso: fixed their HP being set to 0 when the battle started a second time in the same play session.
- The mod's base stats for the characters (more Defense and Magic Def for everyone; less MP for Yuna, Kimahri and Lulu; more HP and Strength for Kimahri) now apply from the start of a new game and to every save you load. Before, they only took effect after the first battle.
