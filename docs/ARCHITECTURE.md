# PointTaken 架构

PointTaken 在每次开点前重新规划，只向游戏提交下一站。本文说明路线选择、开点时机和游戏确认的处理方式。
环境搭建、发布流程和测试矩阵见 [MAINTENANCE.md](MAINTENANCE.md)。

## 1. 目标与非目标

**目标**

- 从当前位置规划尽量短的搬运路线，把走回出生点最近的提取点留到最后。队友提前交货后重新选点。
- 默认使用经典规划。团队规划可单独启用，手动和自动请求共用发现规则与开点检查。

**非目标**

- 玩家仍可直接按原版按钮。游戏负责开关状态、联机确认、金额、溢出和复活。
- 不修改或分发游戏程序集。

## 2. 运行环境与依赖

| 组件 | 版本 | 说明 |
|---|---|---|
| R.E.P.O. | v0.5.4 | 引用本机游戏程序集，使用 Unity NavMesh 计算步行距离 |
| BepInEx | 编译引用 BepInEx.Core 5.4.21，安装依赖 BepInExPack 5.4.2305 | 插件入口、配置、日志 |
| REPOConfig 和 MenuLib | 1.4.0 和 2.7.0 | 游戏内配置菜单和按键录入 |
| BepInEx.AssemblyPublicizer.MSBuild | 0.4.3 | 仅在 `obj/` 生成编译引用 |

## 3. 网络模型

每个安装实例独立判断，通过游戏原有的 `ExtractionPoint.OnClick()` 请求开点，无自定义 RPC。房主按所有存活玩家的位置记录发现，客户端只记录本地玩家的发现。

`Classic` 允许客户端自动请求。`Adaptive` 只在单人或房主端自动请求，客户端仍能手动开点。房主死亡后，有存活队员时可以继续观察团队送货，快捷键不会转给队友。

## 4. 分层与依赖

| 层 | 职责 |
|---|---|
| [Plugin](../src/REPO_Active/Plugin.cs) 和 [Config](../src/REPO_Active/Config/ModSettings.cs) | 读配置和按键，记录加载与异常信息 |
| [Runtime](../src/REPO_Active/Runtime/ExtractionRuntime.cs) | 管理关卡生命周期和采样时机，按模式选择规划器 |
| [Game](../src/REPO_Active/Game/ExtractionMap.cs) | 读取原版状态，提供点位、距离与送货数据，执行点击 |
| [Domain](../src/REPO_Active/Domain/Planning.cs) | `IExtractionPlanner` 根据快照和请求上下文选点，[ActivationController](../src/REPO_Active/Domain/ActivationController.cs) 管理等待与重试 |

## 5. 启动流程

1. `Plugin.Awake` 加载配置并创建 `ExtractionRuntime`，输出当前模式、自动开关、发现规则和快捷键。
2. `Plugin.Update` 读取按键。关卡生成完成后，运行时创建本关的请求控制器，以角色的 `spawnPosition` 作为路线终点。
3. [ExtractionMap](../src/REPO_Active/Game/ExtractionMap.cs) 从 `RoundDirector.extractionPointList` 读取点位，去重并移除失效对象。只有 `Adaptive` 创建 [PlanningSession](../src/REPO_Active/Runtime/PlanningSession.cs) 并采集团队数据。

## 6. 配置子系统

保留插件标识 `angelcomilk.repo_active`，沿用旧配置文件。全新安装默认使用中文和经典规划，自动开点与全图发现均开启，快捷键为 `F3`。[LocalizedMenu](../src/REPO_Active/Config/LocalizedMenu.cs) 在启动时按所选语言绑定配置项，切换语言后需重启游戏。切换规划模式保留当前请求的确认等待期。旧键处理见[配置迁移操作](MAINTENANCE.md#9-配置迁移操作)。

## 7. 运行时模型

### 7.1 组合根与生命周期

`ExtractionRuntime` 按 `LevelGenerator` 和 `RoundDirector` 实例区分关卡。加载中、非游玩关卡、暂停或打开菜单时不发请求。输入文字时忽略手动按键。

### 7.2 观察管线

- [Discovery](../src/REPO_Active/Game/Discovery.cs) 按 20 米三维直线距离判断发现，无视线检查。全图发现只放宽候选条件，不把所有点写进探索记录。
- [NavMeshDistances](../src/REPO_Active/Game/NavMeshDistances.cs) 先在端点 3 米内采样，失败再试 10 米。只接受完整路径，沿拐点累加距离。去程与回程分别计算。
- [DeliveryCollector](../src/REPO_Active/Game/Collectors/DeliveryCollector.cs) 通过 [DeliveryAccess](../src/REPO_Active/Game/Collectors/DeliveryAccess.cs) 读取大车、小车、手持货物、钱袋和头颅。物品按 ID 去重，已提交、失效或未定价的货物不计入金额。头颅只影响救援判断。
- [DeliveryTracker](../src/REPO_Active/Domain/Adaptive/Analysis/DeliveryTracker.cs) 根据连续样本的步行距离变化推断送货方向。同一件在途货物只归给一个目标。未发现且无人搬运、未装车的散货不参与评分。实际钱袋按位置采样，预计溢出只影响接力评分。

### 7.3 各功能

**共用路线规则**

[RoutePlanner](../src/REPO_Active/Domain/RoutePlanner.cs) 比较所有未完成点到出生点的路程，包括未发现的点。下一站必须在当前发现范围内，且能留出一个回程最短的点作为末站。并列时留一个即可。只剩一个点时仍需满足发现规则。

**经典规划**

剩余 2 至 10 个点时，[ShortestOrder](../src/REPO_Active/Domain/ShortestOrder.cs) 用子集动态规划比较「当前位置 → 所有剩余点 → 出生点」的总路程。总长相同时先比较第一段距离，再按点位 ID 选择。超过 10 个点时选离当前位置最近的可用首站，仍保留末站。

**团队规划**

1. 手动请求先看本地玩家步行 5 米内最近的点，再看正在送货的目标。命中保留末站或不可开的目标就等待。
2. 没有明确的本地目标时，[TeamRoutes](../src/REPO_Active/Domain/Adaptive/TeamRoutes.cs) 用最多 4 个起点计算团队总步程。各队从自己的位置出发。剩余超过 6 个点时回退到经典规划。
3. [DetourBudget](../src/REPO_Active/Domain/Adaptive/DetourBudget.cs) 把自动选点的绕路上限设为最短团队路程的 5%、8 米和剩余额度中的最小值。自动请求对应的点完成后才扣除，队友完成其他点时重新计算。
4. 按 [ActivationPolicy](../src/REPO_Active/Domain/Adaptive/Timing/ActivationPolicy.cs) 规定的 3.25 米步行距离合计已送达货值，单站目标取 `haulGoal / extractionPoints` 的整数值。金额达标、附近有人且最近有接近或卸货迹象的点优先。头颅已送达或预计 6 秒内送达时增加救援分。开点无需等待货物或头颅。
5. [AdaptivePlanner](../src/REPO_Active/Domain/Adaptive/AdaptivePlanner.cs) 按就绪状态和评分选点。自动规划优先照顾等待较久的队伍。同等就绪状态下，新候选得分比上次目标高出 3 分以上才切换。

## 8. 开点请求与游戏确认

[GameAccess](../src/REPO_Active/Game/GameAccess.cs) 只允许未锁定的 `Idle` 开点，只有 `Complete` 记为完成。全局已有激活点、全部完成或任一点忙碌时停止请求。`Success`、取消、切换中和未知状态都按忙碌处理。

只有规划器返回 `Activate` 时，`ExtractionMap.Activate` 才会复查全局状态、目标对象、可见性和空闲状态，并调用一次原版按钮。下一次采样以游戏状态为准。

| 条件 | 处理 |
|---|---|
| 原版首站尚未开启 | 不规划、不自动开点，也不缓存快捷键。检测到激活或完成记录后才接手 |
| 忙碌解除或刚有点完成 | 单人或房主自动请求等 0.35 秒，经典规划客户端等 1 秒。手动请求无需额外等待 |
| 已发出请求 | 手动和自动共用最长 2 秒的确认等待期 |
| 未确认 | 同一轮尝试中 Classic 最多自动请求 2 次，Adaptive 最多 1 次。达到上限后暂停自动请求，手动仍可重试 |

## 9. 采样频率与开销预算

| 对象 | 频率 |
|---|---|
| 点位、玩家与发现 | 通常每 0.2 秒，按键立即刷新 |
| 团队送货 | 通常每 0.4 秒，地图变化或按键时提前刷新。自动请求只使用本次新采集的数据 |
| 静止物品测距 | 最多复用约 2 秒 |

## 10. 故障降级矩阵

| 情况 | 行为 |
|---|---|
| 没有可用首站 | 自动等待点位、可见性或设置变化 |
| 必要路径不完整 | 自动约 3 秒后重算，手动可立即重试 |
| 单站完全脱离导航网格 | 剩余 3 至 10 站时可暂时跳过孤立点，下次规划重新测距 |
| 货物仍在路上 | 运输方向和货值参与排序，允许提前开点 |
| 团队数据不可用或评分异常 | 手动和自动请求均回退 Classic，客户端仍不能在团队模式下自动开点。采集或评分抛出异常时，本关停用团队规划 |
| 推车或头颅字段不可用 | 本关单独停用对应采集 |
| 主循环缺少必要游戏成员 | 停用插件并记录 `Game API mismatch` |

## 11. 缓存与失效点

- 地图每次刷新都会清空有方向的路径距离缓存。临时不可达的路径下次重新测量。
- 切回 `Classic` 后释放团队规划会话，保留本局发现记录和请求控制器。
- 离开关卡或关卡实例变化时清空发现记录、团队观测和请求计时。

## 12. 扩展指南

[WeightProfile](../src/REPO_Active/Domain/Adaptive/Scoring/WeightProfile.cs) 按完成比例、已搬运比例、到点聚集程度与分队情况连续混合下列权重。没有救援目标时，救援的 2 分归还路程项。

| 参考状态 | 路程 | 方向与距离 | 货值 | 散货密度 | 搬运意图 | 救援 |
|---|---:|---:|---:|---:|---:|---:|
| 探索 | 50 | 20 | 6 | 17 | 5 | 2 |
| 收集 | 45 | 20 | 15 | 10 | 8 | 2 |
| 分头搬运 | 45 | 20 | 18 | 5 | 10 | 2 |
| 返程 | 52 | 20 | 15 | 3 | 8 | 2 |

[DynamicScoringModel](../src/REPO_Active/Domain/Adaptive/Scoring/DynamicScoringModel.cs) 额外计入接力和等待，分别最多加 2 分和 6 分。更换算法时实现 `IScoringModel.Evaluate`，通过 `AdaptivePlanner` 构造函数注入。评分器只负责排序，发现、末站、自动时机和绕路限制由规划器处理。

用 [PlannerTests](../tests/REPO_Active.Tests/Adaptive/PlannerTests.cs)、[AdaptiveRuntimeTests](../tests/REPO_Active.Tests/Runtime/AdaptiveRuntimeTests.cs) 和 [RoutePlannerTests](../tests/REPO_Active.Tests/RoutePlannerTests.cs) 对比同一场景中的首站和等待行为。
