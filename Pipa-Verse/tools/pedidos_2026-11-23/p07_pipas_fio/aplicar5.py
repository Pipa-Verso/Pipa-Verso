# -*- coding: utf-8 -*-
"""P07, 5ª passada (24/11 18:40), fora do Unity; aplicar SÓ com a trava do Unity na mão e fora do Play.
 (b) roupa na axila: AbrirBracoPuxando.cs (novo, 1 MonoBehaviour) gira cada braço em volta do eixo ombro→punho enquanto a criança
     puxa a pipa do fio: o cotovelo sai, a axila abre, a mão e a pegada ficam iguais. Rival põe o componente na criança.
Uso: python aplicar5.py [--seco]
"""
import os, sys, shutil, datetime
S = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"
AQUI = os.path.dirname(os.path.abspath(__file__)); ANTES = os.path.join(AQUI, "antes")
SECO = "--seco" in sys.argv; CARIMBO = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
E = {}
def ed(a, v, n): E.setdefault(a, []).append((v, n))

ed("EmpinarComoJogador.cs",
"        Transform RaizVisivel()\n",
"        /// <summary>24/11 (P07): o corpo visível que a pose calculada move (AbrirBracoPuxando abre o braço dele).</summary>\n        internal Transform RaizVisivelParaPose => RaizVisivel();\n\n        Transform RaizVisivel()\n")
ed("Rival.cs",
"                    controls.pull = true;\n",
"                    controls.pull = true;\n                    if (abrir == null) { abrir = model.GetComponent<AbrirBracoPuxando>() ?? model.gameObject.AddComponent<AbrirBracoPuxando>(); abrir.bot = this; }   // 24/11 (P07): axila aberta puxando\n")
ed("Rival.cs",
"        Pipa desenroscando;\n",
"        Pipa desenroscando;\n        AbrirBracoPuxando abrir;\n")
# 24/11 19:10: o salto da cópia presa para o fio desenhado (até 1,2 m) foi TIRADO: com o obstaculos_pipa.bytes novo do P05
# (obstáculo × fio visível ≤ 1,7 cm nos 5.103 cabos) ele seria remendo; o gancho já cai no fio.

def main():
    os.makedirs(ANTES, exist_ok=True); erros = []; novos = {}
    for arq, lst in E.items():
        cam = S + arq; raw = open(cam, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"
        txt = raw.decode("utf-8-sig"); crlf = "\r\n" in txt; t = txt.replace("\r\n", "\n")
        for v, n in lst:
            c = t.count(v)
            if c != 1: erros.append(f"{arq}: ancora {c}x: {v[:80]!r}"); continue
            t = t.replace(v, n)
        if crlf: t = t.replace("\n", "\r\n")
        novos[arq] = (cam, t, bom)
    if erros: print("NADA GRAVADO:\n" + "\n".join(erros)); sys.exit(1)
    for arq, (cam, t, bom) in novos.items():
        dst = os.path.join(ANTES, os.path.basename(arq).replace(".cs", f"_antes_aplicar5_{CARIMBO}.cs"))
        if not SECO:
            shutil.copy2(cam, dst)
            with open(cam, "w", encoding="utf-8-sig" if bom else "utf-8", newline="") as f: f.write(t)
        print(("[seco] " if SECO else "") + f"ok {arq} ({len(E[arq])})")
    novo = S + "AbrirBracoPuxando.cs"
    if not SECO and not os.path.exists(novo): shutil.copy2(os.path.join(AQUI, "novo", "AbrirBracoPuxando.cs"), novo); print("novo: AbrirBracoPuxando.cs")

if __name__ == "__main__": main()
