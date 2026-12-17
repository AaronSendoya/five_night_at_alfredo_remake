"""Música original del corto de inicio (noche 1), con la API de música de ElevenLabs (plan de composición).
Las secciones siguen la línea de tiempo del corto (IntroCinematic): intro 0-12 s, viaje 12-38 s, llegada 38-50 s,
interior 50-82 s, título 82-96 s. Instrumental. Uso: python musica.py  (gasta créditos una vez; luego reusa raw/)."""
import json, sys, subprocess, urllib.request, urllib.error
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "audio_elevenlabs"))
import el_tool

HERE = Path(__file__).resolve().parent
RAW = HERE / "raw"; RAW.mkdir(exist_ok=True)
OUT = HERE.parent.parent / "Assets" / "_Game" / "Audio" / "v2" / "corto_inicio_musica.ogg"
NO_VOX = ["vocals", "singing", "choir", "spoken word", "rap"]
plan = {"chunks": [
    {"text": "[Intro]\nDark ambient opening: rain-soaked night, a slow detuned music box melody, warm analog pads, distant low booms",
     "duration_ms": 12000,
     "positive_styles": ["dark synthwave", "horror", "cinematic", "music box", "analog synth pads", "nostalgic 80s", "instrumental"],
     "negative_styles": NO_VOX + ["happy", "acoustic folk"], "context_adherence": "high"},
    {"text": "[Main theme]\nEnergetic electronic rock anthem: driving drums, pulsing synth bass, arpeggiated synth lead carrying a haunting minor-key melody, distorted guitars",
     "duration_ms": 26000,
     "positive_styles": ["electro rock", "dark synth", "driving drums", "distorted electric guitar", "arpeggiated synth lead", "minor key", "anthemic"],
     "negative_styles": NO_VOX + ["lo-fi", "jazz"], "context_adherence": "high"},
    {"text": "[Breakdown]\nThe band drops out: one long sustained synth chord, a slow heartbeat kick, eerie music box echo of the theme",
     "duration_ms": 12000,
     "positive_styles": ["breakdown", "suspense", "sustained synth chord", "heartbeat kick", "music box"],
     "negative_styles": NO_VOX + ["full drums"], "context_adherence": "high"},
    {"text": "[Underscore]\nQuiet, creepy underscore: low drone, sparse detuned music box notes from the theme, metallic creaks, very slow tension rise",
     "duration_ms": 32000,
     "positive_styles": ["dark ambient", "drone", "horror underscore", "sparse", "music box", "tension"],
     "negative_styles": NO_VOX + ["drums", "upbeat"], "context_adherence": "high"},
    {"text": "[Finale]\nFull band returns with the main theme for one huge final statement, ending on a massive hit and a long dark decay",
     "duration_ms": 14000,
     "positive_styles": ["electro rock", "dark synth", "epic", "distorted electric guitar", "big drums", "final hit"],
     "negative_styles": NO_VOX, "context_adherence": "high"},
]}
raw = RAW / "corto_inicio_musica.mp3"
if not raw.exists():
    body = json.dumps({"composition_plan": plan, "model_id": "music_v2_5"}).encode()
    req = urllib.request.Request(el_tool.BASE + "/v1/music?output_format=mp3_48000_192", data=body, method="POST",
                                 headers={"xi-api-key": el_tool.key(), "Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=600) as r:
            raw.write_bytes(r.read()); cost = r.headers.get("character-cost")
    except urllib.error.HTTPError as e:
        sys.exit(f"HTTP {e.code}: {e.read().decode(errors='replace')[:800]}")
    el_tool.log({"op": "music", "stem": "corto_inicio_musica", "model": "music_v2_5", "cost": cost, "duration": 96.0, "plan": plan})
    print("generada, costo", cost)
OUT.parent.mkdir(parents=True, exist_ok=True)
subprocess.run(["ffmpeg", "-y", "-hide_banner", "-loglevel", "error", "-i", str(raw), "-af", "loudnorm=I=-16:TP=-1.5:LRA=11",
                "-ar", "48000", "-c:a", "libvorbis", "-q:a", "6", str(OUT)], check=True)
print("->", OUT)
