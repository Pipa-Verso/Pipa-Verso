using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Cruzamento de linhas ("corte", LineCombat.ts). Sem cerol: o atributo fictício "resistência" (lineStrength) é o que segura.
    /// 30/10/2026 (Eduardo: "as linhas precisam colidir, eu percebi que as linhas se cruzam e atravessam uma a outra, quando a linha
    /// passar por baixo de outra elas devem ficar engarranchadas uma na outra e se passar por cima de outra linha cortar igual já é
    /// hoje"): duas linhas nunca se atravessam. No encontro vale quem estava por cima (a altura das duas no ponto em que se cruzam,
    /// guardada do passo anterior, para um cruzamento rápido entre dois passos também contar): a de baixo fica engarranchada na de
    /// cima (<see cref="Pipa.Engatar"/>: dobra no nó e não passa).
    /// Todos os pares são medidos (antes, par em que nenhuma cortava a outra nem era medido), com uma caixa em volta de cada linha
    /// antes da conta fina.
    /// <para>
    /// 03/11/2026 (Eduardo, vídeos: "a linha está toda enrolada, enrolou tudo, aí fica forçando; eu mexo o mouse e a pipa não mexe;
    /// fica soltando linha; comecei a soltar e já enrolou numa linha"): Rélo de verdade — as linhas se tocam, escorregam uma na outra
    /// e uma é cortada pelo atrito; nunca um nó para sempre, e o jogador segue no controle:
    /// <list type="bullet">
    /// <item>contato só a <see cref="raioContato"/> (era 0,9 m: subir no meio das linhas da molecada engatava na hora);</item>
    /// <item>o nó ESCORREGA na linha de cima (<see cref="Deslizar"/>: a puxada das duas pernas da linha de baixo, menos o atrito);</item>
    /// <item>solta sozinho depois de <see cref="janelaEngate"/> s ou quando o nó chega na ponta; o mesmo par só reengata depois de
    /// <see cref="pausaReengate"/> s (nesse meio tempo as linhas só se roçam);</item>
    /// <item>o corte é por desgaste e perde o lado mais fraco (não mais "só a de cima corta"): taxa ∝ velocidade relativa das linhas
    /// no contato (puxar/dar linha + o nó escorregando) × (<see cref="difMinima"/> + diferença de força), força = cerol × serrando
    /// (+<see cref="bonusSerrar"/>) + <see cref="vantagemCima"/> para quem está por cima.</item>
    /// </list>
    /// </para>
    /// <para>
    /// 11/11/2026 (Eduardo, tarefa 4: "as linhas se cruzam e ... elas se separam sem ninguém ser cortado"): linhas que se CRUZAM
    /// ficam presas até uma ser cortada — nunca se descruzam sozinhas. Cada par cruzado (em que pelo menos uma pode ser cortada)
    /// entra no registro de cruzados e só sai pelo corte. Quem perde é decidido pela mesma regra de sempre (<see cref="Contato"/>:
    /// cerol × serrando + vantagem de quem está por cima; quem tem canCutLines corta quem tem canBeCut); o desgaste continua valendo
    /// e, se não acabar antes, o corte acontece: em <see cref="AjustesCorteLinha.tempoMaxCruzado"/> s; na hora em que o nó escorrega
    /// para fora da ponta; na hora em que as linhas se afastam (<see cref="AjustesCorteLinha.distSeparar"/>); na hora em que um dos
    /// dois recolhe (F / chuva = serrar). No mesmo passo do corte toca o "tec" da linha arrebentando no ponto do cruzamento
    /// (<see cref="Audio.SomLinhaCortando"/>). Par em que nenhuma pode ser cortada (rodadas de missão com o corte desligado) segue
    /// como antes (encosta, engata e solta na <see cref="janelaEngate"/>).
    /// </para>
    /// <para>
    /// 22/11/2026 (T25, Eduardo: "Em cima de cada pipa tem que ter a quantos metros ela tá de linha… aí uma pipa só pode cortar a
    /// outra se tiver na mesma altura, ou uns 5 metros de distância só"): todo corte (desgaste, cruzamento preso, forçado) exige as
    /// duas PIPAS a no máximo <see cref="AjustesCorteLinha.difAlturaCorte"/> m uma da outra na vertical (<see cref="MesmaAltura"/>).
    /// Mais longe as linhas só se roçam, engatam e soltam, como o par sem corte; um cruzamento preso cujas pipas se afastam além
    /// disso solta sem corte (<see cref="SaidasAltura"/>). O som e o resto do corte justo não mudam.
    /// </para>
    /// </summary>
    public class CombateLinha
    {
        const int AMOSTRAS = 14;
        /// <summary>Até esta distância (m) entre as linhas a altura relativa é guardada para saber quem estava por cima.</summary>
        const float DIST_LEMBRAR = 4f;

        // ------------------------------------------------ 03/11/2026: ajustes do Rélo (o designer mexe sem tocar no código)
        /// <summary>03/11/2026: distância (m) entre as linhas que conta como encostar (era 0,9).</summary>
        public float raioContato = 0.3f;
        /// <summary>03/11/2026: passou de um lado para o outro entre dois passos a menos disto (m) = cruzou (conta como encontro). Era 3 m.</summary>
        public float distAtravessou = 1.2f;
        /// <summary>03/11/2026: atrito do nó na linha de cima (Coulomb: só escorrega se a puxada ao longo da linha passar de atrito × a puxada de lado).</summary>
        public float atritoNo = 0.35f;
        /// <summary>03/11/2026: velocidade (m/s) com que o nó escorrega por unidade de puxada que sobra do atrito (a puxada vai de 0 a 2).</summary>
        public float velDeslize = 3f;
        /// <summary>03/11/2026: o engate solta sozinho depois disto (s): as linhas escorregam e se separam (era só a molecada, 12 s).</summary>
        public float janelaEngate = 3f;
        /// <summary>11/11/2026 (tarefa 4): números do cruzamento que sempre corta e do som (nulo = <see cref="AjustesCorteLinha.Atual"/>,
        /// lido na primeira atualização; o teste em modo de edição passa os seus).</summary>
        public AjustesCorteLinha ajustes;
        /// <summary>11/11/2026: tempo máximo cruzado (s) só desta instância (rodada 2 do desafio); ≤ 0 = o da config.</summary>
        public float tempoMaxCruzado = -1f;
        float TempoMax => tempoMaxCruzado > 0f ? tempoMaxCruzado : Aj.tempoMaxCruzado;
        AjustesCorteLinha Aj => ajustes ??= AjustesCorteLinha.Atual;
        /// <summary>03/11/2026: depois de soltar, o mesmo par não reengata por este tempo (s); só se roça (desgasta sem nó).</summary>
        public float pausaReengate = 1.5f;
        /// <summary>03/11/2026: o nó chegou a esta fração de uma das pontas da linha de cima (0 = mão, 1 = pipa): escorregou para fora.</summary>
        public float fimDoNo = 0.03f;
        /// <summary>03/11/2026: desgaste por segundo, por m/s de linha passando no contato e por ponto de diferença de força.</summary>
        public float taxaDesgaste = 0.12f;
        /// <summary>03/11/2026: diferença de força mínima: duas linhas iguais ainda se gastam (o lado com a vantagem de cima ganha).</summary>
        public float difMinima = 0.5f;
        /// <summary>03/11/2026: força a mais (× cerol) de quem está serrando (puxando com a linha esticada).</summary>
        public float bonusSerrar = 0.6f;
        /// <summary>03/11/2026: força a mais de quem está por cima no cruzamento (desempate: por cima corta, como sempre).</summary>
        public float vantagemCima = 0.15f;
        /// <summary>03/11/2026: velocidade de atrito (m/s) das linhas esticadas se roçando, mesmo sem puxar nem dar linha (× média do taut).</summary>
        public float velAtritoBase = 1f;
        /// <summary>03/11/2026: linha recolhendo mais rápido que isto (m/s) e esticada = serrando.</summary>
        public float limiarSerrar = 0.5f;
        /// <summary>Desgaste que a linha recupera por segundo fora do contato.</summary>
        public float recuperaDesgaste = 0.15f;

        // ------------------------------------------------ 03/11/2026 (item 10): cortada avoa; engancha só cortada por baixo
        /// <summary>
        /// 03/11/2026: chance (0..1) de a cortada ficar enganchada na linha de quem cortou quando o corte foi POR BAIXO (a linha de
        /// quem ganhou passou por baixo da dela: a ponta arrebentada cai em cima). Cortada por cima: sempre avoa.
        /// </summary>
        public float chanceEnganche = 0.25f;
        /// <summary>03/11/2026: quanto tempo (s) a enganchada fica presa antes de se soltar e avoar (sorteado entre mín. e máx.).</summary>
        public float tempoEngancheMin = 3f, tempoEngancheMax = 7f;
        /// <summary>03/11/2026: a linha de uma pipa do jogador (não "leve") que encosta no pedaço de linha de uma avoada a menos disto (m) apara no ar.</summary>
        public float raioApararNoAr = 0.5f;
        /// <summary>03/11/2026: a avoada só pode ser aparada no ar depois disto (s) do corte (senão a linha que cortou já a pegaria na hora).</summary>
        public float apararDepoisDe = 2.5f;
        /// <summary>03/11/2026: liga/desliga aparar a avoada no ar com a linha.</summary>
        public bool apararNoAr = true;

        public struct Evento
        {
            public bool corte;
            public Pipa loser, winner;
            /// <summary>29/10/2026 (item 9): onde as linhas se cruzaram, na linha de quem ganhou (0 = mão, 1 = pipa): ali a cortada embola.</summary>
            public float fracaoVencedor;
            /// <summary>03/11/2026 (item 10): o corte foi por baixo e a cortada vai ficar enganchada (senão avoa).</summary>
            public bool enganchou;
            /// <summary>11/11/2026 (tarefa 4): ponto do cruzamento (onde toca o som da linha arrebentando).</summary>
            public Vector3 ponto;
            /// <summary>11/11/2026 (tarefa 4): o corte veio do cruzamento preso (tempo máximo, separação, nó na ponta, recolher), não do desgaste.</summary>
            public bool forcado;
        }

        // ------------------------------------------------ 11/11/2026 (tarefa 4): cruzamentos presos até o corte
        /// <summary>Um par de linhas cruzadas: <c>top</c> por cima, <c>baixo</c> por baixo (a que engata no nó).</summary>
        class Cruz
        {
            public Pipa top, baixo;
            public float t, fTop, fBaixo;
            public Vector3 ponto;
            public bool fim;
            /// <summary>12/12/2026 (T1): perpendicular comum das linhas quando cruzaram (a de cima ficou do lado +).</summary>
            public Vector3 n;
        }
        readonly Dictionary<(Pipa, Pipa), Cruz> cruzados = new Dictionary<(Pipa, Pipa), Cruz>();
        readonly List<Cruz> cruzLista = new List<Cruz>(), cruzDesligar = new List<Cruz>();
        readonly Vector3[] cruzA = new Vector3[AMOSTRAS], cruzB = new Vector3[AMOSTRAS];
        static (Pipa, Pipa) Chave(Pipa a, Pipa b)
        {
            int ha = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(a), hb = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(b);
            return ha <= hb ? (a, b) : (b, a);
        }
        /// <summary>Quantos pares estão cruzados agora (presos, esperando o corte).</summary>
        public int Cruzamentos => cruzados.Count;
        /// <summary>Esta pipa está num cruzamento preso (o Missao a mantém no combate mesmo longe/fora da tela).</summary>
        public bool Cruzada(Pipa k)
        {
            if (k == null || cruzados.Count == 0) return false;
            foreach (var c in cruzados.Values) if (c.top == k || c.baixo == k) return true;
            return false;
        }
        /// <summary>Cortes feitos por esta instância (desgaste + forçados) e quantos cruzamentos acabaram SEM corte (uma das pipas
        /// saiu do ar por fora do combate: guardada ao entrar numa loja, enroscada no poste). Diagnóstico/teste.</summary>
        public int Cortes { get; private set; }
        /// <summary>Cortes sucessivos em sobras de linha de pipas já cortadas; sem recompensa de corte ativo.</summary>
        public int Fateadas { get; private set; }
        public int SaidasSemCorte { get; private set; }
        /// <summary>
        /// O cruzamento tem que acabar em corte quando algum corte é permitido: uma pode cortar a outra (canCutLines × canBeCut), ou as
        /// duas podem ser cortadas (molecada dos bairros entre si: ninguém tem canCutLines, perde a mais fraca). Quem não pode ser
        /// cortado nem cortar (crianças da vila no desafio, rodadas com o corte desligado) segue como antes.
        /// </summary>
        bool Cruzavel(Pipa a, Pipa b) => AcimaDoMinimo(a, b, Aj) && MesmaAltura(a, b) && ((a.canCutLines && b.canBeCut) || (b.canCutLines && a.canBeCut) || (a.canBeCut && b.canBeCut));

        /// <summary>
        /// 06/12/2026 (item 4, regra do Eduardo: "só corta acima de 30 m de LINHA, o número em cima da pipa", jogador e NPCs): a pipa
        /// tem pelo menos <see cref="AjustesCorteLinha.linhaMinCorte"/> m de linha (arredondado como o rótulo de metros).
        /// </summary>
        public static bool LinhaAcima(Pipa p, AjustesCorteLinha aj = null)
        {
            if (p == null) return false;
            float min = (aj ?? AjustesCorteLinha.Atual).linhaMinCorte;
            return min <= 0f || Mathf.RoundToInt(p.lineLength) >= min;
        }
        /// <summary>06/12/2026 (item 4): as DUAS pipas acima do mínimo de linha — só assim uma corta a outra (desgaste, cruzamento
        /// preso, forçado, corte roteirizado do Missao, caça do Rival). Abaixo, as linhas passam sem engatar nem desgastar.</summary>
        public static bool AcimaDoMinimo(Pipa a, Pipa b, AjustesCorteLinha aj = null) => LinhaAcima(a, aj) && LinhaAcima(b, aj);
        /// <summary>06/12/2026 (item 4): pares que se tocaram abaixo do mínimo de linha e passaram sem corte (diagnóstico/teste).</summary>
        public int PassagensAbaixoMin { get; private set; }

        /// <summary>06/12/2026 (item 4): o par saiu (ou está) abaixo do mínimo de linha: solta o nó, se houver, e sai do cruzamento.</summary>
        void SoltarAbaixoMin(Pipa a, Pipa b)
        {
            if (a.EngateEm == b) a.SoltarEngate();
            if (b.EngateEm == a) b.SoltarEngate();
            if (cruzados.TryGetValue(Chave(a, b), out var c)) TirarCruz(c);
            PassagensAbaixoMin++;
        }

        /// <summary>22/11/2026 (T25): diferença de altura (m) entre as duas PIPAS (não entre as linhas).</summary>
        public static float DifAltura(Pipa a, Pipa b) => Mathf.Abs(a.position.y - b.position.y);
        /// <summary>22/11/2026 (T25): as duas pipas estão na mesma altura (até <see cref="AjustesCorteLinha.difAlturaCorte"/> m): só assim
        /// uma linha corta a outra. Limite ≤ 0 = sem limite.</summary>
        /// <remarks>29/11/2026 (i12): só vale com <see cref="AjustesCorteLinha.exigirMesmaAlturaPipas"/> ligado; desligado (padrão), linha
        /// que cruza de verdade em 3D sempre pode cortar, qualquer que seja a altura das pipas.</remarks>
        public bool MesmaAltura(Pipa a, Pipa b) { if (!Aj.exigirMesmaAlturaPipas) return true; float lim = Aj.difAlturaCorte; return lim <= 0f || DifAltura(a, b) <= lim; }
        /// <summary>22/11/2026 (T25): cruzamentos presos que soltaram sem corte porque as pipas saíram da mesma altura. Diagnóstico/teste.</summary>
        public int SaidasAltura { get; private set; }
        /// <summary>22/11/2026 (T25): o par saiu da mesma altura: as linhas se soltam sem corte (o par volta a só se roçar).</summary>
        void SoltarPorAltura(Cruz c)
        {
            if (c.baixo.EngateEm == c.top) c.baixo.SoltarEngate();
            TirarCruz(c);
            SaidasAltura++;
        }

        /// <summary>10/12/2026: passos em que um par cruzado seguiu em contato porque uma linha empurrava a outra (diagnóstico/teste).</summary>
        public int EmpurroesContato { get; private set; }
        /// <summary>Pipas em contato neste passo (para a HUD).</summary>
        public Pipa contatoA, contatoB;
        readonly HashSet<Pipa> contatos = new HashSet<Pipa>();
        public bool EmContato(Pipa k) => k != null && contatos.Contains(k);

        const int GROSSO = 5;
        readonly List<Evento> eventos = new List<Evento>();
        /// <summary>Por par: +1 = a primeira estava por cima no último passo em que estavam perto; −1 = a segunda.</summary>
        readonly Dictionary<(Pipa, Pipa), int> porCima = new Dictionary<(Pipa, Pipa), int>();
        readonly List<(Pipa, Pipa)> velhos = new List<(Pipa, Pipa)>();
        readonly HashSet<(Pipa, Pipa)> vistos = new HashSet<(Pipa, Pipa)>();
        int[] indicesAtivos = new int[0];
        Bounds[] caixas = new Bounds[0];
        // pontos de cada linha, calculados uma vez por passo (fino: 14; grosso: 5, para descartar o par antes da conta fina)
        Vector3[][] finos = new Vector3[0][], grossos = new Vector3[0][];
        readonly Vector3[] sobraBuf = new Vector3[AMOSTRAS];
        Pipa[] kitesAtual;
        int[] nFino = new int[0], nGrosso = new int[0];
        int passo;

        static readonly Unity.Profiling.ProfilerMarker PM_Pares = new Unity.Profiling.ProfilerMarker("PV.Combate.Pares"), PM_Aparar = new Unity.Profiling.ProfilerMarker("PV.Combate.Aparar");
        public List<Evento> Update(float dt, Pipa[] kites)
        {
            eventos.Clear();
            contatos.Clear();
            vistos.Clear();
            contatoA = contatoB = null;
            passo++;
            kitesAtual = kites;
            if (caixas.Length < kites.Length)
            {
                System.Array.Resize(ref indicesAtivos, kites.Length);
                int n0 = finos.Length;
                System.Array.Resize(ref caixas, kites.Length); System.Array.Resize(ref finos, kites.Length); System.Array.Resize(ref grossos, kites.Length);
                System.Array.Resize(ref nFino, kites.Length); System.Array.Resize(ref nGrosso, kites.Length);
                for (int i = n0; i < kites.Length; i++) { finos[i] = new Vector3[AMOSTRAS]; grossos[i] = new Vector3[GROSSO]; }
            }
            for (int i = 0; i < kites.Length; i++)
            {
                var k = kites[i];
                nFino[i] = nGrosso[i] = 0;
                if (k == null || !k.Active) continue;
                nFino[i] = k.PontosLinha(finos[i]);
                nGrosso[i] = k.PontosLinha(grossos[i]);
                var c = new Bounds(k.Ancora, Vector3.zero);
                for (int p = 0; p < nGrosso[i]; p++) c.Encapsulate(grossos[i][p]);
                c.Expand(DIST_LEMBRAR * 2f + 2f);
                caixas[i] = c;
            }
            ContarPuxoes(kites);   // 07/12/2026: puxões do passo (o desgaste só usa os do contato)
            PM_Pares.Begin();
            PassoCruzados(dt);
            // Manter os indices originais para o escalonamento dos NPCs e a ordem dos cortes.
            int ativos = 0;
            for (int i = 0; i < kites.Length; i++)
                if (kites[i] != null && kites[i].Active) indicesAtivos[ativos++] = i;
            for (int ai = 0; ai < ativos; ai++)
            {
                int i = indicesAtivos[ai];
                var ka = kites[i];
                for (int outroIndice = ai + 1; outroIndice < ativos; outroIndice++)
                {
                    if (!ka.Active) break;
                    int j = indicesAtivos[outroIndice];
                    var kb = kites[j];
                    if (!kb.Active) continue;
                    if (IgnorarPar != null && IgnorarPar(ka, kb)) continue;   // 07/12/2026: par calculado em outra instância
                    var par = (ka, kb);
                    // 11/11/2026 (tarefa 4): par cruzado já foi tratado em PassoCruzados (só sai pelo corte)
                    if (cruzados.TryGetValue(Chave(ka, kb), out var cz)) { porCima[par] = cz.top == ka ? 1 : -1; vistos.Add(par); continue; }
                    // engarranchadas: o nó escorrega, solta na janela/na ponta; enquanto isso as linhas se desgastam
                    // (11/11/2026: engatadas por outro combate e cortáveis entram no cruzamento preso)
                    // 06/12/2026 (item 4): abaixo do mínimo de linha as duas passam uma pela outra (sem nó, sem desgaste, sem corte)
                    if (!AcimaDoMinimo(ka, kb, Aj))
                    {
                        if (kb.EngateEm == ka || ka.EngateEm == kb) SoltarAbaixoMin(ka, kb);
                        porCima.Remove(par);
                        continue;
                    }
                    // 12/12/2026 (T1): engatadas por outro combate e cortáveis = cruzamento sem nó (a pipa volta para a mão do dono)
                    if (kb.EngateEm == ka && Cruzavel(ka, kb)) { porCima[par] = 1; vistos.Add(par); var no = kb.NoDoEngate; float fe = kb.engateFracao; kb.SoltarEngate(); Registrar(ka, kb, fe, 0.5f, no); continue; }
                    if (ka.EngateEm == kb && Cruzavel(ka, kb)) { porCima[par] = -1; vistos.Add(par); var no = ka.NoDoEngate; float fe = ka.engateFracao; ka.SoltarEngate(); Registrar(kb, ka, fe, 0.5f, no); continue; }
                    if (kb.EngateEm == ka) { porCima[par] = 1; vistos.Add(par); Engatadas(dt, ka, kb); continue; }
                    if (ka.EngateEm == kb) { porCima[par] = -1; vistos.Add(par); Engatadas(dt, kb, ka); continue; }
                    if (!caixas[i].Intersects(caixas[j])) continue;
                    // 12/12/2026 (T1, ACEITE A7): pipa caída no chão não cruza linha nenhuma (cruzado que cai é cortado em PassoCruzados)
                    if (ka.state == EstadoPipa.Caida || kb.state == EstadoPipa.Caida) { porCima.Remove(par); continue; }
                    // 06/12/2026 (item 4): criança × criança só cruza (e corta) uma vez a cada intervaloCorteNpc s por área; senão passam
                    if (ka.leve && kb.leve && !NpcPodeCruzar(ka, kb)) { porCima.Remove(par); continue; }
                    // molecada com molecada (nenhuma é a do jogador): 1 passo em 3, alternando os pares
                    if (ka.leve && kb.leve && (i + j + passo) % 3 != 0) { if (porCima.ContainsKey(par)) vistos.Add(par); continue; }
                    if (MinDistancia(grossos[i], nGrosso[i], grossos[j], nGrosso[j], out _, out _, out _, out _) > DIST_LEMBRAR + 1.5f) { porCima.Remove(par); continue; }
                    float d = MinDistancia(finos[i], nFino[i], finos[j], nFino[j], out float fa, out float fb, out var pa, out var pb);
                    if (d > DIST_LEMBRAR) { porCima.Remove(par); continue; }
                    // 12/12/2026 (T1, Eduardo: "a linha grudando na outra do nada"; ACEITE A1): o lado de uma linha em relação à outra é
                    // medido na perpendicular comum das duas (não mais pela altura dos pontos mais perto: duas linhas quase paralelas a
                    // 1 m trocavam de "quem está mais alto" com a rajada e entravam no cruzamento sem se tocar). Atravessou = trocou de
                    // lado entre dois passos, perto, com ângulo, e no meio das duas linhas (não pela ponta). Paralelas só se roçam.
                    int agora = Lado(ka, fa, kb, fb, pa, pb);
                    bool lembra = porCima.TryGetValue(par, out int antes);
                    bool atravessou = lembra && antes != 0 && agora != 0 && antes != agora && d < distAtravessou && NoMeio(fa) && NoMeio(fb);
                    if (d > raioContato && !atravessou) { if (agora != 0) porCima[par] = agora; else porCima.Remove(par); vistos.Add(par); continue; }
                    int cima = lembra && antes != 0 ? antes : agora != 0 ? agora : (pa.y >= pb.y ? 1 : -1);
                    porCima[par] = cima; vistos.Add(par);
                    var top = cima > 0 ? ka : kb;
                    var baixo = cima > 0 ? kb : ka;
                    float fTop = cima > 0 ? fa : fb, fBaixo = cima > 0 ? fb : fa;
                    // 11/11/2026 (tarefa 4): cruzou = preso até o corte. 12/12/2026 (T1, "quando vou começar a cortar fica travada no lugar
                    // ... quando vou recolher vem pra cima de mim"): sem nó — a linha de baixo NÃO passa a sair de um ponto da linha do
                    // outro (a pipa ficava presa e era arrastada pela outra, a mão não conduzia, recolher puxava para o nó). Cada pipa
                    // continua na sua mão; as linhas ficam no registro, se desgastam no contato e o par termina em corte (PassoCruzados).
                    // 12/12/2026 (T1, Play #5: cruzamento registrado com fração 0,00 = encostou na MÃO do jogador): toque na mão não é
                    // cruzar linha (na ponta da pipa é: é a pipa que leva a linha para cima da outra)
                    if (!LongeDaMao(fTop) || !LongeDaMao(fBaixo)) continue;
                    if (Cruzavel(top, baixo))
                    {
                        var cr = Registrar(top, baixo, fTop, fBaixo, (pa + pb) * 0.5f);
                        if (cr.t <= 0f) cr.n = Normal(ka, fa, kb, fb);   // a perpendicular de quando cruzaram (o lado da de cima é +)
                        Contato(dt, top, baixo, fTop, fBaixo, Tangente(top, fTop), Tangente(baixo, fBaixo), 0f, cr.ponto);
                        continue;
                    }
                    // Se o par não pode disputar o corte, a linha do jogador também
                    // precisa continuar ancorada na mão (inclusive em alturas diferentes).
                    if (!ka.leve || !kb.leve) continue;
                    // 03/11/2026: logo depois de soltar, o mesmo par só se roça (sem nó): o engate não volta na hora
                    bool pausa = (baixo.SoltouDe == top && baixo.soltouT < pausaReengate) || (top.SoltouDe == baixo && top.soltouT < pausaReengate);
                    if (!pausa && baixo.EngateEm == null && baixo.Engatar(top, fTop)) { Engatadas(dt, top, baixo); continue; }
                    // na pausa a linha que soltou passa para o outro lado de verdade (escorregou para fora): aceita o lado de agora,
                    // senão o "atravessou" ficaria valendo a cada passo e o par seguiria grudado
                    if (pausa) porCima[par] = agora;
                    var tTop = Tangente(top, fTop); var tBaixo = Tangente(baixo, fBaixo);
                    Contato(dt, top, baixo, fTop, fBaixo, tTop, tBaixo, 0f, (pa + pb) * 0.5f);
                }
            }
            PM_Pares.End();
            PM_Aparar.Begin();
            if (apararNoAr) ApararAvoadas(kites, dt);
            if ((passo & 1) == 0) CortarRabiolas(kites);   // 07/12/2026 (item 12): passo sim, passo não
            PM_Aparar.End();
            // esquece os pares que se afastaram (a lista não cresce sem fim)
            velhos.Clear();
            foreach (var kv in porCima) if (!vistos.Contains(kv.Key)) velhos.Add(kv.Key);
            foreach (var p in velhos) porCima.Remove(p);
            foreach (var kite in kites)
                if (kite != null && kite.Active && !contatos.Contains(kite)) kite.lineWear = CorteLinhaCalculo.Recuperar(kite.lineWear, dt, PC);
            return eventos;
        }

        static Vector3 Tangente(Pipa p, float f) { p.PontoNaLinha(f, out var t); return t; }

        // ------------------------------------------------ 12/12/2026 (T1): lado de uma linha em relação à outra
        /// <summary>Linhas com ângulo menor que este (°) entre si são "paralelas": não há lado definido (só se roçam).</summary>
        public float anguloMinCruzar = 10f;
        /// <summary>O ponto do encontro tem de estar entre estas frações de cada linha (0 = mão, 1 = pipa): pela ponta não cruza.</summary>
        const float PONTA_CRUZ = 0.02f;
        static bool NoMeio(float f) => f > PONTA_CRUZ && f < 1f - PONTA_CRUZ;
        /// <summary>12/12/2026 (T1): o ponto não está na mão (fração 0 = mão): um corte ali não deixaria linha na mão.</summary>
        static bool LongeDaMao(float f) => f > PONTA_CRUZ;
        /// <summary>Perpendicular comum das duas linhas no encontro (tA × tB), virada para cima (ou para +x/+z se for quase horizontal);
        /// zero se as linhas estão quase paralelas (ângulo &lt; <see cref="anguloMinCruzar"/>).</summary>
        Vector3 Normal(Pipa a, float fa, Pipa b, float fb)
        {
            var n = Vector3.Cross(Tangente(a, fa), Tangente(b, fb));
            float s = n.magnitude;
            if (s < Mathf.Sin(anguloMinCruzar * Mathf.Deg2Rad)) return Vector3.zero;
            n /= s;
            float ref_ = Mathf.Abs(n.y) >= 0.2f ? n.y : Mathf.Abs(n.x) >= Mathf.Abs(n.z) ? n.x : n.z;
            return ref_ < 0f ? -n : n;
        }
        /// <summary>+1 = a linha de <paramref name="a"/> está do lado da normal (por cima) em relação à de <paramref name="b"/>; −1 = do
        /// outro; 0 = paralelas (sem lado).</summary>
        int Lado(Pipa a, float fa, Pipa b, float fb, Vector3 pa, Vector3 pb)
        {
            var n = Normal(a, fa, b, fb);
            if (n == Vector3.zero) return 0;
            return Vector3.Dot(pa - pb, n) >= 0f ? 1 : -1;
        }

        /// <summary>
        /// 03/11/2026: <paramref name="baixo"/> engarranchada por baixo na linha de <paramref name="top"/>: o nó escorrega, solta na janela
        /// ou na ponta, e as duas se desgastam no contato.
        /// </summary>
        void Engatadas(float dt, Pipa top, Pipa baixo, Cruz c = null)
        {
            float deslize = Deslizar(dt, top, baixo, out var tTop);
            bool naPonta = baixo.engateFracao <= fimDoNo || baixo.engateFracao >= 1f - fimDoNo;
            if (c != null)
            {
                // 11/11/2026 (tarefa 4): preso até o corte — o nó escorregar para fora da ponta é a linha arrebentando ali
                var noC = baixo.NoDoEngate;
                float b1 = Vector3.Distance(baixo.Ancora, noC), b2 = Vector3.Distance(noC, baixo.position);
                c.fTop = baixo.engateFracao; c.fBaixo = b1 / Mathf.Max(0.01f, b1 + b2); c.ponto = noC;
                // 07/12/2026 (Play, reformulação item 5: "o contato sozinho não garante a vitória"): o nó saiu pela ponta = as linhas
                // se soltam; só arrebenta quem já está gasta até o fim (antes cortava na marra, com o ponto do corte na pipa: perda 0)
                if (naPonta) { Desfazer(c); return; }
            }
            else if (baixo.engateT > janelaEngate || naPonta)
            {
                baixo.SoltarEngate();
                // ainda se tocaram neste passo (a HUD e o cursor de corte não piscam)
                contatos.Add(top); contatos.Add(baixo);
                top.emCorteT = baixo.emCorteT = 0.15f;
                contatoA = top; contatoB = baixo;
                eventos.Add(new Evento { corte = false });
                return;
            }
            // onde está o nó na linha de baixo (0 = mão, 1 = pipa): pelo caminho mão → nó → pipa
            var no = baixo.NoDoEngate;
            float a1 = Vector3.Distance(baixo.Ancora, no), a2 = Vector3.Distance(no, baixo.position);
            float fBaixo = a1 / Mathf.Max(0.01f, a1 + a2);
            var tBaixo = a2 > 1e-3f ? (baixo.position - no) / a2 : tTop;
            Contato(dt, top, baixo, baixo.engateFracao, fBaixo, tTop, tBaixo, deslize, no);
        }

        /// <summary>
        /// 03/11/2026: o nó escorrega na linha de cima. A linha de baixo dobra no nó e puxa a de cima com as duas pernas (nó → mão e
        /// nó → pipa, cada uma com o peso do quanto a linha de baixo está esticada): a parte da puxada AO LONGO da linha de cima, menos
        /// <see cref="atritoNo"/> × a parte de lado, vira velocidade (<see cref="velDeslize"/>). O jogador virando a pipa muda a perna
        /// nó → pipa e leva o nó junto. Devolve a velocidade (m/s, + = para a pipa de cima).
        /// </summary>
        float Deslizar(float dt, Pipa top, Pipa baixo, out Vector3 tTop)
        {
            var no = top.PontoNaLinha(baixo.engateFracao, out tTop);
            var u1 = baixo.Ancora - no; var u2 = baixo.position - no;
            if (u1.sqrMagnitude > 1e-6f) u1.Normalize(); else u1 = Vector3.zero;
            if (u2.sqrMagnitude > 1e-6f) u2.Normalize(); else u2 = Vector3.zero;
            var puxa = (u1 + u2) * (0.3f + 0.7f * Mathf.Clamp01(baixo.taut));
            float ao = Vector3.Dot(puxa, tTop);
            float lado = (puxa - tTop * ao).magnitude;
            float sobra = Mathf.Abs(ao) - atritoNo * lado;
            if (sobra <= 0f) return 0f;
            float v = Mathf.Sign(ao) * velDeslize * sobra;
            baixo.engateFracao += v * dt / Mathf.Max(1f, top.lineLength);
            return v;
        }

        /// <summary>Linha recolhendo e esticada (o "serrar" do Rélo).</summary>
        bool Serrando(Pipa p) => !p.slack && p.lineRate < -limiarSerrar;

        bool PodeSerrar(Pipa p) => !p.requiresActivePull || Serrando(p);

        /// <summary>03/11/2026: força no Rélo: cerol × (1 + bônus se serrando) + vantagem de quem está por cima.</summary>
        float Forca(Pipa p, bool cima) => Mathf.Max(0f, p.cerol) * (1f + (Serrando(p) ? bonusSerrar : 0f)) + (cima ? vantagemCima : 0f);

        /// <summary>
        /// 03/11/2026: as linhas de <paramref name="top"/> e <paramref name="baixo"/> se tocando (em <paramref name="fTop"/>/<paramref name="fBaixo"/>
        /// de cada uma, com as direções das linhas ali): perde o lado mais fraco que pode ser cortado por quem pode cortar. Desgaste =
        /// <see cref="taxaDesgaste"/> × velocidade relativa das linhas no contato × (<see cref="difMinima"/> + diferença de força) / resistência.
        /// </summary>
        void Contato(float dt, Pipa top, Pipa baixo, float fTop, float fBaixo, Vector3 tTop, Vector3 tBaixo, float deslize, Vector3 ponto)
        {
            contatos.Add(top); contatos.Add(baixo);
            top.emCorteT = baixo.emCorteT = 0.15f;
            contatoA = top; contatoB = baixo;
            bool topPode = Corta(top, baixo), baixoPode = Corta(baixo, top);
            if (!MesmaAltura(top, baixo)) topPode = baixoPode = false;   // 22/11/2026 (T25): alturas diferentes = só se roçam
            if (!AcimaDoMinimo(top, baixo, Aj)) topPode = baixoPode = false;   // 06/12/2026 (item 4): abaixo de 30 m de linha não corta
            if (!topPode && !baixoPode) { eventos.Add(new Evento { corte = false }); return; }
            // 07/12/2026 (reformulação do combate, itens 5 e 6): desgaste SIMÉTRICO e sem sorteio — cada linha gasta a outra pelos
            // puxões de quem a puxa (CorteLinhaCalculo: nível de cada uma, tensão, ângulo do cruzamento, velocidade) e um atrito pequeno
            // enquanto se tocam. Ninguém ganha por estar por cima; quem chega a 1 primeiro arrebenta no ponto do contato.
            float sen = Vector3.Cross(tTop, tBaixo).magnitude;
            if (topPode) Desgastar(dt, top, baixo, sen, deslize);
            if (baixoPode) Desgastar(dt, baixo, top, sen, deslize);
            bool cortaBaixo = topPode && baixo.lineWear >= 1f, cortaTop = baixoPode && top.lineWear >= 1f;
            if (cortaBaixo || cortaTop)
            {
                bool topGanha = cortaBaixo && (!cortaTop || baixo.lineWear >= top.lineWear);
                Arrebentar(top, baixo, topGanha, fTop, fBaixo, ponto, false);
            }
            else eventos.Add(new Evento { corte = false });
        }

        // ------------------------------------------------ 07/12/2026: corte por nível, puxões e habilidade (sem sorteio)
        CorteLinhaCalculo.Parametros PC => Aj.combate ?? (Aj.combate = new CorteLinhaCalculo.Parametros());
        /// <summary>07/12/2026: <paramref name="a"/> pode cortar <paramref name="d"/>: as permissões de sempre (quem tem canCutLines corta
        /// quem tem canBeCut; molecada entre si, as duas cortáveis) e o nível — corta no máximo 2 níveis acima do seu.</summary>
        bool Corta(Pipa a, Pipa d)
        {
            if (!d.canBeCut) return false;
            bool permite = a.canCutLines || (a.canBeCut && !d.canCutLines);
            return permite && CorteLinhaCalculo.PodeCortar(a.nivelLinha, d.nivelLinha, PC);
        }
        readonly Dictionary<Pipa, int> puxoesVistos = new Dictionary<Pipa, int>();
        readonly Dictionary<Pipa, int> puxoesNovos = new Dictionary<Pipa, int>();
        readonly Dictionary<Pipa, float> ritmoNpc = new Dictionary<Pipa, float>();
        /// <summary>07/12/2026: puxões feitos desde o passo anterior por cada pipa (contador da própria pipa; os de fora do contato não
        /// guardam crédito: só valem os do passo em que as linhas se tocam).</summary>
        void ContarPuxoes(Pipa[] kites)
        {
            puxoesNovos.Clear();
            foreach (var k in kites)
            {
                if (k == null) continue;
                int t = k.puxoesCombate;
                int antes = puxoesVistos.TryGetValue(k, out var v) ? v : t;
                puxoesVistos[k] = t;
                if (t > antes) puxoesNovos[k] = t - antes;
            }
        }
        /// <summary>Puxões de <paramref name="a"/> que contam agora (uma vez por passo). Criança: o ritmo fixo dela na disputa
        /// (<see cref="Pipa.frequenciaPuxoes"/>), acumulado só enquanto as linhas se tocam. Recolhendo: a linha correndo no
        /// carretel conta como <see cref="AjustesCorteLinha.recolherPuxoesPorSeg"/> puxões por segundo.</summary>
        int PuxoesAgora(float dt, Pipa a)
        {
            int n = puxoesNovos.TryGetValue(a, out var x) ? x : 0;
            puxoesNovos.Remove(a);
            float por = 0f;
            if (a.ritmoAutomatico && a.frequenciaPuxoes > 0f && a.state == EstadoPipa.Voando) por += a.frequenciaPuxoes;
            if (a.state == EstadoPipa.Recolhendo) por += Mathf.Max(0f, Aj.recolherPuxoesPorSeg);
            if (por > 0f)
            {
                float acc = (ritmoNpc.TryGetValue(a, out var r) ? r : 0f) + por * dt;
                int m = Mathf.FloorToInt(acc);
                ritmoNpc[a] = acc - m; n += m;
            }
            return n;
        }
        /// <summary>07/12/2026: <paramref name="a"/> gasta a linha de <paramref name="d"/>: puxões × desgaste por puxão + atrito passivo.</summary>
        void Desgastar(float dt, Pipa a, Pipa d, float sen, float deslize)
        {
            var pc = PC; var ajc = Aj;
            float tens = 0.5f * (Mathf.Clamp01(a.taut) + Mathf.Clamp01(d.taut));
            float vPux = ajc.puxaoMetros / Mathf.Max(0.02f, ajc.puxaoDuracao) + Mathf.Abs(deslize);
            int n = PuxoesAgora(dt, a);
            float w = 0f;
            if (n > 0) w += n * CorteLinhaCalculo.DesgastePuxao(a.nivelLinha, d.nivelLinha, tens, sen, vPux, pc);
            if (PodeSerrar(a)) w += CorteLinhaCalculo.DesgastePassivo(dt, a.nivelLinha, d.nivelLinha, tens, sen, pc);
            if (w > 0f) { d.lineWear += w; d.desgasteRecebidoDe = a; }
        }

        /// <summary>
        /// 11/11/2026 (tarefa 4): a linha de quem perdeu arrebenta (desgaste ou cruzamento preso): corta, às vezes engancha (só a
        /// cortada por baixo, item 10), sai de todo contato, gera o evento e toca o "tec" no ponto do cruzamento, no mesmo passo.
        /// </summary>
        void Arrebentar(Pipa top, Pipa baixo, bool topGanha, float fTop, float fBaixo, Vector3 ponto, bool forcado)
        {
            var w = topGanha ? top : baixo; var l = topGanha ? baixo : top;
            float fW = topGanha ? fTop : fBaixo, fL = topGanha ? fBaixo : fTop;
            // 06/12/2026 (item 4): trava final — nenhum caminho corta abaixo do mínimo de linha
            if (!AcimaDoMinimo(w, l, Aj)) { SoltarAbaixoMin(w, l); eventos.Add(new Evento { corte = false }); return; }
            LogCorte(w, l, forcado);
            l.Cortar(fL);
            // 03/11/2026 (item 10): por cima corta e avoa; por baixo (quem perdeu estava em cima) às vezes engancha um tempo
            // 07/12/2026 (reformulação, item 5: nada sorteado): a cortada sempre avoa; pegá-la no ar é enroscar a linha nela (item 9)
            bool engancha = false;
            Desligar(l);
            eventos.Add(new Evento { corte = true, loser = l, winner = w, fracaoVencedor = fW, enganchou = engancha, ponto = ponto, forcado = forcado });
            Cortes++;
            Audio.SomLinhaCortando.Tocar(ponto, !l.leve || !w.leve, Aj);
        }

        /// <summary>06/12/2026 (item 4): prova no jogo compilado — uma linha por corte, com linha (m, como o rótulo) e altura acima da
        /// mão das duas pipas. Esperado: linhaV e linhaP sempre ≥ <see cref="AjustesCorteLinha.linhaMinCorte"/>.</summary>
        public static void LogCorte(Pipa venc, Pipa perd, bool forcado, string origem = "combate")
        {
            if (venc == null || perd == null) return;
            // IDs distinguem NPCs com o mesmo owner visível (por exemplo, "Rival").
            Debug.Log($"[Corte] venc={venc.owner} perd={perd.owner} idV={venc.Linha.GetInstanceID()} idP={perd.Linha.GetInstanceID()} linhaV={Mathf.RoundToInt(venc.lineLength)} linhaP={Mathf.RoundToInt(perd.lineLength)} " +
                      $"altV={venc.AlturaAcimaDaMao():0.0} altP={perd.AlturaAcimaDaMao():0.0} forcado={(forcado ? 1 : 0)} origem={origem} min={AjustesCorteLinha.Atual.linhaMinCorte:0}");
        }

        /// <summary>
        /// 11/11/2026 (tarefa 4): o cruzamento tem que acabar agora — quem perde pela regra de sempre (<see cref="Contato"/>): quem
        /// pode cortar corta quem pode ser cortado, e entre os dois vale a força (cerol × serrando + vantagem de quem está por cima;
        /// empate = por cima corta). Sem nenhum canCutLines (molecada dos bairros entre si: as duas podem ser cortadas), pela força.
        /// Aqui não se exige estar serrando (requiresActivePull): o tempo acabou, a linha cede.
        /// </summary>
        void Forcar(Cruz c)
        {
            var top = c.top; var baixo = c.baixo;
            if (!MesmaAltura(top, baixo)) { SoltarPorAltura(c); return; }   // 22/11/2026 (T25): só corta na mesma altura
            if (!AcimaDoMinimo(top, baixo, Aj)) { SoltarAbaixoMin(top, baixo); return; }   // 06/12/2026 (item 4)
            // 07/12/2026 (item 5): sem vantagem de cima nem sorteio — perde a linha mais gasta (desempate: a de nível menor; depois a
            // que puxou menos nesta disputa). Quem não pode ser cortada por nível não perde.
            bool topPode = Corta(top, baixo), baixoPode = Corta(baixo, top);
            if (!topPode && !baixoPode) { if (baixo.EngateEm == top) baixo.SoltarEngate(); TirarCruz(c); SaidasSemCorte++; return; }
            bool topGanha;
            if (topPode != baixoPode) topGanha = topPode;
            else if (!Mathf.Approximately(top.lineWear, baixo.lineWear)) topGanha = baixo.lineWear > top.lineWear;
            else if (top.nivelLinha != baixo.nivelLinha) topGanha = top.nivelLinha > baixo.nivelLinha;
            else topGanha = top.puxoesCombate >= baixo.puxoesCombate;
            Arrebentar(top, baixo, topGanha, c.fTop, c.fBaixo, c.ponto, true);
        }

        /// <summary>07/12/2026 (Play): o cruzamento acabou sem a trava de tempo (nó saiu pela ponta / linhas separaram): se alguma linha
        /// já chegou ao desgaste máximo, arrebenta pela regra de sempre (<see cref="Forcar"/>); senão solta sem corte.</summary>
        void Desfazer(Cruz c)
        {
            // 12/12/2026 (T1, lei l.1202 / ACEITE A5: "nunca 'Linhas cruzadas!' que some e volta sem corte"): o cruzamento que acaba
            // acaba em corte, pela regra de sempre (Forcar: perde a mais gasta; quem não pode ser cortada por nível não perde)
            Forcar(c);
        }

        /// <summary>11/11/2026 (tarefa 4): põe o par no registro de cruzados (ou devolve o que já está lá).</summary>
        // ------------------------------------------------------------ 06/12/2026 (item 4): ritmo dos cortes entre crianças
        /// <summary>O Missao diz qual par é o corte agendado (esse sempre pode cruzar; ele também conta para o limite).</summary>
        public System.Func<Pipa, Pipa, bool> ParProgramado;
        /// <summary>07/12/2026: par que esta instância NÃO calcula (o corte agendado do Missao tem a instância dele; sem isto o mesmo
        /// par era gasto duas vezes por passo).</summary>
        public System.Func<Pipa, Pipa, bool> IgnorarPar;
        readonly List<(Vector3 onde, float quando)> cruzamentosNpc = new List<(Vector3, float)>();
        /// <summary>Criança × criança: pode começar um cruzamento novo se nenhum outro entre crianças começou a menos de
        /// <see cref="AjustesCorteLinha.raioCorteNpc"/> m nos últimos <see cref="AjustesCorteLinha.intervaloCorteNpc"/> s.</summary>
        bool NpcPodeCruzar(Pipa a, Pipa b)
        {
            float intervalo = Aj.intervaloCorteNpc;
            if (intervalo <= 0f) return true;
            if (ParProgramado != null && ParProgramado(a, b)) return true;
            float agora = Time.time, r2 = Aj.raioCorteNpc * Aj.raioCorteNpc;
            cruzamentosNpc.RemoveAll(c => agora - c.quando >= intervalo);
            var p = a.Ancora;
            foreach (var c in cruzamentosNpc) { var d = c.onde - p; d.y = 0f; if (d.sqrMagnitude < r2) return false; }
            return true;
        }

        Cruz Registrar(Pipa top, Pipa baixo, float fTop, float fBaixo, Vector3 ponto)
        {
            var k = Chave(top, baixo);
            if (cruzados.TryGetValue(k, out var c)) return c;
            c = new Cruz { top = top, baixo = baixo, fTop = fTop, fBaixo = fBaixo, ponto = ponto };
            cruzados[k] = c;
            emCruz.Add(top); emCruz.Add(baixo);
            if (top.leve && baixo.leve) cruzamentosNpc.Add((top.Ancora, Time.time));   // 06/12/2026 (item 4): conta para o limite da área
            return c;
        }

        void TirarCruz(Cruz c)
        {
            c.fim = true; cruzados.Remove(Chave(c.top, c.baixo));
            foreach (var p in new[] { c.top, c.baixo })
            {
                bool outro = false;
                foreach (var o in cruzados.Values) if (o.top == p || o.baixo == p) { outro = true; break; }
                if (!outro) emCruz.Remove(p);
            }
        }

        /// <summary>12/12/2026 (T1, lei l.1202 / ACEITE A5: no Play a criança guardou a pipa no meio do cruzamento — o céu dela "ficou
        /// ocupado" pela pipa do jogador — e o par saiu sem corte): pipas que estão num cruzamento agora (qualquer combate). Quem
        /// guarda pipa por conta própria (Rival) espera o cruzamento acabar, em corte.</summary>
        static readonly HashSet<Pipa> emCruz = new HashSet<Pipa>();
        /// <summary>12/12/2026 (T1): a pipa está num cruzamento (em qualquer combate) e só sai dele pelo corte.</summary>
        public static bool Cruzando(Pipa p) => p != null && emCruz.Contains(p);

        /// <summary>
        /// 11/11/2026 (tarefa 4): cada passo, todo par cruzado (mesmo com uma das pipas fora da lista deste passo): o tempo corre;
        /// recolhendo, no tempo máximo ou afastadas = corte agora; engatadas = o nó escorrega e as linhas se desgastam
        /// (<see cref="Engatadas"/>); sem nó = tenta engatar de novo e se desgastam no contato.
        /// </summary>
        void PassoCruzados(float dt)
        {
            if (cruzados.Count == 0) return;
            var aj = Aj;
            cruzLista.Clear(); cruzLista.AddRange(cruzados.Values);
            foreach (var c in cruzLista)
            {
                if (c.fim) continue;
                if (c.top.EngateEm == c.baixo) { var x = c.top; c.top = c.baixo; c.baixo = x; float f = c.fTop; c.fTop = c.fBaixo; c.fBaixo = f; }
                var top = c.top; var baixo = c.baixo;
                if (!top.Active || !baixo.Active)
                {
                    // uma saiu do ar: cortada por outro combate (ok) ou guardada/enroscada por fora (conta como saída sem corte)
                    if (top.state != EstadoPipa.Cortada && baixo.state != EstadoPipa.Cortada) SaidasSemCorte++;
                    if (baixo.EngateEm == top) baixo.SoltarEngate();
                    TirarCruz(c);
                    continue;
                }
                // 22/11/2026 (T25): as pipas saíram da mesma altura: solta sem corte (nada de cortar quem está 10 m acima)
                if (!MesmaAltura(top, baixo)) { SoltarPorAltura(c); continue; }
                // 06/12/2026 (item 4): uma recolheu para baixo de 30 m de linha: o cruzamento solta sem corte (recolher não corta abaixo)
                if (!AcimaDoMinimo(top, baixo, aj)) { SoltarAbaixoMin(top, baixo); continue; }
                // 12/12/2026 (T1, ACEITE A7: no vídeo a pipa ficou no chão 2 s ainda "Linhas cruzadas!"): uma caiu = acabou o cruzamento,
                // com corte no mesmo passo (lei l.1202: cruzou termina em corte)
                if (top.state == EstadoPipa.Caida || baixo.state == EstadoPipa.Caida) { Forcar(c); continue; }
                // 12/12/2026 (T1, A5/A6): recolhendo cruzada, a pipa chegou perto da mão: corta antes de ela ser guardada (antes saía sem corte)
                if (ChegandoNaMao(top) || ChegandoNaMao(baixo)) { Forcar(c); continue; }
                c.t += dt;
                // 07/12/2026 (item 5): o cruzamento NÃO corta sozinho em 4 s — os puxões (e o recolher) decidem pelo desgaste. A trava de
                // tempo (tempoMaxSeguranca; 12/12/2026, T1/A6: 8 s, era 45 — no vídeo o par ficou 15 s cruzado até a pipa cair) corta
                // pela regra de sempre (perde a mais gasta).
                if (c.t >= Mathf.Max(TempoMax, aj.tempoMaxSeguranca)) { Forcar(c); continue; }
                // 12/12/2026 (T1): sem nó no cruzamento (um nó de outro combate é desfeito: a pipa segue na mão do dono)
                if (baixo.EngateEm == top) baixo.SoltarEngate();
                if (top.EngateEm == baixo) top.SoltarEngate();
                int nt = top.PontosLinha(cruzA), nb = baixo.PontosLinha(cruzB);
                float d = MinDistancia(cruzA, nt, cruzB, nb, out float fa, out float fb, out var pa, out var pb);
                // 12/12/2026 (T1, Play #7: corte "na mão", sem linha da mão): afastando-se pela ponta, o ponto mais perto escorrega para a
                // mão ou para a pipa (fração 0/1) — o corte fica onde as linhas se cruzaram (a fração guardada); no meio, acompanha
                if (LongeDaMao(fa)) c.fTop = fa; else fa = c.fTop;
                if (LongeDaMao(fb)) c.fBaixo = fb; else fb = c.fBaixo;
                c.ponto = (pa + pb) * 0.5f;
                // 10/12/2026 (Eduardo, áudio 12.48.31: "se eu mandar minha pipa pra cima ela já desenrosca a linha de novo"): linha não
                // atravessa linha — a de baixo que passou para o outro lado da de cima está EMPURRANDO a outra: seguem encostadas, com atrito.
                // 12/12/2026 (T1, "a linha grudando na outra do nada"): o lado é medido na perpendicular guardada no cruzamento (a de
                // cima do lado +), não numa recalculada a cada passo (ela virava sozinha e o par ficava "empurrando" a 10–20 m), e o
                // contato só vale até distSeparar (encostadas) / distEmpurrar (uma passando através da outra). Além disso as linhas
                // arrebentaram ao se soltar: corte agora (lei l.1202), nunca "soltaram sem corte".
                var tTopE = Tangente(top, fa); var tBaixoE = Tangente(baixo, fb);
                var nE = Normal(top, fa, baixo, fb);
                if (c.n == Vector3.zero) c.n = nE == Vector3.zero ? Vector3.up : nE;
                if (nE == Vector3.zero) nE = c.n; else if (Vector3.Dot(nE, c.n) < 0f) nE = -nE;
                bool empurrando = Vector3.Dot(pa - pb, nE) < 0f;
                float limite = empurrando ? Mathf.Max(aj.distSeparar, distEmpurrar) : aj.distSeparar;
                if (d > limite) { Forcar(c); continue; }
                if (empurrando) EmpurroesContato++;
                Contato(dt, top, baixo, fa, fb, tTopE, tBaixoE, 0f, c.ponto);
            }
        }

        /// <summary>12/12/2026 (T1): uma linha passando através da outra (empurrando) segue em contato até esta distância (m); mais
        /// que isso = arrebentou.</summary>
        public float distEmpurrar = 2.5f;
        /// <summary>12/12/2026 (T1): recolhendo, a pipa a menos disto (m) da mão — o cruzamento acaba em corte antes de ela ser guardada.</summary>
        public float distMaoCorte = 4f;
        bool ChegandoNaMao(Pipa p) => p.state == EstadoPipa.Recolhendo && Vector3.Distance(p.position, p.Ancora) < distMaoCorte;

        /// <summary>11/11/2026 (tarefa 4): ponto mais perto entre as duas linhas (corte roteirizado que cede no tempo: o som toca ali).</summary>
        public static Vector3 PontoEntre(Pipa a, Pipa b)
        {
            if (a == null || b == null) return a != null ? a.position : b != null ? b.position : Vector3.zero;
            int na = a.PontosLinha(bufEstA), nb = b.PontosLinha(bufEstB);
            if (na < 2 || nb < 2) return b.position;
            MinDistancia(bufEstA, na, bufEstB, nb, out _, out _, out var pa, out var pb);
            return (pa + pb) * 0.5f;
        }
        static readonly Vector3[] bufEstA = new Vector3[AMOSTRAS], bufEstB = new Vector3[AMOSTRAS];

        /// <summary>
        /// 03/11/2026 (item 10): a cortada sai de todo contato na hora: quem estava engarranchado na linha dela solta, e os pares
        /// dela saem da memória de quem estava por cima (nada a segura no lugar; ela vai com o vento).
        /// </summary>
        void Desligar(Pipa l)
        {
            if (kitesAtual != null)
                foreach (var k in kitesAtual) if (k != null && k.EngateEm == l) k.SoltarEngate();
            velhos.Clear();
            foreach (var kv in porCima) if (kv.Key.Item1 == l || kv.Key.Item2 == l) velhos.Add(kv.Key);
            foreach (var p in velhos) { porCima.Remove(p); vistos.Remove(p); }
            velhos.Clear();
            contatos.Remove(l);
            // 11/11/2026 (tarefa 4): os cruzamentos da cortada acabam (os outros, entre duas pipas que seguem no ar, continuam)
            if (cruzados.Count > 0)
            {
                cruzDesligar.Clear();
                foreach (var c in cruzados.Values) if (c.top == l || c.baixo == l) cruzDesligar.Add(c);
                foreach (var c in cruzDesligar) { if (c.baixo.EngateEm == l) c.baixo.SoltarEngate(); TirarCruz(c); }
            }
        }

        /// <summary>
        /// 03/11/2026 (item 10): aparar no ar: a linha de uma pipa não "leve" (a do jogador) que encosta no pedaço de linha de uma
        /// avoada (depois de <see cref="apararDepoisDe"/> s do corte) a prende; recolhendo, ela chega na mão (<see cref="Pipa.AoAparar"/>).
        /// </summary>
        void ApararAvoadas(Pipa[] kites, float dt)
        {
            enroscoVistos.Clear();
            for (int i = 0; i < kites.Length; i++)
            {
                var c = kites[i];
                if (c == null || !c.Avoada || c.cortadaT < apararDepoisDe) continue;
                int ns = c.PontosSobra(sobraBuf);
                if (ns < 2) continue;
                var cx = new Bounds(sobraBuf[0], Vector3.zero);
                for (int p = 1; p < ns; p++) cx.Encapsulate(sobraBuf[p]);
                cx.Expand(Mathf.Max(raioApararNoAr, distAtravessou) * 2f);
                for (int j = 0; j < kites.Length; j++)
                {
                    var k = kites[j];
                    if (k == null || k == c || !k.Active || k.leve || j >= nFino.Length || nFino[j] < 2 || !caixas[j].Intersects(cx)) continue;
                    float d = MinDistancia(finos[j], nFino[j], sobraBuf, ns, out float fk, out float fs, out var pk, out var ps);
                    if (d > distAtravessou) continue;
                    // 07/12/2026 (reformulação do combate, item 13; vídeo 06.37.38): pegar a cortada no ar é ENROSCAR — a linha do jogador
                    // passa por cima/por baixo do pedaço de linha solta dela (troca de lado), cruzando com ângulo e velocidade. Encostar
                    // devagar ou correr junto ao longo da linha não pega (antes pegava sozinho a 0,5 m).
                    k.PontoNaLinha(fk, out var tk);
                    var ts = SobraTangente(ns, fs);
                    var nrm = Vector3.Cross(tk, ts);
                    float sen = nrm.magnitude;
                    var chave = (c, k);
                    enroscoVistos.Add(chave);
                    // Após um corte, aguardar que o par saia da faixa de contato.
                    if (fateouEmContato.Contains(chave))
                    {
                        if (d <= raioContato) continue;
                        fateouEmContato.Remove(chave);
                    }
                    if (sen < 1e-3f) { ladoEnrosco.Remove(chave); continue; }
                    float lado = Vector3.Dot(ps - pk, nrm / sen);
                    bool lembra = ladoEnrosco.TryGetValue(chave, out var antes);
                    ladoEnrosco[chave] = (lado, Time.time);
                    if (!lembra) continue;
                    float dtl = Mathf.Max(dt, Time.time - antes.t);
                    bool trocou = Mathf.Sign(lado) != Mathf.Sign(antes.lado) && Mathf.Abs(lado) + Mathf.Abs(antes.lado) < 2f * distAtravessou;
                    float vel = (Mathf.Abs(lado) + Mathf.Abs(antes.lado)) / Mathf.Max(1e-3f, dtl);
                    if (!trocou || sen < Mathf.Sin(enroscoAnguloMin * Mathf.Deg2Rad) || vel < enroscoVelMin) continue;
                    if (k.Puxando)
                    {
                        ladoEnrosco.Remove(chave);
                        if (c.FatearSobra(fs, dt))
                        {
                            fateouEmContato.Add(chave);
                            Fateadas++;
                            Audio.SomLinhaCortando.Tocar(ps, !k.leve);
                        }
                        break;
                    }
                    if (k.slack || !(k.tension > 0f)) continue;
                    Debug.Log($"[Enrosco] linha de {k.owner} enroscou a cortada de {c.owner}: ângulo {Mathf.Asin(Mathf.Min(1f, sen)) * Mathf.Rad2Deg:0}° vel {vel:0.0} m/s");
                    ladoEnrosco.Remove(chave);
                    c.ApararNoAr(k, fk);
                    break;
                }
            }
            // pares que não estão mais perto saem da memória
            velhosEnrosco.Clear();
            foreach (var kv in ladoEnrosco) if (!enroscoVistos.Contains(kv.Key)) velhosEnrosco.Add(kv.Key);
            foreach (var kk in velhosEnrosco) ladoEnrosco.Remove(kk);
            velhosEnrosco.Clear();
            foreach (var par in fateouEmContato) if (!enroscoVistos.Contains(par)) velhosEnrosco.Add(par);
            foreach (var par in velhosEnrosco) fateouEmContato.Remove(par);
        }
        /// <summary>07/12/2026 (item 13): ângulo mínimo (°) entre a linha e o pedaço solto da cortada para enroscar.</summary>
        public float enroscoAnguloMin = 30f;
        /// <summary>07/12/2026 (item 13): velocidade mínima (m/s) da linha atravessando o pedaço solto para enroscar.</summary>
        public float enroscoVelMin = 1.5f;
        readonly Dictionary<(Pipa, Pipa), (float lado, float t)> ladoEnrosco = new Dictionary<(Pipa, Pipa), (float, float)>();
        readonly HashSet<(Pipa, Pipa)> enroscoVistos = new HashSet<(Pipa, Pipa)>();
        readonly HashSet<(Pipa, Pipa)> fateouEmContato = new HashSet<(Pipa, Pipa)>();
        readonly List<(Pipa, Pipa)> velhosEnrosco = new List<(Pipa, Pipa)>();
        Vector3 SobraTangente(int ns, float f)
        {
            float x = Mathf.Clamp01(f) * (ns - 1); int a = Mathf.Min(ns - 2, Mathf.FloorToInt(x));
            var t = sobraBuf[a + 1] - sobraBuf[a];
            return t.sqrMagnitude > 1e-8f ? t.normalized : Vector3.up;
        }

        // ------------------------------------------------ 07/12/2026 (reformulação do combate, item 12): linha corta rabiola
        /// <summary>Distância (m) da linha até a rabiola que conta como encostar (a fita tem ~3 cm; a linha, mm).</summary>
        public float raioRabiola = 0.12f;
        /// <summary>Linha mais frouxa que isto (taut) não corta a rabiola (só encosta).</summary>
        public float tautCortaRabiola = 0.3f;
        readonly Vector3[] rabBuf = new Vector3[32];
        /// <summary>Rabiolas cortadas por esta instância (diagnóstico/teste).</summary>
        public int RabiolasCortadas { get; private set; }
        /// <summary>
        /// A linha esticada de uma pipa no ar que encosta na rabiola de outra (no ar ou cortada caindo) corta a rabiola no ponto do
        /// contato (<see cref="Pipa.CortarRabiola"/>). Caixa em volta da rabiola antes da conta fina (segmento × segmento).
        /// </summary>
        /// <summary>08/12/2026 (Eduardo, vídeo: "a rabiola não pode encostar em nada que já corta ... se alguém realmente tentar cortar"):
        /// linha que só encosta na rabiola passa por ela; corta só quem está tentando — o jogador dando puxões (<see cref="Pipa.Puxando"/>)
        /// ou a criança caçando esta pipa (<see cref="Pipa.cacando"/>) e puxando a linha (<see cref="Serrando"/>).</summary>
        bool TentandoCortarRabiola(Pipa l, Pipa k) => l.Puxando || (l.cacando == k && Serrando(l));

        void CortarRabiolas(Pipa[] kites)
        {
            for (int i = 0; i < kites.Length; i++)
            {
                var k = kites[i];
                if (k == null) continue;
                int nr = k.PontosRabiola(rabBuf);
                if (nr < 3)
                {
                    // 07/12/2026: pipa-modelo — a cauda com física (CaudaFisica) é conferida contra cada linha esticada perto dela
                    if (k.tail || !(k.Active || k.state == EstadoPipa.Cortada) || k.CaudaModelo == null) continue;
                    var px = new Bounds(k.position, Vector3.one * 8f);
                    for (int j = 0; j < kites.Length; j++)
                    {
                        var l = kites[j];
                        if (l == null || l == k || !l.Active || l.taut < tautCortaRabiola || !TentandoCortarRabiola(l, k) || j >= nFino.Length || nFino[j] < 2 || !caixas[j].Intersects(px)) continue;
                        if (k.CortarCaudaModelo(finos[j], nFino[j], raioRabiola)) { RabiolasCortadas++; Debug.Log($"[Rabiola] linha de {l.owner} cortou a cauda do modelo de {k.owner} (sobrou {k.CaudaModelo.FracaoRestante:P0})"); break; }
                    }
                    continue;
                }
                var cx = new Bounds(rabBuf[0], Vector3.zero);
                for (int p = 1; p < nr; p++) cx.Encapsulate(rabBuf[p]);
                cx.Expand(raioRabiola * 2f);
                for (int j = 0; j < kites.Length; j++)
                {
                    var l = kites[j];
                    if (l == null || l == k || !l.Active || l.taut < tautCortaRabiola || !TentandoCortarRabiola(l, k) || j >= nFino.Length || nFino[j] < 2 || !caixas[j].Intersects(cx)) continue;
                    if (MinDistancia(finos[j], nFino[j], rabBuf, nr, out _, out float fr, out _, out var pr) > raioRabiola) continue;
                    int idx = Mathf.RoundToInt(fr * (nr - 1));
                    if (k.CortarRabiola(idx)) { RabiolasCortadas++; Debug.Log($"[Rabiola] linha de {l.owner} cortou a rabiola de {k.owner} no laço {idx} (sobrou {k.FracaoRabiola:P0})"); }
                    break;
                }
            }
        }

        /// <summary>Menor distância entre as duas linhas; <paramref name="fa"/>/<paramref name="fb"/> = onde (0 = mão, 1 = pipa) em cada uma.</summary>
        static float MinDistancia(Vector3[] a, int na, Vector3[] b, int nb, out float fa, out float fb, out Vector3 pa, out Vector3 pb)
        {
            float best = float.PositiveInfinity;
            fa = fb = 0.5f; pa = pb = default;
            for (int i = 0; i + 1 < na; i++)
                for (int j = 0; j + 1 < nb; j++)
                {
                    ObstaculosPipa.PontosMaisPerto(a[i], a[i + 1], b[j], b[j + 1], out var p, out var q, out float s);
                    float d = Vector3.Distance(p, q);
                    if (d >= best) continue;
                    best = d; pa = p; pb = q;
                    float lb = (b[j + 1] - b[j]).sqrMagnitude;
                    float t = lb > 1e-8f ? Mathf.Clamp01(Vector3.Dot(q - b[j], b[j + 1] - b[j]) / lb) : 0f;
                    fa = (i + s) / Mathf.Max(1, na - 1); fb = (j + t) / Mathf.Max(1, nb - 1);
                }
            return best;
        }
    }
}
