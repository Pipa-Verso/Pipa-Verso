TROCAS = [
("""                {
                    var ajc = AjustesCorteLinha.Atual;
                    uint h = 2166136261u; foreach (char ch in nome) h = (h ^ ch) * 16777619u;
                    bool arena = grupo == GRUPO_ARENA;
                    int nMin = arena ? ajc.nivelArenaMin : ajc.nivelCriancaMin, nMax = arena ? ajc.nivelArenaMax : ajc.nivelCriancaMax;
                    kite.nivelLinha = Mathf.Clamp(nMin + (int)(h % (uint)Mathf.Max(1, nMax - nMin + 1)), 1, 10);
                    kite.frequenciaPuxoes = Mathf.Lerp(ajc.puxadaCriancaMin, ajc.puxadaCriancaMax, ((h >> 8) & 1023u) / 1023f);
                }""","""                {
                    var ajc = AjustesCorteLinha.Atual;
                    bool arena = grupo == GRUPO_ARENA;
                    kite.NivelERitmoDoNome(nome, arena ? ajc.nivelArenaMin : ajc.nivelCriancaMin, arena ? ajc.nivelArenaMax : ajc.nivelCriancaMax,
                        ajc.puxadaCriancaMin, ajc.puxadaCriancaMax);
                }"""),
]
