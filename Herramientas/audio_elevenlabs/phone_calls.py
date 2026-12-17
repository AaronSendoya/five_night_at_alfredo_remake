"""
Llamadas del teléfono de las noches 2 y 3 con una voz lo más parecida posible a la de la noche 1
(Audio/snd_phone_guy_hello.mp3, que NO se toca: solo se lee para medirla).

    python phone_calls.py test <voz> [<voz>...]   genera una frase de prueba con cada voz prediseñada y la compara
    python phone_calls.py build [2] [3]           genera la llamada completa + subtítulos .srt sincronizados

La API key se lee SOLO de ELEVENLABS_API_KEY (nunca se imprime ni se guarda). Todo lo pagado queda en uso.jsonl.
Guion, voz, modelo y efectos: phone_manifest.json. Los audios crudos quedan en raw/ (regenerar = gratis).
"""
import base64, json, os, subprocess, sys, urllib.request, wave
from pathlib import Path
import numpy as np

ROOT = Path(__file__).resolve().parent
PROJECT = ROOT.parent.parent
AUDIO = PROJECT / "Assets/_Game/Audio"
CALLS = AUDIO / "Llamadas"
RAW = ROOT / "raw"
NIGHT1 = AUDIO / "snd_phone_guy_hello.mp3"
SR = 44100


def api(path, body):
    key = os.environ.get("ELEVENLABS_API_KEY")
    if not key: sys.exit("ELEVENLABS_API_KEY no está definida")
    req = urllib.request.Request("https://api.elevenlabs.io" + path, json.dumps(body).encode(),
                                 {"xi-api-key": key, "Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=300) as r:
        return r.read(), r.headers.get("character-cost") or r.headers.get("x-character-count")


def log(entry):
    with open(ROOT / "uso.jsonl", "a", encoding="utf-8") as f: f.write(json.dumps(entry, ensure_ascii=False) + "\n")


def ff(*args):
    subprocess.run(["ffmpeg", "-y", "-hide_banner", "-loglevel", "error", *map(str, args)], check=True)


def read(path):
    tmp = RAW / "_read.wav"
    ff("-i", path, "-ac", "1", "-ar", SR, tmp)
    with wave.open(str(tmp)) as w: return np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(np.float32) / 32768


def write(path, x):
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype(np.int16).tobytes())


def lufs(path):
    out = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", str(path), "-af", "ebur128", "-f", "null", "-"],
                         capture_output=True, text=True).stderr
    for line in out.splitlines()[::-1]:
        if line.strip().startswith("I:"): return float(line.split()[1])


BANDS = [315, 400, 500, 630, 800, 1000, 1250, 1600, 2000, 2500, 3150]


def ltas(x):
    """Espectro medio de largo plazo en tercios de octava (dB), solo de los tramos con voz."""
    n = 4096
    frames = [x[i:i + n] * np.hanning(n) for i in range(0, len(x) - n, n // 2)]
    frames = [f for f in frames if np.sqrt((f ** 2).mean()) > 0.01]
    p = np.mean([np.abs(np.fft.rfft(f)) ** 2 for f in frames], axis=0)
    fr = np.fft.rfftfreq(n, 1 / SR)
    return np.array([10 * np.log10(p[(fr >= b / 1.122) & (fr < b * 1.122)].mean() + 1e-12) for b in BANDS])


def f0_stats(x):
    f0s = []
    for i in range(0, len(x) - 2048, 1024):
        fr = x[i:i + 2048] * np.hanning(2048)
        if np.sqrt((fr ** 2).mean()) < 0.015: continue
        ac = np.correlate(fr, fr, "full")[2047:]
        lo, hi = SR // 350, SR // 70
        k = lo + np.argmax(ac[lo:hi])
        if ac[k] > 0.4 * ac[0]: f0s.append(SR / k)
    f0s = np.array(f0s)
    return np.median(f0s), np.std(12 * np.log2(f0s / np.median(f0s)))


def phone_chain(src, dst, eq):
    """Línea telefónica como la de la noche 1: banda estrecha, el EQ medido contra ella, compresión y su ruido de fondo."""
    gains = ";".join(f"entry({b},{g:.1f})" for b, g in zip(BANDS, eq))
    ff("-i", src, "-af",
       f"highpass=f=300,highpass=f=300,lowpass=f=3200,lowpass=f=3200,firequalizer=gain_entry='{gains}',"
       "acompressor=threshold=-22dB:ratio=3:attack=8:release=150,aresample=" + str(SR), dst)


def line_noise(seconds):
    """Ruido de línea sacado de los silencios de la grabación de la noche 1 (solo se lee)."""
    x = read(NIGHT1)
    hop = 2205
    rms = np.array([np.sqrt((x[i:i + hop] ** 2).mean()) for i in range(0, len(x) - hop, hop)])
    quiet = np.concatenate([x[i * hop:(i + 1) * hop] for i in np.where(rms < np.percentile(rms, 8))[0]])
    reps = int(np.ceil(seconds * SR / len(quiet))) + 1
    return np.tile(quiet, reps)[:int(seconds * SR)]


def tts(voice_id, text, model, seed, stem, timestamps=False):
    raw = RAW / f"{stem}.wav"
    meta = RAW / f"{stem}.align.json"
    if raw.exists() and (not timestamps or meta.exists()):
        print(f"{stem}: ya generado, sin costo")
        return raw, (json.loads(meta.read_text(encoding="utf-8")) if timestamps else None)
    body = {"text": text, "model_id": model, "seed": seed, "language_code": "es"}
    path = f"/v1/text-to-speech/{voice_id}" + ("/with-timestamps" if timestamps else "") + "?output_format=pcm_24000"
    data, cost = api(path, body)
    align = None
    if timestamps:
        j = json.loads(data)
        pcm = base64.b64decode(j["audio_base64"])
        align = j.get("alignment") or j.get("normalized_alignment")
        meta.write_text(json.dumps(align, ensure_ascii=False), encoding="utf-8")
    else:
        pcm = data
    tmp = RAW / f"{stem}.pcm"
    tmp.write_bytes(pcm)
    ff("-f", "s16le", "-ar", 24000, "-ac", 1, "-i", tmp, "-ar", SR, raw)
    tmp.unlink()
    log({"op": "tts-phone", "stem": stem, "voice": voice_id, "model": model, "chars": len(text), "cost": cost})
    return raw, align


def test(voices):
    man = json.loads((ROOT / "phone_manifest.json").read_text(encoding="utf-8"))
    ref = read(NIGHT1)
    ref_l, (ref_f0, ref_var) = ltas(ref), f0_stats(ref)
    print(f"{'noche 1':<10} F0 {ref_f0:5.0f} Hz  variación {ref_var:4.2f} st")
    for name in voices:
        vid = man["candidates"][name]
        raw, _ = tts(vid, man["test_text"], man["model"], 7, f"phone_test_{name}")
        x = read(raw)
        f0, var = f0_stats(x)
        d = ltas(x) - ref_l
        print(f"{name:<10} F0 {f0:5.0f} Hz  variación {var:4.2f} st  timbre (desvío de espectro tras EQ fijo) {np.std(d - d.mean()):4.1f} dB")


def sfx(stem, prompt, seconds):
    raw = RAW / f"{stem}.wav"
    if raw.exists(): return raw
    data, cost = api("/v1/sound-generation?output_format=pcm_44100",
                     {"text": prompt, "duration_seconds": seconds, "prompt_influence": 0.6, "model_id": "eleven_text_to_sound_v3"})
    tmp = RAW / f"{stem}.pcm"; tmp.write_bytes(data)
    ff("-f", "s16le", "-ar", SR, "-ac", 1, "-i", tmp, raw); tmp.unlink()
    log({"op": "sfx-phone", "stem": stem, "seconds": seconds, "cost": cost, "prompt": prompt})
    return raw


def to_srt(t):
    ms = int(round(t * 1000))
    return f"{ms // 3600000:02}:{ms // 60000 % 60:02}:{ms // 1000 % 60:02},{ms % 1000:03}"


def build(nights):
    man = json.loads((ROOT / "phone_manifest.json").read_text(encoding="utf-8"))
    ref = read(NIGHT1)
    ref_l, ref_lufs = ltas(ref), lufs(NIGHT1)
    vid = man["candidates"][man["voice"]]
    for night in nights:
        call = man["calls"][str(night)]
        lines = call["lines"]
        # Las etiquetas [..] marcan la actuación (no se leen); el subtítulo es el texto sin ellas.
        text = " ".join(l["say"] for l in lines)
        raw, align = tts(vid, text, man["model"], call.get("seed", 11), f"llamada_noche{night}", timestamps=True)
        x = read(raw)
        # EQ: la diferencia de espectro contra la noche 1 (limitado a ±10 dB) para que suene por la misma línea.
        eq = np.clip(ref_l - ltas(x), -10, 10); eq -= eq.mean()
        tel = RAW / f"llamada_noche{night}_tel.wav"
        phone_chain(raw, tel, eq)
        y = read(tel)
        lead = int(call.get("lead_in", 0.6) * SR)          # la noche 1 empieza a hablar a los ~0,9 s
        y = np.concatenate([np.zeros(lead, np.float32), y])
        # Inicio/fin de cada línea según la alineación por carácter de ElevenLabs (también ancla los efectos).
        chars, st, en = align["characters"], align["character_start_times_seconds"], align["character_end_times_seconds"]
        joined = "".join(chars)
        times, pos = [], 0
        for l in lines:
            k = joined.find(l["say"], pos)
            if k < 0: sys.exit(f"no encuentro la línea en la alineación: {l['say'][:40]}")
            pos = k + len(l["say"])
            spoken = [i for i in range(k, pos) if chars[i].strip() and not _in_tag(l["say"], i - k)]
            times.append((st[spoken[0]] + lead / SR, en[spoken[-1]] + lead / SR) if spoken else None)
        tail = call.get("ending")
        cut = None
        if tail:   # final: efectos mezclados por la misma línea telefónica, y la llamada se corta
            for fx in tail["sfx"]:
                s_ = read(sfx(fx["stem"], fx["prompt"], fx["seconds"])) * 10 ** (fx.get("gain_db", 0) / 20)
                if fx.get("phone", True):
                    p = RAW / f"{fx['stem']}_in.wav"; write(p, s_)
                    q = RAW / f"{fx['stem']}_tel.wav"; phone_chain(p, q, eq); s_ = read(q)
                at = int((times[fx["line"]][0] + fx.get("offset", 0)) * SR)
                if len(y) < at + len(s_): y = np.concatenate([y, np.zeros(at + len(s_) - len(y), np.float32)])
                y[at:at + len(s_)] += s_
            cut = times[tail["cut_line"]][0] + tail["cut_offset"]
            y = y[:int(cut * SR)]
            fade = int(tail.get("cut_fade", 0.012) * SR); y[-fade:] *= np.linspace(1, 0, fade)
        y = y + line_noise(len(y) / SR)[:len(y)] * call.get("noise_gain", 1.0)
        if tail: y = np.concatenate([y, np.zeros(int(tail.get("dead_air", 1.5) * SR), np.float32)])   # línea muerta
        mix = RAW / f"llamada_noche{night}_mix.wav"; write(mix, y)
        CALLS.mkdir(exist_ok=True)
        out = CALLS / f"llamada_noche{night}.wav"
        gain = ref_lufs - lufs(mix)
        ff("-i", mix, "-af", f"volume={gain:.2f}dB,alimiter=limit=0.89:level=false", out)
        srt, n = [], 1
        for l, t in zip(lines, times):
            if not t or not l.get("sub"): continue
            a_, b_ = t[0], (min(t[1], cut) if cut else t[1])
            if a_ >= b_: continue
            srt.append(f"{n}\n{to_srt(a_)} --> {to_srt(b_ + l.get('hold', 0.15))}\n{l['sub']}\n"); n += 1
        (CALLS / f"llamada_noche{night}.srt").write_text("\n".join(srt) + "\n", encoding="utf-8")
        print(f"noche {night}: {len(y) / SR:.1f} s, {lufs(out):.1f} LUFS (noche 1: {ref_lufs:.1f}), {n - 1} subtítulos")


def _in_tag(s, i):
    depth = 0
    for c in s[:i + 1]:
        if c == "[": depth += 1
        elif c == "]": depth -= 1
    return depth > 0 or s[i] in "[]"


if __name__ == "__main__":
    RAW.mkdir(exist_ok=True)
    if len(sys.argv) < 2: sys.exit(__doc__)
    if sys.argv[1] == "test": test(sys.argv[2:])
    elif sys.argv[1] == "build": build([int(a) for a in sys.argv[2:]] or [2, 3])
    else: sys.exit(__doc__)
