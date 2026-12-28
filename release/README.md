# Release artifacts

Релизные файлы создаются скриптами из `scripts`.

```powershell
.\scripts\publish.ps1 -Configuration Release -Runtime win-x64 -SelfContained
.\scripts\package.ps1 -Configuration Release -Runtime win-x64 -SelfContained
.\scripts\build-installer.ps1 -Configuration Release -Runtime win-x64 -SelfContained
```

После упаковки в каталоге `release` находятся:

- `WindowPilot-0.2.0-win-x64-portable.zip`
- `WindowPilot-0.2.0-win-x64-portable.zip.sha256`
- `publish\win-x64` с опубликованными файлами
- `installer` с установщиком, если найден Inno Setup 6

Portable ZIP включает executable, runtime-файлы, `README.md`, `LICENSE`, `PRIVACY.md`, `VERSION.txt` и папку `docs`.

Пакет рассчитан на Windows 11 x64. Защита SmartScreen и подпись кода в версии 0.2.0 не настроены.

