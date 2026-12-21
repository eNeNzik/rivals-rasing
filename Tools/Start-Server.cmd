@echo off
setlocal
cd /d "%~dp0"
RivalsServer.exe
if errorlevel 1 pause
