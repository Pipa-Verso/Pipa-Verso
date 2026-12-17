using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 11/11/2026 (Eduardo, tarefa 4: "as linhas se cruzam e a mensagem 'Luna pegou a pipa de volta!' aparece: elas se separam sem
    /// ninguém ser cortado"): números do cruzamento de linhas que SEMPRE termina em corte e do som da linha arrebentando, num lugar
    /// só. Os padrões abaixo valem se não houver o arquivo opcional Resources/ajustes_corte_linha.json (mesmos nomes de campo; só os
    /// campos presentes mudam). Lido pelo <see cref="CombateLinha"/> e pelo <see cref="Audio.SomLinhaCortando"/>.
    /// </summary>
    [System.Serializable]
    public class AjustesCorteLinha
    {
        // ---------------------------------------------------------------- cruzamento
        /// <summary>Tempo máximo (s) que duas linhas ficam cruzadas/presas antes de uma ser cortada pela regra do Rélo.</summary>
        public float tempoMaxCruzado = 4f;
        /// <summary>Cruzadas sem nó (a linha de baixo não conseguiu dobrar no nó): afastaram-se mais que isto (m) = arrebentou na hora.</summary>
        public float distSeparar = 1.2f;
        /// <summary>Recolher (F / chuva) com a linha cruzada é serrar: o corte é decidido na hora pela regra (ninguém sai recolhendo).</summary>
        public bool cortarAoRecolher = true;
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

        // ---------------------------------------------------------------- 22/11/2026 (T25): altura do corte e metros sobre as pipas
        /// <summary>22/11/2026 (T25, Eduardo: "uma pipa só pode cortar a outra se tiver na mesma altura, ou uns 5 metros de distância
        /// só"): diferença máxima (m) na VERTICAL entre as duas PIPAS para uma linha cortar a outra. Mais que isto as linhas só se
        /// roçam, engatam e soltam (sem corte, sem desgaste). ≤ 0 = sem limite (como antes de 22/11).</summary>
        public float difAlturaCorte = 5f;
        /// <summary>29/11/2026 (i12, Eduardo: "não tá dando pra cortar as linhas das outras pipas ... enroscou, mas não está cortando
        /// nenhuma linha"): a regra acima comparava a altura das duas PIPAS, e a linha da pipa baixa que cruza a linha de uma pipa
        /// alta perto da mão do empinador (o caso comum na praça) nunca cortava — "Linhas cruzadas!" com 0% de desgaste até soltar.
        /// Desligado (padrão) = linha que encosta/cruza de verdade em 3D (<see cref="CombateLinha.raioContato"/>, ou passou de um lado
        /// para o outro entre dois passos) sempre pode cortar. Ligado = volta a exigir as pipas a até <see cref="difAlturaCorte"/> m.
        /// O <see cref="difAlturaCorte"/> continua valendo para a caça do <see cref="Rival"/> (quanto ela desce abaixo da pipa alvo).</summary>
        public bool exigirMesmaAlturaPipas = false;
        /// <summary>22/11/2026 (T25): rótulo "48 m" (metros de linha soltos) em cima de cada pipa no céu (<see cref="UI.MetrosPipa"/>).</summary>
        public bool rotuloMetros = true;
        /// <summary>22/11/2026 (T25): além desta distância (m) da câmera o rótulo some; esmaece nos últimos <see cref="rotuloEsmaecer"/> m.</summary>
        public float rotuloDistMax = 160f;
        public float rotuloEsmaecer = 40f;
        /// <summary>22/11/2026 (T25): no máximo tantos rótulos ao mesmo tempo (os das pipas mais perto da câmera).</summary>
        public int rotuloMax = 16;

        // ---------------------------------------------------------------- som da linha arrebentando
        /// <summary>Clipe em Resources (sem extensão).</summary>
        public string somArquivo = "Sons/linha_cortando";
        /// <summary>Volume do "tec" (0..1). O clipe é normalizado; 0,55 fica abaixo do "plim" (0,6) e dos passos.</summary>
        public float somVolume = 0.55f;
        /// <summary>Até esta distância (m) do ponto do cruzamento o som está no volume cheio (atenuação logarítmica a partir daqui).</summary>
        public float somDistMin = 12f;
        /// <summary>Além desta distância (m) do ouvinte o som não toca.</summary>
        public float somDistMax = 110f;
        /// <summary>Corte em que a pipa do jogador está envolvida: quanto o som é 3D (0 = no ouvido, 1 = só no ponto). Fica audível
        /// mesmo com 50 m de linha, ainda vindo do lado do cruzamento.</summary>
        public float somEspacialJogador = 0.6f;
        /// <summary>Corte só entre NPCs: quanto o som é 3D.</summary>
        public float somEspacialNpc = 1f;
        /// <summary>Dois cortes a menos disto (s): o segundo não toca (nada de estouro com vários cortes no mesmo quadro).</summary>
        public float somIntervaloMin = 0.06f;
        /// <summary>Tom sorteado entre estes (o mesmo estalo não soa idêntico toda vez).</summary>
        public float somTomMin = 0.95f, somTomMax = 1.06f;

        static AjustesCorteLinha atual;
        /// <summary>Os ajustes do jogo (carregados uma vez, do Resources, na primeira leitura — nunca num construtor de MonoBehaviour).</summary>
        public static AjustesCorteLinha Atual => atual ?? (atual = Carregar());

        public static AjustesCorteLinha Carregar()
        {
            var padrao = new AjustesCorteLinha();
            var ta = Resources.Load<TextAsset>("ajustes_corte_linha");
            if (ta != null) { try { JsonUtility.FromJsonOverwrite(ta.text, padrao); } catch (System.Exception e) { Debug.LogWarning("ajustes_corte_linha.json: " + e.Message); } }
            return padrao;
        }
    }
}
