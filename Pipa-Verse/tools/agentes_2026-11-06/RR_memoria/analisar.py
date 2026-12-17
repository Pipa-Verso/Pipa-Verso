# Agente RR (06/11/2026): junta as amostras externas (amostras.csv do amostrador.ps1) com os trechos do percurso.txt.
# Para cada trecho: RAM working set (fim/pico), commit (fim/pico), vídeo dedicada (fim/pico), compartilhada (fim/pico),
# vídeo total = dedicada + compartilhada (pico). O 1º processo começa na 1ª amostra dele; o processo novo do reinício na 1ª dele.
# Uso: python analisar.py <pasta da medida>  → imprime a tabela e grava resumo.txt na pasta.
import csv, io, os, re, sys

pasta = sys.argv[1]
am = []
with io.open(os.path.join(pasta, "amostras.csv"), encoding="utf-8-sig") as f:
    for r in csv.DictReader(f):
        try:
            am.append({k: (float(r[k]) if k not in ("hora", "cena_log", "marca") else r[k]) for k in r if k})
        except (ValueError, TypeError):
            pass
pids = []
for a in am:
    if a["pid"] not in pids: pids.append(a["pid"])
ini = {p: min(a["t_s"] for a in am if a["pid"] == p) for p in pids}

trechos = []
arq = os.path.join(pasta, "percurso.txt")
if os.path.exists(arq):
    for l in io.open(arq, encoding="utf-8", errors="replace"):
        c = [x.strip() for x in l.split("|")]
        if len(c) > 3 and re.match(r"^\d+,\d$", c[1]): trechos.append((c[0], float(c[1].replace(",", "."))))

def janela(pid, t0, t1):
    return [a for a in am if a["pid"] == pid and t0 - 1 <= a["t_s"] - ini[pid] <= t1 + 1]

linhas = []
cab = "trecho | s | RAM ws fim/pico MB | commit fim/pico MB | vídeo dedicada fim/pico MB | compartilhada fim/pico MB | vídeo total pico MB"
linhas.append(cab)
proc = 0; t = 0.0
for nome, s in trechos:
    if nome.startswith("reinício: processo novo") and proc + 1 < len(pids): proc += 1; t = 0.0
    pid = pids[min(proc, len(pids) - 1)] if pids else None
    js = janela(pid, t, t + s) if pid is not None else []
    t += s
    if not js: linhas.append(f"{nome} | {s:.0f} | - | - | - | - | -"); continue
    fim = js[-1]
    pico = lambda k: max(a[k] for a in js)
    tot = max(a["vid_dedicada_MB"] + a["vid_compartilhada_MB"] for a in js)
    linhas.append(f"{nome} | {s:.0f} | {fim['ws_MB']:.0f}/{pico('ws_MB'):.0f} | {fim['commit_MB']:.0f}/{pico('commit_MB'):.0f} | "
                  f"{fim['vid_dedicada_MB']:.0f}/{pico('vid_dedicada_MB'):.0f} | {fim['vid_compartilhada_MB']:.0f}/{pico('vid_compartilhada_MB'):.0f} | {tot:.0f}")
if am:
    linhas.append("")
    linhas.append(f"geral: pico ws {max(a['ws_MB'] for a in am):.0f} MB, pico commit {max(a['commit_MB'] for a in am):.0f} MB, "
                  f"pico dedicada {max(a['vid_dedicada_MB'] for a in am):.0f} MB, pico compartilhada {max(a['vid_compartilhada_MB'] for a in am):.0f} MB, "
                  f"pico vídeo total {max(a['vid_dedicada_MB'] + a['vid_compartilhada_MB'] for a in am):.0f} MB; {len(am)} amostras, processos {', '.join(str(int(p)) for p in pids)}")
txt = "\n".join(linhas)
io.open(os.path.join(pasta, "resumo.txt"), "w", encoding="utf-8").write(txt + "\n")
print(txt)
