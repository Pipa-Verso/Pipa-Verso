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
        /// 08/12/2026 (Eduardo, vídeo: "tinha que dar pra eu cortar essas linhas em qualquer ponto e não só lá perto da metragem"): mínimo
        /// tirado (0) — linha cruzada corta com qualquer metragem. O valor fica na config para voltar, se ele pedir.
        public float linhaMinCorte = 0f;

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
        /// <summary>07/12/2026 (reformulação do combate, item 11): a cortada anda no máximo isto (m) na horizontal desde o ponto do corte.</summary>
        public float derivaMaxCortada = 50f;
        /// <summary>07/12/2026 (item 11): velocidade de lado (m/s) da cortada planando; acima disto cai suave (≈0,3 s), sem disparar.</summary>
        public float velMaxHorizCortada = 3f;
        /// <summary>07/12/2026 (item 13): enroscada no ar, escorrega linha abaixo a isto (m/s) × (seno da inclinação − atrito).</summary>
        public float escorregarEnroscada = 4f;
        /// <summary>07/12/2026 (item 13): abaixo deste seno de inclinação (≈ 9°) a enroscada não escorrega.</summary>
        public float atritoEnroscada = 0.15f;
        /// <summary>07/12/2026 (item 17): volumes (0..1) dos sons do carretel gerados na hora (Audio.SomCarretel).</summary>
        public float somCarretelPuxao = 0.5f, somCarretelGiro = 0.3f, somCarretelToque = 0.6f;
        /// <summary>Balanço de folha caindo (m/s, média zero: não soma distância).</summary>
        public float balancoCortada = 0.8f;
        /// <summary>06/12/2026 (item 4, medido no Play: 0,23 corte/s na Arena × ciclo de 83 s = 19 de 26 crianças sem pipa no ar; meta ≥ 20
        /// no ar): entre DUAS crianças, no máximo um cruzamento novo a cada <c>intervaloCorteNpc</c> s num raio de <c>raioCorteNpc</c> m
        /// (fora disso as linhas passam, como abaixo de 30 m). Lei de Little: no chão ≈ (1/40 + 1/32 agendado) × 83 s ≈ 4,7 → ~82 % no ar.
        /// A pipa do jogador NUNCA entra nesta conta (linha cruzada com o jogador sempre corta). ≤ 0 = sem limite.</summary>
        public float intervaloCorteNpc = 40f, raioCorteNpc = 120f;

        // ---------------------------------------------------------------- 06/12/2026: recolher (decisão do Eduardo: 3 m/s)
        /// <summary>Velocidade (m/s) com que a linha é recolhida (F) na pipa do jogador (era 15).</summary>
        public float velRecolherJogador = 12f;   // 08/12/2026 (Eduardo: "tá muito devagar, ela tinha que vir disparada"; era 3)
        /// <summary>Velocidade (m/s) do recolher das pipas das crianças (pipa "leve"; à noite, indo para casa).</summary>
        public float velRecolherNpc = 15f;

        // ---------------------------------------------------------------- 07/12/2026: Espaço (segurar = recolher; toques = puxada)
        /// <summary>07/12/2026 (reformulação do combate, item 3.3): apertado por mais que isto (s) sem soltar = segurar (recolher).</summary>
        public float espacoSegurar = 0.25f;
        /// <summary>Apertou e soltou em até isto (s) = toque.</summary>
        public float espacoToqueMax = 0.2f;
        /// <summary>Do fim do 1º toque à descida do 2º (s): até isto entra na puxada. Medido no vídeo 06.36.52: ~1,1–1,4 por s.</summary>
        public float espacoJanelaDoisToques = 1.0f;
        /// <summary>Puxada sem toque por isto (s): segura a linha parada (carretel continua no chão).</summary>
        public float espacoOcioPuxada = 1.2f;
        /// <summary>Puxada sem toque por isto (s): pega o carretel sozinho e volta ao normal (≤ 0 = nunca).</summary>
        public float espacoVoltarSozinho = 3f;
        /// <summary>Duração (s) de abaixar e pegar o carretel (trecho final da emenda aprovada: quadros 88→120 a 24 q/s).</summary>
        public float espacoPegarCarretel = 1.33f;
        /// <summary>Teto de puxões por segundo (anti-autoclicker).</summary>
        public float espacoMaxPuxoes = 10f;   // 08/12/2026: era 5 — tocar mais rápido que 5/s não contava (ele quer: mais rápido = mais forte)
        /// <summary>Janela (s) da frequência medida dos puxões.</summary>
        public float espacoJanelaFrequencia = 1.5f;

        /// <summary>Os tempos acima no formato do <see cref="ControleEspacoPipa"/>.</summary>
        public ControleEspacoPipa.Parametros ParametrosEspaco() => new ControleEspacoPipa.Parametros
        {
            tSegurar = espacoSegurar, tToqueMax = espacoToqueMax, janelaDoisToques = espacoJanelaDoisToques, tOcioPuxada = espacoOcioPuxada,
            tVoltarSozinho = espacoVoltarSozinho, tPegarCarretel = espacoPegarCarretel, fMaxPuxoes = espacoMaxPuxoes, janelaFrequencia = espacoJanelaFrequencia,
        };

        // ---------------------------------------------------------------- 07/12/2026: física do puxão (item 3.2)
        /// <summary>Linha (m) que cada puxão traz com a mão (vai para o monte de linha solta, não para o carretel).</summary>
        public float puxaoMetros = 0.35f;
        /// <summary>Duração (s) de um puxão (a linha corre a puxaoMetros/puxaoDuracao m/s).</summary>
        public float puxaoDuracao = 0.15f;
        /// <summary>Aceleração (m/s²) para onde o bico aponta durante o puxão (× (0,4 + 0,6 × linha esticada)). 16 × 0,15 s ≈ 2,4 m/s por puxão.</summary>
        public float puxaoAcel = 16f;
        /// <summary>08/12/2026 (Eduardo: "tinha que vir disparada, como se estivesse desbicando ... quanto mais rápido apertar, mais
        /// rápido ela acelera"): com toques seguidos a pipa do jogador é empurrada para onde o bico aponta com isto × toques/s (m/s²);
        /// 8 × 2 toques/s = 16 m/s² (o desbicar é 12, BAIXAR_ACEL).</summary>
        public float puxaoRitmoAcel = 8f;
        /// <summary>Teto (m/s²) do empurrão do ritmo (7,5 toques/s).</summary>
        public float puxaoRitmoAcelMax = 60f;
        /// <summary>O empurrão do ritmo vale enquanto o último toque foi há menos disto (s); parou de tocar, para.</summary>
        public float puxaoRitmoJanela = 0.6f;
        /// <summary>Quadros por segundo da pose das duas mãos (pose_reu_puxar, 30 quadros = 2 puxadas): meio laço por puxão, tocado a
        /// esta velocidade máxima (vezes o clipe).</summary>
        public float puxaoPoseVelMax = 2.5f;

        // ---------------------------------------------------------------- 07/12/2026: corte por nível e habilidade (itens 5 e 6)
        /// <summary>A conta do corte (desgaste por puxão, tabela por diferença de nível, tensão, ângulo, velocidade, atrito, perda 60%).</summary>
        public CorteLinhaCalculo.Parametros combate = new CorteLinhaCalculo.Parametros();
        /// <summary>Nível da linha das crianças nos bairros e na praça. 09/12/2026 (Eduardo: "os npcs que empinam pipa tem que ter a
        /// linha tudo nível 1"): todo NPC com linha nível 1 (era sorteio 1–3).</summary>
        public int nivelCriancaMin = 1, nivelCriancaMax = 1;
        /// <summary>Nível da linha das crianças da Arena. 09/12/2026: nível 1 também (era 3–6).</summary>
        public int nivelArenaMin = 1, nivelArenaMax = 1;
        /// <summary>Puxões por segundo das crianças na disputa (fixo por criança entre mín. e máx.; o vídeo mede ~1,1–1,4).</summary>
        public float puxadaCriancaMin = 1f, puxadaCriancaMax = 2.5f;
        /// <summary>Recolhendo com as linhas cruzadas: a linha correndo no carretel desgasta como estes puxões por segundo.</summary>
        public float recolherPuxoesPorSeg = 2f;
        /// <summary>Trava de segurança (s): cruzamento que dure isto sem ninguém cortar acaba pelo desgaste (perde a mais gasta).
        /// Não é mais o corte de 4 s: o atrito sozinho corta em ~34 s (CorteLinhaCalculo.atritoPassivo). 12/12/2026 (T1, ACEITE A6: no
        /// vídeo do Eduardo o par ficou 15 s cruzado até a pipa cair): 8 s (era 45) — o corte vem com as pipas no ar.</summary>
        public float tempoMaxSeguranca = 8f;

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
