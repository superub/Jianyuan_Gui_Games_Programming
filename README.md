# Jianyuan Gui Games Programming

This repository contains my Games Programming coursework and the main Unity final project.

## Featured Project: Ashen Spire

`ashen-spire/` is the main final project: a 2D pixel ACT/ARPG vertical slice built in Unity.

The game is set in a ruined ash-covered village. The player wakes near a shrine, explores the village, talks to NPCs, gathers resources, fights monsters, upgrades abilities, and eventually challenges the Ashen Knight boss.

## Project Snapshot

- Engine: Unity 2022.3.62f3
- Genre: 2D side-scrolling ACT/ARPG
- Theme: dark fantasy village, ash, ruins, shrine, fallen knight
- Current scope: one playable village map vertical slice
- Main scene: `ashen-spire/Assets/Scenes/MainWorld.unity`
- Start menu scene: `ashen-spire/Assets/Scenes/StartMenu.unity`

## Current Gameplay Features

- Player movement, jump, wall slide, dash, double jump, combo attacks, block, parry, charged attack, sword wave, ultimate skill, and enchant skill
- Health, mana, stamina, poise, strength, agility, defense, endurance, and progression stats
- Melee enemies, ranged enemies, boss enemy, poise break logic, loot drops, and resource nodes
- Inventory, equipment, consumables, quick slots, shops, chest rewards, and item pickups
- Quest system, NPC dialogue, CG cutscenes, shrine save/upgrade menu, and statue-based world refresh
- Main HUD, pause menu, skill guide, developer modifier, and save slots
- Scene music, player running sound, attack sound, ashfall ambience effect, and visual status shaders

## Repository Structure

```text
Jianyuan_Gui_Games_Programming/
  assignments/
    solar-system-demo/
  ashen-spire/
    Assets/
    Docs/
    Packages/
    ProjectSettings/
  demo/
  prototype.jpg
  README.md
```

## Unity Project Structure

```text
ashen-spire/Assets/
  Animations/
  Art/
  Audio/
  Editor/
  Items/
  Materials/
  Prefabs/
  Quests/
  Scenes/
  Scripts/
  Shaders/
  Tilemaps/
```

The script folder is organized by gameplay responsibility:

```text
Scripts/
  Audio/
  Bosses/
  Camera/
  Combat/
  Effects/
  Enemies/
  Interactables/
  Inventory/
  NPC/
  Player/
  Quests/
  Respawn/
  Save/
  Scene/
  UI/
```

## How To Open

1. Install Unity `2022.3.62f3` or a compatible Unity 2022.3 LTS version.
2. Open Unity Hub.
3. Add the project folder: `ashen-spire/`.
4. Open `Assets/Scenes/StartMenu.unity` or `Assets/Scenes/MainWorld.unity`.
5. Press Play.

## Notes

- Unity generated folders such as `Library/`, `Temp/`, `Logs/`, `obj/`, and `UserSettings/` are intentionally not committed.
- Large binary game assets may be tracked with Git LFS.
- The `assignments/` folder is kept separate from the final project.
- The `demo/` folder contains exported or presentation-related demo files when available.

## Current Goal

The current target is not a full multi-region game yet. The goal is a polished playable vertical slice with a complete village flow, stable combat, clear progression, NPC interaction, item systems, quests, and a final boss encounter.
