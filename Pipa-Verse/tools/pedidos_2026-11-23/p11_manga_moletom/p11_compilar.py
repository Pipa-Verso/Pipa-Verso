# -*- coding: utf-8 -*-
# P11 — COMPILAÇÃO A SECO de tools/ue/rs/p11_quadros.cs, fora do Unity, em pasta temporária: nada é gravado no projeto.
# O script só usa UnityEngine/UnityEditor (nenhum tipo do jogo), então compila sozinho com as referências do
# Assembly-CSharp-Editor (lista do Unity em Library/Bee), sem recompilar o Assembly-CSharp (leve: segundos, pouca memória).
# Usa as funções do T26 b19/provar.py (csc do editor 6000.3.25f1). Recusa com tools/.PARAR_MEMORIA. Grava compilacao_p11_quadros.txt.
import os, sys, io, datetime, tempfile
AQUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-22\t26_pipa_parede\b19")
import provar as P
if os.path.exists(P.PARAR): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
S = r"D:\Pipa Verse\Pipa-Verse\tools\ue\rs\p11_quadros.cs"
P.L("P11 — compilação a seco de p11_quadros.cs em %s; md5 %s" % (datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"), P.md5(S)))
c = tempfile.mkdtemp(prefix="p11_seco_")
ed = P.base("Assembly-CSharp-Editor.rsp", "x.dll", c, {})
ed = [l for l in ed if not (l.startswith('"') and l.endswith('.cs"')) and "Assembly-CSharp.ref.dll" not in l and "Assembly-CSharp.dll" not in l and not l.startswith("-out:")]
P.csc("p11_quadros.cs", ed + ['-out:"%s"' % os.path.join(c, "p11_quadros.dll"), '"%s"' % S], c)
P.L("RESULTADO: %s" % ("TUDO OK" if P.RUIM[0] == 0 else "%d FALHA(S)" % P.RUIM[0]))
io.open(os.path.join(AQUI, "compilacao_p11_quadros.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(P.SAI) + "\n")
sys.exit(1 if P.RUIM[0] else 0)
