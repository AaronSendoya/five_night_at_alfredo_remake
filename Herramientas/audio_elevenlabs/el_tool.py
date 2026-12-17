"""Reproducible ElevenLabs generation for Five Nights at Alfredo's.

The API key is read only from the ELEVENLABS_API_KEY environment variable; it is never printed,
logged or written. Every paid call is appended to uso.jsonl (prompt, model, output file, cost header).

Usage:
  python el_tool.py design <voice> [<voice> ...]   -> previews/<voice>_<n>.mp3 + state.json
"""
import base64, json, os, sys, time, urllib.request, urllib.error
from pathlib import Path

ROOT = Path(__file__).resolve().parent
MANIFEST = json.loads((ROOT / "manifest.json").read_text(encoding="utf-8"))
STATE_FILE = ROOT / "state.json"
LOG_FILE = ROOT / "uso.jsonl"
BASE = "https://api.elevenlabs.io"


def key():
    k = os.environ.get("ELEVENLABS_API_KEY")
    if not k:
        sys.exit("ELEVENLABS_API_KEY is not set")
    return k


def state():
    return json.loads(STATE_FILE.read_text(encoding="utf-8")) if STATE_FILE.exists() else {}


def save_state(s):
    STATE_FILE.write_text(json.dumps(s, indent=2, ensure_ascii=False), encoding="utf-8")


def log(entry):
    entry["time"] = time.strftime("%Y-%m-%d %H:%M:%S")
    with LOG_FILE.open("a", encoding="utf-8") as f:
        f.write(json.dumps(entry, ensure_ascii=False) + "\n")


def post(path, body):
    req = urllib.request.Request(BASE + path, data=json.dumps(body).encode(), method="POST",
                                 headers={"xi-api-key": key(), "Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=180) as r:
            cost = r.headers.get("character-cost") or r.headers.get("x-character-count")
            return r.read(), r.headers.get("Content-Type", ""), cost
    except urllib.error.HTTPError as e:
        detail = e.read().decode(errors="replace")[:400]
        sys.exit(f"HTTP {e.code} on {path}: {detail}")


def design(names):
    s = state()
    out = ROOT / "previews"
    out.mkdir(exist_ok=True)
    model = MANIFEST["models"]["voice_design"]
    for name in names:
        v = MANIFEST["voices"][name]
        body = {"voice_description": v["description"], "text": v["preview_text"], "model_id": model,
                "seed": v["seed"], "auto_generate_text": False}
        raw, _, cost = post("/v1/text-to-voice/design?output_format=mp3_44100_128", body)
        data = json.loads(raw)
        previews = []
        for i, p in enumerate(data.get("previews", []), 1):
            f = out / f"{name}_{i}.mp3"
            f.write_bytes(base64.b64decode(p["audio_base_64"]))
            previews.append({"file": str(f.relative_to(ROOT)), "generated_voice_id": p["generated_voice_id"],
                             "duration": p.get("duration_secs")})
        s.setdefault("design", {})[name] = previews
        save_state(s)
        log({"op": "design", "voice": name, "model": model, "seed": v["seed"], "cost": cost,
             "chars": len(v["preview_text"]), "previews": [p["file"] for p in previews]})
        print(f"{name}: {len(previews)} previews, cost header={cost}")


# ---------------------------------------------------------------- sound effects

import subprocess, wave

PROJECT = ROOT.parent.parent
AUDIO = PROJECT / "Assets" / "_Game" / "Audio"
V2 = AUDIO / "v2"
RAW = ROOT / "raw"
SFX_MANIFEST = ROOT / "sfx_manifest.json"
FORMATS = ["pcm_44100", "mp3_44100_192", "mp3_44100_128"]


def lufs(path):
    """Integrated loudness and true peak via ffmpeg ebur128."""
    out = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", str(path), "-af", "ebur128=peak=true",
                          "-f", "null", "-"], capture_output=True, text=True).stderr
    i = peak = None
    for line in out.splitlines():
        s = line.strip()
        if s.startswith("I:"): i = float(s.split()[1])
        if s.startswith("Peak:"): peak = float(s.split()[1])
    return i, peak


def master(src, dst, target_lufs):
    """Linear gain to the target loudness, then a soft limiter at -1 dBTP; 44.1 kHz mono 16-bit WAV."""
    i, _ = lufs(src)
    gain = 0.0 if i is None or i < -60 else target_lufs - i
    dst.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run(["ffmpeg", "-y", "-hide_banner", "-loglevel", "error", "-i", str(src), "-af",
                    f"volume={gain:.2f}dB,alimiter=limit=0.84:attack=1:release=50:level=false",
                    "-ac", "1", "-ar", "44100", "-c:a", "pcm_s16le", str(dst)], check=True)
    return lufs(dst)


def slice_steps(src, stem, n, target_lufs):
    """Cuts a clip with n footsteps into n one-shots at the n strongest onsets."""
    import numpy as np
    w = wave.open(str(src)); sr = w.getframerate()
    x = np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(float); w.close()
    hop = int(sr * 0.01)
    env = np.array([np.abs(x[k:k + hop]).max() for k in range(0, len(x) - hop, hop)])
    env = np.convolve(env, np.ones(3) / 3, mode="same")
    min_gap = max(8, int(len(env) / (n * 1.6)))
    # Footfalls = the n loudest envelope peaks, at least min_gap apart; onset = walk back to 15 % of that peak.
    onsets = []
    for k in np.argsort(env)[::-1]:
        if env[k] < 0.12 * env.max(): break
        if all(abs(k - o[0]) >= min_gap for o in onsets): onsets.append((int(k), env[k]))
        if len(onsets) == n: break
    starts = []
    for k, peak in onsets:
        j = k
        while j > 0 and env[j - 1] > 0.15 * peak and k - j < 25: j -= 1
        starts.append(j)
    onsets = starts
    onsets.sort()
    outs = []
    for j, o in enumerate(onsets):
        start = max(0, o - 2) * hop / sr
        end = (onsets[j + 1] - 2) * hop / sr if j + 1 < len(onsets) else len(x) / sr
        length = min(end - start, 0.8)
        piece = RAW / f"{stem}_{j + 1}_cut.wav"
        subprocess.run(["ffmpeg", "-y", "-hide_banner", "-loglevel", "error", "-ss", f"{start:.3f}", "-t", f"{length:.3f}",
                        "-i", str(src), "-af", f"afade=t=out:st={max(0, length - 0.05):.3f}:d=0.05", str(piece)], check=True)
        outs.append((V2 / f"{stem}_{j + 1}.wav", master(piece, V2 / f"{stem}_{j + 1}.wav", target_lufs)))
    return outs


def sound(item, model):
    """One paid generation; tries lossless PCM first and falls back to the best MP3 the plan accepts."""
    body = {"text": item["prompt"], "model_id": model, "duration_seconds": item["duration"],
            "prompt_influence": item.get("influence", 0.5), "loop": bool(item.get("loop"))}
    for fmt in FORMATS:
        req = urllib.request.Request(BASE + "/v1/sound-generation?output_format=" + fmt, data=json.dumps(body).encode(),
                                     method="POST", headers={"xi-api-key": key(), "Content-Type": "application/json"})
        try:
            with urllib.request.urlopen(req, timeout=180) as r:
                return r.read(), fmt, r.headers.get("character-cost")
        except urllib.error.HTTPError as e:
            detail = e.read().decode(errors="replace")
            if e.code in (400, 401, 403, 422) and "format" in detail.lower():
                continue   # output format not allowed on this plan: rejected before generating
            sys.exit(f"HTTP {e.code} for {item['stem']}: {detail[:300]}")
    sys.exit("no output format accepted")


def to_wav(data, fmt, path):
    if fmt.startswith("pcm_"):
        with wave.open(str(path), "wb") as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(int(fmt.split("_")[1])); w.writeframes(data)
    else:
        mp3 = path.with_suffix(".mp3"); mp3.write_bytes(data)
        subprocess.run(["ffmpeg", "-y", "-hide_banner", "-loglevel", "error", "-i", str(mp3), "-ar", "44100", str(path)], check=True)


def sfx(groups):
    man = json.loads(SFX_MANIFEST.read_text(encoding="utf-8"))
    RAW.mkdir(exist_ok=True); V2.mkdir(parents=True, exist_ok=True)
    s = state()
    for item in man["items"]:
        if groups != ["all"] and item["group"] not in groups and item["stem"] not in groups: continue
        stem = item["stem"]
        raw = RAW / f"{stem}.wav"
        if raw.exists():
            print(f"{stem}: raw already generated, re-mastering only (no credits)")
        else:
            data, fmt, cost = sound(item, man["model"])
            to_wav(data, fmt, raw)
            log({"op": "sfx", "stem": stem, "model": man["model"], "format": fmt, "cost": cost,
                 "duration": item["duration"], "loop": bool(item.get("loop")), "prompt": item["prompt"]})
        target = item.get("target_lufs")
        if "replaces" in item and target is None:
            target, _ = lufs(AUDIO / item["replaces"])
        if item.get("slice"):
            res = slice_steps(raw, stem, item["slice"], target)
            print(f"{stem}: {len(res)} slices, target {target:.1f} LUFS -> " + ", ".join(f"{p.name} {r[0]} LUFS pk {r[1]}" for p, r in res))
        else:
            i, pk = master(raw, V2 / f"{stem}.wav", target)
            print(f"{stem}: target {target:.1f} LUFS -> {i} LUFS, true peak {pk} dBFS")
        s.setdefault("sfx", {})[stem] = {"target_lufs": target}
        save_state(s)


# ---------------------------------------------------------------- saved voices + speech

def save_voices(picks):
    """picks: voice=previewNumber ... Saves the chosen design preview as a permanent voice (no credits)."""
    s = state()
    for pick in picks:
        name, n = pick.split("=")
        if name in s.get("voices", {}):
            print(f"{name}: already saved as {s['voices'][name]['voice_id']}"); continue
        prev = s["design"][name][int(n) - 1]
        raw, _, _ = post("/v1/text-to-voice", {"voice_name": f"FNaA {name.capitalize()}",
                                               "voice_description": MANIFEST["voices"][name]["description"],
                                               "generated_voice_id": prev["generated_voice_id"]})
        vid = json.loads(raw)["voice_id"]
        s.setdefault("voices", {})[name] = {"voice_id": vid, "preview": prev["file"]}
        save_state(s)
        log({"op": "save_voice", "voice": name, "preview": prev["file"], "voice_id": vid})
        print(f"{name}: saved {vid} from {prev['file']}")


def fix_tail(path, fx):
    """Cuts a bad ending (cut_at s) and fills it with a softer copy of an earlier breath (fill_from [a, b] s)."""
    import wave, numpy as np
    with wave.open(str(path)) as w:
        sr, ch = w.getframerate(), w.getnchannels()
        x = np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(np.float32)
    if ch > 1: x = x.reshape(-1, ch).mean(1)
    cut = int(fx["cut_at"] * sr)
    a, b = int(fx["fill_from"][0] * sr), int(fx["fill_from"][1] * sr)
    fill = x[a:b] * 10 ** (fx.get("gain_db", -3) / 20)
    xf = int(0.03 * sr)
    head = x[:cut].copy()
    head[-xf:] *= np.linspace(1, 0, xf)
    fill[:xf] *= np.linspace(0, 1, xf)
    fo = int(fx.get("fade_out", 0.2) * sr)
    fill[-fo:] *= np.linspace(1, 0, fo)
    y = np.concatenate([head[:-xf], head[-xf:] + fill[:xf], fill[xf:]])
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes(np.clip(y, -32768, 32767).astype(np.int16).tobytes())


def mechanize(stem, out, mech, man):
    """Grito de animatrónico, no de monstruo: la voz sale por un altavoz roto (rango estrecho, bitcrush, modulación
    en anillo que la vuelve metálica, saturación dura) y debajo va un chirrido de servos y metal propio de cada uno."""
    layer = RAW / f"{stem}_mech_layer.wav"
    if not layer.exists():
        data, fmt, cost = sound({"stem": stem + "_mech", "prompt": mech["prompt"], "duration": mech.get("seconds", 2.0),
                                 "influence": 0.6}, man.get("sfx_model", "eleven_text_to_sound_v3"))
        to_wav(data, fmt, layer)
        log({"op": "sfx", "stem": stem + "_mech", "format": fmt, "cost": cost, "prompt": mech["prompt"]})
    voice = RAW / f"{stem}_mech_voice.wav"
    voice.write_bytes(out.read_bytes())
    dur = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(voice)],
                               capture_output=True, text=True).stdout)   # el chirrido acompaña al grito, no lo alarga
    ring, crush, vol = mech.get("ring_hz", 70), mech.get("bits", 7), mech.get("layer_db", -4)
    graph = (f"[0:a]aresample=44100,highpass=f=380,lowpass=f=5500,"
             f"aeval='val(0)*(0.5+0.5*sin(2*PI*{ring}*t))',acrusher=bits={crush}:mix=0.45:mode=log:samples=2,"
             f"volume=6dB,asoftclip=type=hard:threshold=0.6,vibrato=f=11:d=0.25[v];"
             f"[1:a]aresample=44100,highpass=f=120,volume={vol}dB,atrim=0:{dur + 0.3:.2f},"
             f"afade=t=out:st={dur - 0.1:.2f}:d=0.4[m];"
             f"[v][m]amix=inputs=2:duration=longest:normalize=0,alimiter=limit=0.9")
    subprocess.run(["ffmpeg", "-y", "-hide_banner", "-loglevel", "error", "-i", str(voice), "-i", str(layer),
                    "-filter_complex", graph, "-ac", "1", str(out)], check=True)


def speech(groups):
    """Generates every line in lines_manifest.json with the saved voice, then applies the animatronic chain."""
    sys.path.insert(0, str(ROOT))
    import voice_fx
    man = json.loads((ROOT / "lines_manifest.json").read_text(encoding="utf-8"))
    s = state()
    RAW.mkdir(exist_ok=True); V2.mkdir(parents=True, exist_ok=True)
    for item in man["items"]:
        if groups != ["all"] and item["group"] not in groups and item["stem"] not in groups: continue
        stem, voice = item["stem"], item["voice"]
        raw = RAW / f"{stem}.wav"
        if raw.exists():
            print(f"{stem}: raw already generated, re-processing only (no credits)")
        else:
            vid = s["voices"][voice]["voice_id"]
            body = {"text": item["text"], "model_id": man["model"], "seed": item.get("seed", 7)}
            if item.get("language_code"): body["language_code"] = item["language_code"]
            fmt = "pcm_24000"   # Starter: pcm_44100 is Pro-only for TTS; 24 kHz PCM is lossless and covers the voice band
            data, _, cost = post(f"/v1/text-to-speech/{vid}?output_format={fmt}", body)
            to_wav(data, fmt, raw)
            log({"op": "tts", "stem": stem, "voice": voice, "model": man["model"], "format": fmt, "cost": cost, "text": item["text"]})
        target = item.get("target_lufs")
        if target is None and item.get("replaces"):
            target, _ = lufs(AUDIO / item["replaces"])
        target = target if target is not None else -18.0
        fx = item.get("fx")
        out = V2 / f"{stem}.wav"
        if fx:
            voice_fx.process(raw, out, fx, target, item.get("fx_override"))
            got, _ = lufs(out)
            if got is not None and abs(got - target) > 1.0:   # loudnorm falls short on short/whispered clips
                tmp = RAW / f"{stem}_fx.wav"
                tmp.write_bytes(out.read_bytes())
                master(tmp, out, target)
        else:
            trimmed = RAW / f"{stem}_trim.wav"
            subprocess.run(["ffmpeg", "-y", "-hide_banner", "-loglevel", "error", "-i", str(raw), "-af",
                            "silenceremove=start_periods=1:start_threshold=-50dB,areverse,silenceremove=start_periods=1:start_threshold=-50dB,areverse",
                            str(trimmed)], check=True)
            if item.get("tail_fix"): fix_tail(trimmed, item["tail_fix"])
            master(trimmed, out, target)
        if item.get("mech"): mechanize(stem, out, item["mech"], man)
        loud = man.get("loud_groups", {}).get(item["group"])
        if loud is not None:
            # Jumpscare: dynamics squeezed (whispers come up next to the shouts) and pushed to a scare level.
            tmp = RAW / f"{stem}_dyn.wav"
            subprocess.run(["ffmpeg", "-y", "-hide_banner", "-loglevel", "error", "-i", str(out), "-af",
                            "acompressor=threshold=-28dB:ratio=5:attack=4:release=120:makeup=1,"
                            "equalizer=f=2800:t=q:w=1:g=3,highpass=f=90", str(tmp)], check=True)
            master(tmp, out, loud)
        i, pk = lufs(out)
        dur = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(out)],
                                   capture_output=True, text=True).stdout)
        print(f"{stem}: {dur:.2f}s  {i} LUFS (target {target:.1f})  true peak {pk}")


if __name__ == "__main__":
    cmds = {"design": design, "sfx": sfx, "save": save_voices, "speech": speech}
    if len(sys.argv) < 3 or sys.argv[1] not in cmds:
        sys.exit(__doc__)
    cmds[sys.argv[1]](sys.argv[2:])
