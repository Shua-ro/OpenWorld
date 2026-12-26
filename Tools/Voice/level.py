# Makes every recording of the game equally loud and takes the silence off its start and end: py Tools/Voice/level.py
# Run it after a new recording is put into Resources/Voice. The untouched file is kept in Tools/Voice/originals, and it
# is what gets worked on again, so running twice changes nothing. leveled.txt knows which files are done.
import array, hashlib, os, re, shutil, subprocess, sys
import imageio_ffmpeg

FF = imageio_ffmpeg.get_ffmpeg_exe()
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
os.chdir(ROOT)
GAME, KEPT, DONE = "Assets/_Project/Resources/Voice/", "Tools/Voice/originals/", "Tools/Voice/leveled.txt"
LOUD, PEAK = -20.0, -1.5         # LUFS, and the highest the sound may reach (dBTP)
QUIET = 10 ** (-45 / 20) * 32768  # below this it is silence
HEAD, TAIL, RATE = 0.03, 0.07, 44100  # seconds of silence left; DungeonStory counts on them

def run(*args):
    return subprocess.run([FF, "-hide_banner", "-nostats", *args], capture_output=True, check=True)

def print_of(path):
    return hashlib.md5(open(path, "rb").read()).hexdigest()[:16]

def measure(path):
    text = run("-i", path, "-af", "ebur128=peak=true", "-f", "null", "-").stderr.decode(errors="replace")
    summary = text[text.rindex("Summary:"):]
    return float(re.search(r"I:\s+(-?[\d.]+)", summary).group(1)), float(re.search(r"Peak:\s+(-?[\d.]+)", summary).group(1))

def speech(path):
    """Where the voice starts and ends, in seconds."""
    pcm = array.array("h", run("-i", path, "-ac", "1", "-ar", str(RATE), "-f", "s16le", "-").stdout)
    step = RATE // 100
    heard = [i for i in range(0, len(pcm), step) if max(map(abs, pcm[i:i + step])) > QUIET]
    return max(0.0, heard[0] / RATE - HEAD), min(len(pcm), heard[-1] + step) / RATE + TAIL

def main():
    os.makedirs(KEPT, exist_ok=True)
    done = {}
    if os.path.exists(DONE):
        done = dict(l.split(" | ") for l in open(DONE, encoding="utf8").read().split("\n") if " | " in l and l[0] != "#")
    for name in sorted(f for f in os.listdir(GAME) if f.endswith((".mp3", ".wav"))):
        game, kept = GAME + name, KEPT + name
        if done.get(name) != print_of(game) or not os.path.exists(kept):
            shutil.copyfile(game, kept)  # a new recording: this is its original
        start, end = speech(kept)
        cut = f"atrim={start:.3f}:{end:.3f},asetpts=PTS-STARTPTS"
        cut_file = game + ".cut.wav"
        run("-y", "-i", kept, "-af", cut + f",apad=whole_dur={end - start:.3f}", cut_file)
        loud, peak = measure(cut_file)
        gain = min(LOUD - loud, PEAK - peak)
        out = ["-b:a", "128k"] if name.endswith(".mp3") else []
        new = game + ".new" + os.path.splitext(name)[1]
        run("-y", "-i", cut_file, "-af", f"volume={gain:.2f}dB", "-ar", str(RATE), *out, new)
        os.replace(new, game)  # the .meta beside it stays
        os.remove(cut_file)
        done[name] = print_of(game)
        now = measure(game)
        print(f"{name:32} {loud:6.1f} -> {now[0]:6.1f} LUFS, peak {now[1]:5.1f}, {end - start:.2f} s")
    with open(DONE, "w", encoding="utf8", newline="\n") as o:
        o.write("# Written by level.py: recording | fingerprint of the levelled file.\n" +
                "".join(f"{n} | {p}\n" for n, p in sorted(done.items()) if os.path.exists(GAME + n)))

if __name__ == "__main__":
    main()
