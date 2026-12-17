# -*- coding: utf-8 -*-
"""P07 (24/11 21:15): DESFAZ a 5ª passada (AbrirBracoPuxando): a varredura no Play (15/25/30/35/40°) não levou a roupa a ≤ 1 mm,
então não fica no jogo o que não provou (ordem do coordenador). Volta ao estado de f5f838b54 (pose de empinar com puxadas).
Remove: a linha do Rival que põe o componente, o campo 'abrir', o RaizVisivelParaPose e o arquivo AbrirBracoPuxando.cs (+ .meta).
SÓ com a trava do Unity na mão e fora do Play. Cópia datada em antes/.
"""
import os, sys, shutil, datetime
S = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"
AQUI = os.path.dirname(os.path.abspath(__file__)); ANTES = os.path.join(AQUI, "antes"); C = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
E = {
 "Rival.cs": [
  ("                    if (abrir == null) { abrir = model.GetComponent<AbrirBracoPuxando>() ?? model.gameObject.AddComponent<AbrirBracoPuxando>(); abrir.bot = this; }   // 24/11 (P07): axila aberta puxando\n", ""),
  ("        Pipa desenroscando;\n        AbrirBracoPuxando abrir;\n", "        Pipa desenroscando;\n")],
 "EmpinarComoJogador.cs": [
  ("        /// <summary>24/11 (P07): o corpo visível que a pose calculada move (AbrirBracoPuxando abre o braço dele).</summary>\n        internal Transform RaizVisivelParaPose => RaizVisivel();\n\n", "")],
}
erros = []; novos = {}
for arq, lst in E.items():
    raw = open(S + arq, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", "\n")
    for v, n in lst:
        if t.count(v) != 1: erros.append(f"{arq}: {t.count(v)}x {v[:60]!r}"); continue
        t = t.replace(v, n)
    novos[arq] = (t.replace("\n", "\r\n") if crlf else t, bom)
if erros: print("NADA GRAVADO:", erros); sys.exit(1)
for arq, (t, bom) in novos.items():
    shutil.copy2(S + arq, os.path.join(ANTES, arq.replace(".cs", f"_antes_desfazer_{C}.cs")))
    open(S + arq, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t); print("ok", arq)
for f in ("AbrirBracoPuxando.cs", "AbrirBracoPuxando.cs.meta"):
    if os.path.exists(S + f): shutil.copy2(S + f, os.path.join(ANTES, f.replace(".cs", f"_apagado_{C}.cs"))); os.remove(S + f); print("apagado", f)
