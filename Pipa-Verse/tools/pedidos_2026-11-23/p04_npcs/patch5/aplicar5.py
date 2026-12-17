# -*- coding: utf-8 -*-
"""P04 patch 5 (24/11/2026): "PlayableGraph is invalid" em Personagem.Tocar <- PeladaPES.Andar (580 no Editor-prev.log).
CAUSA: quem assume o esqueleto (ReacaoNpc/RevideNpc/CorpoAtivo/VarredorPraca/CorredorPipa) chama Personagem.Pausar(), que DESTRÓI o
grafo e deixa o Personagem desligado, mas mantém os clipes; quem continua pedindo animação (PeladaPES.Andar a cada quadro) cai em
AnimationClipPlayable.Create com o grafo destruído. Não vem do LodPersonagens (05abbbe7a só põe o grafo em modo manual, com IsValid).
CORREÇÃO NA CAUSA (semântica do Pausar: "outro componente anima este Animator"): Tocar com o Personagem pausado não cria nada e
guarda o pedido; quem religa (enabled = true + Preparar) toca o último pedido; com o Personagem ligado e sem grafo, prepara antes.
Uso: python -I aplicar5.py [--ensaio | --copia DIR]"""
import os, sys, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); NL = chr(10)
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None
A1 = ("        public void Tocar(string nome, float fade = 0.2f, float velocidade = 1f)" + NL +
      "        {" + NL +
      "            var real = Resolver(nome);" + NL +
      "            if (real == null) return;" + NL)
B1 = (A1 +
      "            // 24/11/2026 (P04 patch 5): pausado (Pausar: outro componente anima este esqueleto e o grafo foi destruído) não cria playable" + NL +
      "            // em grafo inválido (\"PlayableGraph is invalid\", PeladaPES.Andar); guarda o pedido para quando religar. Ligado e sem grafo: prepara." + NL +
      "            if (!graph.IsValid())" + NL +
      "            {" + NL +
      "                if (!enabled) { pedidoPausado = nome; return; }" + NL +
      "                Preparar(); if (!graph.IsValid()) return;" + NL +
      "            }" + NL)
A2 = ("            if (!string.IsNullOrEmpty(animacaoInicial)) Tocar(animacaoInicial, 0f);" + NL)
B2 = ("            if (!string.IsNullOrEmpty(animacaoInicial)) Tocar(animacaoInicial, 0f);" + NL +
      "            // 24/11/2026 (P04 patch 5): o último pedido feito enquanto estava pausado vale ao religar" + NL +
      "            if (!string.IsNullOrEmpty(pedidoPausado)) { var pp = pedidoPausado; pedidoPausado = null; Tocar(pp, 0f); }" + NL)
A3 = ("        public bool npcGenies;" + NL)
B3 = (A3 + "        string pedidoPausado;   // 24/11/2026 (P04 patch 5)" + NL)
def main():
    ensaio = "--ensaio" in sys.argv; destino = arg("--copia") or RAIZ
    if destino == RAIZ and not ensaio and not (os.path.isdir(os.path.join(TOOLS, ".trava_unity")) and os.path.isdir(os.path.join(TOOLS, ".trava_codigo"))):
        print("FALHA: exige as travas"); return 1
    p = os.path.join(RAIZ, "Personagem.cs"); pf = os.path.join(destino, "Personagem.cs")
    raw = open(pf if os.path.exists(pf) else p, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"
    t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "pedidoPausado" in t: print("já aplicado: Personagem.cs"); return 0
    for a, b in ((A1, B1), (A2, B2), (A3, B3)):
        n = t.count(a)
        if n != 1: print(f"FALHA Personagem.cs: trecho {n}x: {a[:70]!r}"); return 1
        t = t.replace(a, b)
    print("conferido: Personagem.cs")
    if ensaio: return 0
    if destino == RAIZ: os.makedirs(os.path.join(AQUI, "antes"), exist_ok=True); shutil.copyfile(p, os.path.join(AQUI, "antes", "Personagem.cs"))
    os.makedirs(os.path.dirname(pf), exist_ok=True)
    open(pf, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", pf)
    return 0
if __name__ == "__main__": sys.exit(main())
