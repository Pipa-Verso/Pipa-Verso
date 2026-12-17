# -*- coding: utf-8 -*-
# T26 b29 — prova FORA do Unity, em cópia NOVA (nada é gravado no projeto):
#   1. t26_teste.cs ATUAL (com o laço) + lote (b20) + fotos (b23) + contato (b29): --conferir e --aplicar de cada um numa cópia;
#      depois --desfazer na ordem inversa e o md5 volta ao de agora.
#   2. Assembly-CSharp do projeto (lista do Unity em Library/Bee + .cs novos do disco): 0 erros.
#   3. contra esse Assembly-CSharp: o teste com os 3 patches: 0 erros.
# Recusa com tools/.PARAR_MEMORIA.      python compilar.py   -> compilacao.txt
import os, sys, io, shutil, tempfile, datetime
PP = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-22\t26_pipa_parede"; AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(PP, "b19"))
import provar as P
if os.path.exists(P.PARAR): print("RECUSADO: .PARAR_MEMORIA"); sys.exit(4)
L = P.L; confere = P.confere; md5 = P.md5; T = "t26_teste.cs"
LOTE = os.path.join(PP, "b20", "lote.py"); FOTOS = os.path.join(PP, "b23_fotos", "fotos.py"); CON = os.path.join(AQUI, "contato.py")
TESTE = os.path.join(P.RAIZ, r"tools\ue\rs\t26_teste.cs"); MD5_TESTE = "d35f157f31c65a0fb646fc325f1b2ffa"
L("T26 b29 — compilação em cópia, %s" % datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"))
confere(md5(TESTE) == MD5_TESTE, "tools/ue/rs/t26_teste.cs md5 %s (o com o laço: %s)" % (md5(TESTE), MD5_TESTE))
for rel in (r"Assets\PipaVerse\Scripts\Pipa.cs", r"Assets\PipaVerse\Scripts\PipaParede.cs", r"Assets\PipaVerse\Scripts\CaudaFisica.cs", r"Assets\PipaVerse\Scripts\EscadasMao.cs"):
    L("  (só leitura) %s md5 %s" % (rel, md5(os.path.join(P.P, rel))))
c = tempfile.mkdtemp(prefix="t26_b29_"); shutil.copyfile(TESTE, os.path.join(c, T)); L("cópia em %s" % c)

L(""); L("1. TESTE: lote -> fotos -> contato na cópia")
passos = []
for nome, s in (("lote", LOTE), ("fotos", FOTOS), ("contato", CON)):
    k, ok = P.py(s, "--conferir", "--copia", c); r, o = P.py(s, "--aplicar", "--copia", c); passos.append((nome, s))
    confere(k == 0 and r == 0, "%s: conferir %d, aplicar %d; teste %s" % (nome, k, r, md5(os.path.join(c, T))))
    if k != 0 or r != 0: L("        " + (ok + " | " + o)[:900])
aplicado = os.path.join(c, "t26_teste_com_lote_fotos_contato.cs"); shutil.copyfile(os.path.join(c, T), aplicado)
r, o = P.py(CON, "--aplicar", "--copia", c); confere(r == 3, "contato: aplicar de novo por cima RECUSADO (código %d)" % r)
r, o = P.py(CON, "--copia", c); confere(r == 2, "contato: sem modo não grava (código %d)" % r)
for nome, s in reversed(passos):
    r, o = P.py(s, "--desfazer", "--copia", c); confere(r == 0, "desfazer %s: %d; teste %s" % (nome, r, md5(os.path.join(c, T))))
confere(md5(os.path.join(c, T)) == md5(TESTE), "teste de volta ao de agora: md5 %s" % md5(os.path.join(c, T)))

L(""); L("2. Assembly-CSharp do projeto")
jogo = P.base("Assembly-CSharp.rsp", "Assembly-CSharp.dll", c, {})
tem = {l.strip('"').replace("\\", "/").lower() for l in jogo if l.endswith('.cs"')}; novos = 0
for d_, _, fs_ in os.walk(P.SCR):
    if "/editor/" in (d_.replace("\\", "/") + "/").lower(): continue
    for f_ in fs_:
        rel = os.path.relpath(os.path.join(d_, f_), P.P).replace("\\", "/")
        if f_.endswith(".cs") and rel.lower() not in tem: jogo.append('"%s"' % rel); novos += 1
L("  Assembly-CSharp: %d arquivos .cs (%d do disco que a lista do Unity ainda não tinha)" % (sum(1 for l in jogo if l.endswith('.cs"')), novos))
if P.csc("Assembly-CSharp", jogo, c) == 0:
    L(""); L("3. o teste com os 3 patches (script de Editor) contra esse Assembly-CSharp")
    ed = P.base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
    ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and "Assembly-CSharp.ref.dll" not in l and "Assembly-CSharp.dll" not in l and not l.startswith("-out:")]
    ed += ['-r:"%s"' % os.path.join(c, "Assembly-CSharp.dll")]
    P.csc(os.path.splitext(os.path.basename(aplicado))[0], ed + ['-out:"%s"' % os.path.join(c, "ed_0.dll"), '"%s"' % aplicado], c)
L(""); L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
io.open(os.path.join(AQUI, "compilacao.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
sys.exit(1 if P.RUIM[0] else 0)
