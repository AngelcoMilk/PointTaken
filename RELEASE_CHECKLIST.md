# PointTaken 构建与发布清单

[玩家说明](README.md) · [技术说明](TECHNICAL_NOTES.md) · [更新日志](CHANGELOG.md)

<details>
<summary><b>Build a local test package (English)</b></summary>

On Windows, install the .NET SDK (tested with SDK 10), a .NET Framework 4.7.2 or later runtime and a local copy of R.E.P.O. Open PowerShell in the repository root. Set the first line to your game's actual Managed folder.

```powershell
$env:UnityManagedPath = 'E:\Games\Steam\steamapps\common\REPO\REPO_Data\Managed'
.\scripts\test.ps1 -Configuration Release
.\scripts\pack.ps1 -Variant test -NoBuild -OutputZip dist\PointTaken_local.zip
```

Run the packaging command only after the tests pass. Import `dist/PointTaken_local.zip` into a separate mod manager profile with BepInExPack installed. Keep REPO_Active disabled in that profile. These commands do not upload anything.

</details>

## 本地环境

- Windows、PowerShell 和 .NET SDK。当前开发环境使用 SDK 10。插件目标为 `netstandard2.1`，测试在 .NET Framework 4.7.2 或兼容的更高版本上运行。
- 本机安装 R.E.P.O.。插件依赖游戏的 `REPO_Data/Managed` 目录，当前按游戏 `0.5.4` 的程序集验证。测试替身不能代替实机联机检查。
- 首次还原依赖使用 [NuGet.Config](NuGet.Config) 中的 NuGet 与 BepInEx 源。游戏 DLL 只作本地引用，公开化后的编译引用保存在 `obj/`。

[Directory.Build.props](Directory.Build.props) 先检查 D 盘 SteamLibrary，再使用 C 盘默认 Steam 路径。自定义安装位置可在仓库根目录创建已忽略的 `REPO_Active.local.props`，填写实际目录。

```xml
<Project>
  <PropertyGroup>
    <UnityManagedPath>E:\Games\Steam\steamapps\common\REPO\REPO_Data\Managed</UnityManagedPath>
  </PropertyGroup>
</Project>
```

## 日常操作

在仓库根目录运行以下 PowerShell 命令。脚本优先使用 PATH 中的 `dotnet`，找不到时尝试相邻工具目录 `../.tools/dotnet/dotnet.exe`。

| 用途 | 命令 |
| --- | --- |
| 只编译插件 | `.\scripts\build.ps1` |
| 调试构建与测试 | `.\scripts\test.ps1 -Configuration Debug` |
| 发布构建与测试 | `.\scripts\test.ps1 -Configuration Release` |
| 本地测试包 | `.\scripts\pack.ps1 -Variant test -OutputZip dist\PointTaken_local.zip` |
| 用清单版本测试并打包 | `.\scripts\release.ps1 -OutputZip dist\PointTaken_release.zip` |

`pack.ps1` 默认编译 Release，不自动跑测试。`-NoBuild` 用于刚完成同一配置构建的情况。`release.ps1` 先执行 Release 测试，再复用本次产物打包。两个脚本都只在本地生成 ZIP，不会推送提交、打标签或上传。

## 改动检查

- [ ] 核对默认配置 `Classic`、手动、按距离发现、`F3`。调整设置时同时检查 [ModSettings.cs](src/REPO_Active/Config/ModSettings.cs)、中英文 README 和 [ConfigTests.cs](tests/REPO_Active.Tests/ConfigTests.cs)。
- [ ] 升级游戏后，用实际游戏目录重建并运行 [PluginContractTests.cs](tests/REPO_Active.Tests/PluginContractTests.cs)。核对状态枚举、非公开只读字段和原版 `OnClick()`。程序集引用能解析并不保证游戏交互语义没有变化。
- [ ] 修改评分或时机时，分别检查 Classic 和 Adaptive。保留一组能重现问题的场景，记录起点、剩余点、货值、移动方向、等待时长以及预期首站。
- [ ] 对照 [CHANGELOG.md](CHANGELOG.md) 区分已实现行为、待验证场景和后续计划。

## 游戏内回归

用独立游戏配置档导入测试包，先只启用 BepInExPack 和 PointTaken。确认日志中出现 `PointTaken … loaded.`，然后逐项记录游戏版本、模组版本、主客机身份和结果。

| 场景 | 要检查的现象 |
| --- | --- |
| 全新安装 | 生成 `BepInEx/config/angelcomilk.repo_active.cfg`，四个配置项与 README 一致 |
| 从旧版升级 | 停用旧包后加载旧设置。迁移早期快捷键时检查同目录 `.bak.*` 备份。重启后不重复迁移 |
| Classic，手动，按距离发现 | 多点关卡只发现唯一最近末站时按键等待。发现其他点后能够远程激活。剩下一个点时仍需满足发现条件 |
| Classic，自动，全图 | 生成约 30 秒前不自动开点。站点忙碌和结算期间不重开，完成后重新规划 |
| 队友提前交货 | 让队友完成原定末站，移动到地图另一端。下一次请求应按当前玩家位置重排，并重新保留回程最近的点 |
| Adaptive，手动 | 本地送货和远处队友同时就绪时，检查本地意图优先。贴近保留末站按键不会误开远处的点 |
| Adaptive，自动 | 单人或房主测试多车凑额、独自停放的满车、卸货、分队、钱袋和头颅送达。非房主不自动发起，但仍可手动请求 |
| 状态切换 | 输入文字、暂停时按键无效。等待确认时切换模式不重复请求。换关后不继承发现记录和倒计时 |
| 实验数据异常 | 缺失必要观测时手动可用经典路线。切回 Classic 后不再运行团队采集 |

## 排查日志

先看当前配置档的 BepInEx 日志（通常为 `BepInEx/LogOutput.log`）。插件使用 BepInEx 自带日志，不单独创建路线日志文件。

| 日志片段 | 建议检查 |
| --- | --- |
| `Activation unconfirmed` | 原版是否接受开点，当前是否仍在切换状态，是否有多台客户端同时开自动 |
| `Adaptive planning paused` | 先切回 Classic，保留异常类型、触发场景和游戏版本 |
| `Cart data unavailable` 或 `Revival data unavailable` | 对应采集已在本关停用，检查游戏更新后的字段 |
| `Game API mismatch` | 本次运行已停用插件。核对游戏版本并执行程序集检查 |
| `Could not back up configuration` | 检查配置目录权限，手动备份旧文件后再尝试迁移 |

## 正式发布前

1. 确定 PointTaken 的首发版本号。`manifest.json` 中继承的 `5.2.3` 是旧仓库构建基线。更新 README 的开发中标记和安装入口，将更新日志的开发中条目改为本次版本，保留原项目链接，将后续计划与已发布改动分开。
2. 检查包名、简介、依赖、GitHub 链接和封面。新包使用 `PointTaken`，旧包名 `REPO_Active` 仅用于迁移和历史说明。按 [Thunderstore 打包规范](https://wiki.thunderstore.io/mods/creating-a-package) 检查材料。
3. 执行 `.\scripts\release.ps1 -Version $version -OutputZip dist\PointTaken_release.zip`，其中 `$version` 是已确定的三段式版本字符串。版本来自 [manifest.json](manifest.json)，构建时生成插件版本常量。打包失败时脚本还原原始清单，成功时保留版本修改。
4. 检查 ZIP 只有下列五项。脚本会检查程序集名称与版本、README 和更新日志的 UTF-8 编码，并逐项比对文件哈希。确认不含旧 DLL、游戏文件、个人配置或日志。
5. 把最终 ZIP 导入干净的配置档，完成上表的实机回归。确认 GitHub 版本记录、Thunderstore 新包和升级说明指向同一份构建。

```text
manifest.json
README.md
CHANGELOG.md
icon.png
BepInEx/plugins/PointTaken/PointTaken.dll
```
