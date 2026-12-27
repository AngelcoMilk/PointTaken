# PointTaken 更新日志 / Changelog

## PointTaken · 开发中 / Unreleased

**PointTaken 是 AngelcoMilk 的 [REPO_Active](https://thunderstore.io/c/repo/p/AngelcoMilk/REPO_Active/) 改名并重写后的版本。** 原 GitHub 仓库 `AngelcoMilk/REPO_Active` 已原地更名为 [AngelcoMilk/PointTaken](https://github.com/AngelcoMilk/PointTaken)，早期提交和版本记录都保留在这里。下列改动属于开发中的 PointTaken，旧版下载页仍提供 REPO_Active。

### 给老玩家

先备份 `BepInEx/config/angelcomilk.repo_active.cfg`，再停用旧包或移除手动安装的 `REPO_Active.dll`。新文件名是 `PointTaken.dll`，插件标识仍为 `angelcomilk.repo_active`，同一个配置档里只启用一份。

原有自动开点、发现范围开关和快捷键设置都可以继续使用。新增的规划选项默认是 `Classic`。迁移早期组合键时只保留第一个支持的按键，找不到有效按键时恢复 `F3`。

### 开点顺序

- **把离家最近的一站留到最后。** 依据提取点走回出生点的路线长短选择末站。队友提前完成了这一站，就从剩余点位中重新选。
- **从当前位置接着算。** 例如队友在西边交完货，你已经把车推到东边，经典模式会从你现在的位置重新排，减少折返。
- **按键和自动开点共用同一套检查。** 有站点正在使用、切换状态或等待游戏确认时，先等这一轮处理完。开启自动模式后仍能用快捷键。
- **保留探索玩法。** 默认只开启走近发现过的点。房主会考虑存活队友的位置。开启全图候选后再关闭，先前仅靠开关加入的点不会永久算作已探索。

### 可选的团队规划

- `Mode = Adaptive` 启用实验性规划。它会考虑分头搬运的队员、大小推车、手持货物、附近已知贵重物的价值和交货进度。同一站的多辆车可以一起凑足目标金额。
- 团队规划可以只用快捷键。启用自动激活时，只有单人或房主端会自动请求。必要数据缺失时暂停自动请求，快捷键可回退到经典规划。
- 想切回经典路线，改回 `Mode = Classic` 即可。自动激活和发现设置保持独立。

### 后续计划

1. **实机联机回归。** 重点验证队友抢先开点、房主死亡、分队送货、钱袋转运和跨关卡重置。
2. **根据实际路线调校实验模式。** 对比相同场景下的绕路距离、开点等待时间和误开次数。保留经典模式作为默认选项。
3. **按需要搭建独立测试沙盒。** 如果仅靠反馈难以复现某条路线，再补充可重复回放的多人、多车场景。
4. **准备重新上架。** 确定 PointTaken 的首发版本号，更新封面，验证全新安装和旧配置迁移，再发布新包。

以上是计划，尚未确定发布时间。欢迎把想复现的路线发到 [Issues](https://github.com/AngelcoMilk/PointTaken/issues/new/choose)。

<details>
<summary><b>English</b> (click to expand)</summary>

**PointTaken is the renamed and rewritten successor to [REPO_Active](https://thunderstore.io/c/repo/p/AngelcoMilk/REPO_Active/) by AngelcoMilk.** The original Git history lives in [AngelcoMilk/PointTaken](https://github.com/AngelcoMilk/PointTaken). These changes are in development. Downloads on the old listing still contain REPO_Active.

### Upgrading

Back up `BepInEx/config/angelcomilk.repo_active.cfg` and disable the old package or remove `REPO_Active.dll` before installing `PointTaken.dll`. Both use `angelcomilk.repo_active`. Enable only one per profile.

Your auto activation, discovery and hotkey settings carry over. Old shortcuts keep the first supported key, falling back to `F3` if none is valid. The new planner setting defaults to `Classic`.

### What changed

- The planner saves the shortest walk back to spawn for last. If a teammate finishes that point early, it picks a new final stop from the remaining points.
- Classic replans from your current position on each request. The hotkey and automatic requests share the same checks for busy stations, state transitions and pending confirmations.
- By default, only points discovered by proximity can open. The host includes living teammates. Turning off full-map selection restores proximity-based discovery.
- Optional `Adaptive` planning considers separate delivery routes, full-size and small carts, hand-carried items, nearby known valuables and progress. Several carts can contribute to one station.
- Adaptive works with the hotkey alone. Its automatic requests run only in single player or on the host. If essential delivery data is missing, automatic requests pause and the hotkey can fall back to Classic. Return to `Mode = Classic` without changing the other settings.

### Plans

Test real multiplayer sessions, including teammates opening early, host death, split deliveries, surplus bags and level changes. Compare detours, wait times and unintended activations before adjusting Adaptive. If reports are hard to reproduce, build a separate scenario sandbox. Choose a release version, refresh the cover and check clean installs and upgrades before publishing the new listing.

</details>

---

## REPO_Active · 原项目记录 / Project history

| 日期 / Date | 记录 / Milestone |
| --- | --- |
| 2026-05-12 | [Thunderstore · REPO_Active 5.2.5](https://thunderstore.io/c/repo/p/AngelcoMilk/REPO_Active/v/5.2.5/) · 旧包发布记录 / Original package |
| 2026-05-12 | [GitHub · 32f2215](https://github.com/AngelcoMilk/PointTaken/tree/32f221599eadb763e7062bd283fc685b789f1942) · 重写前的仓库快照，清单版本为 `5.2.3` / Last source snapshot before the rewrite |
| 2026-02-02 | [GitHub · 72a6af9](https://github.com/AngelcoMilk/PointTaken/commit/72a6af97a08203f1c5f24bf2d0d7ae2d2239c3a3) · REPO_Active 最初提交 / First commit |

[旧包全部版本 / All legacy releases](https://thunderstore.io/c/repo/p/AngelcoMilk/REPO_Active/versions/)
