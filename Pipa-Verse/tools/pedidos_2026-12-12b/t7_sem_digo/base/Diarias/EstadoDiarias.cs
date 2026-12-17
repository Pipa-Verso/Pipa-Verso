using System.Collections.Generic;

namespace PipaVerse.Diarias
{
    /// <summary>
    /// Progresso das missões diárias no save do jogador (EstadoDemo.diarias). Mesmos campos do servidor online
    /// (tools/online/servidor/modulo/src/diarias.ts): quando o jogo passar a pedir ao servidor, ele devolve este estado.
    /// </summary>
    [System.Serializable]
    public class EstadoDiarias
    {
        /// <summary>Dia corrido de Brasília (dias desde 01/01/1970) da contagem de cortes e da tarefa de hoje. 0 = nunca jogou.</summary>
        public int dia;
        /// <summary>Cortes válidos no mundo aberto hoje e se o bônus de 100 do dia já foi pago.</summary>
        public int cortes;
        public bool bonusPago;
        /// <summary>Semana (segunda a domingo) das marcas abaixo e qual dia dela teve a tarefa entregue [seg..dom].</summary>
        public int semana;
        public List<bool> feitasSemana = new List<bool> { false, false, false, false, false, false, false };
        /// <summary>1..5 = nível fixo das recompensas; 6 = fase sorteada (depois de receber a pipa do estágio 5).</summary>
        public int estagio = 1;
        /// <summary>Tarefa de hoje: aceita, ação principal feita (só falta entregar) e presente recebido.</summary>
        public bool aceita, feita, entregue;
        /// <summary>Etapa de dentro da tarefa, para continuar depois de sair do jogo ("pacote_na_bag", "gato_seguindo"...).</summary>
        public string etapa = "";
        /// <summary>Semente própria deste save para os sorteios fixos (o mesmo prêmio ao reabrir o jogo).</summary>
        public int semente;
    }
}
