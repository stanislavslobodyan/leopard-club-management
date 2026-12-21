@echo off
setlocal
set /p "SERVER_IP=Enter the server PC IPv4 address: "
if "%SERVER_IP%"=="" (
  echo Server address is required.
  pause
  exit /b 1
)
set "LEOPARD_API_URL=http://%SERVER_IP%:47832"
if not exist "%~dp0LEOPARD.exe" (
  echo Copy this script next to LEOPARD.exe before running it.
  pause
  exit /b 1
)
start "LEOPARD" "%~dp0LEOPARD.exe"
endlocal
