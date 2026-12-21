@echo off
setlocal
cd /d "%~dp0"
set "ASPNETCORE_URLS=http://0.0.0.0:47832"
echo LEOPARD server starting on port 47832...
echo Keep this window open while the club is using the shared database.
LEOPARD.Server.exe
pause
endlocal
