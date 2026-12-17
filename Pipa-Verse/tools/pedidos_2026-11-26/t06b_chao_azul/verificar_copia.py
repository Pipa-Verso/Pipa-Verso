"""T06b: confere a cópia gravada pelo aplicar.py --copia com um leitor INDEPENDENTE (cena_chao.ler_malha do T06/T07).
Uso: python verificar_copia.py PASTA_DA_COPIA"""
import sys, os, numpy as np
sys.stdout.reconfigure(encoding="utf-8")
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI)
sys.path.insert(1, os.path.join(AQUI, "..", "t06_t07_chao_duplo"))
import aplicar as A, cena_chao as CC
cop = sys.argv[1]
k = lambda P, T: {tuple(sorted(tuple(np.round(P[v] * 1000).astype(np.int64)) for v in t)) for t in T}
ruim = 0
for rel, de, para, nome in A.ALVOS:
    a = os.path.join(A.UNITY, rel).replace("\\", "/"); b = os.path.join(cop, rel).replace("\\", "/")
    _, p0, s0 = CC.ler_malha(a, "x"); _, p1, s1 = CC.ler_malha(b, "x"); CC._cache_malha.clear()
    sup_esp = k(p0, s0[para]) if nome.startswith("A1") else (k(p0, s0[de]) | k(p0, s0[para]))
    sup_ok = k(p1, s1[para]) == sup_esp
    outros = all(np.array_equal(p0[s0[i]], p1[s1[i]]) for i in range(len(s0)) if i not in (de, para))
    pos_ok = np.array_equal(p0, p1)
    l0 = open(a, encoding="utf-8").read().split("\n"); l1 = open(b, encoding="utf-8").read().split("\n")
    dif = [i for i, (x, y) in enumerate(zip(l0, l1)) if x != y]
    ok = len(s1[de]) == 0 and sup_ok and outros and pos_ok and len(l0) == len(l1)
    ruim += not ok
    print("%-32s %s | azul agora %d tri | destino %d tri | superfície = esperada %s | outras submalhas iguais %s | posições iguais %s | linhas YAML mudadas %d de %d" % (
        nome, "OK" if ok else "FALHA", len(s1[de]), len(s1[para]), sup_ok, outros, pos_ok, len(dif), len(l0)))
print("RESULTADO:", "tudo OK" if not ruim else "%d FALHAS" % ruim)
