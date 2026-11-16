#!/usr/bin/env python3
"""
Sincroniza los subtítulos de una llamada grabada y genera el .srt que lee el juego.

Uso (desde la carpeta del proyecto):
    python Herramientas/sincronizar_llamada.py Assets/_Game/Audio/Llamadas/llamada_noche2.wav Assets/_Game/Audio/Llamadas/llamada_noche2.txt

- El .txt lleva una línea de subtítulo por renglón, en el orden en que se dicen.
- Escribe llamada_noche2.srt al lado del audio. Después: Unity > Alfredo > 1. Construir escenas.
- Cómo sincroniza: mide dónde hay voz y dónde hay pausas, reparte las líneas según cuánto texto tiene cada una
  y ajusta cada corte a la pausa más cercana. Funciona bien si al grabar haces una pausa breve entre frases.
- Es un primer borrador: con la llamada de la noche 1 acierta la mayoría de las líneas, pero puede correr
  alguna 1-3 s si el ritmo de habla cambia mucho. Para que quede exacto, pásale la grabación a Claude y la mide
  con reconocimiento de voz (así se hizo llamada_noche1.srt).
- Si alguna línea queda corrida, abre el .srt con cualquier editor de texto (o Subtitle Edit / Aegisub) y
  corrige el tiempo a mano: el juego usa exactamente lo que diga el .srt.

Necesita Python 3 con numpy y soundfile (pip install numpy soundfile). Para .mp3 u .ogg necesita además ffmpeg.
"""
import os, subprocess, sys, tempfile
import numpy as np
import soundfile as sf


def load_audio(path):
    if path.lower().endswith(('.wav', '.flac')):
        x, sr = sf.read(path, always_2d=True)
        return x.mean(axis=1), sr
    tmp = tempfile.NamedTemporaryFile(suffix='.wav', delete=False).name
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', path, '-ac', '1', '-ar', '16000', tmp], check=True)
    x, sr = sf.read(tmp)
    os.remove(tmp)
    return x, sr


def voiced_mask(x, sr, hop_s=0.01):
    hop = int(sr * hop_s)
    n = len(x) // hop
    rms = np.array([np.sqrt(np.mean(x[i * hop:(i + 1) * hop] ** 2)) for i in range(n)])
    db = 20 * np.log10(rms + 1e-9)
    thr = np.percentile(db, 25) + 0.45 * (np.percentile(db, 90) - np.percentile(db, 25))
    v = db > thr
    # rellena huecos de menos de 0,12 s (entre sílabas) y quita ruidos de menos de 0,08 s
    def fill(mask, val, maxlen):
        out = mask.copy(); i = 0
        while i < len(out):
            if out[i] == val:
                j = i
                while j < len(out) and out[j] == val: j += 1
                if j - i <= maxlen and i > 0 and j < len(out): out[i:j] = not val
                i = j
            else: i += 1
        return out
    v = fill(v, False, int(0.12 / hop_s))
    v = fill(v, True, int(0.08 / hop_s))
    return v, hop_s


def pauses(v, hop_s):
    """Centro y largo de cada pausa entre tramos de voz."""
    res = []; i = 0
    while i < len(v):
        if not v[i]:
            j = i
            while j < len(v) and not v[j]: j += 1
            if i > 0 and j < len(v): res.append(((i + j) / 2 * hop_s, (j - i) * hop_s, i * hop_s, j * hop_s))
            i = j
        else: i += 1
    return res


def ts(t):
    t = max(0.0, t)
    h = int(t // 3600); m = int(t % 3600 // 60); s = t % 60
    return f"{h:02d}:{m:02d}:{int(s):02d},{int(round((s - int(s)) * 1000)) % 1000:03d}"


def main():
    if len(sys.argv) < 3:
        print(__doc__); sys.exit(1)
    audio, text = sys.argv[1], sys.argv[2]
    lines = [l.strip() for l in open(text, encoding='utf-8') if l.strip()]
    x, sr = load_audio(audio)
    v, hop = voiced_mask(x, sr)
    idx = np.nonzero(v)[0]
    if len(idx) == 0 or not lines: print('No se encontró voz o no hay líneas.'); sys.exit(1)
    first, last = idx[0] * hop, (idx[-1] + 1) * hop
    # tiempo de voz acumulado: las líneas se reparten sobre la voz, no sobre los silencios
    cum = np.cumsum(v) * hop
    def time_at_voice(target):
        k = int(np.searchsorted(cum, target)); return min(k, len(v) - 1) * hop
    total_chars = sum(len(l) for l in lines)
    ps = pauses(v, hop)
    cuts = [first]
    acc = 0
    for l in lines[:-1]:
        acc += len(l)
        guess = time_at_voice(cum[-1] * acc / total_chars)
        # la pausa más cercana a lo estimado por el largo del texto (las largas pesan más), sin retroceder
        best = None; best_score = 1e9
        for c, length, a0, b0 in ps:
            if c <= cuts[-1] + 0.3: continue
            score = abs(c - guess) - min(length, 0.8) * 1.5
            if score < best_score: best, best_score = (a0, b0), score
        if best is None or abs((best[0] + best[1]) / 2 - guess) > 4.0:
            cuts.append(guess)
        else:
            cuts.append(best[1])          # la línea siguiente empieza donde vuelve la voz
    starts = cuts
    ends = []
    for i in range(len(lines)):
        nxt = starts[i + 1] if i + 1 < len(starts) else last
        # fin: la última voz antes del siguiente inicio
        k = int(nxt / hop) - 1
        while k > int(starts[i] / hop) and not v[k]: k -= 1
        ends.append(max(starts[i] + 0.6, (k + 1) * hop))
    out = os.path.splitext(audio)[0] + '.srt'
    with open(out, 'w', encoding='utf-8') as f:
        for i, l in enumerate(lines):
            f.write(f"{i + 1}\n{ts(starts[i])} --> {ts(ends[i])}\n{l}\n\n")
    print(f'Listo: {out} ({len(lines)} líneas)')
    for i, l in enumerate(lines): print(f'  {ts(starts[i])}  {l[:60]}')


if __name__ == '__main__':
    main()
