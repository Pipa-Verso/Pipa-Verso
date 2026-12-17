# -*- coding: utf-8 -*-
# T14 bloco 5 — NPCs (NpcsGenies, DiretorPopulacao, AmbienteNpc, RitmoAmbiente), pegadas e aderência dos carros.

NG = S + "Avatar/NpcsGenies.cs"
T(NG, """    /// pelada, corpo ativo da briga, chuva) ficam sempre montados: esses sistemas guardam ossos/malhas do avatar e não remontam.""",
"""    /// pelada, corpo ativo da briga) ficam sempre montados: esses sistemas guardam ossos/malhas do avatar e não remontam.""")
T(NG, """              || go.TryGetComponent<PipaVerse.GTA4.CorpoAtivo>(out _) || go.TryGetComponent<PipaVerse.GTA4.ChuvaNoNpc>(out _));

        /// <summary>
        /// Uma passada""", """              || go.TryGetComponent<PipaVerse.GTA4.CorpoAtivo>(out _));

        /// <summary>
        /// Uma passada""")
T(NG, """              || go.TryGetComponent<PipaVerse.GTA4.CorpoAtivo>(out _) || go.TryGetComponent<PipaVerse.GTA4.ChuvaNoNpc>(out _));""",
"""              || go.TryGetComponent<PipaVerse.GTA4.CorpoAtivo>(out _));""")

DP = S + "GTA4/Populacao/DiretorPopulacao.cs"
T(DP, """                fPed[i] = Mathf.Clamp01(l.pedestres / pp) * ChuvaPopulacao.FatorRua;   // chuva etapa 4: menos gente na rua (recolhida fora da vista)""",
"""                fPed[i] = Mathf.Clamp01(l.pedestres / pp);""")

AN = S + "GTA4/Npcs/AmbienteNpc.cs"
T(AN, """    // Chuva (WaitForDryWeather 236 / GoToShelterAndWait 959): quando AmbienteNpc.Chovendo = true, vai para o PontoCenario Abrigo mais perto.
""", "")
T(AN, """        // Gancho do clima: quem tiver chuva no jogo liga isto (não há sistema de chuva hoje).
        public static bool Chovendo;

""", "")
T(AN, """            // chuva: abrigo (959)
            if (Chovendo && Time.time >= proxAtrator && !agendaFazendo)
            {
                proxAtrator = Time.time + 4f;
                var ab = PontoCenario.Achar(cerebro, transform.position, true);
                if (ab != null) { cerebro.Tentar(new TUsarCenario(ab, cerebro), 3); return; }
            }

""", "")
T(AN, """                if (andando && c.gestos != null && c.gestos.Livre && !Chovendo)   // celular nunca na chuva (Ambient.dat)""",
"""                if (andando && c.gestos != null && c.gestos.Livre)""")

RA = S + "GTA4/Populacao/RitmoAmbiente.cs"
T(RA, """    /// Chuva (guarda-chuva 50 %, jornal na cabeça 30 %) e lanche/MP3 das 9 às 20 h ficam como gancho: faltam animação e objeto.""",
"""    /// Lanche/MP3 das 9 às 20 h ficam como gancho: faltam animação e objeto.""")
T(RA, """        /// <summary>Gancho de clima (o projeto ainda não tem chuva).</summary>
        public static bool Chovendo;
""", "")
T(RA, """                    if (Chovendo) continue;                               // celular só sem chuva (Ambient.dat: !IsRaining)
""", "")

PG = S + "GTA4/Jogador/PegadasMaterial.cs"
T(PG, """        [Tooltip("Chuva acima disto molha os pés.")] public float chuvaMolha = 0.3f;
""", "")
T(PG, """        bool Molhado => Time.time < molhadoAte || ClimaHorario.Chuva > chuvaMolha;""",
"""        bool Molhado => Time.time < molhadoAte;""")

# Aderência: grip = TYRE_GRIP + WET_GRIP × umidade; a umidade só vinha da chuva (ClimaVeiculos.Chuva, escrita pelo ChuvaClima)
# → sem chuva = TYRE_GRIP. Sai o WET_GRIP (coluna da tabela e campo), ClimaVeiculos e o parâmetro do Grip.
SV = S + "GTA4/Veiculos/SuperficiesVeiculo.cs"
T(SV, """    /// <summary>VEI-09: uma linha do materials.dat do GTA IV (TYRE_GRIP, WET_GRIP, ROUGHNESS, RAGE_FRICTION).</summary>""",
"""    /// <summary>VEI-09: uma linha do materials.dat do GTA IV (TYRE_GRIP, ROUGHNESS, RAGE_FRICTION). 26/11/2026 (T14): sem chuva, saiu o WET_GRIP.</summary>""")
T(SV, """        [Tooltip("WET_GRIP: somado × chuva (0..1)")] public float aderenciaChuva;
""", "")
T(SV, """        public float Grip(float chuva) => Mathf.Max(0.05f, aderencia + aderenciaChuva * Mathf.Clamp01(chuva));""",
"""        public float Grip() => Mathf.Max(0.05f, aderencia);""")
T(SV, """    /// VEI-09: tabela de aderência por superfície e chuva. Fórmula (inferida): grip = TYRE_GRIP + WET_GRIP × umidade.""",
"""    /// VEI-09: tabela de aderência por superfície. grip = TYRE_GRIP.""")
T(SV, """            // nome, chaves, grip, chuva, aspereza, atrito corpo — números do materials.dat (VEI-09)""",
"""            // nome, chaves, grip, aspereza, atrito corpo — números do materials.dat (VEI-09)""")
T(SV, """0.75f, +0.25f, 0, 0.7f),   // areia molhada firma""", """0.75f, +0.25f, 0, 0.7f),""")
T(SV, """        static MaterialSuperficie S(string n, string[] c, float g, float w, int a, float r)
            => new MaterialSuperficie { nome = n, chaves = c, aderencia = g, aderenciaChuva = w, aspereza = a, atritoCorpo = r };""",
"""        static MaterialSuperficie S(string n, string[] c, float g, int a, float r)
            => new MaterialSuperficie { nome = n, chaves = c, aderencia = g, aspereza = a, atritoCorpo = r };""")
T(SV, """
    /// <summary>
    /// VEI-09: umidade do mundo (0 seco … 1 chuva forte). O jogo ainda não tem chuva: quem fizer o clima escreve aqui
    /// (ex.: CicloDiaNoite). Seca sozinha em <see cref="tempoSecar"/> s depois que a chuva para.
    /// </summary>
    public static class ClimaVeiculos
    {
        public static float Chuva;           // 0..1, intensidade atual
        static float umidade; static int quadro = -1;
        public const float tempoSecar = 300f;

        /// <summary>Umidade do chão (sobe junto com a chuva, cai devagar).</summary>
        public static float Umidade
        {
            get
            {
                if (Time.frameCount == quadro) return umidade;
                quadro = Time.frameCount;
                float dt = Time.deltaTime;
                umidade = Chuva >= umidade ? Mathf.MoveTowards(umidade, Chuva, dt / 20f) : Mathf.MoveTowards(umidade, Chuva, dt / tempoSecar);
                return umidade;
            }
        }
    }
""", "")
RENOMEAR += [
    # tira a 4ª coluna (WET_GRIP) das 19 linhas da tabela: S("Nome", new[] {...}, GRIP, WET, ASP, ATR) → S("Nome", new[] {...}, GRIP, ASP, ATR)
    (SV, r'(S\("[^"]+",\s+new\[\] \{[^}]*\},\s+\d\.\d\df),\s+[+-]?\d\.\d\df(, \d, \d\.\df\),)', r"\1\2", 19),
]

CR = S + "GTA4/Veiculos/CarroDirigivel.cs"
T(CR, """            float umid = ClimaVeiculos.Umidade;
""", "")
T(CR, """grip = sup.Grip(umid);""", """grip = sup.Grip();""")
