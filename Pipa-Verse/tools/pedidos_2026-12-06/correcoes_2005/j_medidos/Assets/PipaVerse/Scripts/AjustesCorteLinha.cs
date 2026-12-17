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
        /// <summary>06/12/2026 (item 4, regra do Eduardo: "só corta acima de 30 m de LINHA, o número em cima da pipa", jogador e NPCs):
        /// as DUAS pipas precisam ter pelo menos isto de linha (m, arredondado como o rótulo <see cref="UI.MetrosPipa"/>) para uma
        /// cortar a outra. Abaixo disso as linhas passam uma pela outra sem engatar, sem desgastar e sem corte
        /// (<see cref="CombateLinha.AcimaDoMinimo"/>). ≤ 0 = sem mínimo.</summary>
        public float linhaMinCorte = 30f;

        // ---------------------------------------------------------------- 06/12/2026 (item 4): pipa cortada cai perto, sem pulo
        /// <summary>Fração do vento que a avoada busca na horizontal (era o vento inteiro): D ≈ h × deriva × V / queda.</summary>
        public float derivaCortada = 0.45f;
        /// <summary>Velocidade máxima de queda da avoada (m/s; era 2,5).</summary>
        public float quedaMaxCortada = 4f;
        /// <summary>Impulso para cima no corte (m/s) com a pipa a <see cref="alturaImpulsoCortada"/> m ou mais acima da mão; mais baixa,
        /// proporcional (pipa baixa não sobe ao ser cortada).</summary>
        public float impulsoCortada = 2f;
        public float alturaImpulsoCortada = 30f;
        /// <summary>Fração mínima/máxima da linha de quem ganhou onde a cortada embola (fração REAL do cruzamento; era mín. 0,35).</summary>
        public float fracaoMinEmbolar = 0.03f, fracaoMaxEmbolar = 0.97f;
        /// <summary>Nó a mais que isto (m) da pipa cortada: ela não embola (avoa) — nada de a pipa pular até o nó.</summary>
        public float distMaxNoEmbolar = 3f;
        /// <summary>Teto (m/s) da velocidade da pipa cortada/embolada (protege a conta que dava NaN).</summary>
        public float velMaxCortada = 60f;
        /// <summary>Raio (m) do chão alcançável procurado primeiro em volta de onde a pipa do jogador pousou (antes do raio grande).</summary>
        public float raioPousoPerto = 15f;
        /// <summary>06/12/2026 (item 4, medido no Play: a avoada caía 1,2–2,3× mais longe que h × deriva × V / queda porque o arrasto
        /// da pipa leve segurava a queda abaixo de 1,5 m/s): a avoada tende à queda <see cref="quedaMaxCortada"/> e ao vento ×
        /// <see cref="derivaCortada"/> com estas constantes de tempo (s). Tempo de queda T = H/queda + tauV·(1 + v0/queda).</summary>
        public float tauVertCortada = 0.6f, tauHorizCortada = 0.8f;
        /// <summary>Balanço de folha caindo (m/s, média zero: não soma distância).</summary>
        public float balancoCortada = 0.8f;
        /// <summary>06/12/2026 (item 4, medido no Play: 0,23 corte/s na Arena × ciclo de 83 s = 19 de 26 crianças sem pipa no ar; meta ≥ 20
        /// no ar): entre DUAS crianças, no máximo um cruzamento novo a cada <c>intervaloCorteNpc</c> s num raio de <c>raioCorteNpc</c> m
        /// (fora disso as linhas passam, como abaixo de 30 m). Lei de Little: no chão ≈ (1/40 + 1/32 agendado) × 83 s ≈ 4,7 → ~82 % no ar.
        /// A pipa do jogador NUNCA entra nesta conta (linha cruzada com o jogador sempre corta). ≤ 0 = sem limite.</summary>
        public float intervaloCorteNpc = 40f, raioCorteNpc = 120f;

        // ---------------------------------------------------------------- 06/12/2026: recolher (decisão do Eduardo: 3 m/s)
        /// <summary>Velocidade (m/s) com que a linha é recolhida (F) na pipa do jogador (era 15).</summary>
        public float velRecolherJogador = 3f;
        /// <summary>Velocidade (m/s) do recolher das pipas das crianças (pipa "leve"; à noite, indo para casa).</summary>
        public float velRecolherNpc = 15f;

        // ---------------------------------------------------------------- 06/12/2026 (item 4): linha mais visível sem engrossar
        /// <summary>Até esta distância (m) da câmera a linha tem a cor inteira (era 8).</summary>
        public float fioCheioM = 20f;
        /// <summary>Fração mínima da cor da linha das crianças longe (era 0,3). A do jogador continua a dos ajustes dele.</summary>
        public float alfaMinLinhaNpc = 0.55f;

        // ---------------------------------------------------------------- 06/12/2026 (item 4): rótulo só com a pipa visível
        /// <summary>De quantos em quantos quadros o raio câmera → pipa do rótulo é refeito (cache por pipa).</summary>
        public int rotuloQuadrosOclusao = 6;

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
