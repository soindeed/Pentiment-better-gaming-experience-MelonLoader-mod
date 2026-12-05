# Pentiment Better Gaming Experience

[English](README.md) | 简体中文

**Pentiment** 的 MelonLoader mod，新增三个提升游戏体验的操作。

> **AI 生成项目声明**
>
> 本项目（包括本 README）100% 由 AI 生成。虽然它在发布者的电脑上运行良好，但无法保证在您的电脑上也能正常工作。
>
> 请不要期待在这里提交的问题会得到解决：我只会把您的问题转述给我的 AI agent，并希望它能解决。如果方便，请自行排查和解决问题——我本人对游戏 mod 开发一无所知。

## 功能

| 功能 | 默认键盘 | 默认手柄 | 说明 |
| --- | --- | --- | --- |
| 跳过打字机效果（Skip Typewriter） | `G` | 右扳机 | 立即显示当前对话全文并推进。 |
| 显示全文（Reveal Text） | `H` | 左扳机 | 立即显示当前对话全文，但不推进。 |
| 倍速移动（Speed Boost） | `Y`（按住） | 右肩键 / RB（按住） | 可自由移动时以 3 倍速度移动。 |

游戏禁用自由移动时（对话、过场动画、脚本控制的移动），倍速移动会自动恢复正常速度，因此不会影响这些段落。

所有按键都可以在游戏内 **选项 → 控制 → 游戏控制（Options → Controls → Game Controls）** 中修改。三行选项位于**快速回应 6（Quick Response 6）**下方，键盘和手柄各有一列。按键绑定保存在 `UserData/MelonPreferences.cfg` 中，重启游戏后仍然有效。

## 环境要求

- **Pentiment** 1.3（Steam 版），Unity 2021.3.45f2
- **MelonLoader** 0.7.x（已在 0.7.3 Open-Beta 上测试）
- .NET 6 运行时（随 MelonLoader 安装）

## 安装

1. 将 [MelonLoader](https://melonwiki.xyz/) 安装到 Pentiment 文件夹，并启动一次游戏，让 MelonLoader 生成 `MelonLoader/Il2CppAssemblies`。
2. 从本仓库的 **Releases** 页面下载 `PentimentSkipTypewriter.dll`（如果是从源码构建，也可使用 `dist/PentimentSkipTypewriter.dll`）。
3. 将 DLL 复制到游戏的 `Mods` 文件夹：

   ```
   <Pentiment>\Mods\PentimentSkipTypewriter.dll
   ```

4. 启动游戏。游戏输入就绪后，mod 会在 `MelonLoader/Latest.log` 中输出 `Input actions initialized.`。

## 从源码构建

1. 安装 MelonLoader，并启动一次游戏以生成 `MelonLoader/Il2CppAssemblies`。
2. 安装 .NET 6 SDK 或更新版本。
3. 通过属性传入游戏文件夹进行构建：

   ```powershell
   dotnet build .\src -c Release -p:GameDir="C:\Program Files (x86)\Steam\steamapps\common\Pentiment"
   ```

   或运行辅助脚本：

   ```powershell
   .\build.ps1 -GameDir "C:\Program Files (x86)\Steam\steamapps\common\Pentiment"
   ```

   该脚本也接受 `PENTIMENT_DIR` 环境变量。

4. 输出的 DLL 位于 `src/bin/Release/net6.0/PentimentSkipTypewriter.dll`。

## 注意事项

- 本 mod 会修改游戏的运行时输入动作和 UI 行，仅针对上述 Steam 版本。其他游戏版本可能导致控制选项行失效，或使 mod 无法加载。
- 如果启动游戏时没有 MelonLoader 生成的程序集，mod 将无法构建或加载。
- 如果三行选项没有出现在**快速回应 6（Quick Response 6）**下方，请在 `MelonLoader/Latest.log` 中查看 `PentimentSkipTypewriter` 输出的警告。
- mod 本身不需要网络连接。如果 MelonLoader 启动时因连接其远程 API 而耗时很久，请在 `UserData/Loader.cfg` 的 `[unityengine]` 下设置 `force_offline_generation = true`。
- 卸载方法：从 `Mods` 文件夹删除 `PentimentSkipTypewriter.dll`。不会修改任何游戏文件。
