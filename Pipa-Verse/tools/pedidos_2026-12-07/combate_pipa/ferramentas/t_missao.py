TROCAS = [
("""                kite.cerol = AjustesCorteLinha.Atual.cerolCrianca;
""","""                kite.cerol = AjustesCorteLinha.Atual.cerolCrianca;
                // 07/12/2026 (reformulação do combate, item 6; decisão do Eduardo 07/12): nível da linha e ritmo de puxada fixos por
                // criança (pelo nome, nada sorteado na hora): bairros e praça 1–3, Arena 3–6; puxadas entre mín. e máx. por segundo
                {
                    var ajc = AjustesCorteLinha.Atual;
                    uint h = 2166136261u; foreach (char ch in nome) h = (h ^ ch) * 16777619u;
                    bool arena = grupo == GRUPO_ARENA;
                    int nMin = arena ? ajc.nivelArenaMin : ajc.nivelCriancaMin, nMax = arena ? ajc.nivelArenaMax : ajc.nivelCriancaMax;
                    kite.nivelLinha = Mathf.Clamp(nMin + (int)(h % (uint)Mathf.Max(1, nMax - nMin + 1)), 1, 10);
                    kite.frequenciaPuxoes = Mathf.Lerp(ajc.puxadaCriancaMin, ajc.puxadaCriancaMax, ((h >> 8) & 1023u) / 1023f);
                }
"""),
]
