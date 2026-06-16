# Ashen Village Story, Quest, and CG Plan

## Current Main Story

The current version takes place entirely within Ashen Village. The player awakens beside an abandoned shrine, helps the surviving villagers clear out monsters and restore the resource loop, then defeats the Ashen Knight deep within the village.

Main story flow:

1. The player awakens at the shrine.
2. Speak with Sister Eileen to learn what happened to the village.
3. Clear the ruined road at the left village entrance.
4. Help Blacksmith Wulf collect copper ore and learn equipment progression.
5. Get information from Merchant Rook about deeper village areas and monster materials.
6. Enter the boss area and defeat the Ashen Knight.
7. Return to Sister Eileen and confirm that the village has briefly returned to calm.

## Current Quest Chain

Quest resource path:

`Assets/Quests/Resources/QuestDefinitions`

| Quest ID | Title | NPC | Objective | Story Purpose |
| --- | --- | --- | --- | --- |
| `q001_awakening` | Awakening in Ash | Sister Eileen | Speak with Sister Eileen | Establish the player's awakening and the village crisis |
| `q002_clear_outskirts` | Clear the Left Gate | Sister Eileen | Defeat 3 `basic_enemy` enemies | Teach basic combat |
| `q003_copper_for_blacksmith` | Copper for the Blacksmith | Blacksmith Wulf | Collect 3 `copper_ore` items | Introduce mining and equipment growth |
| `q004_merchant_intel` | The Merchant's Ashen Intel | Merchant Rook | Speak with Merchant Rook | Introduce material trading and boss-area hints |
| `q005_defeat_ashen_knight` | End the Ashen Knight | Sister Eileen | Defeat `fallen_knight` | Complete the current main-story loop |

## CG Rules

The current version uses only 3 key CG images. All other story beats are delivered through NPC dialogue, quest logs, and environmental storytelling.

### 1. Opening CG

Trigger timing:

When starting a new game and entering `MainWorld`, before the player gains control for the first time.

Suggested content:

The abandoned shrine is covered in ash. A village bell rings in the distance. The player wakes among the ashes, with an old sword or broken emblem nearby.

Purpose:

Set the world tone and tell the player that this is a village trapped by ash.

### 2. Pre-Boss CG

Trigger timing:

When the player enters the boss courtyard, or after starting `q005_defeat_ashen_knight` and approaching the boss area.

Suggested content:

The Ashen Knight appears while dragging heavy armor. The bell falls silent, the courtyard wind drops, and the boss raises his head as the fight begins.

Purpose:

Elevate the Ashen Knight from a normal enemy into the endpoint of the current version.

### 3. Victory CG

Trigger timing:

After defeating the boss and completing `q005_defeat_ashen_knight`.

Suggested content:

The chapel flame steadies. Ash continues to fall, but it no longer burns. Sister Eileen and the survivors look toward the deeper village. The village is not fully saved, but it has finally earned one quiet night.

Purpose:

Give the current version a clear ending and tell the player that the Ashen Village main loop is complete.

## Non-CG Story Beats

These moments should be presented through dialogue and quest text rather than CG:

- First meeting with Sister Eileen: handled through the dialogue for `q001_awakening`.
- Feedback after clearing the village entrance: handled through completion dialogue for `q002_clear_outskirts`.
- Blacksmith equipment repair: handled through `q003_copper_for_blacksmith` completion dialogue and blacksmith trading.
- Merchant explanation of monster materials: handled through `q004_merchant_intel` dialogue.
- The village's brief quiet after the boss fight: show the victory CG, then close with Sister Eileen's final dialogue.

## Scene Setup Notes

Sister Eileen:

- Add 3 `QuestGiverInteractable` components.
- Assign `q001_awakening`, `q002_clear_outskirts`, and `q005_defeat_ashen_knight`.

Blacksmith Wulf:

- Add `QuestGiverInteractable`.
- Assign `q003_copper_for_blacksmith`.

Merchant Rook:

- Add `QuestGiverInteractable`.
- Assign `q004_merchant_intel`.

Basic enemies:

- Use `questEnemyId = basic_enemy`.

Boss Ashen Knight:

- Use `bossQuestId = fallen_knight`.

Copper ore:

- Drop or grant `copper_ore`.

## Inventory and Quest Viewing

The player can view quests in two ways:

- Press `Q` to open the standalone quest log.
- Press `B` to open the inventory, then switch to `Quests` on the right side.

The inventory quest tab displays:

- Active quests.
- Ready-to-turn-in quests.
- Completed quests.
- Objective progress for each quest.

## Statue Rest and Refresh Rules

The statue now acts like a rest point:

- After selecting a save slot and saving successfully in the statue menu, a rest is triggered.
- Player health, stamina, mana, and poise are fully restored.
- Normal enemies respawn.
- Ranged enemies respawn.
- Mineable resources respawn.
- Dynamic drops are cleaned up to prevent duplicate piles.
- The boss does not respawn by default, so the main story remains complete after victory.

If an enemy or resource should not refresh after resting, disable `respawnAtStatue` on that object.

## Future Extensions

- Add `CGTrigger` to play the 3 CG images according to quest state.
- Add a boss-area trigger dedicated to playing the pre-boss CG.
- Add "Return to Main Menu" or "Continue Exploring" buttons after the victory CG.
