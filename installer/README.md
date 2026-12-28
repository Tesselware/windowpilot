# Установка WindowPilot

## Portable ZIP

Соберите portable ZIP из корня проекта:

```powershell
.\scripts\package.ps1 -Configuration Release -Runtime win-x64 -SelfContained
```

Архив появится в `release\WindowPilot-0.2.0-win-x64-portable.zip`. Распакуйте его в каталог пользователя и запустите `WindowPilot.exe`.

Self-contained вариант содержит .NET runtime и не требует отдельной установки .NET. Для меньшего архива можно опустить `-SelfContained`, но тогда на компьютере должен быть установлен .NET 8 Desktop Runtime.

## Inno Setup

Исходник установщика находится в `installer\WindowPilot.iss`.

Если установлен Inno Setup 6, выполните:

```powershell
.\scripts\build-installer.ps1 -Configuration Release -Runtime win-x64 -SelfContained
```

Скрипт ищет `ISCC.exe` в стандартных каталогах Inno Setup. Если компилятор отсутствует, он оставляет готовый portable ZIP и сообщает, что `WindowPilot.iss` нужно собрать на машине с Inno Setup.

## Пути установки и данные

- приложение устанавливается в `%LocalAppData%\Programs\Tesselware\WindowPilot`
- снимки и настройки хранятся в `%LocalAppData%\Tesselware\WindowPilot`
- установщик работает без прав администратора
- удаление приложения не удаляет пользовательские снимки

## Известные ограничения

- MVP не перемещает окна и не запускает приложения
- MSI не создаётся, используется Inno Setup script
- подпись установщика и executable не добавлена
- установка проверена только на Windows x64

