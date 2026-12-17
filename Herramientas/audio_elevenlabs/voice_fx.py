"""Applies the animatronic voice chain from voice_fx.json (local ffmpeg only, no API, no credits).

  python voice_fx.py <in.wav|mp3> <out.wav> <character> [target_lufs]
  python voice_fx.py --previews            -> previews_fx/<voice>_<n>_fx.wav for every design preview
"""
import json, subprocess, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
FX = json.loads((ROOT / "voice_fx.json").read_text(encoding="utf-8"))["characters"]


def chain(p):
    ratio = 2 ** (p["semitones"] / 12)
    vib = f",vibrato=f={p['vib_f']}:d={p['vib_d']}" if p["vib_d"] > 0 else ""
    flutter = f",tremolo=f={p['flutter_f']}:d={p['flutter_d']}" if p["flutter_d"] > 0 else ""
    room = p["room"]
    return (
        "[0:a]aformat=sample_rates=44100:channel_layouts=mono,"
        "silenceremove=start_periods=1:start_threshold=-50dB,areverse,silenceremove=start_periods=1:start_threshold=-50dB,areverse,"
        "apad=pad_dur=0.25,asplit=2[d][b];"
        f"[d]highpass=f=140,lowpass=f={p['dry_lp']}{vib},aecho=0.85:0.55:{p['comb_ms']}:0.35,volume={p['dry']}[dd];"
        f"[b]rubberband=pitch={ratio:.4f}:formant=shifted:pitchq=quality,volume={p['drive_db']}dB,asoftclip=type=tanh,"
        f"lowpass=f={p['body_lp']},highpass=f=60,volume={p['body']}[bb];"
        f"[dd][bb]amix=inputs=2:normalize=0{flutter},"
        f"aecho=0.8:0.5:47|83|131:{room:.2f}|{room * 0.7:.2f}|{room * 0.45:.2f}"
    )


def process(src, dst, who, target=-18.0, override=None):
    p = dict(FX[who], **(override or {}))
    dst.parent.mkdir(parents=True, exist_ok=True)
    tmp = dst.with_suffix(".tmp.wav")
    subprocess.run(["ffmpeg", "-y", "-hide_banner", "-loglevel", "error", "-i", str(src), "-filter_complex", chain(p),
                    "-ar", "44100", "-ac", "1", str(tmp)], check=True)
    # Two-pass-free mastering: loudness to target, true peak ceiling -1.5 dBTP.
    subprocess.run(["ffmpeg", "-y", "-hide_banner", "-loglevel", "error", "-i", str(tmp), "-af",
                    f"loudnorm=I={target}:TP=-1.5:LRA=11", "-ar", "44100", "-ac", "1", "-c:a", "pcm_s16le", str(dst)], check=True)
    tmp.unlink()


if __name__ == "__main__":
    if sys.argv[1:] == ["--previews"]:
        for who in FX:
            src_voice = FX[who].get("source", who)
            for f in sorted((ROOT / "previews").glob(f"{src_voice}_*.mp3")):
                out = ROOT / "previews_fx" / f"{who}_{f.stem.split('_')[-1]}_fx.wav"
                process(f, out, who)
                print(out.name)
    else:
        process(Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3], float(sys.argv[4]) if len(sys.argv) > 4 else -18.0)
