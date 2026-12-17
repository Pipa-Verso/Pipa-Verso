# t13 (12/11/2026) — patch pontual em Jogo.cs (MaoDaLinha): o mouse volta a guiar a pipa sem precisar do clique.
# Relê o arquivo do disco na hora, troca só os trechos exatos, preserva BOM/CRLF. "desfazer" = troca de volta.
# Uso: python aplicar.py [desfazer]
import sys, io

ARQ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Jogo.cs"

A1 = """        const float MOUSE_LINHA = 1f / 90f, VOLTA_LINHA = 1.2f, GIRO_BICO = 2.4f;
"""
B1 = """        const float MOUSE_LINHA = 1f / 90f, VOLTA_LINHA = 1.2f, GIRO_BICO = 2.4f;
        /// <summary>12/11/2026 (t13): mouse parado há mais que isto (s), sem clique, no automático = a mão da linha volta ao centro.</summary>
        const float MOUSE_PARADO = 0.15f;
        float mouseParadoT = 99f;
"""

A2 = """            // item 5 (29/10/2026): no piloto automático o mouse só leva a pipa com o clique (puxada) segurado — mexer o mouse
            // sem clicar não tira a pipa do lugar; clicou, ela vai para o lado em que o mouse vai e fica lá ao soltar
            float dxMouse = pipa.automatico && !a.pull ? 0f : entrada.mouseLinhaDX;
            maoLinha = Mathf.Clamp(maoLinha + dxMouse * MOUSE_LINHA, -1f, 1f);
            maoLinha *= Mathf.Exp(-VOLTA_LINHA * dt);
            // item 5 (30/10): no automático, soltou o clique = a mão volta ao centro em ~0,15 s (senão o bico seguia virando ~2 s e o piloto não pegava)
            if (pipa.automatico && !a.pull) maoLinha = Mathf.MoveTowards(maoLinha, 0f, dt * 6f);
"""
B2 = """            // 12/11/2026 (t13, Eduardo: "não tô mais conseguindo mexer a pipa com o mouse, não tá saindo do lugar"): o item 5
            // (29/10) zerava o movimento do mouse sem o clique segurado. Agora o mouse leva a mão da linha SEMPRE, como antes do
            // item 5 (o clique continua sendo a puxada). No automático, mouse parado (MOUSE_PARADO) e sem clique = a mão volta
            // ao centro em ~0,3 s e o piloto segura a pipa no lado novo.
            float dxMouse = entrada.mouseLinhaDX;
            mouseParadoT = Mathf.Abs(dxMouse) > 0.01f ? 0f : mouseParadoT + dt;
            maoLinha = Mathf.Clamp(maoLinha + dxMouse * MOUSE_LINHA, -1f, 1f);
            maoLinha *= Mathf.Exp(-VOLTA_LINHA * dt);
            if (pipa.automatico && !a.pull && mouseParadoT > MOUSE_PARADO) maoLinha = Mathf.MoveTowards(maoLinha, 0f, dt * 3f);
"""


def main():
    desfazer = len(sys.argv) > 1 and sys.argv[1] == "desfazer"
    raw = open(ARQ, "rb").read()
    bom = raw.startswith(b"\xef\xbb\xbf")
    txt = raw.decode("utf-8-sig")
    crlf = "\r\n" in txt
    nl = (lambda s: s.replace("\n", "\r\n")) if crlf else (lambda s: s)
    pares = [(A1, B1), (A2, B2)]
    if desfazer:
        pares = [(b, a) for a, b in pares]
    ja = "MOUSE_PARADO" in txt
    if ja != desfazer:
        print("nada a fazer: ja " + ("aplicado" if ja else "desfeito")); return
    for velho, novo in pares:
        v, n = nl(velho), nl(novo)
        if txt.count(v) != 1:
            print("TRECHO NAO ENCONTRADO (1 vez):", velho.strip().splitlines()[0][:70], "achados", txt.count(v)); sys.exit(2)
        txt = txt.replace(v, n)
    out = txt.encode("utf-8")
    if bom: out = b"\xef\xbb\xbf" + out
    open(ARQ, "wb").write(out)
    print("desfeito" if desfazer else "aplicado", "Jogo.cs")


main()
