# PointTaken 维护手册

本文面向维护者，说明本地构建、更新检查、发布和游戏内测试流程。路线规划与开点逻辑见 [ARCHITECTURE.md](ARCHITECTURE.md)。

## 1. 环境搭建

1. 在 Windows 上准备 PowerShell 和 .NET SDK。当前使用 SDK 10，插件目标为 `netstandard2.1`，测试需要 .NET Framework 4.7.2 或兼容的更高版本。
2. 安装 R.E.P.O.。构建时引用本机 `REPO_Data\Managed` 目录。[Directory.Build.props](../Directory.Build.props) 先检查 D 盘 SteamLibrary，再检查 C 盘默认 Steam 路径。
3. 如需指定游戏路径，在仓库根目录创建已被 Git 忽略的 `REPO_Active.local.props`，将示例中的目录改为实际路径。

   ```xml
   <Project>
     <PropertyGroup>
       <UnityManagedPath>E:\Games\Steam\steamapps\common\REPO\REPO_Data\Managed</UnityManagedPath>
     </PropertyGroup>
   </Project>
   ```

4. 准备独立的测试配置档，启用 PointTaken 和 [manifest.json](../manifest.json) 中的 BepInExPack、REPOConfig、MenuLib。测试升级时停用 REPO_Active 并保留原配置。

## 2. 目录结构

```text
PointTaken.sln              解决方案
src/REPO_Active/            插件代码
tests/REPO_Active.Tests/    自动化测试
scripts/                    编译、测试与打包脚本
docs/                       架构与维护文档
manifest.json               包名、版本、依赖和仓库地址
README.md                   中英文玩家说明
CHANGELOG.md                更新日志
icon.png                    包图标
```

源码目录和命名空间保留旧名，方便已有的地图回放工具继续引用。插件显示名、程序集和发布包均使用 `PointTaken`。

## 3. 日常命令

在仓库根目录用 PowerShell 执行。脚本优先使用 PATH 中的 `dotnet`，找不到时尝试 `../.tools/dotnet/dotnet.exe`。

| 用途 | 命令 |
|---|---|
| 编译插件 | `.\scripts\build.ps1` |
| 调试构建与测试 | `.\scripts\test.ps1 -Configuration Debug` |
| 发布构建与测试 | `.\scripts\test.ps1 -Configuration Release` |
| 本地测试包 | `.\scripts\pack.ps1 -Variant test -OutputZip dist\PointTaken_local.zip` |
| 按当前清单版本测试并打包 | `.\scripts\release.ps1 -OutputZip dist\PointTaken_release.zip` |

`pack.ps1` 默认编译 Release，跳过测试。刚完成同一配置的构建时可以加 `-NoBuild`。`release.ps1` 会先跑 Release 测试，成功后复用本次产物打包。两个脚本都只生成本地 ZIP。

## 4. 游戏更新流程

1. 用更新后的游戏目录跑 Release 测试，检查 [PluginContractTests.cs](../tests/REPO_Active.Tests/PluginContractTests.cs) 覆盖的状态枚举、字段和原版 `OnClick()`。
2. 核对 [GameAccess.cs](../src/REPO_Active/Game/GameAccess.cs) 中的提取点状态，以及 [DeliveryAccess.cs](../src/REPO_Active/Game/Collectors/DeliveryAccess.cs) 读取的推车、货物和头颅数据。
3. 按第 7 节分别验证单人、房主和客户端行为。调整规划算法时，记录起点、剩余点位、货值、搬运方向、等待时长和预期首站，便于复现。
4. 根据验证结果更新 [README.md](../README.md) 和 [CHANGELOG.md](../CHANGELOG.md) 中的适配版本与行为说明。

## 5. 依赖更新流程

1. 对照 [NuGet.Config](../NuGet.Config) 和 [REPO_Active.csproj](../src/REPO_Active/REPO_Active.csproj) 核对 NuGet、BepInEx 源和编译依赖。游戏程序集和 `obj/` 里的编译引用只在本地使用。
2. 如果玩家需要更新 BepInExPack，同步修改 [manifest.json](../manifest.json)、中英文安装说明和更新日志。
3. 重新运行 Release 测试，用最小依赖配置档验证插件加载和开点。

## 6. 发布清单

- [ ] 确定本次三段式版本号，核对清单、更新日志和 Git 标签。PointTaken 从 `6.0.0` 起发布，旧版 REPO_Active 的历史标签保留。
- [ ] 核对包名、简介、依赖、GitHub 链接和图标。核对 README 的安装入口，保留旧版弃用和迁移说明。
- [ ] 将 `$version` 设为本次版本字符串，执行 `.\scripts\release.ps1 -Version $version -OutputZip dist\PointTaken_release.zip`。构建从清单生成插件版本，失败时脚本还原原清单。
- [ ] 确认 ZIP 只包含下列五项。打包脚本会校验程序集名称和版本、两份 Markdown 的 UTF-8 无 BOM 编码及各项文件哈希。
- [ ] 将最终 ZIP 导入干净的配置档，完成下表的实机回归。核对 GitHub 版本记录、Thunderstore 包和升级说明。

```text
manifest.json
README.md
CHANGELOG.md
icon.png
BepInEx/plugins/PointTaken/PointTaken.dll
```

## 7. 游戏内测试矩阵

记录游戏版本、模组版本、主客机身份和测试结果。启动时先确认日志中出现 `PointTaken … loaded.`，并核对模式和快捷键。

| 场景 | 预期结果 |
|---|---|
| 全新安装 | 生成 `BepInEx/config/angelcomilk.repo_active.cfg`，默认中文、经典规划、自动开点和全图发现开启、快捷键 F3 |
| 旧版升级 | 沿用旧设置。旧快捷键需要转换时生成备份，重启后不重复迁移 |
| 原版首站 | 两种模式都要等原版开启首站。开局超过 30 秒也不自动开点，按 F3 无效。首站提前完成时无需等到第 30 秒 |
| Classic 手动 | 关闭自动开点和全图发现。若只发现唯一回程最近的点且还有其他点未完成，按键时等待。发现其他点后能远程开点。最后一个点也需要先发现 |
| Classic 自动、全图发现 | 首站结算并解锁后自动请求下一站，单人或房主等约 0.35 秒，客户端等约 1 秒。忙碌和结算期间不重复开点。关闭全图发现后恢复距离限制 |
| 队友先完成原定末站 | 移动到地图另一端，再次请求时按当前位置重排，保留剩余点中回程最近的点 |
| Adaptive 手动 | 本地和远处队友同时就绪时优先本地目标。靠近保留末站按键不会误开远处的点 |
| Adaptive 自动 | 单人或房主检查多车凑额、无人看管的满车、卸货、分队、钱袋和头颅对排序的影响。未凑足金额仍可开点。客户端只能手动请求 |
| 切换状态 | 输入文字或暂停时按键无效。等待确认时切换模式不重复请求。换关后重置发现记录和计时 |
| 团队数据缺失 | 手动和自动请求均可回退经典规划，仍遵守房主限制。切回 Classic 后停止采集团队数据 |

## 8. 日志排障

查看当前配置档的 `BepInEx/LogOutput.log`。插件使用 BepInEx 日志。

| 日志片段 | 检查项 |
|---|---|
| `Activation unconfirmed` | 检查游戏是否接受请求、点位是否仍在切换，以及是否有多人开启自动开点 |
| `Adaptive data unavailable` | 本关已回退经典规划，记录异常类型、场景和游戏版本 |
| `Cart data unavailable` 或 `Revival data unavailable` | 对应采集已在本关停用，核对游戏更新后的字段 |
| `Game API mismatch` | 插件在本次运行中已停用，核对游戏版本和程序集引用 |
| `Could not back up configuration` | 检查配置目录权限，手动备份后再尝试迁移 |

## 9. 配置迁移操作

1. 升级前备份 `BepInEx/config/angelcomilk.repo_active.cfg`，停用旧包或移除手动安装的 `REPO_Active.dll`。新旧版本共用插件标识。
2. [LocalizedMenu.cs](../src/REPO_Active/Config/LocalizedMenu.cs) 优先读取当前语言的设置，再查另一种语言和旧配置。迁移旧快捷键时，[ModSettings.cs](../src/REPO_Active/Config/ModSettings.cs) 依次查找 `ActivateNearestKey`、`ActivateNearestShortcut`、`ActivateNearest`。组合键按 `+` 或逗号拆分，保留第一个受支持的按键，无可用按键时恢复 `F3`。
3. 转换旧键时检查配置目录下的 `.bak.*` 备份。备份失败时跳过本次迁移保存。重启后核对快捷键、自动开关和全图发现设置。
4. 修改默认值时同步检查 [ConfigTests.cs](../tests/REPO_Active.Tests/ConfigTests.cs) 和 README 的中英文配置示例。
