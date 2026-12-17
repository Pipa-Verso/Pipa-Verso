"""Transcreve as falas já geradas (sem gerar de novo) e grava a nota no _relatorio.json."""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gerar_falas import AQUI, SAIDA, ler16k, nota
import torch  # carrega as DLLs do CUDA antes do Whisper
from faster_whisper import WhisperModel
falas = json.load(open(os.path.join(AQUI, "falas.json"), encoding="utf-8"))["falas"]
ids = set(sys.argv[1:])
m = WhisperModel("medium", device="cuda", compute_type="float16")
rel_p = os.path.join(SAIDA, "_relatorio.json")
rel = json.load(open(rel_p, encoding="utf-8")) if os.path.exists(rel_p) else {}
for f in falas:
    if ids and f["id"] not in ids: continue
    segs, _ = m.transcribe(ler16k(os.path.join(SAIDA, f["id"] + ".wav")), language="pt", beam_size=5)
    txt = " ".join(x.text.strip() for x in segs)
    n = nota(f["tts"], txt)
    rel[f["id"]] = {**rel.get(f["id"], {}), "id": f["id"], "nota": round(n, 3), "ouvido": txt}
    print(f"{f['id']}: {n:.2f} -> {txt}", flush=True)
json.dump(rel, open(rel_p, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
