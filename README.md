# Endless Maze

**Developer:** Reese Marks — CS 2520 Game Development I, Final Project

## Description

A first-person survival rogue-lite. You're dropped into a dark, randomly generated maze with only a flashlight. Your health drains constantly and monsters roam the halls. Grab as many coins as you can before you die, then spend them on permanent upgrades to survive longer next run.

## Download & Launch

1. Download the build ZIP from the release: [Endless Maze – latest release](https://github.com/ReeseMarks/my-game-2026-11-30_12-06-34/releases/latest)
2. Extract the **whole** ZIP to a folder (don't run it from inside the ZIP).
3. Run `Endless Maze.exe` _(Windows 64-bit)_.

To open the source: Unity **6000.6.0f1**, open this folder as a project, load `Assets/Scenes/test.unity`.

## Controls

| Action | Key |
| ------ | --- |
| Move | W A S D / Arrow keys |
| Look | Mouse |
| Flashlight on/off | F |
| Pause | Esc |
| Menus | Mouse click |

## Objective

Survive as long as possible and collect coins.

- Your health drains over time, and monsters deal damage when they catch you.
- The flashlight battery drains while it's on. Each coin restores some battery.
- Every 10 coins you collect in a run spawns another monster.

## Completion & Replay

There is no final level: it's an endless score attack. A run ends when your health hits 0. The death screen shows your time survived, coins collected, distance traveled and total coins.

To replay, open the **Shop** from the death screen, buy upgrades (Max Health, Vitality, Battery Pack, Flashlight Range, Running Shoes, Coin Magnet), then start a new run. Each run generates a new maze. Coins and upgrades are saved between sessions.

## Known Issues

- The maze is a fixed 50×50 size, not infinite.
- There is no leaderboard or saved best run.
- Monsters can occasionally get stuck on corners.
- Upgrade costs aren't fully balanced.
- There's no sound yet. The audio system is coded, but no sound clips were added in time.

## Credits & External Assets

- Engine: Unity 6 (URP, Input System, AI Navigation, TextMesh Pro)
- Wall/floor textures: concrete and dark rock seamless textures — **[FILL IN source URL / license]**
- Sound effects/music: none (no audio in this version)

## Repository Layout

- `Assets/`, `Packages/`, `ProjectSettings/` — Unity project
- `Documentation/Updated_Blueprint.docx` — updated Game Design Blueprint, including playtesting notes
