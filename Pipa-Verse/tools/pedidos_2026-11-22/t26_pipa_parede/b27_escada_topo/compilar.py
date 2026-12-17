# -*- coding: utf-8 -*-
# T26 b27 — prova FORA do Unity, em cópias novas (nada é gravado no projeto):
#   1. t26_teste.cs ATUAL (com o laço) + lote (b20) + fotos (b23) + mirado (b27): --conferir e --aplicar de cada um numa cópia;
#      depois --desfazer na ordem inversa e o md5 volta ao de agora.
#   2. aplicar_ignorar.py numa cópia (--conferir, --aplicar, --desfazer).
#   3. Assembly-CSharp do projeto (lista do Unity em Library/Bee + .cs novos do disco) COM o IgnorarJogador.cs: 0 erros.
#   4. contra esse Assembly-CSharp: o teste com os 3 patches, t26_escada_topo.cs / _aplicar / _desfazer e t26_escada_subida.cs.
# Recusa com tools/.PARAR_MEMORIA.      python compilar.py   -> compilacao.txt
import os, sys, io, shutil, tempfile, datetime
PP = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-22\t26_pipa_parede"; AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(PP, "b19"))
import provar as P
if os.path.exists(P.PARAR): print("RECUSADO: .PARAR_MEMORIA"); sys.exit(4)
L = P.L; confere = P.confere; md5 = P.md5; T = "t26_teste.cs"
LOTE = os.path.join(PP, "b20", "lote.py"); FOTOS = os.path.join(PP, "b23_fotos", "fotos.py"); MIR = os.path.join(AQUI, "mirado.py"); IGN = os.path.join(AQUI, "aplicar_ignorar.py")
TESTE = os.path.join(P.RAIZ, r"tools\ue\rs\t26_teste.cs"); MD5_TESTE = "d35f157f31c65a0fb646fc325f1b2ffa"
ESP = {r"Assets\PipaVerse\Scripts\Pipa.cs": "04a0b93b36377762f09a7291d2254589", r"Assets\PipaVerse\Scripts\PipaParede.cs": "37c93f2bf18241a9fbf57058715fc782",
       r"Assets\PipaVerse\Scripts\CaudaFisica.cs": "f93e3085d8fc8dc0fdf36a1a0d1e83a5"}
L("T26 b27 — compilação em cópia, %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
confere(md5(TESTE) == MD5_TESTE, "tools/ue/rs/t26_teste.cs md5 %s (o com o laço: %s)" % (md5(TESTE), MD5_TESTE))
for rel, m in sorted(ESP.items()): confere(md5(os.path.join(P.P, rel)) == m, "%s md5 %s" % (rel, md5(os.path.join(P.P, rel))))
c = tempfile.mkdtemp(prefix="t26_b27_"); shutil.copyfile(TESTE, os.path.join(c, T)); L("cópia em %s" % c)

L(""); L("1. TESTE: lote -> fotos -> mirado na cópia")
passos = []
for nome, s in (("lote", LOTE), ("fotos", FOTOS), ("mirado", MIR)):
    k, ok = P.py(s, "--conferir", "--copia", c); r, o = P.py(s, "--aplicar", "--copia", c); passos.append((nome, s))
    confere(k == 0 and r == 0, "%s: conferir %d, aplicar %d; teste %s" % (nome, k, r, md5(os.path.join(c, T))))
    if k != 0 or r != 0: L("        " + (ok + " | " + o)[:900])
aplicado = os.path.join(c, "t26_teste_com_lote_fotos_mirado.cs"); shutil.copyfile(os.path.join(c, T), aplicado)
for nome, s in reversed(passos):
    r, o = P.py(s, "--desfazer", "--copia", c); confere(r == 0, "desfazer %s: %d; teste %s" % (nome, r, md5(os.path.join(c, T))))
confere(md5(os.path.join(c, T)) == md5(TESTE), "teste de volta ao de agora: md5 %s" % md5(os.path.join(c, T)))

L(""); L("2. aplicar_ignorar.py na cópia")
ci = os.path.join(c, "ign"); os.makedirs(ci)
k, o1 = P.py(IGN, "--conferir", "--copia", ci); r, o2 = P.py(IGN, "--aplicar", "--copia", ci)
tem = os.path.exists(os.path.join(ci, "IgnorarJogador.cs")) and os.path.exists(os.path.join(ci, "IgnorarJogador.cs.meta"))
confere(k == 0 and r == 0 and tem, "conferir %d, aplicar %d, .cs e .meta gravados: %s" % (k, r, tem))
os.makedirs(os.path.join(ci, "cenas")); io.open(os.path.join(ci, "cenas", "Perto_x.unity"), "w").write("guid: 70ef49fc614cc94a6b10e15316f46cfe\n")
r, o = P.py(IGN, "--desfazer", "--copia", ci); confere(r == 3 and os.path.exists(os.path.join(ci, "IgnorarJogador.cs")), "desfazer RECUSADO com uma cena usando o guid (código %d)" % r)
io.open(os.path.join(ci, "cenas", "Perto_x.unity"), "w").write("sem\n")
r, o = P.py(IGN, "--desfazer", "--copia", ci)
confere(r == 0 and not os.path.exists(os.path.join(ci, "IgnorarJogador.cs")) and not os.path.exists(os.path.join(ci, "IgnorarJogador.cs.meta")), "desfazer sem cena usando: %d, .cs e .meta apagados" % r)
r, o = P.py(IGN, "--copia", ci); confere(r == 2, "sem modo: não grava (código %d)" % r)

L(""); L("3. Assembly-CSharp com o IgnorarJogador.cs")
jogo = P.base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, {})
tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}; novos = 0
for d_, _, fs_ in os.walk(P.SCR):
    if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
    for f_ in fs_:
        rel = os.path.relpath(os.path.join(d_, f_), P.P).replace("\\", "/")
        if f_.endswith(".cs") and rel.lower() not in tem: jogo.append('"%s"' % rel); novos += 1
jogo.append('"%s"' % os.path.join(AQUI, "IgnorarJogador.cs"))
L("  Assembly-CSharp: %d arquivos .cs (%d do disco que a lista do Unity ainda não tinha, + IgnorarJogador.cs)" % (sum(1 for l in jogo if l.endswith('.cs"')), novos))
if P.csc("Assembly-CSharp_com_IgnorarJogador", jogo, c) == 0:
    L(""); L("4. scripts de Editor contra esse Assembly-CSharp")
    ed = P.base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
    ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and "Assembly-CSharp.ref.dll" not in l and "Assembly-CSharp.dll" not in l and not l.startswith("-out:")]
    ed += ['-r:"%s"' % os.path.join(c, "Assembly-CSharp.dll")]
    for i, arq in enumerate([aplicado] + [os.path.join(AQUI, n) for n in ("t26_escada_topo.cs", "t26_escada_topo_aplicar.cs", "t26_escada_topo_desfazer.cs", "t26_escada_subida.cs")]):
        P.csc(os.path.splitext(os.path.basename(arq))[0], ed + ['-out:"%s"' % os.path.join(c, "ed_%d.dll" % i), '"%s"' % arq], c)
L(""); L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
sys.exit(1 if P.RUIM[0] else 0)
