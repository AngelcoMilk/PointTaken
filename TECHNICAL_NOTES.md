# PointTaken 技术说明

[玩家说明](README.md) · [变更与后续计划](CHANGELOG.md) · [开发环境、测试和打包](RELEASE_CHECKLIST.md)

PointTaken 一次只选择一个提取点。游戏继续负责开关状态、联机确认、金额、溢出和复活。插件只在请求通过检查后调用一次 `ExtractionPoint.OnClick()`，无需向队友发送自定义 RPC。

## 代码入口

解决方案是 [PointTaken.sln](PointTaken.sln)。为了让现有的地图回放工具继续引用源码，保留了 `src/REPO_Active`、`tests/REPO_Active.Tests` 和原命名空间。面向玩家的包名、BepInEx 显示名和程序集名均为 `PointTaken`。

| 要改的内容 | 从这里看 |
| --- | --- |
| 按键、启动日志、错误处理 | [Plugin.cs](src/REPO_Active/Plugin.cs) |
| 规划选项、默认值、旧配置迁移 | [ModSettings.cs](src/REPO_Active/Config/ModSettings.cs) |
| 关卡切换、采样、单人和联机分支 | [ExtractionRuntime.cs](src/REPO_Active/Runtime/ExtractionRuntime.cs) |
| 点位状态、玩家发现、发出点击 | [GameAccess.cs](src/REPO_Active/Game/GameAccess.cs)、[Discovery.cs](src/REPO_Active/Game/Discovery.cs)、[ExtractionMap.cs](src/REPO_Active/Game/ExtractionMap.cs) |
| 游戏寻路及距离缓存 | [NavMeshDistances.cs](src/REPO_Active/Game/NavMeshDistances.cs) |
| 请求冷却、确认、重试 | [ActivationController.cs](src/REPO_Active/Domain/ActivationController.cs) |
| 规划器接口、末站选择、经典排序 | [Planning.cs](src/REPO_Active/Domain/Planning.cs)、[RoutePlanner.cs](src/REPO_Active/Domain/RoutePlanner.cs)、[ShortestOrder.cs](src/REPO_Active/Domain/ShortestOrder.cs) |
| 团队数据、实验模式生命周期 | [DeliveryCollector.cs](src/REPO_Active/Game/Collectors/DeliveryCollector.cs)、[PlanningSession.cs](src/REPO_Active/Runtime/PlanningSession.cs) |
| 团队路程、评分和时机 | [AdaptivePlanner.cs](src/REPO_Active/Domain/Adaptive/AdaptivePlanner.cs) 和下文各模块 |

## 一次开点请求

1. `Plugin.Update` 读取当前配置和按键。`ExtractionRuntime` 一般每 0.2 秒检查一次，按键会立即刷新。新关卡实例或新的 `RoundDirector` 会重建本局状态。加载、非游玩关卡、暂停时不发请求，输入文字和打开退出菜单时忽略手动按键。
2. `ExtractionMap.Refresh` 从原版 `RoundDirector.extractionPointList` 读取点位，去重并移除失效对象。只有未锁定的 `Idle` 可开，只有 `Complete` 记为完成。`Success`、取消、切换中和未知状态都先按忙碌处理。全局激活标记或任一点忙碌都会拦住新请求。
3. `ActivationController` 在共用的等待期结束后调用 `IExtractionPlanner.Plan`。规划器只读取点位、距离和时间，返回开点、等待、无候选、无路径或数据不可用。只有 `Activate` 产生请求。
4. `ExtractionMap.Activate` 再核对全局状态、目标对象、可见性和空闲状态，然后调用原版按钮。发出请求不代表游戏已经接受。下一次采样以游戏状态为准，队友抢先开点也走同一流程。

| 条件 | 行为 |
| --- | --- |
| 进入已生成的关卡 | 自动请求等待 30 秒。手动请求无需等这段时间 |
| 忙碌解除或刚有点完成 | 自动请求再等 0.35 秒，避开状态切换 |
| 请求已发出 | 最长等 2 秒确认。手动和自动共用等待期，切换规划模式也不会清掉它 |
| 没有确认 | 同一轮尝试中 Classic 最多发 2 次，Adaptive 最多 1 次。达到上限暂停自动请求，手动仍可尝试 |
| 没有合适的已发现点 | 自动等待点位、可见性、模式等变化 |
| 无法规划完整路线 | 自动模式约 3 秒后重算。快捷键可主动重试 |
| 还在送货 | 继续观察，避免把暂时等待误判为无候选 |

## 两种模式共用的路线规则

- **发现决定谁能先开。** 默认以玩家到提取点的三维直线距离 20 米为发现半径，无视线检查。房主或单人采样有效玩家列表，客户端只采样本地玩家。发现结果按本局点位保存。`DiscoverAllPoints` 只放宽本次候选条件，不把全图写入探索记录。
- **回家看的是可走的距离。** 以本地角色的 `spawnPosition` 为固定终点。对所有未完成点计算从该点走回出生点的距离，包括尚未发现的点。若只有一个最近点且仍有其他点，就排除它作为首站。距离并列时留任意一个最近点即可。
- **距离有方向。** 端点先用 `NavMesh.SamplePosition` 在 3 米内采样，失败再试 10 米。只接受 `NavMesh.CalculatePath` 返回的完整路径，累加拐点段长。临时不可达记为无穷大，下一次地图刷新重新测量。缺少任一必要的返程距离时先等待。
- **每次只提交第一站。** 完成点、玩家位置或可走路线改变后，下一次规划重新计算。模组不会拦截玩家直接操作原版按钮。

### Classic · 默认

当剩余点数在 2 到 10 之间时，`ShortestOrder.First` 用子集动态规划比较「当前位置 → 所有剩余点 → 出生点」的总路程。未发现的点可以用于估计后续路程，只有已发现且符合末站限制的点可以马上开启。总长相同时优先第一段更短的路线，再按点位 ID 稳定选择。

只剩一个点时直接检查它是否符合条件。超过 10 个点的自定义关卡改选当前距离最近的可用首站，继续保留最近末站，避免大地图的指数开销。Classic 不创建团队采集器。

## Adaptive · 实验性

`Mode = Adaptive` 与 `AutoActivate` 相互独立。自动开点只在单人或房主端运行。房主死亡后，有存活队员时仍能观察团队送货，死亡玩家的快捷键不会转给队友。Classic 没有这项房主限制。每个安装实例都独立判断，建议只让房主开自动。

### 采样和归属

[DeliveryAccess.cs](src/REPO_Active/Game/Collectors/DeliveryAccess.cs) 隔离额外的游戏字段。[DeliveryTracker.cs](src/REPO_Active/Domain/Adaptive/Analysis/DeliveryTracker.cs) 把连续样本转为各站的搬运情况。

- 一般每 0.4 秒采样，地图变化或按键时提前刷新。静止对象的测距最多复用约 2 秒。大车、小车、手持货、钱袋和死亡头颅分别识别，按物品 ID 去重。
- 单站目标取 `haulGoal / extractionPoints` 的整数值。已提交、失效或未定价的货物不计入。未发现且无人搬运、未装车的散货不参与评分。头颅只影响救援判断。
- 根据到各站的步行距离变化估计搬运方向。共用走廊难以分辨目标时，不把同一件在途货重复计给多站。实际钱袋按当前位置采样，预计溢出只影响接力评分，不提前入账。
- 若剩余总货值可能不足一站，单人或房主在无待发溢出、持续短缺至少 6 秒后复核场上物品。确认短缺可放宽自动开点的到货条件，仍由原版处理结算。复核包括未发现货物，其位置不提供给评分器。

### 选点和时机

1. **手动优先。** 先看本地约 5 米步程内的点，再看本地正在送货的目标。命中保留末站或不可开的目标就等待，避免把按键转到远处。没有明确目标时再比较团队路线。手动无需满足自动到货条件。
2. **比较团队路程。** [TeamRoutes.cs](src/REPO_Active/Domain/Adaptive/TeamRoutes.cs) 在最多 6 个剩余点、最多 4 个起点上比较各首站的团队总步程。优先保留正在送货的队员，分队之间不计虚构的跨图步程。超过 6 点时，未命中本地意图的请求借用 Classic 选点，自动请求仍检查交货时机。
3. **限制自动绕路。** [DetourBudget.cs](src/REPO_Active/Domain/Adaptive/DetourBudget.cs) 将额外距离限制在最短团队路程的 5% 和 8 米中较小者，同时受剩余额度限制。自动请求对应的点完成后才扣除。队友完成其他点会重算额度。
4. **判断是否可以开。** [ActivationPolicy.cs](src/REPO_Active/Domain/Adaptive/Timing/ActivationPolicy.cs) 汇总 3.25 米步程内送达的货值。通常要金额达标、有人在附近且有接近或卸货迹象。真正卸货后可立即开，推车到达通常留 2.5 秒给玩家手动操作。快送到的头颅最多额外等约 6 秒。
5. **比较合格候选。** 已满足金额的候选优先，结合等待时间限制和切换阈值减少反复改选。数据不可用或评分异常时暂停实验性自动请求，手动可回退 Classic。可选推车或头颅字段缺失时单独停用相应采集。

### 以后调整权重

[WeightProfile.cs](src/REPO_Active/Domain/Adaptive/Scoring/WeightProfile.cs) 根据完成比例、已搬运比例、到点聚集程度和分队情况连续混合下列参数。没有救援目标时，救援的 2 分归还路线项。

| 参考状态 | 路程 | 方向与距离 | 货值 | 散货密度 | 搬运意图 | 救援 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 探索 | 50 | 20 | 6 | 17 | 5 | 2 |
| 收集 | 45 | 20 | 15 | 10 | 8 | 2 |
| 分头搬运 | 45 | 20 | 18 | 5 | 10 | 2 |
| 返程 | 52 | 20 | 15 | 3 | 8 | 2 |

[DynamicScoringModel.cs](src/REPO_Active/Domain/Adaptive/Scoring/DynamicScoringModel.cs) 在基础分上额外计入接力和等待，分别最多加 2 分和 6 分。若要更换算法，实现 `IScoringModel.Evaluate`，通过 `AdaptivePlanner` 构造函数注入并用同一批场景对比。评分器只负责排序，不直接操作 Unity 对象，也不能绕过发现、末站、自动时机和绕路限制。

回归入口见 [PlannerTests.cs](tests/REPO_Active.Tests/Adaptive/PlannerTests.cs)、[AdaptiveRuntimeTests.cs](tests/REPO_Active.Tests/Runtime/AdaptiveRuntimeTests.cs) 和 [RoutePlannerTests.cs](tests/REPO_Active.Tests/RoutePlannerTests.cs)。先比较两种算法对同一场景的首站和等待行为，再做真人联机验证。
