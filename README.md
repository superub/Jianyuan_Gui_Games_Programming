# Jianyuan_Gui_Games_Programming
Games programming coursework repository for Unity assignments and the final game project.

## Overview
This repository is used to organize coursework deliverables, prototypes, and development documents for the Games Programming course.

The long-term featured project is **AshenSpire / 灰烬尖塔**:

- A dark fantasy 2D pixel ARPG with a roguelike trial tower
- Main loop: `overworld exploration -> enter the tower -> gain random blessings -> defeat bosses -> return with rewards -> grow stronger`
- Core theme: memory, fate, kingship, fire, and whether power saves the world or prolongs its curse

## Current Repository Contents
- [assignments/solar-system-demo](</D:/LearnProject/Jianyuan_Gui_Games_Programming/assignments/solar-system-demo>): completed Unity classroom assignment for an interactive solar system demo
- `prototype.jpg`: visual reference stored at repository root

Detailed setup and operation notes for the classroom assignment are documented in:

- [assignments/solar-system-demo/README.md](</D:/LearnProject/Jianyuan_Gui_Games_Programming/assignments/solar-system-demo/README.md>)

## Final Project Direction: AshenSpire
**AshenSpire / 灰烬尖塔** is planned as the final course project.

### Project Positioning
- Genre: `2D pixel ARPG + Roguelike trial tower`
- Structure: side-scrolling overworld exploration + tower dungeon runs
- Setting: dark fantasy, ruined kingdom, curse, ancient trial
- Engine target: `Unity 2022.3.62f3`
- Recommended template: `Universal 2D`

### One-Sentence Pitch
In a ruined kingdom consumed by ash, an amnesiac exile explores the overworld and challenges the Ashen Spire to recover lost power, uncover their identity, and decide the fate of a dying world.

### Core Gameplay Loop
1. Explore the main world and unlock new routes.
2. Fight enemies and elite encounters in ARPG-style combat.
3. Enter the Ashen Spire for roguelike trial runs.
4. Choose temporary blessings during the tower climb.
5. Defeat bosses and bring rewards back to the overworld.
6. Use permanent upgrades to push deeper into both exploration and tower progression.

### Planned World Structure
- Ashen Village
- Blackroot Forest
- Bellgrave Cemetery
- Outer Ring of the Kingdom
- Ashen Spire

### Major Characters
- The Nameless One
- Sister Aileen
- Ulf the Blacksmith
- Moen the Raven Merchant
- Voice of the Tower
- The Ashen King

## Development Roadmap
The project roadmap is organized into these eight stages:

1. Project initialization
2. Player core movement and control
3. Combat core systems
4. Main world exploration structure
5. Roguelike tower systems
6. Growth and reward systems
7. Story, UI, and audio
8. Polish, testing, and build export

Priority principle:

> Build the gameplay loop first, then expand content, then polish presentation.

## Repository Structure
```text
Jianyuan_Gui_Games_Programming/
  assignments/
    solar-system-demo/
  prototype.jpg
  README.md
```

Planned addition later in development:

```text
assignments/
  ashen-spire/
```

## Tools and Version Notes
- Unity-generated folders such as `Library/`, `Temp/`, and `Build/` are not committed
- The classroom solar system project and the final project should be kept as separate Unity projects
- Recommended Unity version for AshenSpire: `2022.3.62f3`

## Course Goal
The final deliverable is not just a concept, but a playable project that can:

- run reliably
- support exploration
- support combat
- allow tower entry
- grant upgrades
- feature boss fights
- return rewards to the main world progression loop
