# Changelog

## 1.1.0 (not released yet)

### Installation

- The mod now runs on the official Fahrenheit v1.0.0-alpha12, which is included in the archive. It still loads by itself when you start the game from Steam.
- The .NET runtime is no longer included. Install the .NET 10 Runtime (x86) and the Visual C++ Redistributable (x86). If one is missing, a message at startup tells you.
- The mod keeps its own saves, separate from your normal ones. To continue an older game, copy your save files into the mod's save folder.

### Sphere Grid

- New games always use the Expert Sphere Grid. The game no longer asks you to choose.
- **Return Sphere** now resets the character who uses it. The character goes back to their starting node with only their starting nodes active, and gets back every sphere level spent and every sphere used on the nodes they lose. It no longer moves a character to another node.
- **Clear Sphere** now undoes a stat sphere. Use it on any node, anywhere on the grid, that was filled with a Strength, Defense, Magic, Magic Def, Agility, Evasion, Accuracy, Luck, HP or MP Sphere. The node becomes empty again and the sphere returns to your inventory. It no longer works on other nodes.
- The Bribe node is replaced by a Luck +4 node. This applies to new games.
- Spent sphere levels are counted up to 255. The game stopped at 101, which also let high-level characters ignore the area level caps.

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

### Weapons and armor

- These abilities can no longer be customized: Break Damage Limit, Break HP Limit, Break MP Limit, Evade & Counter, Triple Overdrive, Overdrive → AP, Auto-Med, Auto-Phoenix, Ribbon, Distill Power, Distill Mana, Distill Speed and Distill Ability.
- Every character breaks the damage, HP and MP limits without any ability: damage and HP go up to 99,999, MP up to 9,999.
- Gear that comes with Evade & Counter or Triple Overdrive, such as the Celestial Weapons, has Counterattack or Double Overdrive instead.
- Counterattack is customized with 1 Clear Sphere. It needed a Friend Sphere.
- Strength +3%, +5% and +10% now give +5%, +10% and +15%. The same goes for Magic, Defense and Magic Def. +20% is unchanged. Gear you already own gets the new values.
- One MP Cost becomes **Quarter MP Cost**: commands cost a quarter of their MP, rounded up, instead of 1 MP.
- Sensor works for the whole party as long as any party member has it equipped, including the ones in reserve.
- No Encounters only works against weaker enemies: at least one party member must have reached the level cap of the area.
- The elemental defenses no longer halve, cancel or absorb damage. Ward, Proof and Eater are now **-40%**, **-60%** and **-75%** to the damage of that element, and are named that way (for example Fire -40%). Aeons keep their own elemental defenses.
- Capture, Auto-Med, Auto-Phoenix, Ribbon and the four Distill abilities are removed from the gear you buy and from monster drops. The Monster Arena still sells its weapons, without Capture.
- Gear dropped by monsters now comes in **tiers**. Each area has its own chances of each tier, from 0 to 4. The tier decides how many slots and abilities a piece has and which abilities it can get. The abilities no longer depend on the monster, and a monster no longer always gives the same ability. How often monsters drop gear has not changed.

### Text

- New names and descriptions for the changed spheres and abilities in English, Italian, French, German and Spanish. Japanese, Korean and Chinese keep the original text.

### Fixes

- Ghost: fixed its HP. A calculation error multiplied it by 0 instead of 0.6.
- Biran and Yenke Ronso: fixed their HP being set to 0 when the battle started a second time in the same play session.
