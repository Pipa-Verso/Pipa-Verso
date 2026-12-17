using System;
using System.Collections.Generic;
using PipaVerse.Demo;

namespace PipaVerse.Diarias
{
    /// <summary>
    /// Regras das missões diárias (Bíblia Mestra Parte 2, que substitui a Parte 1 e o documento de 14/10 no calendário,
    /// na qualificação semanal, no recebimento, na expiração e na progressão dos prêmios). Iguais às do servidor online
    /// (diarias.ts), sem nada de Unity: dá para testar fora do jogo.
    ///  - 10 cortes válidos no mundo aberto por dia: o 10º dá +100 Coins uma vez no dia (os Coins do corte são os de sempre).
    ///  - Dona Cida em semana fixa de segunda a domingo, uma tarefa por dia da semana; a tarefa expira à meia-noite de Brasília.
    ///  - Prévia da peça do dia; a pipa de domingo é surpresa e só sai se as 7 tarefas da mesma semana foram feitas.
    ///  - Estágio sobe só ao RECEBER a pipa semanal; depois do estágio 5, nível sorteado (20% cada, de 1 a 5) e fixo.
    ///  - Entrega: o pacote inteiro sai sempre; 02/12/2026 (Eduardo, item 4) sem espaço na bag a pipa vai para o baú do quarto.
    /// </summary>
    public static class RegrasDiarias
    {
        public const int CortesPorDia = 10, BonusCortes = 100, EstagiosFixos = 5, NivelMaximo = 5;

        public class Tarefa { public string id, diaSemana, titulo, objetivo, peca, nomePeca; }

        /// <summary>Segunda (0) a domingo (6).</summary>
        public static readonly Tarefa[] Tarefas =
        {
            new Tarefa { id = "roupa", diaSemana = "segunda", titulo = "A roupa reservada", objetivo = "Busque a roupa da Dona Cida na Reelo Wear", peca = "armacao" },
            new Tarefa { id = "gato", diaSemana = "terça", titulo = "O gato que fugiu", objetivo = "Encontre o gato nas vielas e traga de volta", peca = "vela" },
            new Tarefa { id = "recado", diaSemana = "quarta", titulo = "Um recado no Centro Reelo", objetivo = "Leve o recado ao Seu Antônio no Centro Reelo", peca = "cabresto" },
            new Tarefa { id = "cachorro", diaSemana = "quinta", titulo = "O cachorro na Praça do Vento", objetivo = "Encontre o cachorro na Praça do Vento", peca = "rabiola" },
            new Tarefa { id = "bicicleta", diaSemana = "sexta", titulo = "A bicicleta que ficou pronta", objetivo = "Busque a bicicleta da Dona Cida na Reelo Bikes", peca = "reforcos" },
            new Tarefa { id = "filho", diaSemana = "sábado", titulo = "Chamar o filho na praça", objetivo = "Chame o Lucas na Praça do Vento", peca = "linha" },
            new Tarefa { id = "chave", diaSemana = "domingo", titulo = "A chave perdida", objetivo = "Procure a chave perto da casa da Dona Cida", peca = "carretel" },
        };

        // ------------------------------------------------------------ calendário (Brasília, UTC−3, sem horário de verão)
        public static int DiaDe(DateTime utc) => (int)Math.Floor((utc.AddHours(-3) - new DateTime(1970, 1, 1)).TotalDays);
        /// <summary>Só para teste no editor: dias somados ao relógio (0 no jogo).</summary>
        public static int DiasTeste;
        public static int Hoje() => DiaDe(DateTime.UtcNow) + DiasTeste;
        /// <summary>0 = segunda ... 6 = domingo (01/01/1970 foi quinta-feira).</summary>
        public static int DiaDaSemana(int dia) => ((dia + 3) % 7 + 7) % 7;
        public static int SemanaDe(int dia) => (int)Math.Floor((dia + 3) / 7.0);
        public static Tarefa TarefaDe(int dia) => Tarefas[DiaDaSemana(dia)];

        /// <summary>
        /// Aplica a virada do dia (e da semana). Devolve true se uma tarefa aceita e não entregue expirou:
        /// quem chama limpa os objetos dela (roupa/chave da bag, gato/cachorro/filho/bicicleta seguindo).
        /// </summary>
        public static bool Virar(EstadoDiarias d, int hoje, Random sementeNova = null)
        {
            if (d.semente == 0) d.semente = (sementeNova ?? new Random()).Next(1, int.MaxValue);
            if (d.feitasSemana == null || d.feitasSemana.Count != 7) d.feitasSemana = new List<bool> { false, false, false, false, false, false, false };
            if (d.estagio < 1) d.estagio = 1;
            bool expirou = false;
            if (d.dia != hoje)
            {
                expirou = d.dia != 0 && d.aceita && !d.entregue;
                d.dia = hoje; d.cortes = 0; d.bonusPago = false;
                d.aceita = false; d.feita = false; d.entregue = false; d.etapa = "";
            }
            int s = SemanaDe(hoje);
            if (d.semana != s) { d.semana = s; for (int i = 0; i < 7; i++) d.feitasSemana[i] = false; }
            return expirou;
        }

        // ------------------------------------------------------------ níveis (fixo por estágio; depois sorteio fixo de 20%)
        static uint Fnv(string s) { uint h = 2166136261; foreach (char c in s) { h ^= c; h *= 16777619; } return h; }
        static int Sorteado(EstadoDiarias d, string chave) => 1 + (int)(Fnv("diaria|" + d.semente + "|" + chave) % NivelMaximo);
        public static bool FaseSorteada(EstadoDiarias d) => d.estagio > EstagiosFixos;
        public static int NivelPeca(EstadoDiarias d) => FaseSorteada(d) ? Sorteado(d, "peca|" + d.dia) : d.estagio;
        public static int NivelPipa(EstadoDiarias d) => FaseSorteada(d) ? Sorteado(d, "pipa|" + d.semana) : d.estagio;

        /// <summary>Domingo dá a pipa extra só se segunda a sábado desta mesma semana foram entregues.</summary>
        public static bool GanhaPipaSemanal(EstadoDiarias d)
        {
            if (DiaDaSemana(d.dia) != 6) return false;
            for (int i = 0; i < 6; i++) if (!d.feitasSemana[i]) return false;
            return true;
        }

        // ------------------------------------------------------------ cortes
        /// <summary>Um corte válido. Devolve o bônus a pagar agora (100 no 10º corte do mundo aberto do dia; 0 nos outros).</summary>
        public static int ContarCorte(EstadoDiarias d, bool mundoAberto)
        {
            if (!mundoAberto) return 0;
            d.cortes++;
            if (d.cortes >= CortesPorDia && !d.bonusPago) { d.bonusPago = true; return BonusCortes; }
            return 0;
        }

        // ------------------------------------------------------------ Dona Cida
        public static bool PodeAceitar(EstadoDiarias d) => !d.entregue;

        /// <summary>02/12/2026 (item 4): <see cref="noBau"/> = a pipa semanal não coube na bag e foi para o baú do quarto.</summary>
        public class Entrega { public bool pago, pipaSemanal, noBau; public List<ItemEq> recebidos = new List<ItemEq>(); }

        /// <summary>
        /// Entrega da tarefa de hoje (a ação já foi feita). Dá a peça do dia e, no domingo de semana completa, também a pipa extra,
        /// tudo de uma vez. Sem espaço na bag a pipa vai para o baú do quarto. Repetir depois de entregue não dá de novo.
        /// </summary>
        public static Entrega Entregar(EstadoDiarias d, EstadoEquipamento e)
        {
            var r = new Entrega();
            if (!d.aceita || !d.feita || d.entregue) return r;
            bool comPipa = GanhaPipaSemanal(d);
            // 02/12/2026 (Eduardo, item 4): sem espaço na bag a pipa semanal vai para o baú do quarto (sem limite) — antes não entregava
            string localPipa = comPipa ? Equip.LocalParaNovo(e, "pipa") : "bag";
            var t = TarefaDe(d.dia);
            r.recebidos.Add(Equip.CriarItem(e, t.peca, NivelPeca(d), "diaria"));
            if (comPipa) r.recebidos.Add(Equip.CriarPipa(e, NivelPipa(d), "diaria", localPipa, "Pipa da Dona Cida"));
            r.noBau = localPipa == "bau";
            d.entregue = true;
            d.feitasSemana[DiaDaSemana(d.dia)] = true;
            if (comPipa && d.estagio <= EstagiosFixos) d.estagio++;   // só sobe ao RECEBER a pipa semanal
            r.pago = true; r.pipaSemanal = comPipa;
            return r;
        }
    }
}
