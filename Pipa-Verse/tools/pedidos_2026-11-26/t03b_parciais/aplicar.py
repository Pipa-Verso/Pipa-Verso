"""T03b (26/11) - recorta as faces de telhado/laje com sobreposicao PARCIAL (por cima do T03, que ja foi aplicado).
Entrada: plano.json (recorte.py). Em cada malha: tira os triangulos recortados e poe a sobra triangulada, com vertices novos
interpolados pela coordenada baricentrica do triangulo original (posicao/normal/tangente/uv), na mesma submalha/material.
Mesmos fileID/guid -> a CENA NAO MUDA; nenhum vertice existente se move (nada muda de tamanho).
Partida: cada arquivo tem de estar com o md5 de partida (md5.json, = projeto depois do T03); saida conferida pelo md5 final.
Modos: --conferir | --aplicar | --desfazer | --copia PASTA (copia os arquivos do projeto para PASTA/Assets e aplica la).
Sem modo: nada. --aplicar/--desfazer exigem tools/.trava_unity/dono.txt com "T03" e o Unity FECHADO.
"""
import sys, os, json, hashlib, shutil, subprocess, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI)
import malha, glbw
PROJ = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"
TRAVA = r"D:\Pipa Verse\Pipa-Verse\tools\.trava_unity\dono.txt"
ANTES = os.path.join(AQUI, "antes")
md5 = lambda p: hashlib.md5(open(p, "rb").read()).hexdigest()

def carregar():
    """-> etapas [ {arquivo: plano} ] (etapa 1 = plano.json + plano_glb.json; etapa 2 = plano2*.json, sobre o resultado da 1), md5"""
    etapas = []
    for suf in ("", "2"):
        por = {}
        p = os.path.join(AQUI, f"plano{suf}.json")
        for k, v in (json.load(open(p, encoding="utf-8")) if os.path.exists(p) else {}).items():
            arq, fid = k.rsplit("|", 1); por.setdefault(arq, {})[int(fid)] = v
        pg = os.path.join(AQUI, f"plano{suf}_glb.json")
        for arq, v in (json.load(open(pg, encoding="utf-8")) if os.path.exists(pg) else {}).items(): por[arq] = v
        etapas.append(por)
    mf = os.path.join(AQUI, "md5.json")
    return etapas, (json.load(open(mf)) if os.path.exists(mf) else {})

def editar(txt, mal, log):
    docs = malha.indice_docs(txt); trocas = []
    for fid, p in mal.items():
        f = malha.achar_doc(docs, fid); a, b = docs[f]
        m = malha.Malha(txt[a:b])
        assert m.nome == p["nome"], (m.nome, p["nome"])
        nov = {}
        for s in set(p["tira"]) | set(p["poe"]):
            si = int(s); t = m.tris(si); fora = set(p["tira"].get(s, []))
            keep = t[[i for i in range(len(t)) if i not in fora]]
            extra = np.array(p["poe"].get(s, []), np.int64).reshape(-1, 3)
            nov[si] = np.concatenate([keep, extra])
        trocas.append((a, b, m.gravar(p["novos_vertices"], nov)))
        log.append(f"  {m.nome}: -{sum(len(v) for v in p['tira'].values())} tri, +{sum(len(v) for v in p['poe'].values())} tri, "
                   f"+{len(p['novos_vertices'])} vertices" + (f" (malha de {p['usuarios']} objetos: recorte interno, igual para todos)" if p["usuarios"] > 1 else ""))
    for a, b, n in sorted(trocas, reverse=True): txt = txt[:a] + n + txt[b:]
    return txt

def processar(raiz, gravar, conferir_md5=True):
    etapas, M = carregar(); log = []; erros = []
    arqs = sorted(set().union(*[set(e) for e in etapas]))
    for arq in arqs:
        cam = os.path.join(raiz, "Assets", arq)
        if conferir_md5 and M and md5(cam) != M[arq]["partida"]: erros.append(f"md5 de partida diferente: {arq}"); continue
        log.append(arq)
        if arq.endswith(".glb"):
            G = glbw.Glb(cam)
            for n, e in enumerate(etapas, 1):
                if arq not in e: continue
                mal = e[arq]
                for chave, p in mal["prims"].items():
                    no, si = chave.rsplit("|", 1); G.editar(no, int(si), p["novos_vertices"], p["tira"], p["poe"])
                    log.append(f"  [{n}] {no} prim {si}: -{len(p['tira'])} tri, +{len(p['poe'])} tri, +{len(p['novos_vertices'])} vertices (no .glb: vale para as {mal['instancias']} casas)")
            if gravar: G.gravar(cam)
        else:
            txt = open(cam, encoding="utf-8", newline="").read()
            for n, e in enumerate(etapas, 1):
                if arq in e: log.append(f"  etapa {n}:"); txt = editar(txt, e[arq], log)
            if gravar: open(cam, "w", encoding="utf-8", newline="").write(txt)
        if gravar and M and md5(cam) != M[arq]["final"]: erros.append(f"md5 final diferente do testado: {arq}")
    log.append(f"TOTAL: {len(arqs)} arquivos ({sum(a.endswith('.glb') for a in arqs)} .glb)")
    return log, arqs, erros

def unity_aberto():
    return "Unity.exe" in subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True).stdout

def main():
    modo = sys.argv[1] if len(sys.argv) > 1 else ""
    if modo == "--conferir":
        log, _, err = processar(PROJ, False); print("\n".join(log + err)); print("ERROS:", len(err)); return
    if modo == "--copia":
        pasta = sys.argv[2]; etapas, _ = carregar()
        for a in set().union(*[set(e) for e in etapas]):
            d = os.path.join(pasta, "Assets", a); os.makedirs(os.path.dirname(d), exist_ok=True); shutil.copy2(os.path.join(PROJ, "Assets", a), d)
        log, _, err = processar(pasta, True); print("\n".join(log + err)); print("aplicado na copia", pasta, "ERROS:", len(err)); sys.exit(1 if err else 0)
    if modo in ("--aplicar", "--desfazer"):
        if not os.path.exists(TRAVA) or "T03" not in open(TRAVA, encoding="utf-8", errors="replace").read():
            sys.exit("ERRO: trava tools/.trava_unity/dono.txt sem 'T03'")
        if unity_aberto(): sys.exit("ERRO: Unity aberto - feche antes")
    if modo == "--aplicar":
        if os.path.exists(os.path.join(ANTES, "manifesto.json")): sys.exit("ERRO: ja aplicado (antes/manifesto.json existe); --desfazer primeiro")
        _, arqs, err = processar(PROJ, False)
        if err: sys.exit("ERRO, nada gravado:\n" + "\n".join(err))
        os.makedirs(ANTES, exist_ok=True); man = {}
        for a in arqs:
            dst = os.path.join(ANTES, a.replace("/", "__")); shutil.copy2(os.path.join(PROJ, "Assets", a), dst); man[a] = md5(dst)
        json.dump(man, open(os.path.join(ANTES, "manifesto.json"), "w"), indent=1)
        log, _, err = processar(PROJ, True); print("\n".join(log + err)); print("copias em", ANTES, "ERROS:", len(err)); return
    if modo == "--desfazer":
        man = json.load(open(os.path.join(ANTES, "manifesto.json")))
        for a, h in man.items():
            src = os.path.join(ANTES, a.replace("/", "__"))
            if md5(src) != h: sys.exit("ERRO: copia alterada: " + a)
        for a in man: shutil.copy2(os.path.join(ANTES, a.replace("/", "__")), os.path.join(PROJ, "Assets", a)); print("voltou", a)
        os.rename(os.path.join(ANTES, "manifesto.json"), os.path.join(ANTES, "manifesto_desfeito.json")); return
    print(__doc__)

if __name__ == "__main__":
    main()
