TROCAS = [
("""            pipa = new Pipa(vento, Color.white);
""",
"""            pipa = new Pipa(vento, Color.white);
            // 08/12/2026 (Eduardo, vídeo 09.50.59: dando linha e desbicando "ela está rodando, não é pra fazer isso"): a pipa do jogador não
            // roda sozinha com a linha frouxa (autoSpin); quem vira o bico é o mouse
            pipa.autoSpin = false;
"""),
]
