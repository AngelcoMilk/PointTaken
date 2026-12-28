# PointTaken

<details open>
<summary><b>中文 / Chinese</b>（点击展开或收起）</summary>

<br>

**适配 R.E.P.O. v0.5.4 的提取点规划与开点模组** —— 自动规划并开启下一站，把离出生点最近的一站留到最后

> **第一站照常由游戏开启**；从第二站开始，每当上一站结算并解锁，PointTaken 会从你当前位置重新算路，自动或在你按下 `F3` 时远程开启下一站，并把走回出生点最近的一站留到最后。
>
> 每次只开一站，只负责选点与替你按下开关。搬货、配额、结算与奖励完全由游戏原版处理，你随时也可以亲自去按任意提取点的按钮。

## 功能

### 自动开点与快捷键

- **自动接手**：默认开启自动开点。首站由原版（或队友手动）开启，之后每站结算并解锁时自动选出下一站并远程开启
- **随时手动**：自动模式下仍可随时按 `F3` 手动请求，也可在设置里关闭自动开点，改为纯快捷键控制
- **防重触发**：提取点在使用、结算、锁定或等待确认期间不会重复发请求；打开菜单或聊天框时暂停响应

### 全图发现与近距探索

- **全图发现（默认开启）**：无需提前跑图，直接从全部剩余站点中规划下一站
- **近距探索**：关闭全图发现后，走近提取点 **20 米**内即可发现它，之后走远也能远程开启；随时关回近距探索时，之前未走近过的站点不会被永久记为已发现
- **末站保护**：近距探索下若只发现了保留的返程末站且场上还有其他未完成点，会先等你发现别的站再开；只剩最后一站时发现即可开启

### 经典规划（默认）

- **按真实路程算路**：从你当前位置按关卡实际可走路径（而非直线距离）比较全程路程，优先减少绕路，因此下一站有时会比身边的点更远
- **保留最近返程站**：始终把走回出生点最近的剩余提取点留到最后
- **队友抢开自动重排**：若队友提前完成了原定末站，下一次决策会自动从剩余站点里重新挑出回程最短的一站并重排路线

### 团队规划（实验性）

- **面向多人分头搬货**：可在设置中切换为 `团队规划（实验性）`（英文界面为 `Adaptive`）
- **结合团队与货物流向**：综合考虑队友位置、大车 / 小车 / 手持货物与钱袋的搬运方向和货值、本关进度，以及携带死亡头颅前往复活的动向，同样保留回程最短的一站
- **手动就近优先**：按 `F3` 时优先考虑步行约 **5 米**内的站点，其次是你正在送货的目标；靠近保留的返程末站时会先等待，避免误开远点

| 规划模式 | 选点方式 | 自动开点 |
|:---|:---|:---|
| **经典规划**（默认） | 按实际可走路径缩短全程，保留最近返程站 | 单人 / 房主 / 客户端 |
| **团队规划（实验性）** | 结合队友动向、推车与手持货值、复活头颅与绕路预算 | 仅单人 / 房主 |

## 游戏内设置

配置界面由 [REPOConfig](https://thunderstore.io/c/repo/p/REPOModding/REPOConfig/) 提供，可在「语言 / Language」分组切换为英文（应用后重启游戏生效）：

| 分组 | 设置项 | 说明 |
|:---|:---|:---|
| 玩法 | 规划模式 | 在 `经典规划` 与 `团队规划（实验性）` 间切换 |
| 玩法 | 自动开点 | 首站后，每站结算并解锁时自动开启下一站 |
| 玩法 | 全图发现 | 开启后全图选点；关闭后需走近至 20 米内发现 |
| 快捷键 | 开启下一站 | 首站后随时手动开点；改键按 `Delete` 解绑为 `None` |
| 语言 / Language | 配置语言 / Config Language | 切换 `中文` 或 `English`，重启游戏生效 |

## 配置默认值

> 全新安装默认值如下，完整配置见 `angelcomilk.repo_active.cfg`；从旧版 REPO_Active 迁移会保留已有设置

| 配置项 | 默认值 |
|:---|---:|
| 规划模式 | `经典规划` |
| 自动开点 | 开启（`true`） |
| 全图发现 | 开启（`true`） |
| 开启下一站 | `F3` |
| 语言 | `中文` |

## 安装

**推荐（模组管理器）**：通过 Thunderstore Mod Manager / r2modman 安装，自动拉取以下三项依赖：

- [BepInEx-BepInExPack-5.4.2305](https://thunderstore.io/c/repo/p/BepInEx/BepInExPack/)
- [REPOModding-REPOConfig-1.4.0](https://thunderstore.io/c/repo/p/REPOModding/REPOConfig/)
- [REPOModding-MenuLib-2.7.0](https://thunderstore.io/c/repo/p/REPOModding/MenuLib/)（REPOConfig 所需依赖，已装有该版本无需重复安装）

**手动安装**：

1. 安装或更新上述三项依赖
2. 将 `PointTaken.dll` 放入 `BepInEx/plugins/PointTaken/`
3. 启动游戏生成配置文件

配置文件路径：`BepInEx/config/angelcomilk.repo_active.cfg`

> **从旧版 REPO_Active 迁移**：旧版 [REPO_Active](https://thunderstore.io/c/repo/p/AngelcoMilk/REPO_Active/) 已弃用。切换前请先备份配置文件，再停用旧包或移除手动安装的 `REPO_Active.dll`。两者共用插件标识 `angelcomilk.repo_active`，**同一配置档只启用一个版本**；首次迁移旧配置时会自动在同目录生成 `.bak.*` 备份。

## 联机说明

> **建议由房主端安装并开启自动开点**；单边安装也可独立运行，实际是否开点由游戏原版决定。

| 项目 | 房主 / 单人 | 客户端 |
|:---|:---|:---|
| 经典规划自动开点 | 支持（解锁后短暂延迟触发） | 支持（解锁后先等约 1 秒，优先接收房主同步） |
| 团队规划自动开点 | 支持（房主倒地后仍可观察存活队友） | 不触发自动开点 |
| 手动快捷键（`F3`） | 两种模式均可用 | 两种模式均可用 |
| 近距发现（关闭全图时） | 统计所有存活队友 20 米内发现的站点 | 仅统计自己 20 米内发现的站点 |

## 配置文件

配置文件的分组与键名会随语言切换。如需手动修改，请退出游戏后编辑 `angelcomilk.repo_active.cfg` 并保存。以下为默认中文配置：

```ini
[玩法]
规划模式 = 经典规划
自动开点 = true
全图发现 = true

[快捷键]
开启下一站 = F3

[语言 / Language]
配置语言 / Config Language = 中文
```

</details>

---

<details>
<summary><b>English</b> (click to expand)</summary>

<br>

**Extraction route planning and remote activation for R.E.P.O. v0.5.4** — open the next station automatically or on `F3`, saving the shortest walk home for last

> **The game opens the first extraction point as usual.** After each payout unlocks, PointTaken plans from your current position and remotely opens the next station automatically or when you press `F3`, always reserving the closest station to spawn for last.
>
> PointTaken opens one station at a time by pressing its vanilla switch. Hauling, quotas, payouts, and rewards stay untouched, and you can still press any station's own button whenever you like.

## Features

### Auto Activation & Hotkey

- **Automatic takeover**: Auto activation is on by default. Once the game (or your team) opens the first station, PointTaken automatically selects and opens the next station after each payout unlocks
- **Manual anytime**: Press `F3` anytime even with auto activation enabled, or turn auto activation off for hotkey-only control
- **Duplicate protection**: Waits while a station is active, settling, locked, or awaiting confirmation, and pauses while an in-game menu or chat box is open

### Full-Map & Proximity Discovery

- **Full-map discovery (on by default)**: Plans across all remaining stations right away without scouting first
- **Proximity discovery**: Turn full-map discovery off to discover stations within **20 metres** for the rest of the level; turning full-map back off does not permanently mark unseen stations as discovered
- **Final-stop guard**: In proximity mode, if you have only discovered the reserved final stop while other stations remain, PointTaken waits until you find another; once only one station is left, discovering it lets you open it

### Classic Planning (Default)

- **Real walkable paths**: Plans from your current position using actual walkable routes rather than straight-line distance to minimize backtracking — so the next stop may be farther away than the nearest station
- **Saves the shortest walk home**: Always reserves the remaining station closest to spawn for last
- **Dynamic replanning**: If a teammate finishes the planned final stop early, the next decision picks the shortest remaining walk home as the new last stop and replans

### Team Planning (Experimental)

- **Built for split-up crews**: Switch planning mode to `Adaptive` in the config when you want team-aware selection
- **Follows team & cargo flow**: Weighs teammate positions, cart / small-cart / handheld loot and money bag movement and value, level progress, and dead heads carried for revival, while still saving the shortest walk home for last
- **Smart manual targeting**: Pressing `F3` prioritizes a station within about **5 metres** of walking distance, then the station you are delivering toward; pressing `F3` beside the reserved final stop waits instead of opening a distant station by mistake

| Planning Mode | How It Chooses | Auto Activation |
|:---|:---|:---|
| **Classic** (Default) | Shortest walkable total route, saving the closest return point | Singleplayer / Host / Client |
| **Adaptive** (Experimental) | Teammate flow, cart/handheld cargo value, revival heads & detour budget | Singleplayer / Host only |

## In-Game Settings

Configuration is provided through [REPOConfig](https://thunderstore.io/c/repo/p/REPOModding/REPOConfig/). Switch to English in the "语言 / Language" group (apply and restart the game):

| Group | Setting | Description |
|:---|:---|:---|
| Gameplay | `PlanningMode` | Switch between `Classic` and `Adaptive` |
| Gameplay | `AutoActivate` | Automatically open the next station once it unlocks after the first extraction |
| Gameplay | `DiscoverAllPoints` | Plan across the whole map, or turn off to require coming within 20 m to discover stations |
| Keybinds | `ActivateNextPoint` | Manually request the next station; press `Delete` while rebinding to clear to `None` |
| 语言 / Language | `配置语言 / Config Language` | Switch between `中文` and `English` (applies after restart) |

## Default Values

> Fresh-install defaults below — see `angelcomilk.repo_active.cfg` for the full file; migrating from legacy REPO_Active keeps your existing settings

| Setting | Default |
|:---|---:|
| Planning mode | `Classic` |
| Auto activation | On (`true`) |
| Full-map discovery | On (`true`) |
| Activate next point | `F3` |
| Language | `中文` |

## Installation

**Recommended (Mod Manager)**: Install via Thunderstore Mod Manager / r2modman, which automatically installs these three dependencies:

- [BepInEx-BepInExPack-5.4.2305](https://thunderstore.io/c/repo/p/BepInEx/BepInExPack/)
- [REPOModding-REPOConfig-1.4.0](https://thunderstore.io/c/repo/p/REPOModding/REPOConfig/)
- [REPOModding-MenuLib-2.7.0](https://thunderstore.io/c/repo/p/REPOModding/MenuLib/) (also required by REPOConfig — no need to install it twice if you already have that version)

**Manual**:

1. Install or update the three dependencies listed above
2. Place `PointTaken.dll` in `BepInEx/plugins/PointTaken/`
3. Launch the game to generate the config file

Config file: `BepInEx/config/angelcomilk.repo_active.cfg`

> **Migrating from REPO_Active**: [REPO_Active](https://thunderstore.io/c/repo/p/AngelcoMilk/REPO_Active/) is deprecated. Back up your config file first, then disable the old package or remove any manually installed `REPO_Active.dll`. Both share the plugin ID `angelcomilk.repo_active` — **enable only one per profile**. A `.bak.*` backup is created automatically on first legacy migration.

## Multiplayer

> **Recommended to let the host install and handle auto activation**; single-sided installs also work, and the game itself decides whether a request succeeds.

| Behavior | Host / Singleplayer | Client |
|:---|:---|:---|
| `Classic` auto activation | Supported (fires shortly after unlock) | Supported (waits ~1 s after unlock so host sync arrives first) |
| `Adaptive` auto activation | Supported (a dead host can keep observing surviving teammates) | Does not trigger auto activation |
| Manual hotkey (`F3`) | Available in both modes | Available in both modes |
| Proximity discovery (full-map off) | Tracks stations within 20 m of any living teammate | Tracks only your own discoveries within 20 m |

## Configuration

Config section and key names follow the selected language. To edit manually, close the game, update `angelcomilk.repo_active.cfg`, and save. The following is the default English layout:

```ini
[Gameplay]
PlanningMode = Classic
AutoActivate = true
DiscoverAllPoints = true

[Keybinds]
ActivateNextPoint = F3

[语言 / Language]
配置语言 / Config Language = English
```

</details>
