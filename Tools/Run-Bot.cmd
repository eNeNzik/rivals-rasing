@echo off
setlocal
cd /d "%~dp0"
start "" /belownormal "Simulator\ValdoriaBot.exe" -batchmode -nographics -noaudio -nolog
exit /b %errorlevel%
