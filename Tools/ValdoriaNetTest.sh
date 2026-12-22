#!/bin/sh
set -eu
cd "$(dirname "$0")"
if [ -x ./Network/RivalsServer ]; then cd Network; fi
exec ./RivalsServer --nettest "$@"
