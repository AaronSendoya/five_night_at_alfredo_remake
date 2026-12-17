"""Intelligibility check: transcribes processed lines with Scribe and compares with the script (paid, small)."""
import json, os, re, sys, uuid, urllib.request, difflib
from pathlib import Path
ROOT = Path(__file__).resolve().parent
V2 = ROOT.parent.parent / "Assets" / "_Game" / "Audio" / "v2"
man = json.loads((ROOT / "lines_manifest.json").read_text(encoding="utf-8"))
groups = sys.argv[1:] or ["death", "shadow", "guard"]
norm = lambda t: re.sub(r"[^a-záéíóúñü' ]", "", re.sub(r"\[[^\]]*\]", "", t.lower())).split()
results = []
for it in man["items"]:
    if it["group"] not in groups: continue
    data = (V2 / f"{it['stem']}.wav").read_bytes()
    b = uuid.uuid4().hex
    body = (f"--{b}\r\nContent-Disposition: form-data; name=\"model_id\"\r\n\r\nscribe_v2\r\n"
            f"--{b}\r\nContent-Disposition: form-data; name=\"language_code\"\r\n\r\n{it.get('language_code', 'en')}\r\n"
            f"--{b}\r\nContent-Disposition: form-data; name=\"file\"; filename=\"a.wav\"\r\nContent-Type: audio/wav\r\n\r\n").encode() + data + f"\r\n--{b}--\r\n".encode()
    req = urllib.request.Request("https://api.elevenlabs.io/v1/speech-to-text", data=body, method="POST",
                                 headers={"xi-api-key": os.environ["ELEVENLABS_API_KEY"], "Content-Type": f"multipart/form-data; boundary={b}"})
    try:
        text = json.load(urllib.request.urlopen(req, timeout=120))["text"]
    except urllib.error.HTTPError as e:
        sys.exit(f"HTTP {e.code}: {e.read().decode()[:200]}")
    ratio = difflib.SequenceMatcher(None, norm(it["text"]), norm(text)).ratio()
    results.append((it["stem"], ratio, text))
    print(f"{it['stem']:<16} {ratio:4.0%}  heard: {text}")
with open(ROOT / "uso.jsonl", "a", encoding="utf-8") as f:
    f.write(json.dumps({"op": "stt_check", "items": len(results), "avg": sum(r[1] for r in results) / max(1, len(results))}) + "\n")
