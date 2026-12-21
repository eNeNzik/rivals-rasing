@echo off
setlocal
cd /d "%~dp0"
if exist "Network\RivalsServer.exe" cd Network
RivalsServer.exe --test
set "status=%errorlevel%"
pause
exit /b %status%
