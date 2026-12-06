# 王国保卫战：前线金币倍率修改器

简体中文 · [English](README.en.md)

适用于 Steam《王国保卫战：前线》的 Windows x64 便携工具。可把关卡内的击杀金币和提前开波奖励调整为 **1–10 倍**。

![中文版界面预览](docs/screenshot.png)

## 快速开始

1. 在 [v0.2.0 发布页](https://github.com/Daaaaxianer/KingdomRushFrontiersGoldTrainer/releases/tag/v0.2.0)下载 `KingdomRushFrontiersGoldTrainer.exe`。
2. 打开修改器，点击 **连接游戏**。可以先打开修改器，也可以先从 Steam 启动游戏并进入关卡。游戏暂停时，切回游戏继续运行。
3. 用滑块、加减按钮或方向键选择倍率。状态显示 **已连接**后，所选倍率作用于之后的奖励。
4. 点右上角 **English** 切换到英文。下次打开时自动沿用上次选择。

| 操作 | 效果 |
| --- | --- |
| 恢复 1× | 保持连接，后续按正常倍率获得金币 |
| 取消连接 | 停止等待，可随时重试 |
| 断开连接或关闭修改器 | 后续按正常倍率获得金币，已获得的金币保留 |

初始金币、建塔和卖塔金额、宝石与生命维持游戏原有规则。如果修改器异常退出，心跳超时约 2.5 秒后恢复正常倍率。

## 兼容和排查

- 需要 Windows x64、.NET Framework 4.8 和 通过哈希校验的 Steam 构建。游戏程序及 Lua 运行库校验值见 [compatibility.json](compatibility.json)。
- 等待游戏时，请从 Steam 启动对应版本。正在连接时，请切回游戏并继续运行。如果旧版修改器已连接过当前游戏，请先重启游戏，以加载新版连接模块。
- 连接前会将已有本地存档备份到 `%LOCALAPPDATA%\KRFLocalGoldTrainer\存档备份`。连接模块释放到 `%TEMP%\KRFLocalGoldTrainer`，游戏安装文件保持原样。
- 发布附 `SHA256SUMS.txt`。可用 PowerShell 的 `Get-FileHash .\KingdomRushFrontiersGoldTrainer.exe` 查看 EXE 的 SHA-256。

## 从源码构建

需要 Python 3.9+、.NET Framework 4.x x64 的 `csc.exe` 和 MinGW-w64 x64 的 `gcc`。

```powershell
python scripts/build.py --test --screenshots
```

可用 `--gcc "路径\gcc.exe"` 指定编译器。成品、ZIP 和校验值位于 `dist/`。自动化测试使用模拟会话。

## 许可

[MIT License](LICENSE)。非官方工具。Kingdom Rush 及相关商标属于其权利人。
