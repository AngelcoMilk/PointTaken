## 6.0.0

适配 R.E.P.O. v0.5.4，正式以 **PointTaken** 发布（原 REPO_Active 更名并整体重写后的首个版本）。

> **[REPO_Active](https://thunderstore.io/c/repo/p/AngelcoMilk/REPO_Active/) 已弃用，后续只维护 PointTaken。** 老玩家可以直接迁移：先备份配置、停用旧包后安装 PointTaken，原有的快捷键、自动开点和全图发现设置会自动保留并迁移。

### 新增

- **团队规划（实验性）。** 可在设置中切换为 `Adaptive`（中文界面为 `团队规划（实验性）`），综合考虑队友位置、大车 / 小车 / 手持货物与钱袋的搬运方向和货值、本关进度以及携带死亡头颅前往复活的动向来选点，同样把回程最短的一站留到最后。手动按 `F3` 优先考虑步行约 5 米内的站点或当前送货目标，靠近保留末站时会等待以免误开远点；自动开点仅在单人或房主端生效（房主倒地后仍可继续观察存活队友）。
- **游戏内配置菜单与中英双语。** 接入 [REPOConfig](https://thunderstore.io/c/repo/p/REPOModding/REPOConfig/)，游戏内即可切换规划模式、开关自动开点与全图发现并直接录入快捷键，改键时按 `Delete` 可解绑为 `None`。配置语言默认中文，可在「语言 / Language」分组切换为英文（重启生效）。

### 改进

- **首站交由原版，之后自动接手。** 移除旧版开局 30 秒等待机制；第一站照常由游戏开启，之后每站结算并解锁时，自动开点（全新安装默认开启）或手动按 `F3` 即可远程开启下一站。
- **按当前位置与实际可走路径重新规划。** 经典规划（默认）根据当前玩家位置与关卡实际可走路径计算总路程，始终把离出生点最近的剩余提取点留到最后。如果队友提前完成了原定末站，下一次开点会从剩余点里重新挑选回程最短的一站作为末站并重排路线。
- **避免重复开点与误触发。** 发出请求后等待游戏确认（最长 2 秒），等待期间、提取点正在使用或结算中、或切换设置都不会重复请求；打开菜单或聊天框时暂停响应。联机时经典规划客户端自动开点会在解锁后先等约 1 秒，优先接收房主同步。
- **全图发现默认开启，且支持随时切回近距探索。** 全新安装默认开启全图发现；关闭后恢复为靠近提取点 20 米内发现的规则，此前仅靠全图开关可见的站点不会被永久记为已探索。

### 安装与依赖

- **依赖更新。** 依赖项为 [BepInEx-BepInExPack-5.4.2305](https://thunderstore.io/c/repo/p/BepInEx/BepInExPack/)、[REPOModding-REPOConfig-1.4.0](https://thunderstore.io/c/repo/p/REPOModding/REPOConfig/) 和 [REPOModding-MenuLib-2.7.0](https://thunderstore.io/c/repo/p/REPOModding/MenuLib/)（MenuLib 也是 REPOConfig 所需的依赖，已装有该版本无需重复安装）。用模组管理器安装会自动处理，手动安装请同步更新。
- **从 REPO_Active 迁移。** 升级前建议先备份 `BepInEx/config/angelcomilk.repo_active.cfg`，再停用旧包或移除手动安装的 `REPO_Active.dll`。新文件名为 `PointTaken.dll`，与旧版共用插件标识 `angelcomilk.repo_active`，**同一配置档只启用一个版本**。
- **旧配置自动备份与继承。** 首次迁移旧配置键时会自动在配置目录生成 `.bak.*` 备份，保留原有设置；早期组合键保留第一个受支持的主键，没有可用按键时恢复为 `F3`。

### 说明

- 原 GitHub 仓库已原地更名为 [PointTaken](https://github.com/AngelcoMilk/PointTaken)，完整保留了原 REPO_Active 的提交历史；此前的 5.x 版本均属于旧版 REPO_Active，本版 `6.0.0` 为 PointTaken 的首个正式版本。
- 联机时建议由房主端开启自动开点，客户端随时可按 `F3` 手动请求；团队规划仍属实验性功能，如遇到绕路或选点不理想的情况，欢迎到 [GitHub Issues](https://github.com/AngelcoMilk/PointTaken/issues) 反馈。
