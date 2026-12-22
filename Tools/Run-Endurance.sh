#!/bin/sh
set -eu
cd "$(dirname "$0")"
bot=./Simulator/ValdoriaBot.x86_64
if [ ! -x "$bot" ]; then echo 'Missing simulator or execute permission' >&2; exit 1; fi
# Unity still initializes SDL input in batch mode on a host without X11.
export SDL_VIDEODRIVER=dummy
if [ "$#" -gt 0 ] && [ "$1" = "--foreground" ]; then
  shift
  exec "$bot" -batchmode -nographics -noaudio -endurance "$@"
fi
nohup nice -n 8 "$bot" -batchmode -nographics -noaudio -nolog -endurance </dev/null >/dev/null 2>&1 &
echo "ValdoriaBot PID $!  |  Reports/Bot-*.jsonl"
