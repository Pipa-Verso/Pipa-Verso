# -*- coding: utf-8 -*-
"""Tempos das palavras das falas novas do ep. 6 (04/12/2026) para o montar.py --novas.

Transcreve com faster_whisper (small, CPU int8, palavra por palavra, no C:/vzenv, array lido com soundfile) cada arquivo de áudio que a montagem usa
(clipes do Flow e as faixas da voz do jogo) e grava em tempos_falas.json, ao lado deste script:
    { caminho: {"mtime": ..., "livre": "texto sem dica", "palavras": [[palavra, início, fim], ...]} }
"palavras" sai da passada com a fala do roteiro como dica (tempo mais firme); "livre" é a passada sem dica, para
conferir se a fala gravada é mesmo a do Eduardo. Arquivo já transcrito e não alterado não é refeito.

Uso:  python tempos_falas.py arquivo1 [arquivo2 ...]    (ou sem argumentos: todos os do montar.py que existirem)
"""
import os, sys, json

AQUI = os.path.dirname(os.path.abspath(__file__))
JSON = os.path.join(AQUI, "tempos_falas.json")
VZENV = "C:/vzenv/Scripts/python.exe"   # faster_whisper + soundfile (o mcp flow_transcribe falha sem ffmpeg)
MODELO = "small"
_modelo = None


def modelo():
    global _modelo
    if _modelo is None:
        from faster_whisper import WhisperModel
        _modelo = WhisperModel(MODELO, device="cpu", compute_type="int8")
    return _modelo


def audio16k(arq):
    """Áudio mono 16 kHz float32: o ffmpeg tira um .wav e o soundfile lê o array que vai para o faster_whisper."""
    import subprocess, tempfile, numpy as np, soundfile as sf, imageio_ffmpeg
    tmp = os.path.join(tempfile.gettempdir(), "tempos_falas_16k.wav")
    subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-y", "-loglevel", "error", "-i", arq, "-vn", "-ac", "1", "-ar", "16000", tmp],
                   check=True)
    a, sr = sf.read(tmp, dtype="float32")
    return np.ascontiguousarray(a)


def transcrever(arq, dica):
    m = modelo()
    arq = audio16k(arq)
    segs, _ = m.transcribe(arq, language="pt", word_timestamps=True, initial_prompt=dica, vad_filter=False, beam_size=5)
    pal = [[w.word.strip(), round(w.start, 3), round(w.end, 3)] for s in segs for w in s.words]
    segs, _ = m.transcribe(arq, language="pt", beam_size=5)
    livre = " ".join(s.text.strip() for s in segs)
    return pal, livre


def transcrever_vzenv(pedidos):
    """Roda a transcrição no C:/vzenv (onde estão faster_whisper e soundfile). pedidos: [(arquivo, dica)]."""
    import subprocess, tempfile
    ent = os.path.join(tempfile.gettempdir(), "tempos_falas_ent.json")
    sai = os.path.join(tempfile.gettempdir(), "tempos_falas_sai.json")
    with open(ent, "w", encoding="utf-8") as f:
        json.dump(pedidos, f, ensure_ascii=False)
    if os.path.exists(sai):
        os.remove(sai)
    for tentativa in range(3):   # saída capturada: com o console herdado o processo do vzenv cai às vezes (código -1)
        r = subprocess.run([VZENV, os.path.abspath(__file__), "--trabalhador", ent, sai], capture_output=True, text=True,
                           errors="replace", stdin=subprocess.DEVNULL)
        if os.path.exists(sai):
            break
    else:
        raise RuntimeError(f"transcrição falhou (código {r.returncode}): {pedidos} | {r.stderr[-2000:]}")
    with open(sai, encoding="utf-8") as f:
        return json.load(f)


def carregar():
    if os.path.exists(JSON):
        with open(JSON, encoding="utf-8") as f:
            return json.load(f)
    return {}


def atualizar(pares):
    """pares: [(arquivo, fala do roteiro)]. Transcreve o que falta e devolve o dicionário inteiro."""
    db = carregar()
    pedidos = []
    for arq, dica in pares:
        if not os.path.exists(arq):
            continue
        mt = os.path.getmtime(arq)
        e = db.get(arq)
        if e and abs(e["mtime"] - mt) < 1e-3 and e.get("dica") == dica and e.get("modelo") == MODELO:
            continue
        pedidos.append((arq, dica))
    if pedidos:
        for pedido in pedidos:   # um processo por arquivo (dois no mesmo processo derrubam o ctranslate2 no Windows)
            arq, dica, pal, livre = transcrever_vzenv([pedido])[0]
            db[arq] = {"mtime": os.path.getmtime(arq), "dica": dica, "modelo": MODELO, "livre": livre, "palavras": pal}
            print(f"{os.path.basename(arq)}: {livre}")
            with open(JSON, "w", encoding="utf-8") as f:
                json.dump(db, f, ensure_ascii=False, indent=1)
    return db


if __name__ == "__main__" and "--trabalhador" in sys.argv:
    i = sys.argv.index("--trabalhador")
    with open(sys.argv[i + 1], encoding="utf-8") as f:
        pedidos = json.load(f)
    res = [[arq, dica, *transcrever(arq, dica)] for arq, dica in pedidos]
    with open(sys.argv[i + 2], "w", encoding="utf-8") as f:
        json.dump(res, f, ensure_ascii=False)
    sys.stdout.flush()
    os._exit(0)   # sem a finalização do ctranslate2, que derruba o processo no Windows
elif __name__ == "__main__":
    sys.argv.append("--novas")
    import montar
    pares = montar.pares_para_transcrever()
    pedidos = set(a for a in sys.argv[1:] if not a.startswith("--"))
    if pedidos:
        pares = [p for p in pares if p[0] in pedidos]
    atualizar(pares)
