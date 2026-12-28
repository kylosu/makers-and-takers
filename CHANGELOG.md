# Changelog

<!-- Agent read route: read only the newest relevant release; locate older versions by searching `^## ` headings. -->

## 0.1.7 - 2026-12-29

### Added

- Added a button to the mod settings on RimWorld 1.7 that makes all the gear your colony has now neutral, including loot and bought gear. Gear marked as colony-made stays colony-made. Use it if gear from before you added the mod counts as made outside the colony.

### Fixed

- On RimWorld 1.7, fixed gear from before you added the mod counting as made outside the colony when another mod's container caused an error on the first load. Self-made Loved pawns could lose up to 10 mood over it. In a save where this already happened, use the new settings button.

## 0.1.6 - 2026-12-10

### Changed

- Stopped other factions from rolling the Self-made and Gleaner memes when the game makes their ideoligions, so they never get the Gear origin precepts. The Randomize button in the ideoligion editor also skips these memes, but you can still pick them by hand.
- When no ideoligion in the game has the Gear origin precept, the mod now does no work when the game reads armour, insulation, accuracy or weapon damage, or when colonists choose apparel. Its checks turn on as soon as an ideoligion adopts the precept, and turn off again if every ideoligion drops it.

## 0.1.5 - 2026-12-09

### Changed

- Made the Gear origin stat check cheaper on RimWorld 1.7. When no ideoligion in the game has the precept, armour, insulation, accuracy and weapon damage reads skip it entirely. How gear is judged is unchanged.

## 0.1.4 - 2026-12-06

### Fixed

- Unique weapons are now judged by who made them, like the weapon they're based on. Before, every unique weapon counted as neutral.
- Weapons customised with Unique Weapons Unbound keep their colony-made or neutral mark when they become unique or turn back into the base weapon.

## 0.1.3 - 2026-12-03

### Changed

- The mod settings now use number boxes instead of sliders, so you can type an exact value. Bonus and penalty boxes take a percentage.

## 0.1.2 - 2026-12-03

### Changed

- Self-made Loved colonists now take pride when the colony sells gear it made: +3 mood instead of -3. A custom value set in the mod settings is kept.

## 0.1.1 - 2026-12-03

### Added

- Added the Gear origin multiplier to the hover tooltip of held weapons and worn apparel, such as in the Gear tab.
- Added a Gear origin note to the melee damage per second breakdown, whose damage figures already include the multiplier.

### Changed

- Rewrote the mood and memory descriptions for Self-made and Gleaner pawns, in English, Simplified Chinese and Russian.
- Replaced the Gleaner meme icon with a hand-drawn loot sack and swords.

## 0.1.0 - 2026-12-03

First release.

### Added

- Added a Gear origin precept with Self-made and Gleaner levels, each at Liked and Loved, and the Self-made and Gleaner memes.
- Added a stat bonus or penalty on armour, insulation, accuracy, melee damage and ranged damage, depending on whether an item was made by the colony, made outside it, or is neutral.
- Added mood for Loved pawns: a penalty per off-side item and a bonus when everything fits.
- Added a memory for Self-made Loved colonists when the colony sells gear it made, and one for Gleaner Loved pawns when they strip gear from an enemy.
- Added an apparel preference for gear that fits a pawn's belief, and "allow colony-made" and "allow from outside the colony" apparel policy filters.
- Added an inspect line showing how an unworn item is judged.
- Added a mod settings window with a slider for every bonus, penalty, mood value and apparel preference.
- Added English, Simplified Chinese and Russian text.
