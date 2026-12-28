<p align="center">
  <img src="https://raw.githubusercontent.com/Tesselware/.github/main/assets/tesselware-mark.svg" width="72" alt="Tesselware" />
</p>
# WindowPilot
[Product page](https://tesselware.github.io/site/apps/windowpilot/) · [Latest release](https://github.com/Tesselware/windowpilot/releases/latest) · [Actions](https://github.com/Tesselware/windowpilot/actions)


WindowPilot — локальный менеджер раскладки окон и мониторов для Windows 11 от Tesselware Labs.

Версия релиза `0.2.0` сохраняет именованные профили раскладок, показывает preview восстановления, применяет позиции уже открытых окон через Windows API и поддерживает undo через локальный backup. Новые процессы не запускаются автоматически.

## Требования

- Windows 11 x64
- .NET 8 Desktop Runtime для framework-dependent сборки
- self-contained portable ZIP уже содержит .NET runtime
- права администратора не нужны

## Запуск из исходников

```powershell
dotnet restore WindowPilot.sln
dotnet build WindowPilot.sln --configuration Release
dotnet run --project src/WindowPilot.App/WindowPilot.App.csproj --configuration Release
```

## Тесты

```powershell
dotnet test WindowPilot.sln --configuration Release
```

## Релизная упаковка

```powershell
.\scripts\publish.ps1 -Configuration Release -Runtime win-x64 -SelfContained
.\scripts\package.ps1 -Configuration Release -Runtime win-x64 -SelfContained
.\scripts\build-installer.ps1 -Configuration Release -Runtime win-x64 -SelfContained
```

Portable ZIP появится в `release\WindowPilot-0.2.0-win-x64-portable.zip`. Скрипт установщика использует `installer\WindowPilot.iss` и собирает Inno Setup installer только если `ISCC.exe` найден.

## Данные и приватность

Локальные данные приложения находятся в `%LocalAppData%\Tesselware\WindowPilot`. MVP не делает сетевых запросов и не отправляет телеметрию.

- `PRIVACY.md` описывает читаемые и сохраняемые данные.
- `LICENSE` содержит MIT License.
- `installer\README.md` описывает установку и удаление.
- `release\README.md` описывает артефакты.

## Структура

```text
src/
  WindowPilot.Core/             модели и интерфейсы
  WindowPilot.Infrastructure/   Windows API и локальный JSON store
  WindowPilot.App/              WPF shell и Fluent-подобный UI
tests/
  WindowPilot.Core.Tests/       MSTest проверки доменных моделей
docs/
  architecture.md
  ux-ui.md
  threat-model.md
scripts/
  publish.ps1
  package.ps1
  build-installer.ps1
installer/
  WindowPilot.iss
roadmap.md
```

## Документы

- `docs/architecture.md` описывает слои, Windows API, модель данных и фактический WPF fallback.
- `docs/ux-ui.md` описывает Fluent UI, экраны, темы, состояния и клавиатурную навигацию.
- `docs/threat-model.md` фиксирует активы, угрозы и безопасные границы MVP.
- `docs/visual-qa.md` фиксирует реальные визуальные проверки и ограничения масштабирования.
- `docs/release-notes-0.2.0.md` описывает функции и ограничения текущего релиза.
- `PRIVACY.md` фиксирует локальную обработку данных.
- `roadmap.md` содержит следующий план реализации.

## Возможности 0.2.0

- именованные профили и локальная история операций
- preview перед применением, backup и undo
- горячие клавиши Ctrl+Alt+Shift+S и Ctrl+Alt+Shift+R
- восстановление действует на уже открытые окна и не запускает новые процессы
- сетевой синхронизации нет
- executable и installer не подписаны






