"""Run two real QA processes through a time-controlled local TCP connection.

The server, both profiles and the measurement files get new directories.
Only loopback is used. The two FIFOs do not read or log game messages.
"""
import argparse
import asyncio
import json
from pathlib import Path
import random
import shutil
import socket
import subprocess
import sys
import tempfile
import time

HOST = "127.0.0.1"
PROJECT = Path(__file__).resolve().parents[1]


def options():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--qa", type=Path, default=PROJECT/"QA093")
    cli.add_argument("--server", type=Path, default=PROJECT/"Release093"/"Server-Windows")
    cli.add_argument("--out", type=Path, default=PROJECT/"Tests")
    cli.add_argument("--rtt", type=int, default=150, choices=[0, 20, 50, 100, 150, 250, 500])
    cli.add_argument("--jitter", type=int, default=40)
    cli.add_argument("--outage", type=int, default=520, help="pause downstream delivery for 0 to 5000 ms")
    cli.add_argument("--gap", type=int, default=5600, help="time between client launches in ms")
    cli.add_argument("--dedicated", action="store_true")
    cli.add_argument("--seed", type=int, default=4)
    args = cli.parse_args()
    if not 0 <= args.jitter <= 150 or not 0 <= args.outage <= 5000 or not 0 <= args.gap <= 60000:
        cli.error("Use 0..150 for jitter, 0..5000 for outage and 0..60000 for gap")
    if sys.platform != "win32":
        cli.error("The real Unity QA executable used here is built for Windows")
    return args


class Delivery:
    def __init__(self, args, port):
        self.args, self.port = args, port
        self.origin = time.perf_counter()
        self.stats = []
        self.links = 0
        self.waiting = set()
        self.errors = []

    async def pipe(self, reader, writer, downstream, link):
        rng = random.Random(self.args.seed + 164 * link + 1041 * downstream)
        start = time.perf_counter()
        queue = asyncio.Queue(128)
        summary = dict(link=link, direction=downstream, bytes=0, chunks=0, peak=0,
                       lateMs=0, worstDelay=0, events=0, open=round(start-self.origin, 3))
        self.stats.append(summary)

        async def output():
            while True:
                block, arrived, due = await queue.get()
                if block is None:
                    break
                await asyncio.sleep(max(0, due-time.perf_counter()))
                lag = 1000 * (time.perf_counter()-arrived)
                writer.write(block)
                await writer.drain()
                summary["chunks"] += 1
                summary["bytes"] += len(block)
                summary["lateMs"] += lag
                summary["worstDelay"] = max(summary["worstDelay"], lag)
            if writer.can_write_eof():
                writer.write_eof()
            await writer.drain()

        async def receive():
            release = start
            # Begin a long stall before the reset. Short pauses happen
            # during the key hold. Neither clock nor order is changed.
            offset = 3.1 if self.args.outage > 2000 else 4.7
            resume = start + offset + self.args.outage * .001
            while True:
                block = await reader.read(65536)
                if not block:
                    break
                now = time.perf_counter()
                jitter = (rng.random() - .5) * self.args.jitter
                due = now + max(0, (self.args.rtt * .5 + jitter) * .001)
                if downstream and start + offset < now < resume:
                    due = max(due, resume)
                    summary["events"] = 1
                release = max(release, due)
                await queue.put((block, now, release))
                summary["peak"] = max(queue.qsize(), summary["peak"])
            await queue.put((None, 0, 0))

        tasks = [asyncio.create_task(x()) for x in (receive, output)]
        try:
            await asyncio.gather(*tasks)
        except (ConnectionResetError, BrokenPipeError, ConnectionAbortedError):
            summary["closedEarly"] = True
        finally:
            for task in tasks:
                task.cancel()
            await asyncio.gather(*tasks, return_exceptions=True)
            summary["end"] = round(time.perf_counter()-self.origin, 3)

    async def connect(self, source, back):
        self.links += 1
        link = self.links
        if back.get_extra_info("peername")[0] != HOST or link > 12:
            back.close()
            return
        self.waiting.add(asyncio.current_task())
        sink = None
        try:
            remote, sink = await asyncio.open_connection(HOST, self.port)
            await asyncio.wait_for(asyncio.gather(self.pipe(source, sink, 0, link),
                                                  self.pipe(remote, back, 1, link)), timeout=140)
        except Exception as exc:
            self.errors.append(type(exc).__name__)
        finally:
            if sink:
                sink.close()
            back.close()
            self.waiting.discard(asyncio.current_task())

    def save(self, path):
        path.write_text(json.dumps(dict(half=.5*self.args.rtt, jitter=self.args.jitter,
                         outage=self.args.outage, seed=self.args.seed, streams=self.stats,
                         errors=self.errors), indent=2), encoding="utf8")


def prepare(args, root):
    server = root/"Server"
    server.mkdir()
    allowed = {"RivalsServer.deps.json", "RivalsServer.runtimeconfig.json", "Valdoria.json", "RivalsServer.exe"}
    for item in args.server.iterdir():
        if item.is_file() and (item.suffix == ".dll" or item.name in allowed):
            shutil.copy2(item, server)
    if not (server/"Valdoria.json").is_file():
        raise FileNotFoundError("Exported map missing")
    parts = ("MonoBleedingEdge", "D3D12", "ValdoriaChecks_Data", "ValdoriaChecks.exe",
             "UnityPlayer.dll", "UnityCrashHandler64.exe", "dstorage.dll", "dstoragecore.dll")
    for name in ("First", "Second"):
        dest = root/name
        dest.mkdir()
        for part in parts:
            item = args.qa/part
            if item.is_dir():
                shutil.copytree(item, dest/part)
            elif item.is_file():
                shutil.copy2(item, dest)
        shutil.copytree(server, dest/"Network")
    return server


async def exercise(args):
    args.out.mkdir(parents=True, exist_ok=True)
    root = Path(tempfile.mkdtemp(dir=str(args.out.resolve()), prefix="LocalPair-"))
    print("PAIR_FOLDER", root, flush=True)
    server = prepare(args, root)
    with socket.socket() as temp:
        temp.bind((HOST, 0))
        port = temp.getsockname()[1]
    (server/"server.json").write_text(json.dumps(dict(bind=HOST, port=port, economy=(
        "dedicated" if args.dedicated else "hybrid"))), encoding="utf8")
    children = []
    info = subprocess.STARTUPINFO()
    info.dwFlags |= subprocess.STARTF_USESHOWWINDOW
    info.wShowWindow = subprocess.SW_HIDE

    def launch(directory, file, *parameters):
        job = subprocess.Popen([str(directory/file), *parameters], cwd=str(directory),
                               startupinfo=info, creationflags=subprocess.CREATE_NO_WINDOW,
                               stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL,
                               stderr=subprocess.DEVNULL)
        children.append(job)
        return job

    timing = Delivery(args, port)
    codes = {}
    try:
        host = launch(server, "RivalsServer.exe")
        await asyncio.sleep(2)
        if host.poll() is not None:
            raise RuntimeError("Local host could not start")
        async with await asyncio.start_server(timing.connect, HOST, 0) as relay:
            address = relay.sockets[0].getsockname()[1]
            for name in ("First", "Second"):
                if name == "Second":
                    await asyncio.sleep(args.gap*.001)
                launch(root/name, "ValdoriaChecks.exe", "-rrtest", "-rrnet", str(address),
                       "-rrnetonly", "-noaudio", "-force-d3d11", "-screen-fullscreen", "0",
                       "-screen-width", "960", "-screen-height", "540", "-logFile", str(root/(name+".log")))
            until = time.perf_counter()+165
            while any(proc.poll() is None for proc in children[1:]):
                if host.poll() is not None or time.perf_counter()>until:
                    raise RuntimeError("Local server exit or Unity test timeout")
                await asyncio.sleep(.2)
            for name, proc in zip(("First", "Second"), children[1:]):
                log = (root/(name+".log")).read_text("utf8", errors="replace").splitlines()
                for line in log:
                    if line.startswith(("NET_UI_", "NET_DELAY_", "Exception: Regression:")):
                        print(name, line)
                expected = "NET_UI_BANK 1 CR connected=" + str(args.dedicated)
                codes[name] = proc.returncode==0 and expected in log and "NET_UI_PASS" in log
            if timing.waiting:
                await asyncio.wait(list(timing.waiting), timeout=2)
            if not all(codes.values()) or timing.errors or len(timing.stats)<4:
                raise RuntimeError("Local pair failed, see the isolated reports")
            if args.outage and sum(s["events"] for s in timing.stats)<2:
                raise RuntimeError("The requested delay did not occur for both drivers")
            print("PAIR_PASS")
    finally:
        timing.save(root/"timing.json")
        for proc in reversed(children):
            if proc.poll() is None:
                proc.terminate()
                proc.wait(timeout=10)


if __name__ == "__main__":
    asyncio.run(exercise(options()))
