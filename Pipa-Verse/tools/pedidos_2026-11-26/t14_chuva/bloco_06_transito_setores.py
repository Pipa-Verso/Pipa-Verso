# -*- coding: utf-8 -*-
# T14 bloco 6 — trânsito (fatores de clima escritos só pelo ChuvaTransito), setores (chão molhado, poças) e comentários que
# citavam scripts apagados. Listas de nomes do CidadeSetoresCenas NÃO mudam (também servem a ChaoAlcancavel/CAM-04/lojas;
# mudar exigiria regerar os setores) — só o texto que citava a chuva.

TC = S + "Trafego/TrafegoCidade.cs"
T(TC, """        /// <summary>Chuva etapa 4 (ChuvaTransito): limite de velocidade dos trechos × isto (1 seco, ~0,82 na tempestade) e folga ao
        /// carro da frente (3 m + 1,2 s × v) × isto (1 seco, ~1,6 na tempestade).</summary>
        public static float FatorVelocidadeClima = 1f, FatorDistanciaClima = 1f;
""", "")
T(TC, """            float VmaxDe(TrafegoCidade.Trecho t) => (t.conexao ? t.vmax * fCurva : t.vmax) * TrafegoCidade.FatorVelocidadeClima;   // chuva etapa 4""",
"""            float VmaxDe(TrafegoCidade.Trecho t) => t.conexao ? t.vmax * fCurva : t.vmax;""")
T(TC, """(3f + 1.2f * v) * TrafegoCidade.FatorDistanciaClima - (o.Travado ? 4f : 0f);""", """(3f + 1.2f * v) - (o.Travado ? 4f : 0f);""")
T(TC, """(mesmoSentido ? (3f + 1.2f * v) * TrafegoCidade.FatorDistanciaClima : 2f)""", """(mesmoSentido ? (3f + 1.2f * v) : 2f)""")

SS = S + "Mundo/StreamingSetores.cs"
T(SS, """        /// Ganchos da entrada/saída de uma cena de setor: chão molhado (ChuvaChao), sombras pequenas da qualidade atual, corte por""",
"""        /// Ganchos da entrada/saída de uma cena de setor: sombras pequenas da qualidade atual, corte por""")
T(SS, """                if (c.nivel == 0) PipaVerse.GTA4.ChuvaChao.Registrar(c.renderers, true);
""", "")
T(SS, """                if (c.nivel == 0) PipaVerse.GTA4.ChuvaChao.Registrar(c.renderers, false);
""", "")

CS = S + "Mundo/ColisorSetor.cs"
T(CS, """        /// <summary>ChuvaPocas: o Renderer do colisor (ou do pai) era chão de rua/calçada (ChuvaChao.EhChaoDeRua).</summary>
        public bool chaoDeRua;
""", "")
T(CS, """            m.chaoDeRua = GTA4.ChuvaPocas.ChaoDeRuaDoColisor(original);
""", "")

DS = S + "Mundo/DadosSetoresCidade.cs"
T(DS, """    /// ChuvaGotas, paredes/porta da Casa_G131 do Prólogo,""", """    /// vitrine, paredes/porta da Casa_G131 do Prólogo,""")
CC = S + "Mundo/CargaCidade.cs"
T(CC, """e ninguém os procura no começo (ChuvaAnimais lista de 5 em 5 s)""", """e ninguém os procura no começo""")
EJ = S + "EmpinarComoJogador.cs"
T(EJ, """do esqueleto Genies do Blender (o mesmo número do ChuvaNoNpc).</summary>""", """do esqueleto Genies do Blender.</summary>""")
T(EJ, """pode ter pegado a vez): mesmo método do ChuvaNoNpc""", """pode ter pegado a vez)""")
T(EJ, """do esqueleto do Blender (mesma medida do ChuvaNoNpc).</summary>""", """do esqueleto do Blender.</summary>""")
CE = P + "Editor/Cidade/CidadeSetoresCenas.cs"
T(CE, """(só pelo nome do colisor, que fica: ChaoAlcancavel, AbrigosChuva, ChuvaClima; CAM-04 pela ColisorSetor),""",
"""(só pelo nome do colisor, que fica: ChaoAlcancavel; CAM-04 pela ColisorSetor),""")
T(CE, """PF_Shop_/PF_loja_ (ChuvaGotas acha a raiz da loja).""", """PF_Shop_/PF_loja_ (raiz da loja).""")
T(CE, """        /// coberturas (AbrigosChuva.Toldos varre os colisores na partida).""", """        /// coberturas.""")
