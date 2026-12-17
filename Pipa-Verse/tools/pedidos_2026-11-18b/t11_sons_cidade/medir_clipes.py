# T11 (18/11/2026): mede pico/RMS (dBFS) de cada clipe do BancoSons + VozNpcs/VozDigo/Sons, decodificando com o ffmpeg do imageio_ffmpeg.
import os, re, sys, subprocess, json, glob
import numpy as np, imageio_ffmpeg
FF = imageio_ffmpeg.get_ffmpeg_exe()
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets"
def guid_map():
    m = {}
    for root, _, fs in os.walk(A):
        for f in fs:
            if f.endswith(".meta") and f[:-5].lower().endswith((".wav", ".ogg", ".mp3", ".aif", ".aiff")):
                p = os.path.join(root, f)
                with open(p, encoding="utf-8", errors="ignore") as h:
                    g = re.search(r"guid: ([0-9a-f]{32})", h.read())
                if g: m[g.group(1)] = p[:-5]
    return m
def dec(p):
    r = subprocess.run([FF, "-v", "quiet", "-i", p, "-f", "f32le", "-ac", "2", "-ar", "44100", "-"], capture_output=True)
    return np.frombuffer(r.stdout, np.float32).reshape(-1, 2)
def db(x): return 20 * np.log10(max(x, 1e-9))
def medir(p):
    x = dec(p)
    if len(x) == 0: return None
    pk = float(np.abs(x).max()); rms = float(np.sqrt((x.astype(np.float64) ** 2).mean()))
    # RMS "alto": janelas de 50 ms, percentil 95 (mostra o estouro curto mesmo num clipe longo)
    w = 2205; n = len(x) // w
    rw = np.sqrt((x[: n * w].astype(np.float64) ** 2).reshape(n, w * 2).mean(1)) if n else np.array([rms])
    clip = int((np.abs(x) >= 0.999).sum())
    return dict(pico_db=round(db(pk), 1), rms_db=round(db(rms), 1), rms95_db=round(db(float(np.percentile(rw, 95))), 1), amostras_saturadas=clip, dur=round(len(x) / 44100, 2))
if __name__ == "__main__":
    gm = guid_map()
    txt = open(A + "/PipaVerse/Resources/BancoSons.asset", encoding="utf-8").read()
    campo = None; usos = {}
    for ln in txt.splitlines():
        m = re.match(r"\s*-?\s*(\w+):", ln)
        if m and "guid" not in ln: campo = m.group(1)
        g = re.search(r"guid: ([0-9a-f]{32})", ln)
        if g and g.group(1) in gm: usos.setdefault(gm[g.group(1)], set()).add(campo)
    out = {}
    for p, c in sorted(usos.items()):
        r = medir(p); out[os.path.relpath(p, A)] = dict(campos=sorted(c), **(r or {}))
    for p in glob.glob(A + "/PipaVerse/Resources/Sons/*.*") + glob.glob(A + "/PipaVerse/Resources/Agua/*.*"):
        if p.endswith(".meta"): continue
        out[os.path.relpath(p, A)] = dict(campos=["resources"], **(medir(p) or {}))
    # vozes dos NPCs: amostra (todas são parecidas) — resumo
    vz = [p for p in glob.glob(A + "/PipaVerse/Resources/VozNpcs/*.mp3")]
    vm = [medir(p) for p in vz[::20]]
    out["VozNpcs (amostra 1/20)"] = dict(n=len(vm), pico_max=max(v["pico_db"] for v in vm), pico_med=round(float(np.mean([v["pico_db"] for v in vm])), 1), rms_med=round(float(np.mean([v["rms_db"] for v in vm])), 1))
    dg = [medir(p) for p in glob.glob(A + "/PipaVerse/Resources/VozDigo/*.*") if not p.endswith(".meta")]
    if dg: out["VozDigo"] = dict(n=len(dg), pico_max=max(v["pico_db"] for v in dg), rms_med=round(float(np.mean([v["rms_db"] for v in dg])), 1))
    json.dump(out, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    for k, v in out.items(): print(k, v)
