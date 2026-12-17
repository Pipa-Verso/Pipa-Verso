# t27: edição mínima (relê do disco na hora, troca só trechos de UMA linha; preserva CRLF/BOM e o que o t32/t33 fizeram):
# noite do CicloDiaNoite.Noturno() + pesos de cor das chaves 20h/21h do ClimaHorario
import sys, io
B = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"

def aplicar(arq, trocas):
    p = B + arq
    cru = io.open(p, "rb").read()
    bom = cru.startswith(b"\xef\xbb\xbf")
    s = io.open(p, encoding="utf-8-sig", newline="").read()
    for velho, novo in trocas:
        if s.count(velho) != 1:
            print("NAO ACHEI (", s.count(velho), ")", arq, velho[:70]); sys.exit(1)
    for velho, novo in trocas:
        s = s.replace(velho, novo)
    io.open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(s)
    print("ok", arq, len(trocas), "trocas")

aplicar("Mundo/CicloDiaNoite.cs", [
    ("amb = new Color(0.55f, 0.65f, 1f), forcaAmb = 1.1f,   // rosto e roupa legíveis longe dos postes (era 0,5; 29/10: 0,32)",
     "amb = new Color(0.72f, 0.8f, 1f), forcaAmb = 0.85f,   // 12/11 (t27, \"de noite tá bugado\": tudo lilás/roxo lavado): azul menos saturado, luminância 0,72→0,66 (era 0,55/0,65/1 ×1,1)"),
    ("reflexo = reflexo0 * 0.25f,",
     "reflexo = reflexo0 * 0.08f,   // 12/11 (t27): o vidro refletia o céu de DIA a 25% e ficava branco estourado à noite"),
    ("posExpo = posExpo0 + 0.3f, temperatura = temperatura0 - 18f",
     "posExpo = posExpo0 + 0.2f, temperatura = temperatura0 - 8f   /* 12/11 (t27): era +0,3 e −18 — o azul forte virava lilás no ACES */"),
])
aplicar("GTA4/Mundo/ClimaHorario.cs", [
    ("ChaveClima.Nova(20f, 255,134,42, 0.3f,", "ChaveClima.Nova(20f, 255,134,42, 0.08f,"),     # 20h/21h já são noite no ciclo (lua): tinta laranja/rosa
    ("ChaveClima.Nova(21f, 250,125,117, 0.2f,", "ChaveClima.Nova(21f, 250,125,117, 0.04f,"),  # do pôr do sol do GTA deixava a lua lilás (t27)
])
