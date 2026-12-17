"""Gera as falas do Digo clonando a voz dos áudios originais (F5-TTS pt-BR, GPU).
Cada fala é gerada com várias sementes; o Whisper transcreve cada tentativa e fica a
que mais bate com o texto (nada de palavra engolida ou repetida).
Uso: venv/Scripts/python gerar_falas.py [ids...]   (sem ids = todas)"""
import difflib, json, os, re, subprocess, sys, unicodedata
import imageio_ffmpeg
import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
ORIG = os.path.join(AQUI, "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Resources", "VozDigo")
SAIDA = os.path.join(AQUI, "saida")
FF = imageio_ffmpeg.get_ffmpeg_exe()
SEMENTES = [7, 11, 23, 42]
NOTA_BOA = 0.97
# referência: trechos originais, texto como foi falado de verdade, emendados com 0,3 s de silêncio
REF = [("saudacao_2", "e aí, ô cara de linguiça!"), ("aleatoria_2", "vai, ô, manda a linha!"),
       ("pipa_cortada", "nossa, mano, tomei!"), ("chamando_tutorial", "ô, vem, fi, tá com medo?")]


def montar_ref():
    os.makedirs(SAIDA, exist_ok=True)
    ref = os.path.join(SAIDA, "_referencia.wav")
    ent, filt = [], ""
    for i, (n, _) in enumerate(REF):
        ent += ["-i", os.path.join(ORIG, n + ".wav")]
        filt += (f"[{i}:a]aresample=24000,aformat=channel_layouts=mono,"
                 "silenceremove=start_periods=1:start_threshold=-45dB,areverse,"
                 "silenceremove=start_periods=1:start_threshold=-45dB,areverse,"
                 f"apad=pad_dur=0.3[a{i}];")
    filt += "".join(f"[a{i}]" for i in range(len(REF))) + f"concat=n={len(REF)}:v=0:a=1[o]"
    subprocess.run([FF, "-y", "-v", "error", *ent, "-filter_complex", filt, "-map", "[o]", ref], check=True)
    return ref, " ".join(t for _, t in REF) + " "


def ler16k(f):
    raw = subprocess.run([FF, "-v", "quiet", "-i", f, "-f", "s16le", "-ac", "1", "-ar", "16000", "-"],
                         capture_output=True).stdout
    return np.frombuffer(raw, np.int16).astype(np.float32) / 32768.0


def palavras(t):
    t = unicodedata.normalize("NFD", t.lower())
    t = "".join(c for c in t if unicodedata.category(c) != "Mn")
    return re.findall(r"[a-z]+", t)


def nota(esperado, ouvido):
    return difflib.SequenceMatcher(None, palavras(esperado), palavras(ouvido)).ratio()


def main():
    from huggingface_hub import hf_hub_download
    from f5_tts.api import F5TTS
    from faster_whisper import WhisperModel
    falas = json.load(open(os.path.join(AQUI, "falas.json"), encoding="utf-8"))["falas"]
    ids = set(sys.argv[1:])
    if ids:
        falas = [f for f in falas if f["id"] in ids]
    ref, ref_txt = montar_ref()
    ckpt = hf_hub_download("firstpixel/F5-TTS-pt-br", "pt-br/model_last.safetensors")
    tts = F5TTS(model="F5TTS_Base", ckpt_file=ckpt)
    ouvido = WhisperModel("medium", device="cuda", compute_type="float16")
    relatorio = []
    for f in falas:
        out = os.path.join(SAIDA, f["id"] + ".wav")
        tmp = os.path.join(SAIDA, "_tentativa.wav")
        melhor = (-1.0, None, "")
        for s in SEMENTES:
            tts.infer(ref, ref_txt, f["tts"], file_wave=tmp, remove_silence=True, seed=s, nfe_step=48,
                      show_info=lambda *a: None)
            segs, _ = ouvido.transcribe(ler16k(tmp), language="pt", beam_size=5)
            txt = " ".join(x.text.strip() for x in segs)
            n = nota(f["tts"], txt)
            if n > melhor[0]:
                melhor = (n, s, txt)
                os.replace(tmp, out)
            if n >= NOTA_BOA:
                break
        if os.path.exists(tmp):
            os.remove(tmp)
        relatorio.append({"id": f["id"], "nota": round(melhor[0], 3), "semente": melhor[1], "ouvido": melhor[2]})
        print(f"{f['id']}: {melhor[0]:.2f} (semente {melhor[1]}) -> {melhor[2]}", flush=True)
    rel = os.path.join(SAIDA, "_relatorio.json")
    antigo = json.load(open(rel, encoding="utf-8")) if os.path.exists(rel) else {}
    antigo.update({r["id"]: r for r in relatorio})
    json.dump(antigo, open(rel, "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
