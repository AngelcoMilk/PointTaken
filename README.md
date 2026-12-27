# PointTaken

**在 R.E.P.O. 里按 F3 远程开启下一个提取点，少走回头路，把离出生点最近的一站留到最后。**

**Press F3 to activate the next extraction point remotely in R.E.P.O. PointTaken plans a short route and saves the point closest to spawn for last.**

**开发中 / Unreleased** · [更新日志 / Changelog](https://github.com/AngelcoMilk/PointTaken/blob/main/CHANGELOG.md) · [问题反馈 / Issues](https://github.com/AngelcoMilk/PointTaken/issues) · [原项目 / Formerly REPO_Active](https://thunderstore.io/c/repo/p/AngelcoMilk/REPO_Active/)

---

<details open>
<summary><b>中文 / Chinese</b>（点击展开或收起）</summary>

## 第一次使用

1. 照常探索地图。默认走到提取点 **20 米内**，PointTaken 就会记住它，之后离开也能远程开点。
2. 准备交货时按 **F3**。模组会从你现在的位置规划路线，替你按下下一站的开关。货物仍要自己搬，金额、结算和奖励都由游戏处理。
3. 等这一站结算完，再按一次 **F3**。如果队友先开了别的点，下一次会根据剩余点位重新规划。

> **只发现了家门口的点，按 F3 没反应？** 如果地图上还有其他未完成的点，模组会把唯一离家最近的点留到最后。继续探索，或将 `DiscoverAllPoints` 改为 `true`。想直接开眼前这个点，仍然可以用游戏原来的按钮。

## 怎么选下一站

PointTaken 按关卡里的可行走路径估算路程。隔墙看着近的点，绕过去可能更远。每次只开一站，不在地图上画导航线。

比如还剩仓库、楼上和车旁三个提取点。车旁回出生点的路最短，就留着最后开。如果队友先在车旁交完货，模组会重新比较仓库和楼上的回程，把更近的那个留到最后。

| 规划模式 | 按下 F3 | 开启自动激活后 |
| --- | --- | --- |
| `Classic` 经典（默认） | 从当前位置选一条少绕路的路线，开启第一站 | 当前点结算完、游戏允许开点时，自动请求下一站 |
| `Adaptive` 团队（实验性） | 优先考虑身边约 5 米内的点，其次是你正在送货的目标，再考虑全队路线 | 结合队员位置、搬运方向、货值和交货进度，通常等有人带着足够的货到场再开 |

两种模式都保留回程最近的一站。**自动激活与规划模式可以单独设置**。自动模式从关卡生成后约 30 秒开始尝试，期间也能用快捷键。已有提取点在使用、结算或等待游戏确认时，模组会先等。

### 分头搬货时

- `Adaptive` 会把同一站附近多辆大车、小车和手持货物的价值合在一起估算。假设这一站需要 10,000，一车 6,000、另一车 5,500，可以一起算。只留下一辆满载的车、所有人都走远时，通常会等人回来。
- 两队在地图两端送货时，会分别估算各自的路程。钱袋按实际位置计算，队友的头颅快送到时可能会短暂等一下。模组不会替你搬运、结算或复活队友。
- 在保留的最后一站旁边按 `F3`，`Adaptive` 会等，避免替你开到地图另一头。想恢复经典规划，只需把 `Mode` 改回 `Classic`。

## 安装与升级

- **从 [REPO_Active](https://thunderstore.io/c/repo/p/AngelcoMilk/REPO_Active/) 升级**时，先备份旧配置，停用或移除旧包。手动安装的玩家请检查是否还留有 `REPO_Active.dll`。两个版本共用插件标识，同一个配置档里只启用一个版本。
- **模组管理器**用户可以用 r2modman 或 Thunderstore Mod Manager 导入打包好的 ZIP。下载了 GitHub 源码的玩家请先[编译并打包](https://github.com/AngelcoMilk/PointTaken/blob/main/RELEASE_CHECKLIST.md)。
- **手动安装**需要 [BepInExPack](https://thunderstore.io/c/repo/p/BepInEx/BepInExPack/)（清单依赖 `5.4.2100`）。将 `PointTaken.dll` 放在 `BepInEx/plugins/PointTaken/` 下，启动一次游戏。

## 设置

配置文件沿用 `BepInEx/config/angelcomilk.repo_active.cfg`。退出游戏后编辑，保存并重新启动。以下是新安装的默认值，旧配置中已有的开关和按键会继续使用。

```ini
[Planning]
Mode = Classic

[Auto]
AutoActivate = false

[Discovery]
DiscoverAllPoints = false

[Keybinds]
ActivateNearestKey = F3
```

| 想要的玩法 | 修改项 |
| --- | --- |
| 保留探索，自己决定开点时机 | 保持默认设置 |
| 从全图选下一站，不用事先走近 | `DiscoverAllPoints = true` |
| 自动开点，仍可手动按键 | `AutoActivate = true` |
| 只试试团队排序，仍然手动开点 | `Mode = Adaptive`，保留 `AutoActivate = false` |
| 更换或关闭快捷键 | `ActivateNearestKey` 支持 `F1`–`F12`、`A`–`Z`、`Alpha0`–`Alpha9`、`Mouse3`–`Mouse5` 和 `None`（关闭） |

`ActivateNearestKey` 沿用旧键名，实际激活的是规划的下一站。旧组合键只保留第一个受支持的按键。需要转换旧键时，模组会先尝试在同目录备份原文件。

## 联机与排查

- **建议由房主负责自动开点**。房主按全队存活玩家的位置记录发现，其他玩家只按自己的位置记录。`Adaptive` 自动开点仅在单人或房主端运行。客户端仍可按键请求，能否成功由游戏决定。
- **按键无反应**时，先退出聊天或暂停菜单，确认角色存活、上一站已结算、还有已发现且能开启的点。暂时找不到可行走路线时，模组会等待。
- **自动模式停了**时，可以等点位状态变化或按 `F3` 手动尝试。实验模式缺少必要的搬运数据时会暂停自动请求，手动按键可回退到经典规划。

遇到绕路或开错点，欢迎在 [Issues](https://github.com/AngelcoMilk/PointTaken/issues/new/choose) 写下当时的位置、剩余提取点、队友动作和你希望开启的那一站。

</details>

---

<details>
<summary><b>English</b> (click to expand)</summary>

## First run

1. Explore as usual. By default, PointTaken remembers extraction points you come within **20 metres** of. You can activate them after you leave.
2. When you're ready to deliver, press **F3**. PointTaken plans from your current position and presses the next station's button for you. You still haul the loot. The game handles quotas, payouts and rewards.
3. Once the station finishes, press **F3** again. If a teammate opened a different point, the next request uses the remaining points and your new position.

> **Found only the point by the truck and F3 does nothing?** If it's the only point with the shortest walk back to spawn, PointTaken saves it until the others are complete. Explore further or set `DiscoverAllPoints = true`. You can still use the station's own button to open it yourself.

## How the next stop is chosen

PointTaken measures walking routes through the level. A point across a wall may take longer to reach than one down the hall. It opens one station at a time and doesn't draw a route on your map.

Say the warehouse, upstairs and truck-side points are still available. The truck-side point has the shortest walk home, so it stays last. If a teammate finishes it early, PointTaken compares the two remaining walks home and saves the shorter one.

| Planner | Press F3 | With auto activation enabled |
| --- | --- | --- |
| `Classic` (default) | Open the first stop on a short route from your current position | Request the next stop once the previous station finishes and the game allows it |
| `Adaptive` (experimental) | Prefer a point within about 5 m, then your delivery destination, then the team route | Consider player positions, cargo movement, value and progress. Usually wait until someone arrives with enough loot |

Both planners save a short walk home for last. **Auto activation is a separate setting.** It can start about 30 seconds after level generation. The hotkey still works during that delay. PointTaken waits while a station is in use, settling a payout or awaiting confirmation.

### When the team splits up

- `Adaptive` adds up deliveries at the same station, including full-size carts, small carts and hand-carried loot. For a 10,000 goal, carts worth 6,000 and 5,500 can qualify together. A loaded cart left alone usually waits for a player to return.
- Teams on opposite sides of the level get separate walking estimates. Money bags count where they actually are. The planner may wait briefly for a teammate's head to arrive. Players still handle transport, extraction and revivals.
- Pressing `F3` next to the reserved final point in `Adaptive` can leave it waiting to avoid opening a distant station by mistake. Switch `Mode` back to `Classic` to return to route-based planning.

## Installation and upgrades

- **Upgrading from [REPO_Active](https://thunderstore.io/c/repo/p/AngelcoMilk/REPO_Active/)?** Back up the config and disable or remove the old package first. Check for a leftover `REPO_Active.dll` if you installed manually. Both versions share a plugin ID. Keep only one enabled per profile.
- **Mod manager** users can import the packaged ZIP into r2modman or Thunderstore Mod Manager. If you downloaded the GitHub source ZIP, [build the package first](https://github.com/AngelcoMilk/PointTaken/blob/main/RELEASE_CHECKLIST.md).
- **Manual install** requires [BepInExPack](https://thunderstore.io/c/repo/p/BepInEx/BepInExPack/) (manifest dependency `5.4.2100`). Place `PointTaken.dll` in `BepInEx/plugins/PointTaken/` and launch the game once.

## Settings

The config stays at `BepInEx/config/angelcomilk.repo_active.cfg`. Close the game before editing, then save and restart. Existing settings carry over. A fresh install uses these defaults.

```ini
[Planning]
Mode = Classic

[Auto]
AutoActivate = false

[Discovery]
DiscoverAllPoints = false

[Keybinds]
ActivateNearestKey = F3
```

| Goal | Setting |
| --- | --- |
| Explore and choose when to activate | Keep the defaults |
| Allow any point without visiting first | `DiscoverAllPoints = true` |
| Activate automatically and keep the hotkey | `AutoActivate = true` |
| Try team planning with manual activation | `Mode = Adaptive` with `AutoActivate = false` |
| Change or disable the hotkey | `ActivateNearestKey` accepts `F1`–`F12`, `A`–`Z`, `Alpha0`–`Alpha9`, `Mouse3`–`Mouse5` or `None` (off) |

`ActivateNearestKey` is the original config name. It activates the next planned stop, which can be farther away. Old shortcuts keep the first supported key. Before converting legacy bindings, PointTaken attempts to back up the original file in the same folder.

## Multiplayer and troubleshooting

- **Let the host handle auto activation** to avoid competing requests. The host tracks discoveries for the living team. Clients track only their own discoveries. `Adaptive` auto activation runs only in single player or on the host. Clients can still press the hotkey. The game decides whether to accept the request.
- **Hotkey not responding?** Close chat and the pause menu. Check that you're alive, the last station has finished and an eligible point has been discovered. PointTaken waits if it can't find a walkable route.
- **Auto activation stopped?** Wait for a point to change state or press `F3` to try manually. If essential delivery data is unavailable, `Adaptive` pauses automatic requests and can fall back to `Classic` for the hotkey.

Found a detour or an unexpected choice? [Report it](https://github.com/AngelcoMilk/PointTaken/issues/new/choose) with your position, remaining points, teammate actions and the station you expected.

</details>

---

**AngelcoMilk · 天使棉** · [技术说明 / Architecture](https://github.com/AngelcoMilk/PointTaken/blob/main/TECHNICAL_NOTES.md) · [构建与发布 / Maintenance](https://github.com/AngelcoMilk/PointTaken/blob/main/RELEASE_CHECKLIST.md)
