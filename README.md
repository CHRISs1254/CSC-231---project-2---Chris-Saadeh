                                            # SoulBound

CSC 231 Project 3: Platformer Full Game, by Chris Saadeh

**Play it in your browser:** https://chris-sa.itch.io/soulbound

**Name:** Jack Vane.

**Backstory:** Jack is bound to the graveyard by a curse. Every soul he frees weakens it, and the portal at the end is his way out.

## Levels

- **Level 1:** the graveyard, with ghosts and skeletons that rise from the ground. Improved from Project 2.
- **Level 2:** new moving platforms and a new enemy, the hell-gato, which glows and then charges at you.
- **Level 3:** new crumbling platforms and cursed souls that look normal but chase you and explode. It ends with the final boss.

Levels unlock one by one, and your progress is saved.

## Controls

| Action | Keys |
|---|---|
| Move | A / D or Left / Right arrows |
| Jump | Space (hold for a higher jump) |
| Dash | Q or Left Shift |
| Attack | J, X or Left Click |
| Pause | Esc |
| Mute / unmute | M |

## Tools & Credits

### Who made what
- **Game design, level design, character, story and all ideas:** Chris Saadeh.
  Every creative decision in the game is mine.
- **Code and UI support:** Claude, which helped me write and fix the C# scripts
  (player movement, enemies, health, menus, parallax, dash trail, ash effect) and build the
  editor tools that set up and style the UI. I directed all of it and can explain the code.

**Engine:** Unity 6 (6000.3), 2D URP

### Art
- **Gothicvania Cemetery** by Luis Zuno (Ansimuz): hero, ghost and skeleton sprites,
  graveyard tileset, sky and graveyard backgrounds, props.
  https://ansimuz.itch.io/gothicvania-cemetery | License: CC0 (public domain, no credit required)
- **Dark Ages UI** by Hypnobius: menu frames, buttons and health bar.
  https://hypnobius.itch.io/dark-ages-ui | License: free for personal and commercial use, credit optional
- **Pixel Art Animated Portal** by Frostwindz: the end-of-level portal.
  https://frostwindz.itch.io/pixel-art-fantasy-animated-portal | License: free for personal and commercial use, no redistribution
- **Soul sprite:** NoobGodoter's spritesheet. 
- **Art made with AI:** the fence, lantern, candles, bats, fog, crumbling platform, explosion, smoke, portal glow, sparks, the boss's eyes, shadow, cracks and broken pieces, and the Jack statue were made by Claude for this game. The ideas were mine: I decided which assets I wanted, directed how they should look, and approved them before they went into the game.

### Font
- **Gothic Pixel Font** by leonardocosta (made with FontStruct).
  https://fontstruct.com/fontstructions/show/1344429 | License: CC BY 3.0 (credit required)
- **Liberation Sans** (TextMeshPro default font, used for the controls list and numbers) | License: SIL Open Font License

### Sound and music
- **Sound effects from the pack:** jump, sword, hurt, enemy die and skeleton rise come from the
  Gothicvania Cemetery pack by Ansimuz (CC0).
- **Sound effects made with AI:** all the other sounds in `Assets/Resources/Sounds` were made with code by Claude
  for this game. Most of them are changed and mixed versions of the pack sounds above.
- **Music:** "sci_fi_platformer04_main_loop", included in the Gothicvania Cemetery pack by Ansimuz (CC0 per the pack license).
