"""T06b (26/11/2026) — chão azul (Rua_Calcada_Centro.mat, Concrete014) fora da cidade. Aplicador blindado: edita SÓ o índice
(e o UV dos vértices que mudam de material) de malhas .asset da cena fonte ReeloCity. Regra única por malha:
  os triângulos da submalha AZUL vão para a submalha do chão de verdade (slot do mesmo renderer que já tem o material neutro);
  triângulo azul que já existe igual (mesmos 3 vértices em XZ, ±1 mm) na submalha de destino é APAGADO (era a cópia por cima);
  os vértices movidos ganham o UV do destino (ajuste linear u,v = f(x,z) medido na própria submalha de destino).
Grupos (prova em PROVA.txt):
  A1  15 calçadas do Centro com o chão duplo -> sub0 azul apagada (100% cópia da sub1 Meio_fio.002).
  A2  6 calçadas só azuis (7,10,15,16,21,22) -> sub0 vai para a sub1 (renderer: slot 1 = Meio_fio.002).
  B   Calcada_encosto_T1 sub1 azul -> sub0 Rua_Calcada (retângulo da foto 2, perto da placa PARE, x 225..231 z 308).
  C   MalhaViaria/Calcadas sub2 azul -> sub0 Rua_Calcada (a calçada da própria malha; UV já é o mesmo, x/2 z/2 — mantido);
    Preenchimento_frestas sub8 azul -> sub2 Rua_Calcada (frestas de 0,2 m com UV por pedaço — UV mantido).
  (Lotes_predios_removidos tem 1 só material: troca no renderer da cena pelo t06b_aplicar.cs, editor aberto.)
Modos: --conferir (não grava) | --aplicar (trava "T06" + Unity fechado + md5 de partida igual ao esperado.json) |
       --desfazer (volta pelas cópias em antes/ se o md5 for o que o --aplicar gravou) | --copia PASTA (raiz de cópia do projeto).
Sem modo = não grava nada."""
import sys, os, re, json, hashlib, subprocess, shutil, numpy as np
sys.stdout.reconfigure(encoding="utf-8")
AQUI = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
UNITY = os.path.join(REPO, "PipaVerse-Unity63")
ANTES = os.path.join(AQUI, "antes"); REG = os.path.join(ANTES, "md5.json"); ESP = os.path.join(AQUI, "esperado.json")
REC = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Centro_Calcada_quadra_%d.asset"
ALVOS = [(REC % n, 0, 1, "A1 calçada %d (duplo)" % n) for n in (3, 4, 6, 8, 9, 11, 12, 13, 14, 17, 18, 20, 23, 25, 26)]
# UV do Meio_fio.002 nas 15 calçadas vizinhas (medido na sub1 da calçada 9: u = x/1,5  v = z/1,5, erro 1e-5) — as 6 só azuis
# não têm sub1 de referência (q22 só tem 6 triângulos de rampa), então usam esse mapa medido.
UV_CALCADA = (np.array([1 / 1.5, 0, 0]), np.array([0, 1 / 1.5, 0]))
ALVOS += [(REC % n, 0, 1, "A2 calçada %d (só azul)" % n) for n in (7, 10, 15, 16, 21, 22)]
ALVOS += [("Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcada_encosto_T1_t18.asset", 1, 0, "B Calcada_encosto_T1 (foto 2)"),
          ("Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcadas_t18.asset", 2, 0, "C MalhaViaria/Calcadas"),
          ("Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset", 8, 2, "C Preenchimento_frestas")]
md5 = lambda b: hashlib.md5(b).hexdigest()
RE_SUB = re.compile(r"  - serializedVersion: 2\n    firstByte: (\d+)\n    indexCount: (\d+)\n    topology: (\d+)\n    baseVertex: (\d+)\n"
                    r"    firstVertex: (\d+)\n    vertexCount: (\d+)\n    localAABB:\n      m_Center: \{[^}]*\}\n      m_Extent: \{[^}]*\}\n")

def ler(caminho):
    txt = open(caminho, encoding="utf-8").read()
    if txt.count("--- !u!43 ") != 1: raise SystemExit("malha fora do padrão (mais de uma Mesh): " + caminho)
    fmt = int(re.search(r"^  m_IndexFormat: (\d+)", txt, re.M).group(1))
    ib = bytes.fromhex(re.search(r"^  m_IndexBuffer: ([0-9a-f]*)$", txt, re.M).group(1))
    vd = re.search(r"^    _typelessdata: ([0-9a-f]*)$", txt, re.M).group(1)
    nv = int(re.search(r"^    m_VertexCount: (\d+)", txt, re.M).group(1))
    ch = re.findall(r"- stream: (\d+)\n      offset: (\d+)\n      format: (\d+)\n      dimension: (\d+)", txt)
    # canais: 0 posição, 4 UV0 — exige float32 no stream 0
    if not (ch[0] == ("0", "0", "0", "3") and ch[4][0] == "0" and ch[4][2] == "0" and int(ch[4][3]) & 15 in (2, 3, 4)):   # UV0 float x2..x4 (só xy é reescrito)
        raise SystemExit("layout de vértice fora do padrão: " + caminho)
    if any(c[0] != "0" and int(c[3]) & 15 for c in ch): raise SystemExit("malha com mais de um stream: " + caminho)
    raw = bytearray(bytes.fromhex(vd)); stride = len(raw) // nv
    idx = np.frombuffer(ib, dtype=np.uint16 if fmt == 0 else np.uint32).astype(np.int64)
    subs = [dict(fb=int(m.group(1)), n=int(m.group(2)), bv=int(m.group(4))) for m in RE_SUB.finditer(txt)]
    f = np.frombuffer(bytes(raw), "<f4").reshape(nv, stride // 4)
    return dict(txt=txt, fmt=fmt, idx=idx, raw=raw, nv=nv, stride=stride, subs=subs, pos=f[:, :3].astype(np.float64),
                uvoff=int(ch[4][1]))

def tris(m, si):
    s = m["subs"][si]; t = 2 if m["fmt"] == 0 else 4
    return (m["idx"][s["fb"] // t: s["fb"] // t + s["n"]] + s["bv"]).reshape(-1, 3)

def chave(m, t):
    return tuple(sorted(tuple(np.round(m["pos"][v][[0, 2]] * 1000).astype(np.int64)) for v in t))

def uv_de(m, vs):
    f = np.frombuffer(bytes(m["raw"]), "<f4").reshape(m["nv"], m["stride"] // 4)
    return f[vs, m["uvoff"] // 4: m["uvoff"] // 4 + 2].astype(np.float64)

def calcular(m, de, para, uv_fixo=None, manter_uv=False):
    """Devolve (novo texto, relatório)."""
    Td, Tp = tris(m, de), tris(m, para)
    kp = {chave(m, t) for t in Tp}
    dup = np.array([chave(m, t) in kp for t in Td], bool) if len(Td) else np.zeros(0, bool)
    mov = Td[~dup]
    rel = {"azul_tri": int(len(Td)), "apagados_copia": int(dup.sum()), "movidos": int(len(mov))}
    if len(mov) and manter_uv:
        rel["uv_destino"] = "UV mantido"
    elif len(mov):
        vm = np.unique(mov.ravel())
        outros = set()
        for si in range(len(m["subs"])):
            if si != de: outros.update(np.unique(tris(m, si).ravel()).tolist())
        comp = sorted(set(vm.tolist()) & outros)
        if comp: raise SystemExit("vértice da submalha azul usado por outra submalha (%d) — UV não pode mudar" % len(comp))
        if uv_fixo is not None:
            cu, cv = uv_fixo; err = 0.0
        else:
            vp = np.unique(Tp.ravel()) if len(Tp) else None
            if vp is None or len(vp) < 3: raise SystemExit("submalha de destino vazia: sem UV de referência")
            P = m["pos"][vp]; U = uv_de(m, vp); A = np.c_[P[:, 0], P[:, 2], np.ones(len(P))]
            cu = np.linalg.lstsq(A, U[:, 0], rcond=None)[0]; cv = np.linalg.lstsq(A, U[:, 1], rcond=None)[0]
            err = max(np.abs(A @ cu - U[:, 0]).max(), np.abs(A @ cv - U[:, 1]).max())
        rel["uv_destino"] = "u=%.4fx%+.4fz%+.3f v=%.4fx%+.4fz%+.3f (erro do ajuste %.1e)" % (*cu, *cv, err)
        Pm = m["pos"][vm]; Am = np.c_[Pm[:, 0], Pm[:, 2], np.ones(len(Pm))]
        if err < 1e-3:
            nu = np.c_[Am @ cu, Am @ cv].astype("<f4")
        else:   # destino sem mapa planar único: mantém o UV e só iguala a escala (razão das escalas medidas)
            Ud = uv_de(m, vm); cd = np.linalg.lstsq(Am, Ud[:, 0], rcond=None)[0]
            esc = np.hypot(cu[0], cu[1]) / max(np.hypot(cd[0], cd[1]), 1e-9)
            nu = (Ud * esc).astype("<f4"); rel["uv_destino"] += " -> só escala x%.3f" % esc
        for v, uv in zip(vm, nu):
            o = int(v) * m["stride"] + m["uvoff"]; m["raw"][o:o + 8] = uv.tobytes()
        rel["vertices_uv"] = int(len(vm))
    novos = []
    for si in range(len(m["subs"])):
        if si == de: novos.append(np.zeros((0, 3), np.int64))
        elif si == para: novos.append(np.vstack([Tp, mov]) if len(mov) else Tp)
        else: novos.append(tris(m, si))
    return regravar(m, novos), rel

def regravar(m, novos):
    dt = np.uint16 if m["fmt"] == 0 else np.uint32; tam = 2 if m["fmt"] == 0 else 4
    partes, desc, fb = [], [], 0
    for s, T in zip(m["subs"], novos):
        T = np.asarray(T, np.int64)
        if len(T):
            bv = s["bv"]; loc = T.ravel() - bv
            if loc.min() < 0 or loc.max() > np.iinfo(dt).max: raise SystemExit("índice fora da faixa")
            vs = np.unique(T.ravel()); P = m["pos"][vs]; lo, hi = P.min(0), P.max(0)
            desc.append((fb, loc.size, bv, int(vs.min()), int(vs.max() - vs.min() + 1), (lo + hi) / 2, (hi - lo) / 2))
            partes.append(loc.astype(dt)); fb += loc.size * tam
        else:
            desc.append((fb, 0, 0, 0, 0, np.zeros(3), np.zeros(3)))
    txt = m["txt"]
    txt = re.sub(r"^  m_IndexBuffer: [0-9a-f]*$", lambda _: "  m_IndexBuffer: " + b"".join(p.tobytes() for p in partes).hex(), txt, count=1, flags=re.M)
    txt = re.sub(r"^    _typelessdata: [0-9a-f]*$", lambda _: "    _typelessdata: " + bytes(m["raw"]).hex(), txt, count=1, flags=re.M)
    it = iter(desc)
    g = lambda v: ("%.7g" % v).replace("e+", "e+")
    def troca(mm):
        fb_, n_, bv_, fv, vc, c, e = next(it)
        return ("  - serializedVersion: 2\n    firstByte: %d\n    indexCount: %d\n    topology: %s\n    baseVertex: %d\n    firstVertex: %d\n"
                "    vertexCount: %d\n    localAABB:\n      m_Center: {x: %s, y: %s, z: %s}\n      m_Extent: {x: %s, y: %s, z: %s}\n") % (
            fb_, n_, mm.group(3), bv_, fv, vc, g(c[0]), g(c[1]), g(c[2]), g(e[0]), g(e[1]), g(e[2]))
    txt2, k = RE_SUB.subn(troca, txt)
    if k != len(desc): raise SystemExit("submalhas não regravadas")
    return txt2

def unity_aberto():
    return "Unity.exe" in subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True).stdout

def gravar(c, t):
    with open(c, "w", encoding="utf-8", newline="\n") as f: f.write(t)

def main():
    modo = sys.argv[1] if len(sys.argv) > 1 else ""
    if modo == "--desfazer":
        reg = json.load(open(REG, encoding="utf-8"))
        for rel, e in reg.items():
            alvo = os.path.join(UNITY, rel); at = md5(open(alvo, "rb").read())
            if at == e["antes"]: print("já está como antes:", rel); continue
            if at != e["depois"]: print("ATENÇÃO: %s mudou depois do T06b (md5 %s) — não desfaço" % (rel, at)); continue
            shutil.copyfile(os.path.join(ANTES, os.path.basename(rel)), alvo); print("desfeito:", rel)
        return
    if modo not in ("--conferir", "--aplicar", "--copia", "--esperado"):
        print(__doc__); return
    raiz = os.path.abspath(sys.argv[2]) if modo == "--copia" else UNITY
    esp = json.load(open(ESP, encoding="utf-8")) if os.path.exists(ESP) else {}
    novos, md5s = {}, {}
    for rel, de, para, nome in ALVOS:
        c = os.path.join(raiz, rel); b0 = open(c, "rb").read(); md5s[rel] = md5(b0)
        m = ler(c); txt, r = calcular(m, de, para, UV_CALCADA if nome.startswith("A") else None, nome.startswith("C")); novos[rel] = txt
        print("%-34s %s\n   md5 %s -> %s | sub%d->sub%d %s%s" % (nome, rel.split("/")[-1], md5(b0), md5(txt.encode()), de, para, r,
              "" if not esp or esp.get(rel) == md5(b0) else "  ** MD5 DE PARTIDA DIFERENTE DO ESPERADO **"))
    if modo == "--esperado":
        json.dump(md5s, open(ESP, "w", encoding="utf-8"), indent=1); print("esperado.json gravado"); return
    if modo == "--conferir": print("(conferir: nada gravado)"); return
    if modo == "--aplicar":
        dono = os.path.join(REPO, "tools", ".trava_unity", "dono.txt")
        if not os.path.exists(dono) or "T06" not in open(dono, encoding="utf-8", errors="ignore").read():
            print("RECUSADO: tools/.trava_unity/dono.txt não existe ou não contém 'T06'"); sys.exit(1)
        if unity_aberto(): print("RECUSADO: Unity.exe aberto — feche o editor"); sys.exit(1)
        dif = [r for r in novos if esp.get(r) != md5s[r]]
        if dif: print("RECUSADO: md5 de partida mudou (alguém mexeu depois da prova):", dif); sys.exit(1)
        os.makedirs(ANTES, exist_ok=True); reg = {}
        for rel, txt in novos.items():
            alvo = os.path.join(UNITY, rel); shutil.copyfile(alvo, os.path.join(ANTES, os.path.basename(rel)))
            gravar(alvo, txt); reg[rel] = {"antes": md5s[rel], "depois": md5(open(alvo, "rb").read())}
        json.dump(reg, open(REG, "w", encoding="utf-8"), indent=1); print("APLICADO. Desfazer: python aplicar.py --desfazer")
    else:
        for rel, txt in novos.items(): gravar(os.path.join(raiz, rel), txt)
        print("gravado na cópia", raiz)

if __name__ == "__main__":
    main()
