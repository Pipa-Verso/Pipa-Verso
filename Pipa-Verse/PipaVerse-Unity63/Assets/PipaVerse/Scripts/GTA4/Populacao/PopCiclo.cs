using System;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // Bairros da Reelo City (mesmas caixas do PovoarCidade). POP-03 / POP-14.
    public enum BairroPop { Vila, LajeNova, Arena, Centro, Parque, Praca }

    // "Tipos de gente" (os 42 grupos do popcycle.dat do GTA IV adaptados à favela/cidade). POP-01 / POP-04 / POP-05.
    public enum TipoGente { Morador, Trabalhador, Estudante, Ambulante, Entregador, MaeComCrianca, Idoso, Turista, Esportista, Rapaziada, PessoalDoBar, Gari }

    // Uma linha do popcycle (uma faixa de 2 h de um bairro). POP-01 / EXE-15 / MUN-11.
    [Serializable]
    public struct LinhaPop
    {
        public float pedestres;      // #Peds — teto de pedestres ambiente em volta do jogador
        public float cenario;        // #Scenario — teto de NPCs parados em cenário (orçamento separado, POP-08)
        public float carros;         // #Cars — teto de carros andando (TRA-06)
        public float estacionados;   // #prkdcrs — carros estacionados (TRA-07)
        public float pctViatura;     // PercCopCars — % de viaturas entre os carros (TRA-10)
        public float pctPolicialPe;  // PercCopPed — % de policiais a pé (TRA-10)
        public float[] pesos;        // peso relativo de cada TipoGente (não soma 100: normalizado no sorteio, POP-01)

        public static LinhaPop Lerp(LinhaPop a, LinhaPop b, float t)
        {
            var r = new LinhaPop
            {
                pedestres = Mathf.Lerp(a.pedestres, b.pedestres, t), cenario = Mathf.Lerp(a.cenario, b.cenario, t),
                carros = Mathf.Lerp(a.carros, b.carros, t), estacionados = Mathf.Lerp(a.estacionados, b.estacionados, t),
                pctViatura = Mathf.Lerp(a.pctViatura, b.pctViatura, t), pctPolicialPe = Mathf.Lerp(a.pctPolicialPe, b.pctPolicialPe, t),
            };
            int n = Mathf.Max(a.pesos?.Length ?? 0, b.pesos?.Length ?? 0);
            r.pesos = new float[n];
            for (int i = 0; i < n; i++)
                r.pesos[i] = Mathf.Lerp(a.pesos != null && i < a.pesos.Length ? a.pesos[i] : 0f, b.pesos != null && i < b.pesos.Length ? b.pesos[i] : 0f, t);
            return r;
        }

        public float Peso(TipoGente t) => pesos != null && (int)t < pesos.Length ? pesos[(int)t] : 0f;
    }

    [Serializable]
    public class PerfilBairro
    {
        public BairroPop bairro;
        public string perfilGta;                          // zona do GTA IV que serviu de modelo (POP-03)
        public LinhaPop[] diaUtil = new LinhaPop[12];     // 12 faixas de 2 h a partir da meia-noite
        public LinhaPop[] fimDeSemana = new LinhaPop[12];
    }

    /// <summary>
    /// POP-01 / POP-02 / POP-03 / POP-04 / MUN-11 / EXE-15: o popcycle.dat do GTA IV com a mesma forma —
    /// bairro × 12 faixas de 2 h × (dia útil | fim de semana) × {pedestres, cenário, carros, estacionados, % viatura, % PM, pesos}.
    /// Um lugar só para MultidaoCidade, moradores (VidaNpc/AgendaNpc), TrafegoCidade e NoiteCidade.
    /// O dia do jogo dura 1 h real (CicloDiaNoite): cada faixa = 5 min reais, interpolada linearmente entre os centros das faixas.
    /// </summary>
    [CreateAssetMenu(menuName = "PipaVerse/GTA4/PopCiclo", fileName = "PopCiclo")]
    public class PopCiclo : ScriptableObject
    {
        public PerfilBairro[] bairros;
        [Tooltip("popcycle.datnew do GTA IV = tudo × ~0,875 (ajuste de desempenho). 1 = popcycle.dat")]
        public float escalaGlobal = 1f;

        public PerfilBairro Perfil(BairroPop b)
        {
            if (bairros != null) foreach (var p in bairros) if (p != null && p.bairro == b) return p;
            return null;
        }

        /// <summary>Linha interpolada para a hora do jogo (0–24). POP-02: interpola entre os centros das faixas de 2 h.</summary>
        public LinhaPop Amostra(BairroPop b, float hora, bool fimDeSemana)
        {
            var p = Perfil(b);
            if (p == null) return default;
            var tab = fimDeSemana && p.fimDeSemana != null && p.fimDeSemana.Length == 12 && p.fimDeSemana[0].pesos != null ? p.fimDeSemana : p.diaUtil;
            float f = Mathf.Repeat(hora, 24f) / 2f - 0.5f;             // centro da faixa 0 = 01h00
            int i0 = Mathf.FloorToInt(f); float t = f - i0;
            var l = LinhaPop.Lerp(tab[(i0 + 12) % 12], tab[(i0 + 13) % 12], t);
            l.pedestres *= escalaGlobal; l.cenario *= escalaGlobal; l.carros *= escalaGlobal; l.estacionados *= escalaGlobal;
            return l;
        }

        /// <summary>Máximo do dia (para normalizar: fração 0–1 do pico do bairro).</summary>
        public void Picos(BairroPop b, bool fimDeSemana, out float ped, out float car, out float est)
        {
            ped = car = est = 1f;
            var p = Perfil(b); if (p == null) return;
            var tab = fimDeSemana && p.fimDeSemana != null && p.fimDeSemana.Length == 12 && p.fimDeSemana[0].pesos != null ? p.fimDeSemana : p.diaUtil;
            foreach (var l in tab) { ped = Mathf.Max(ped, l.pedestres); car = Mathf.Max(car, l.carros); est = Mathf.Max(est, l.estacionados); }
            ped *= escalaGlobal; car *= escalaGlobal; est *= escalaGlobal;
        }

        // ------------------------------------------------------------------ valores padrão (números do GTA IV)

        static PopCiclo padrao;
        /// <summary>Tabela padrão em memória (quando nenhum asset foi ligado no DiretorPopulacao).</summary>
        public static PopCiclo Padrao { get { if (padrao == null) { padrao = CreateInstance<PopCiclo>(); padrao.name = "PopCiclo_padrao"; padrao.PreencherPadrao(); } return padrao; } }

        // Pesos por tipo: Morador, Trabalhador, Estudante, Ambulante, Entregador, MaeComCrianca, Idoso, Turista, Esportista, Rapaziada, PessoalDoBar, Gari
        // POP-04: viradas fortes às 08 h (sai trabalhador/estudante, entra ambulante/entregador/mãe) e às 22 h (rapaziada, bar, quem volta).
        // Em Acter (GTA) a turma da rua vai de peso 5 de dia para 10–20 das 22 às 08 h.
        static readonly float[] VilaDia   = { 60, 15, 15, 12, 8, 15, 12, 0, 6, 5, 4, 3 };
        static readonly float[] VilaNoite = { 60, 12, 2, 2, 2, 2, 4, 0, 0, 18, 14, 0 };
        static readonly float[] VilaFds   = { 70, 4, 4, 15, 4, 18, 14, 2, 14, 8, 8, 2 };
        static readonly float[] CentroDia   = { 15, 50, 20, 10, 12, 5, 6, 8, 2, 2, 3, 5 };     // The Exchange: Busn 50, BusnL 50
        static readonly float[] CentroNoite = { 20, 15, 2, 2, 4, 0, 2, 4, 0, 10, 14, 4 };
        static readonly float[] CentroFds   = { 25, 15, 5, 15, 6, 8, 6, 15, 4, 6, 8, 4 };
        static readonly float[] ParqueDia   = { 30, 10, 12, 8, 2, 20, 15, 10, 40, 4, 2, 6 };   // Middle Park: Park 80, Busn 40, Bums 10
        static readonly float[] ParqueNoite = { 20, 4, 2, 0, 0, 0, 2, 2, 10, 14, 4, 0 };
        static readonly float[] ParqueFds   = { 35, 4, 8, 12, 2, 28, 15, 15, 50, 6, 4, 4 };
        static readonly float[] PracaDia    = { 30, 25, 10, 15, 8, 8, 8, 15, 4, 6, 10, 4 };    // Star Junction: Mdtwn 50, Harl 25, Bohem 25
        static readonly float[] PracaNoite  = { 25, 8, 4, 8, 4, 0, 2, 10, 0, 14, 30, 2 };
        static readonly float[] PracaFds    = { 35, 8, 8, 18, 4, 12, 8, 20, 6, 10, 25, 2 };
        static readonly float[] ArenaDia    = { 40, 15, 15, 10, 6, 8, 8, 4, 30, 6, 4, 3 };     // Acter: BlPoor 75, SoAmer 25 + esporte
        static readonly float[] ArenaNoite  = { 40, 8, 2, 4, 2, 0, 2, 0, 10, 15, 10, 0 };
        static readonly float[] ArenaFds    = { 40, 4, 8, 15, 4, 10, 8, 8, 45, 10, 10, 2 };

        static float[] Faixas(params float[] v) => v;

        public void PreencherPadrao()
        {
            bairros = new[]
            {
                // POP-03: Vila e Laje Nova com o perfil Firefly Projects (cheio das 10 às 22 h; noite com ~50 %).
                // carros 16–20, estacionados 15–20 (TRA-07: Hove Beach 16 → 7 das 10 às 18 h: o morador sai de carro), viatura 3–6 %, 0 % PM a pé.
                Montar(BairroPop.Vila, "FIREFLY_PROJECTS",
                    Faixas(20, 20, 20, 20, 20, 39, 38, 38, 38, 38, 38, 20), 0.8f,
                    Faixas(16, 16, 16, 18, 20, 20, 20, 20, 20, 20, 18, 16),
                    Faixas(16, 16, 16, 16, 12, 8, 8, 7, 7, 12, 16, 16),
                    Faixas(6, 6, 5, 3, 3, 3, 3, 3, 4, 4, 5, 6), 0f, VilaDia, VilaNoite, VilaFds, 1.08f),
                Montar(BairroPop.LajeNova, "FIREFLY_PROJECTS",
                    Faixas(20, 20, 20, 20, 20, 39, 38, 38, 38, 38, 38, 20), 0.8f,
                    Faixas(16, 16, 16, 18, 20, 20, 20, 20, 20, 20, 18, 16),
                    Faixas(16, 16, 16, 16, 12, 8, 8, 7, 7, 12, 16, 16),
                    Faixas(6, 6, 5, 3, 3, 3, 3, 3, 4, 4, 5, 6), 0f, VilaDia, VilaNoite, VilaFds, 1.08f),
                // Arena: perfil Acter (bairro pobre); o evento da Arena multiplica (DiretorPopulacao.EventoArena).
                Montar(BairroPop.Arena, "ACTER",
                    Faixas(15, 15, 15, 15, 20, 25, 30, 30, 30, 30, 25, 20), 0.75f,
                    Faixas(12, 12, 12, 14, 18, 20, 20, 20, 20, 18, 16, 14),
                    Faixas(25, 25, 25, 25, 22, 20, 20, 20, 20, 22, 25, 25),
                    Faixas(5, 5, 5, 4, 4, 4, 4, 4, 4, 4, 5, 5), 1f, ArenaDia, ArenaNoite, ArenaFds, 1f),
                // Centro: The Exchange (financeiro) — esvazia à noite; estacionados sobem de dia (comercial).
                Montar(BairroPop.Centro, "THE_EXCHANGE",
                    Faixas(15, 12, 12, 20, 36, 40, 40, 40, 40, 35, 30, 20), 0.6f,   // 10/11/2026 (Eduardo: o Centro é onde mais deve ter gente): manhã 12/25/30 → 20/36/40
                    Faixas(14, 14, 14, 15, 16, 16, 16, 16, 16, 15, 14, 14),
                    Faixas(15, 15, 15, 15, 22, 25, 25, 25, 25, 20, 16, 15),
                    Faixas(5, 5, 5, 4, 4, 4, 4, 4, 4, 4, 5, 5), 2f, CentroDia, CentroNoite, CentroFds, 0.85f),
                // Parque: Middle Park.
                Montar(BairroPop.Parque, "MIDDLE_PARK",
                    Faixas(25, 20, 20, 20, 35, 40, 55, 55, 55, 55, 45, 35), 0.7f,
                    Faixas(12, 12, 12, 14, 16, 16, 16, 16, 16, 16, 14, 12),
                    Faixas(25, 25, 25, 25, 20, 20, 20, 20, 20, 22, 25, 25),
                    Faixas(4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4), 2f, ParqueDia, ParqueNoite, ParqueFds, 1.1f),
                // Praça do Vento: Star Junction (vida noturna até 0 h). Carros 22 fixos, estacionados 32.
                Montar(BairroPop.Praca, "STAR_JUNCTION",
                    Faixas(35, 15, 15, 15, 40, 45, 55, 55, 55, 55, 55, 41), 0.7f,
                    Faixas(22, 22, 22, 22, 22, 22, 22, 22, 22, 22, 22, 22),
                    Faixas(32, 32, 32, 32, 32, 32, 32, 32, 32, 32, 32, 32),
                    Faixas(5, 5, 5, 4, 4, 4, 4, 4, 4, 5, 5, 5), 2f, PracaDia, PracaNoite, PracaFds, 1f),
            };
        }

        /// <param name="fracCenario">#Scenario / #Peds (zonas residenciais 70–100 %, POP-08).</param>
        /// <param name="fdsPed">MUN-11 (proposta): fim de semana na favela com pico maior. No GTA as quantidades são iguais (só a mistura muda).</param>
        static PerfilBairro Montar(BairroPop b, string gta, float[] ped, float fracCenario, float[] car, float[] est, float[] viat, float pm,
                                   float[] dia, float[] noite, float[] fds, float fdsPed)
        {
            var p = new PerfilBairro { bairro = b, perfilGta = gta };
            for (int i = 0; i < 12; i++)
            {
                // POP-04: faixas 00–08 h e 22–24 h = mistura da noite; 08–22 h = mistura do dia
                bool noturna = i < 4 || i == 11;
                var l = new LinhaPop
                {
                    pedestres = ped[i], cenario = ped[i] * fracCenario, carros = car[i], estacionados = est[i],
                    pctViatura = viat[i], pctPolicialPe = pm, pesos = (float[])(noturna ? noite : dia).Clone()
                };
                p.diaUtil[i] = l;
                var w = l; w.pesos = (float[])(noturna ? noite : fds).Clone();
                if (!noturna) { w.pedestres = Mathf.Min(65f, l.pedestres * fdsPed); w.cenario = w.pedestres * fracCenario; }   // 65 = máx. do GTA IV
                p.fimDeSemana[i] = w;
            }
            return p;
        }
    }

    /// <summary>Dia da semana do jogo (o CicloDiaNoite só conta a hora): conta as voltas da meia-noite. MUN-11.</summary>
    public static class SemanaJogo
    {
        public static int Dia { get; private set; } = 0;     // 0 = segunda … 5 = sábado, 6 = domingo
        static float ultimaHora = -1f;
        public static bool FimDeSemana => Dia >= 5;
        public static void Atualizar(float hora)
        {
            if (ultimaHora >= 0f && hora + 12f < ultimaHora) Dia = (Dia + 1) % 7;   // passou da meia-noite
            ultimaHora = hora;
        }
        public static void Definir(int dia) { Dia = ((dia % 7) + 7) % 7; }
    }
}
