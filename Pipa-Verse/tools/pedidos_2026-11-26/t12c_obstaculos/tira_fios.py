# T12c (26/11, sem Unity): tira do Resources/obstaculos_pipa.bytes (PVOB1) as linhas de fio dos 315 cabos APAGADOS hoje da
# ReeloCity.unity (T12: 240 Fios_RE + 58 Ramal_RE; T12b: 17 Fios_LN/Ramal_LN/Fios_RE). Casa pelas pontas: uma linha sai se as
# DUAS extremidades ficam a <= TOL das DUAS pontas do cabo (em qualquer ordem). Postes não mudam. Saída: obstaculos_pipa_T12.bytes.
import re, sys, pickle, struct, hashlib, numpy as np
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/"
FONTE = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/obstaculos_pipa.bytes"
SAIDA = AQUI + "t12c_obstaculos/obstaculos_pipa_T12.bytes"
TOL = 0.5   # m, pedida pelo coordenador (regra 1: as 2 pontas da linha a <= TOL das 2 pontas do cabo)
# Regra 2 (fios irmãos da mesma cruzeta): cada vão Fios_* tem até 3 fios paralelos a 0,85 m um do outro, e pontas.pkl guarda a ponta
# do fio da EXTREMIDADE (vértices a 0,15 m do extremo do eixo), não a do meio. Com só a regra 1 casa 1 fio por vão e os outros 2
# ficavam no arquivo (pipa presa em fio apagado). Nem sempre é o mesmo fio nas duas pontas (cabo em diagonal: o extremo do eixo cai
# num fio de um lado e no outro fio do outro lado). Linha irmã: cada ponta a <= CRUZ da ponta do seu lado do cabo = linha que liga as
# cruzetas dos MESMOS 2 postes. Proteção: linha que casaria assim também com um cabo que FICA não sai (ambígua).
CRUZ = 2.5  # m (3 fios = 1,70 m de cruzeta + 0,85 m de troca de fio na ponta, com folga de ~0)
def ler(p):   # mesmo leitor do obstaculos_disco.py (P05)
    b = open(p, "rb").read(); assert b[:5] == b"PVOB1"; o = 5
    n = struct.unpack_from("<i", b, o)[0]; o += 4; postes = []
    for _ in range(n): postes.append(struct.unpack_from("<5f", b, o)); o += 20
    n = struct.unpack_from("<i", b, o)[0]; o += 4; fios = []
    for _ in range(n):
        k = struct.unpack_from("<i", b, o)[0]; o += 4; fios.append(np.array(struct.unpack_from(f"<{3*k}f", b, o)).reshape(k, 3)); o += 12 * k
    assert o == len(b), "sobra no fim do arquivo"
    return postes, fios
def gravar(p, postes, fios):   # mesmo gravador do obstaculos_disco.py; os bytes de cada poste/linha que fica são relidos iguais
    with open(p, "wb") as f:
        f.write(b"PVOB1"); f.write(struct.pack("<i", len(postes)))
        for q in postes: f.write(struct.pack("<5f", *q))
        f.write(struct.pack("<i", len(fios)))
        for l in fios: f.write(struct.pack("<i", len(l))); f.write(struct.pack(f"<{3*len(l)}f", *np.asarray(l, float).ravel()))
# ---- nomes apagados (só as linhas "apaga" dos dois logs de aplicação de 26/11)
apagados = []
for log in ("t02_t12_fios/t12_aplicar.txt", "t12b_fios_mapa/t12b_aplicar.txt"):
    for l in open(AQUI + log, encoding="utf-8"):
        m = re.match(r"^\s+apaga \S*/(\S+) \(", l)
        if m: apagados.append((m.group(1), log.split("/")[0]))
nomes = [n for n, _ in apagados]; assert len(set(nomes)) == len(nomes), "nome repetido"
# ---- pontas: pontas.pkl guarda (Unity X, Unity Z, Unity Y) -> volta para (x, y, z) do Unity, que é o do .bytes
P = pickle.load(open(AQUI + "t12b_fios_mapa/pontas.pkl", "rb"))
uni = lambda v: np.array([v[0], v[2], v[1]], float)
sem_pontas = [n for n in nomes if n not in P]
cab = {n: (uni(P[n]["A"]), uni(P[n]["B"])) for n in nomes if n in P}
todos = {n: (uni(v["A"]), uni(v["B"])) for n, v in P.items()}   # para ver se uma linha tirada também casaria com cabo que FICA
postes, fios = ler(FONTE)
E0 = np.array([l[0] for l in fios]); E1 = np.array([l[-1] for l in fios])
def casa(A, B):   # índices das linhas cujas 2 pontas ficam a <= TOL de A e B (qualquer ordem) + a pior distância
    d1 = np.maximum(np.linalg.norm(E0 - A, axis=1), np.linalg.norm(E1 - B, axis=1))
    d2 = np.maximum(np.linalg.norm(E0 - B, axis=1), np.linalg.norm(E1 - A, axis=1))
    d = np.minimum(d1, d2); return np.nonzero(d <= TOL)[0], d
def irmas(A, B):   # regra 2: linhas presas nas cruzetas dos mesmos 2 postes (cada ponta a <= CRUZ da ponta do seu lado)
    ok = np.zeros(len(E0), bool)
    for X, Y in ((E0, E1), (E1, E0)):
        oA, oB = X - A, Y - B
        ok |= (np.linalg.norm(oA, axis=1) <= CRUZ) & (np.linalg.norm(oB, axis=1) <= CRUZ)
    return set(np.nonzero(ok)[0].tolist())
tira = {}; por_cabo = {}; sem_linha = []; r1 = set()
for n, (A, B) in cab.items():
    idx, d = casa(A, B); r1 |= set(idx.tolist()); todas = set(idx.tolist()) | irmas(A, B)
    por_cabo[n] = (len(idx), float(d.min()), float(np.linalg.norm(A - B)), len(todas))
    if not todas: sem_linha.append(n)
    for i in todas: tira.setdefault(int(i), []).append(n)
# linha tirada que também casaria com um cabo que NÃO foi apagado (ambígua) -> fica (não tirar fio que ainda existe)
ambiguas = {}
ficam = {n: v for n, v in todos.items() if n not in cab}
for n, (A, B) in ficam.items():
    for i in set(casa(A, B)[0].tolist()) | irmas(A, B):
        if int(i) in tira: ambiguas.setdefault(int(i), []).append(n)
for i in ambiguas: tira.pop(i)
novos = [l for i, l in enumerate(fios) if i not in tira]
gravar(SAIDA, postes, novos)
p2, f2 = ler(SAIDA)
assert len(p2) == len(postes) and all(np.allclose(a, b) for a, b in zip(p2, postes))
assert len(f2) == len(fios) - len(tira)
md5 = lambda p: hashlib.md5(open(p, "rb").read()).hexdigest()
print(f"fonte {FONTE}\n  md5 {md5(FONTE)} | postes {len(postes)} | linhas de fio {len(fios)}")
print(f"cabos apagados: {len(nomes)} (T12 {sum(1 for _, t in apagados if t.startswith('t02'))}, T12b {sum(1 for _, t in apagados if t.startswith('t12b'))}); sem pontas no pontas.pkl: {len(sem_pontas)} {sem_pontas}")
print(f"tolerância: as 2 pontas da linha a <= {TOL} m das 2 pontas do cabo (qualquer ordem)")
print(f"regra 2 (fios irmãos da cruzeta): cada ponta da linha a <= {CRUZ} m da ponta do cabo do seu lado (qualquer ordem)")
print(f"linhas casadas: regra 1 = {len(r1)} | regra 1+2 = {len(tira) + len(ambiguas)} | ambíguas (casam também com cabo que FICA, mantidas): {len(ambiguas)}")
print(f"cabos com linha casada: regra 1 = {sum(1 for v in por_cabo.values() if v[0])} | regra 1+2 = {len(cab) - len(sem_linha)} de {len(cab)} com pontas")
print(f"LINHAS: antes {len(fios)} | tiradas {len(tira)} | depois {len(f2)} | postes {len(postes)} -> {len(p2)} (iguais)")
print(f"saída {SAIDA}\n  md5 {md5(SAIDA)} | {len(open(SAIDA,'rb').read())} bytes")
k = [v[3] for v in por_cabo.values()]; print("linhas tiradas por cabo (regra 1+2): {nº linhas: nº cabos}", {x: k.count(x) for x in sorted(set(k))})
dup = sum(1 for v in tira.values() if len(v) > 1); print(f"linhas casadas com 2+ cabos apagados (contadas 1 vez): {dup}")
for i, ns in sorted(ambiguas.items()): print(f"  AMBÍGUA linha {i}: fica por casar com cabo que existe {ns}")
print(f"\ncabos apagados SEM linha casada ({len(sem_linha)}): nome | menor 'pior ponta' (m) | comprimento entre pontas (m)")
for n in sorted(sem_linha): print(f"  {n} | {por_cabo[n][1]:.2f} | {por_cabo[n][2]:.1f}")
print("\ncabos apagados COM linha casada: nome | linhas | pior ponta (m)")
for n in sorted(por_cabo):
    if por_cabo[n][0]: print(f"  {n} | {por_cabo[n][0]} | {por_cabo[n][1]:.3f}")
