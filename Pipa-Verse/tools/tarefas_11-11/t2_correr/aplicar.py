# Aplica SÓ os trechos da tarefa 2 sobre a versão ATUAL de Assets (não sobrescreve arquivos tocados por outros agentes).
# Uso: python aplicar.py  (sai 1 se algum âncora não for encontrada; nada é gravado nesse caso)
import os, shutil, sys, io

T = os.path.dirname(os.path.abspath(__file__))
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
R = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Hud"

def ler(p):
    with open(p, "rb") as f: b = f.read()
    bom = b.startswith(b"\xef\xbb\xbf")
    return b[3:].decode("utf-8") if bom else b.decode("utf-8"), bom

def gravar(p, txt, bom):
    with open(p, "wb") as f: f.write((b"\xef\xbb\xbf" if bom else b"") + txt.encode("utf-8"))

patches = {
    os.path.join(S, "Jogo.cs"): [(
        "            PM_DemoQuadro.End();\n",
        "            PM_DemoQuadro.End();\n            AtualizarDicaCorrer(dt);   // 11/11/2026: dica \"Segure Shift para correr\" (JogoDicaCorrer.cs)\n",
        "AtualizarDicaCorrer(dt)")],
    os.path.join(S, "UI", "HudUI.cs"): [(
        '        static readonly string[] OrdemRodape = { "dialogo", "escolha_historia", "prompt", "hint", "dica", "objetivo", "toast" };\n        readonly RectTransform[] rodape = new RectTransform[7];\n',
        '        // 11/11/2026: "dica_controle" (DicaControle: qual tecla corre etc.) entra na pilha logo acima da dica da pipa (hint)\n        static readonly string[] OrdemRodape = { "dialogo", "escolha_historia", "prompt", "hint", DicaControle.NOME_CARTAO, "dica", "objetivo", "toast" };\n        readonly RectTransform[] rodape = new RectTransform[OrdemRodape.Length];\n',
        "DicaControle.NOME_CARTAO")],
}
# trecho do BalaoCartoon: tirado da cópia preparada
novoBalao, _ = ler(os.path.join(T, "novo", "Scripts", "UI", "BalaoCartoon.cs"))
ini = novoBalao.index("        static readonly Vector3[] cantos")
fim = novoBalao.index("        public void Parcial(string t) {")
patches[os.path.join(S, "UI", "BalaoCartoon.cs")] = [("        public void Parcial(string t) {", novoBalao[ini:fim] + "        public void Parcial(string t) {", "AlgumSobre(RectTransform")]

resultado = {}
for p, lst in patches.items():
    txt, bom = ler(p)
    crlf = "\r\n" in txt
    for antigo, novo, marca in lst:
        if marca in txt: continue          # já aplicado
        a = antigo.replace("\n", "\r\n") if crlf else antigo
        n = novo.replace("\r\n", "\n"); n = n.replace("\n", "\r\n") if crlf else n
        if txt.count(a) != 1: print("ANCORA NAO ENCONTRADA (ou repetida):", p); sys.exit(1)
        txt = txt.replace(a, n)
    resultado[p] = (txt, bom)

for p, (txt, bom) in resultado.items(): gravar(p, txt, bom)
shutil.copy2(os.path.join(T, "novo", "Scripts", "UI", "DicaControle.cs"), os.path.join(S, "UI", "DicaControle.cs"))
shutil.copy2(os.path.join(T, "novo", "Scripts", "JogoDicaCorrer.cs"), os.path.join(S, "JogoDicaCorrer.cs"))
shutil.copy2(os.path.join(T, "novo", "Resources", "Hud", "dicas_controle.json"), os.path.join(R, "dicas_controle.json"))
print("APLICADO")
