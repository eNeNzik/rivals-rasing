@echo off
setlocal
cd /d "%~dp0"
if exist "Network\RivalsServer.exe" cd Network
RivalsServer.exe --nettest %*
set "status=%errorlevel%"
if "%~1"=="" pause
exit /b %status%
