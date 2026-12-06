# Kingdom Rush Frontiers Gold Trainer

[简体中文](README.md) · English

A portable Windows x64 trainer for the Steam edition of **Kingdom Rush Frontiers**. Set a **1×–10×** multiplier for gold earned from kills and early wave calls.

![English interface preview](docs/screenshot-en.png)

## Getting started

1. Download `KingdomRushFrontiersGoldTrainer.exe` from the [v0.2.0 release](https://github.com/Daaaaxianer/KingdomRushFrontiersGoldTrainer/releases/tag/v0.2.0).
2. Open the trainer and select **Connect to game**. You can do this before launching the game or after entering a level. Return to the game and resume if it is paused.
3. Select a multiplier with the slider, plus and minus buttons, or arrow keys. Once the trainer shows **Connected**, the selected multiplier applies to new rewards.
4. Select **简体中文** in the upper-right corner to switch languages. The trainer remembers your choice.

| Action | Result |
| --- | --- |
| Reset to 1× | Normal gold income resumes. The trainer stays connected. |
| Cancel | Stops the pending connection. You can try again. |
| Disconnect or close the trainer | Normal gold income resumes. Keep the gold already earned. |

Starting gold, tower prices, sell refunds, gems, and lives follow the game's original rules. If the trainer exits unexpectedly, normal gold income resumes after the heartbeat expires in about 2.5 seconds.

## Compatibility and troubleshooting

- Requires Windows x64, .NET Framework 4.8, and the hash-verified Steam build. See [compatibility.json](compatibility.json) for the game executable and Lua runtime hashes.
- While waiting for the game, launch the matching edition from Steam. While connecting, return to the game and resume gameplay. If a previous trainer version already connected to the running game, restart the game to load the new module.
- Existing local saves are backed up to `%LOCALAPPDATA%\KRFLocalGoldTrainer\存档备份` before the trainer connects. The module is extracted under `%TEMP%\KRFLocalGoldTrainer`, and the game installation files stay intact.
- The release includes `SHA256SUMS.txt`. Run `Get-FileHash .\KingdomRushFrontiersGoldTrainer.exe` in PowerShell to verify the executable.

## Build from source

Requires Python 3.9+, the .NET Framework 4.x x64 C# compiler, and MinGW-w64 x64 GCC.

```powershell
python scripts/build.py --test --screenshots
```

Pass `--gcc "path\gcc.exe"` to supply the compiler path. The executable, ZIP, and checksums are built in `dist/`. Automated tests use a simulated session.

## License

[MIT License](LICENSE). Unofficial tool. Kingdom Rush and related marks belong to their respective owners.
