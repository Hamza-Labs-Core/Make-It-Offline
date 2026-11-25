"""Plays the clips next to this file in the built application and fails when one of them does not play.

Usage: check_playback.py <application> <mio.dll> <data folder> [--headless]
"""
import os
import re
import sqlite3
import subprocess
import sys
import time
from pathlib import Path

CLIPS = sorted(p for p in Path(__file__).resolve().parent.iterdir() if p.suffix in (".mp4", ".webm", ".mkv"))
POSITION = re.compile(r"\b(?:\d+:)?(\d{1,2}):(\d{2})\b")


WINDOWS_PICTURE = """
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$area = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$picture = New-Object System.Drawing.Bitmap $area.Width, $area.Height
[System.Drawing.Graphics]::FromImage($picture).CopyFromScreen($area.Location, [System.Drawing.Point]::Empty, $area.Size)
$picture.Save('{0}')
"""


def take_picture(path: Path) -> None:
    """The picture is for people to look at: VLC draws outside of what mio can see."""
    if sys.platform == "darwin":
        subprocess.run(["screencapture", "-x", str(path)], check=False)
    else:
        subprocess.run(["powershell", "-NoProfile", "-Command", WINDOWS_PICTURE.replace("{0}", str(path))], check=False)


def main() -> int:
    application, mio_dll, data = (Path(a).resolve() for a in sys.argv[1:4])
    data.mkdir(parents=True, exist_ok=True)
    roaming = data / "Roaming" / "Make-It-Offline"
    roaming.mkdir(parents=True, exist_ok=True)
    (roaming / "settings.json").write_text('{ "HasShownWelcomeScreen": true, "ClipboardMonitor": { "Enabled": false } }')

    def mio(*arguments: str) -> str:
        result = subprocess.run(["dotnet", str(mio_dll), "--data", str(data), *arguments],
                                capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=90)
        return result.stdout + result.stderr

    def position() -> int:
        times = [int(m) * 60 + int(s) for m, s in POSITION.findall(mio("text"))]
        return times[0] if times else -1

    environment = dict(os.environ, MAKEITOFFLINE_DATA_ROOT=str(data), MAKEITOFFLINE_NO_EXTERNAL="1")
    with open(data / "output.log", "w") as output:
        process = subprocess.Popen([str(application), *sys.argv[4:]], env=environment, stdout=output, stderr=output)

    failed = []
    try:
        for _ in range(60):
            if "ready" in mio("status"):
                break
            time.sleep(2)
        else:
            print((data / "output.log").read_text(errors="replace")[-3000:])
            print("The application did not start")
            return 1

        database = next(data.rglob("makeitoffline.db"))
        with sqlite3.connect(database, timeout=30) as connection:
            for clip in CLIPS:
                connection.execute(
                    "INSERT INTO Videos (CreatedAt, DownloadedAt, FilePath, Status, Title, Url) "
                    "SELECT '2026-01-01 00:00:00', '2026-01-01 00:00:00', ?, 2, ?, ?",
                    (str(clip), clip.name, "https://example.com/" + clip.name))
        connection.close()

        for clip in CLIPS:
            print(mio("open", "player", clip.name).strip())
            print(mio("click", "Play/Pause (Space)").strip())
            time.sleep(3)
            first = position()
            if "--headless" not in sys.argv:
                take_picture(data / f"{clip.stem}.png")
            time.sleep(4)
            second = position()
            print(f"{clip.name}: {first} s, then {second} s")
            if not 0 <= first < second:
                failed.append(clip.name)
                print(mio("text"))
            mio("click", "Stop")
            mio("home")
    finally:
        mio("stop")
        try:
            process.wait(30)
        except subprocess.TimeoutExpired:
            failed.append("closing the application")
            process.kill()

        for log in data.rglob("logs/*.log"):
            for line in log.read_text(encoding="utf-8", errors="replace").splitlines():
                if "LibVLC" in line or "[ERR]" in line:
                    print(line[:400])

    print("Failed: " + ", ".join(failed) if failed else "All clips play")
    return 1 if failed else 0


sys.exit(main())
