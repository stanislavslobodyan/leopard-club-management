# Інсталятор LEOPARD для Windows

Збірка створює самодостатній x64 інсталятор. На цільовому ПК не потрібні Git або встановлений .NET. SQLite база клубу зберігається в `%LOCALAPPDATA%\LEOPARD`, окремо від теки застосунку, тому перевстановлення програми її не стирає.

## Збірка

1. Встанови .NET 10 SDK та Inno Setup 6.
2. У PowerShell з кореня репозиторію виконай:

```powershell
powershell -ExecutionPolicy Bypass -File tools\installer\Build-Installer.ps1
```

Інсталятор з’явиться у `artifacts\installer\LEOPARD-Setup-x64.exe`. Для іншої архітектури передай відповідний `-RuntimeIdentifier`. Скрипт спершу публікує self-contained застосунок, потім компілює Inno Setup сценарій. Для CI або кастомного шляху можна додати `-InnoCompiler "C:\шлях\до\ISCC.exe"`.

## Встановлення

Setup встановлює файли до `Program Files\LEOPARD`, додає ярлик у меню «Пуск» і за вибором на робочий стіл. Під час першого запуску LEOPARD створить локальну базу. Наявна база користувача не переміщується і не перезаписується інсталятором.
