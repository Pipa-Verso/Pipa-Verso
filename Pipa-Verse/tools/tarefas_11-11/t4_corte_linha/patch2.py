# 11/11/2026 tarefa 4b (decisões do Eduardo): crianças cortam (justo), chance de serrar/cerol em config, rodada 2 do desafio
# com tempo próprio. Uso: python -I patch2.py <pasta_origem> <pasta_destino> (arquivos: AjustesCorteLinha.cs CombateLinha.cs
# Missao.cs JogoCapitulo2Desafio.cs ajustes_corte_linha.json)
import io, os, sys
src, dst = sys.argv[1], sys.argv[2]
CRLF = chr(13) + chr(10)

def patch(nome, trocas, crlf=True):
    s = io.open(os.path.join(src, nome), encoding='utf-8').read()
    for a, b in trocas:
        n = s.count(a)
        if n != 1: sys.exit('%s: trecho achado %d vezes: %r' % (nome, n, a[:80]))
        s = s.replace(a, b)
    io.open(os.path.join(dst, nome), 'w', encoding='utf-8', newline=CRLF if crlf else chr(10)).write(s)

patch('AjustesCorteLinha.cs', [(
"""        public bool cortarAoRecolher = true;
""",
"""        public bool cortarAoRecolher = true;
        /// <summary>11/11/2026 (Eduardo: "precisa ser justo, as crianças precisam poder cortar"): as rodadas de missão com o corte desligado
        /// não mudam (MolecadaCorta(false)).</summary>
        public bool criancasCortam = true;
        /// <summary>11/11/2026: chance (0..1) de a criança serrar (puxar a linha) num cruzamento, sorteada uma vez por cruzamento. Serrando,
        /// a força dela é a do jogador puxando; sem serrar, decide quem está por cima. Medido no teste t4_justo.cs.</summary>
        public float chanceCriancaSerrar = 0.6f;
        /// <summary>11/11/2026: cerol das pipas das crianças (o do jogador é 1).</summary>
        public float cerolCrianca = 1f;
        /// <summary>11/11/2026 (Eduardo): tempo máximo cruzado (s) na rodada 2 do desafio do Cap. 2 (o jogador corta o Bruninho): dá
        /// tempo de aprender a segurar o clique para serrar antes de a linha ceder sozinha.</summary>
        public float tempoMaxCruzadoDesafioSerrar = 20f;
""")], crlf=False)

patch('ajustes_corte_linha.json', [(
"""    "cortarAoRecolher": true,
""",
"""    "cortarAoRecolher": true,
    "criancasCortam": true,
    "chanceCriancaSerrar": 0.6,
    "cerolCrianca": 1.0,
    "tempoMaxCruzadoDesafioSerrar": 20.0,
""")], crlf=False)

patch('CombateLinha.cs', [
("""        public AjustesCorteLinha ajustes;
""",
"""        public AjustesCorteLinha ajustes;
        /// <summary>11/11/2026: tempo máximo cruzado (s) só desta instância (rodada 2 do desafio); ≤ 0 = o da config.</summary>
        public float tempoMaxCruzado = -1f;
        float TempoMax => tempoMaxCruzado > 0f ? tempoMaxCruzado : Aj.tempoMaxCruzado;
"""),
("""if ((aj.cortarAoRecolher && recolhendo) || c.t >= aj.tempoMaxCruzado) { Forcar(c); continue; }""",
 """if ((aj.cortarAoRecolher && recolhendo) || c.t >= TempoMax) { Forcar(c); continue; }"""),
])

patch('Missao.cs', [
("""            public bool passeando; public float proximoPasseio = -1f;
        }""",
"""            public bool passeando; public float proximoPasseio = -1f;
            /// <summary>11/11/2026 (tarefa 4b): em cruzamento agora e se, neste cruzamento, ela serra (sorteado uma vez).</summary>
            public bool emCruz, serra;
        }"""),
("""            foreach (var e in praca_) e.kite.canCutLines = false;
            var lugares""",
"""            // 11/11/2026 (Eduardo: "precisa ser justo, as crianças precisam poder cortar, o jogador não pode ganhar sempre"): config
            foreach (var e in praca_) e.kite.canCutLines = AjustesCorteLinha.Atual.criancasCortam;
            var lugares"""),
("""                kite.canCutLines = grupo == 0;
                kite.canBeCut = true;""",
"""                kite.canCutLines = grupo == 0 || AjustesCorteLinha.Atual.criancasCortam;   // 11/11/2026: todas cortam (config)
                kite.canBeCut = true;
                kite.cerol = AjustesCorteLinha.Atual.cerolCrianca;"""),
("""        public void MolecadaCorta(bool v) { foreach (var e in praca_) e.kite.canCutLines = v && e.grupo == 0; }""",
 """        public void MolecadaCorta(bool v) { foreach (var e in praca_) e.kite.canCutLines = v && (e.grupo == 0 || AjustesCorteLinha.Atual.criancasCortam); }"""),
("""                bool vitima = corte != null && !corte.feito && corte.vitima == e;
                while (resto > 1e-5f)""",
"""                bool vitima = corte != null && !corte.feito && corte.vitima == e;
                // 11/11/2026 (tarefa 4b): no cruzamento a criança serra (o Rival puxa com contact) com a chance da config, sorteada
                // uma vez por cruzamento: nem sempre ganha, nem sempre perde
                bool emc = combate.EmContato(e.kite) || combateCorte.EmContato(e.kite);
                if (emc && !e.emCruz) e.serra = Random.value < AjustesCorteLinha.Atual.chanceCriancaSerrar;
                e.emCruz = emc;
                e.bot.contact = emc && e.serra;
                while (resto > 1e-5f)"""),
])

patch('JogoCapitulo2Desafio.cs', [
("""                bk.requiresActivePull = false;
                br.aggression = 1f;""",
"""                bk.requiresActivePull = false;
                // 11/11/2026 (Eduardo): na rodada em que o jogador corta, a linha cruzada demora mais a ceder sozinha (aprender a serrar)
                combateDesafio.tempoMaxCruzado = jogadorCorta ? AjustesCorteLinha.Atual.tempoMaxCruzadoDesafioSerrar : -1f;
                br.aggression = 1f;"""),
("""                br.aggression = 0f;
                pipa.canBeCut""",
"""                br.aggression = 0f;
                combateDesafio.tempoMaxCruzado = -1f;
                pipa.canBeCut"""),
("""        void FimDoDesafio()
        {""",
"""        void FimDoDesafio()
        {
            combateDesafio.tempoMaxCruzado = -1f;"""),
])
print('ok')
