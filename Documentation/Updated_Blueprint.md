GAME DESIGN BLUEPRINT

**ACTIVITY 17 / GAME DEVELOPMENT STUDIO**

A living Game Design Document (GDD) • Keep responses short and practical • Revise as your game develops

| **Developer / Team** | **Course / Week**            | **Last updated** |
| -------------------- | ---------------------------- | ---------------- |
| Reese Marks          | Game Development I / Week 16 | 12/14/26         |

## 01 Game Title & Genre

_Working title, genre, and a 1–2 sentence pitch._

**Title:** Endless Maze _(was "my-game")_

**Genre & pitch:** First-person survival rogue-lite. Explore a dark, randomly generated maze with only a flashlight while your health slowly drains and monsters hunt you; grab as many coins as you can before you die, then spend them on permanent upgrades to go further next run.

## 02 Player Objective

_What must the player accomplish? Be specific._

**Objective:** Survive as long as possible and collect as many coins as possible in each run. Coins are banked when you die and spent in the shop on permanent upgrades, so every run makes the next one stronger. The long-term goal is to beat your best run (coins collected / time survived).

## 03 Core Gameplay Loop

_Connect 3–5 repeated actions with arrows._

Explore the maze with the flashlight → Collect coins (recharge flashlight, but more monsters spawn) → Evade monsters while health drains → Die and review run summary → Buy upgrades in the shop → Repeat

## 04 Player Abilities

_List required mechanics and mark each Working, Improve, or Not Built._

| **Ability / mechanic** | **Status** | **Notes / changes needed** |
| ---------------------- | ---------- | -------------------------- |
| Movement (WASD / arrows) + mouse look | Working | First-person controller (footstep audio hook exists, no clips yet) |
| Flashlight (F) | Working | Battery drains while on, flickers when low; coins restore 10 battery |
| Coin collection | Working | Coins bob/rotate; coin magnet upgrade pulls them in |
| Pause (Esc) | Working | Resume / Main Menu |
| Upgrade shop | Working | 6 permanent upgrades, saved between sessions |
| Jump | Cut | Not useful in a maze; removed from design |

## 05 Challenges & Progression

_Describe obstacles, enemies, puzzles, difficulty, or level progression._

**Challenges:**
- Passive health drain — the clock is always ticking.
- Darkness — the flashlight battery is limited, so the player must manage it.
- Monsters — patrol the maze, chase when they spot you, and deal 20 damage per attack.
- Risk/reward — every 10 coins collected in a run spawns an extra monster, so greed raises difficulty.
- New random maze layout (30×30, seeded) every run.

**Progression:** Permanent upgrades bought with banked coins: Max Health, Health Drain reduction, Flashlight Battery, Flashlight Range, Move Speed and Coin Magnet. Costs rise per level so the player has to balance survivability against coin gathering.

GAME DESIGN BLUEPRINT / CONTINUED

## 06 Win / Loss / Retry

_State exactly what triggers each outcome._

**Win when:** There is no final win screen; it is an endless score-attack. A run "wins" by beating your previous best coins / time survived, shown on the death screen run summary.

**Lose when:** Player health reaches 0 (from passive drain or monster attacks). The death screen shows time survived, coins collected, distance traveled and total coins.

**Retry by:** From the death screen, open the Shop to spend coins, then start a new run (a new maze is generated). The Main Menu is also reachable from the pause menu.

## 07 Prototype Inventory

_What works today, and what is still unfinished?_

| **Already working** | **Unfinished / needs improvement** |
| ------------------- | ---------------------------------- |
| Procedural maze (DFS backtracker, seeded) | Maze is fixed-size (30×30), not truly infinite |
| Coins + coin spawner, flashlight recharge on pickup | No leaderboard |
| Monster AI (idle / patrol / chase / attack) + spawner | Monster pathing can be awkward at corners |
| Health drain, damage flash, death screen | Balance/tuning of upgrade costs |
| Shop + 6 persistent upgrades, saved coins | |
| HUD (health, battery, coins, timer), main menu, pause menu | |
| Audio system code (AudioManager, SFX hooks) | No audio clips assigned — game is silent |

## 08 MVP — Must-Haves

_Identify 3–5 essentials for a complete, playable game._

☑ 1. Random maze — **Modified:** new seeded 30×30 maze each run instead of an infinite maze (infinite streaming was too costly for the timeline; a fresh maze each run keeps replayability).

☑ 2. Upgrades — **Completed:** shop with 6 permanent upgrades opens after death.

☐ 3. Leaderboard system — **Deferred:** replaced by the per-run summary on the death screen.

**Added during development (not in original MVP):** monsters, flashlight + battery, coins that recharge the flashlight, extra monsters as coins are collected, pause menu, HUD.

**Stretch goals (deferred):** audio clips for the existing audio system, truly infinite/chunked maze, local high-score leaderboard, more monster types, settings menu (sensitivity/volume).

## 09 Design Changes, Playtesting & Known Limitations

**Significant design changes:**
- Genre shifted from "puzzle" to survival horror rogue-lite once darkness, the flashlight and monsters were added — they made the maze tense instead of just random.
- Added a loss condition (health reaches 0). The original plan had none, which left no stakes.
- Coins now restore flashlight battery (quality-of-life fix) and every 10 coins spawn another monster, turning coin collection into a risk/reward choice.
- Jump was cut; it served no purpose in a maze.

**Playtesting findings & improvements:**

| **Tester / date** | **Finding** | **Change made** |
| ----------------- | ----------- | --------------- |
| [FILL IN] | Flashlight ran out too fast and runs felt unfair | Coins restore flashlight battery |
| [FILL IN] | Late runs became easy once upgraded | Extra monster spawns every 10 coins |
| [FILL IN] | [FILL IN] | [FILL IN] |

**Known limitations:**
- Maze is finite (30×30) rather than infinite.
- No leaderboard or saved best-run record.
- Monsters can occasionally get stuck on maze corners.
- Upgrade costs/strength not fully balanced.
- No sound: the audio system (ambient loops, pickup, hurt, death, flashlight and footstep SFX) is coded, but no clips were added before the deadline. Feedback is visual only (HUD bars, damage flash, flashlight flicker, death screen).
- [FILL IN any bugs found in the final build]

## 10 Next Three Tasks & Feedback

_Prioritize small, testable actions and record one takeaway from peer feedback._

| **Priority** | **Development task** | **How I will know it works** |
| ------------ | -------------------- | ---------------------------- |
| 1 | Add audio clips to the AudioManager | Ambient loop plays in the maze; pickup, hurt, death, flashlight and footstep sounds play on their events |
| 2 | Local best-run leaderboard | Best coins/time shown on main menu and death screen, persists after restart |
| 3 | Chunked / infinite maze | Player can walk in one direction without hitting the outer wall |

**Peer feedback takeaway:** [FILL IN]

**DEVELOPMENT REMINDER** Build on your existing Unity prototype. Update this GDD as priorities change, and commit the revised document to GitLab.
