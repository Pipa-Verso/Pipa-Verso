using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>O que o personagem está fazendo com a pipa (define a animação do corpo).</summary>
    public enum AcaoPipa { Nenhuma, Segurar, Puxar, Recolher }

    public class Intencao
    {
        /// <summary>Direção desejada no mundo (plano XZ), comprimento 0..1.</summary>
        public Vector3 dir;
        /// <summary>01/12/2026: eixo frente/trás do comando (W/S, analógico) sem a câmera, −1..1. Escada de agarrar: W sobe e S desce
        /// sempre (pela direção da câmera, vindo da laje a câmera olha para fora e W descia; de lado não andava).</summary>
        public float frente;
        public bool run, jump, rolar, soco, chute;
        /// <summary>09/12/2026: Espaço (A do controle, "pular" no toque) apertado agora — segurar o 2º toque no ar abre o planador.</summary>
        public bool pularSegurando;
        /// <summary>Mergulhar (afundar) nadando: clique esquerdo do mouse / botão 1 do controle.</summary>
        public bool mergulhar;
        /// <summary>Se definido, o personagem olha para este ângulo (yaw do Three) em vez da direção do movimento.</summary>
        public float? faceYaw;
    }

    /// <summary>
    /// Jogador (Player.ts): cápsula com CharacterController, pulo, escada,
    /// subida na laje (pular e agarrar, pendurado, subir), poses de espera e a
    /// escolha da animação pelo estado.
    /// </summary>
    public class Jogador : MonoBehaviour, IFontePose, IFontePosePernas, IFontePoseTronco
    {
        /// <summary>
        /// 29/10/2026 (60 fps no PC fraco): o jogador da cena, guardado. FindFirstObjectByType varre os ~170 mil objetos da cidade
        /// (2,7 ms cada) e ~25 scripts faziam isso no Update. Some (destruído ou desativado) → procura de novo, no máximo 1 vez por quadro.
        /// </summary>
        public static Jogador Atual
        {
            get
            {
                if (atual != null && atual.gameObject.activeInHierarchy) return atual;
                if (quadroBusca == Time.frameCount) return null;
                quadroBusca = Time.frameCount;
                atual = FindFirstObjectByType<Jogador>();
                return atual;
            }
        }
        static Jogador atual; static int quadroBusca = -1;

        // cápsula do tamanho de uma criança: com raio largo (0,42) ela apoiava pela curva nas
        // bordas de calçada e degraus e o corpo ficava acima do piso; a altura total segue 1,84 m
        const float RAIO = 0.32f;
        const float MEIA_ALTURA = 0.6f;
        const float CENTRO_AOS_PES = MEIA_ALTURA + RAIO;
        // abaixo de 0,25 m o degrau automático (stepOffset 0,2) e o pulo resolvem; acima de 2,4 m não há clipe
        const float ESCALAR_MIN = 0.25f;
        const float ESCALAR_MAX = 2.4f;
        const float PULO_SUBIDA_MAX = 1.35f;
        const float TEMPO_PENDURADO = 0.3f;
        /// <summary>03/11/2026 (Eduardo: pular/escalar muro "tem que ser rapidão"): ritmo da travessia (1 = clipe do Blender).
        /// Só o tempo muda: poses, apoios e contatos são os mesmos quadros (indexados pelo quadro, não pelo tempo).</summary>
        const float VELOCIDADE_TRAVESSIA = 1.7f;
        /// <summary>Alcance do raio que acha o muro ao apertar Espaço (m). Era 0,85; acima de ~1,05 o pé patina até o 1º apoio.</summary>
        const float ALCANCE_MURO = 1.05f;
        const float VEL_ESCALAR = 1.6f;
        const float GRAVIDADE_ESCALAR = 13f;
        static readonly string[] Fidgets = { "idle_olhar", "idle_tedio", "idle_bocejo", "idle_feliz" };

        class Escalada
        {
            public string fase; // impulso, pular, pendurado, subir
            public float t, yaw, antic, flight, vy0, climbDur, jumpScale, climbScale;
            public Vector3 start, hang, end, contatoTopo, dentroParede;
            public Personagem.MovRaiz climbRoot;
            public Vector3[] caminho;
            public float[] caminhoDistancia;
            public float caminhoComprimento;
            // escalada calculada (Blender, altura real do muro) aplicada no Genies
            public string clipe; public int quadros; public Vector3 origem; public Quaternion rot; public float ajusteY, ajusteS;
            // travessia (clipe Humanoid do Blender + motion warping): borda real vs borda do clipe
            public MetaTravessia meta; public float difBorda, difAltura;
        }

        /// <summary>
        /// Trajetória de um clipe de travessia (Blender, Resources/Travessia/*_meta.json): referencial do clipe com os pés
        /// na origem, frente +Z, borda do muro em z = borda_z e topo em y = altura.
        /// </summary>
        public class MetaTravessia
        {
            /// <summary>
            /// O FBX tem a origem 0,45 m à frente da partida (travessia.py: z_meta = -y_blender + 0,45), então no clipe
            /// importado o corpo começa em z = -0,45. Medido no jogo: quadril em z = -0,437 no quadro 0.
            /// </summary>
            public const float ORIGEM_FBX = 0.45f;
            public string clipe;
            public float altura, bordaZ, fps;
            public int quadros;
            /// <summary>Altura do tornozelo no Blender (TORN em travessia.py): classifica pé no chão / no topo.</summary>
            const float TORN = 0.0765f;
            /// <summary>
            /// Por quadro: fração já aplicada do ajuste horizontal (0→1 até o 1º apoio) e vertical. A raiz segue o apoio
            /// que sustenta o corpo: 0 enquanto algum pé está no chão, 1 quando só há apoios no topo (mãos ou pés), e
            /// rampa linear nos trechos sem contato (voo). Assim mãos e pés só precisam de correção pequena por IK.
            /// </summary>
            public float[] ajusteH, ajusteV;
            /// <summary>Por quadro: peso (0..1, rampa de 3 quadros) de cada apoio: mãos no topo, pés no chão, pés no topo.</summary>
            public float[] apoioE, apoioD, peChaoE, peChaoD, peTopoE, peTopoD;
            public Vector3 quadrilFim;

            public float Duracao => (quadros - 1) / fps;

            static readonly Dictionary<string, MetaTravessia> cache = new Dictionary<string, MetaTravessia>();
            // faixas de projeto dos clipes (travessia.py): degrau alto, subida baixa, média e alta
            static readonly (string nome, float ate)[] Faixas =
                { ("travessia_045", 0.60f), ("travessia_085", 1.10f), ("travessia_135", 1.60f), ("travessia_200", 9f) };

            /// <summary>
            /// Clipe para a altura real: o primeiro cuja altura de projeto fica até 12 cm abaixo do muro. Baixar a raiz
            /// para um muro mais baixo é sempre possível (braços e pernas dobram); subir mais que isso exigiria membros
            /// mais longos (as mãos não alcançariam o topo com os pés no chão). Acima do clipe mais alto, fica ele com o
            /// pulo ajustado. O degrau alto (0,45) vale até 0,57 m: sem mãos, só o pé sobe mais.
            /// </summary>
            public static MetaTravessia MaisProxima(float h, Personagem m)
            {
                MetaTravessia melhor = null;
                foreach (var (nome, ate) in Faixas)
                {
                    if (m == null || !m.Tem(nome)) continue;
                    var mt = Carregar(nome);
                    if (mt == null) continue;
                    melhor = mt;
                    if (mt.altura + 0.12f >= h) return mt;
                }
                return melhor;
            }

            static MetaTravessia Carregar(string nome)
            {
                if (cache.TryGetValue(nome, out var c)) return c;
                var ta = Resources.Load<TextAsset>("Travessia/" + nome + "_meta");
                if (ta == null) { cache[nome] = null; return null; }
                var j = Newtonsoft.Json.Linq.JObject.Parse(ta.text);
                var traj = (Newtonsoft.Json.Linq.JArray)j["traj"];
                int n = traj.Count;
                var mt = new MetaTravessia
                {
                    clipe = nome, altura = (float)j["altura"], bordaZ = (float)j["borda_z"], fps = (float)j["fps"], quadros = n,
                    ajusteH = new float[n], ajusteV = new float[n], apoioE = new float[n], apoioD = new float[n],
                    peChaoE = new float[n], peChaoD = new float[n], peTopoE = new float[n], peTopoD = new float[n],
                };
                Vector3 V(int i, string k) { var a = traj[i][k]; return new Vector3((float)a[0], (float)a[1], (float)a[2]); }
                // Contatos medidos na própria trajetória (as janelas mao_E/mao_D do JSON eram estreitas e faltavam na de 1,35 m).
                // mão: palma a menos de 8 cm do topo e já sobre a borda; pé no chão: tornozelo na altura de repouso antes da
                // borda; pé no topo: tornozelo na altura de repouso sobre o topo e além da borda.
                bool MaoApoiada(int i, string mao, string dedos)
                {
                    var palma = Vector3.Lerp(V(i, mao), V(i, dedos), 0.6f);
                    return Mathf.Abs(palma.y - mt.altura) < 0.08f && palma.z > mt.bordaZ - 0.08f;
                }
                bool PeNoChao(int i, string pe) { var p = V(i, pe); return p.y < TORN + 0.02f && p.z < mt.bordaZ - 0.03f; }
                bool PeNoTopo(int i, string pe) { var p = V(i, pe); return Mathf.Abs(p.y - (mt.altura + TORN)) < 0.025f && p.z > mt.bordaZ - 0.02f; }
                // peso com rampa de 3 quadros; trechos de contato com menos de 4 quadros são ruído
                void Pesos(System.Func<int, bool> contato, float[] peso)
                {
                    var bruto = new bool[n];
                    for (int i = 0; i < n;)
                    {
                        if (!contato(i)) { i++; continue; }
                        int k = i; while (k < n && contato(k)) k++;
                        if (k - i >= 4) for (int q = i; q < k; q++) bruto[q] = true;
                        i = k;
                    }
                    for (int i = 0; i < n; i++)
                    {
                        if (!bruto[i]) continue;
                        int ini = i; while (ini > 0 && bruto[ini - 1]) ini--;
                        int fim = i; while (fim < n - 1 && bruto[fim + 1]) fim++;
                        peso[i] = Mathf.Clamp01(Mathf.Min((i - ini + 3) / 3f, (fim + 3 - i) / 3f));
                    }
                }
                Pesos(i => MaoApoiada(i, "maoE", "dedosE"), mt.apoioE);
                Pesos(i => MaoApoiada(i, "maoD", "dedosD"), mt.apoioD);
                Pesos(i => PeNoChao(i, "peE"), mt.peChaoE);
                Pesos(i => PeNoChao(i, "peD"), mt.peChaoD);
                Pesos(i => PeNoTopo(i, "peE"), mt.peTopoE);
                Pesos(i => PeNoTopo(i, "peD"), mt.peTopoD);
                // 1º apoio no topo (mão ou pé): até lá a raiz corrige a distância horizontal à borda
                int primeiro = -1;
                for (int i = 0; i < n && primeiro < 0; i++)
                    if (mt.apoioE[i] >= 1f || mt.apoioD[i] >= 1f || mt.peTopoE[i] >= 1f || mt.peTopoD[i] >= 1f) primeiro = i;
                if (primeiro <= 0) primeiro = Mathf.Max(1, n / 4);
                // raiz: 0 enquanto algum pé está no chão (a perna de apoio não pode esticar além do comprimento), 1 só
                // com apoios no topo, rampa linear no voo e 1 no fim. Ao sair do chão a passagem para 1 leva pelo menos
                // 8 quadros (as mãos apoiadas absorvem o resto por IK, dobrando os braços), sem salto do corpo.
                var alvo = new float[n]; var definido = new bool[n];
                for (int i = 0; i < n; i++)
                {
                    bool chao = mt.peChaoE[i] >= 1f || mt.peChaoD[i] >= 1f;
                    bool topo = mt.apoioE[i] >= 1f || mt.apoioD[i] >= 1f || mt.peTopoE[i] >= 1f || mt.peTopoD[i] >= 1f;
                    if (chao) { alvo[i] = 0f; definido[i] = true; }
                    else if (topo) { alvo[i] = 1f; definido[i] = true; }
                }
                alvo[n - 1] = 1f; definido[n - 1] = true;
                if (!definido[0]) { alvo[0] = 0f; definido[0] = true; }
                for (int i = 0; i < n; i++)
                {
                    if (definido[i]) continue;
                    int a = i - 1; int b = i + 1; while (!definido[b]) b++;
                    alvo[i] = Mathf.Lerp(alvo[a], alvo[b], (i - a) / (float)(b - a));
                    definido[i] = true;
                }
                int ultimoChao = -1;
                for (int i = 0; i < n; i++)
                {
                    if (alvo[i] <= 0f) ultimoChao = i;
                    else if (ultimoChao >= 0) alvo[i] = Mathf.Min(alvo[i], (i - ultimoChao) / 8f);
                }
                alvo[n - 1] = 1f;
                for (int i = 0; i < n; i++) mt.ajusteV[i] = alvo[i];
                for (int i = 0; i < n; i++) mt.ajusteH[i] = Mathf.SmoothStep(0f, 1f, i / (float)primeiro);
                mt.quadrilFim = V(n - 1, "quadril");
                cache[nome] = mt;
                return mt;
            }

            public float Amostra(float[] serie, float quadro)
            {
                int i = Mathf.Clamp(Mathf.FloorToInt(quadro), 0, quadros - 1);
                int k = Mathf.Min(i + 1, quadros - 1);
                return Mathf.Lerp(serie[i], serie[k], quadro - i);
            }
        }
        /// <summary>O avatar Genies aplica animações calculadas (PoseCalculadaGenies) — ligado pelo JogoDemo.</summary>
        public bool poseGenies;

        // velocidades próximas às de uma pessoa (o passo das animações acompanha)
        // 12/11/2026 (Eduardo, vídeo "Andar devagar": "o andar ser metade dessa velocidade que ele está correndo atualmente" e o correr
        // "um pouco mais rápido"): andar 2,0 → 2,6 (metade do correr antigo de 5,2) e correr 5,2 → 6,2 (+19 %). Valem no quarto; na cidade
        // quem escreve aqui a cada quadro é o GTA4.AplicadorMovimento (ParametrosMovimento, os mesmos números).
        // 01/12/2026 (Eduardo, vídeo do andar: passo curto e rápido, braço de avião): andar 2,6 → 1,6 com o andar_natural (Walk_Loop da
        // Quaternius, ANDAR_NOVO): a 2,6 m/s o ciclo tocava a ~212 passos/min (marcha atlética). O correr fica 6,2.
        public float andar = 1.6f, correr = 6.2f, pulo = 6.5f, gravidade = 22f;
        /// <summary>12/11/2026: velocidade (m/s) em que os ciclos aprovados "andar"/"correr" (Resources/AnimacoesJogadorGenies) foram
        /// gravados — passada a 1×, medida no Play com o pé parado no apoio (tools/agentes_12-11/t17_andar). A animação toca a
        /// speed / esta (antes usava andar/correr: mudar a velocidade do jogador fazia o pé patinar).</summary>
        public const float VEL_CLIPE_ANDAR = 2.0f, VEL_CLIPE_CORRER = 6.2f;   // 04/12/2026 (item 11): correr 5,2 → 6,2, a constante usada em todo lugar (Personagem.NaturalGenies["correr"]); aqui só serve de reserva
        /// <summary>13/11/2026 (t17 rodada6, Eduardo: "Sim, pode fazer o andar"): ciclo de andar NOVO do jogador, feito no Blender para
        /// 2,6 m/s (genies_andar_2m6_APROVAR_2026-11-13.blend, ação andar_2m6) — o pé de apoio fica parado no chão. O "andar" antigo
        /// (1,21 m/s) continua sendo o dos moradores.
        /// 01/12/2026: agora é o andar em uso — o <see cref="ANDAR_NATURAL"/> quando o clipe existe em Resources; sem ele, o
        /// <see cref="ANDAR_JOGADOR"/> de 2,6 m/s exatamente como antes. Também é o andar dos NPCs (Personagem.ANDAR_NOVO_NPC).</summary>
        public static string ANDAR_NOVO => TemAndarNatural ? ANDAR_NATURAL : ANDAR_JOGADOR;
        public static float VEL_CLIPE_ANDAR_NOVO => TemAndarNatural ? VEL_CLIPE_ANDAR_NATURAL : VEL_CLIPE_ANDAR_JOGADOR;
        public const string ANDAR_JOGADOR = "andar_jogador";
        public const float VEL_CLIPE_ANDAR_JOGADOR = 2.6f;
        /// <summary>
        /// 01/12/2026 (Eduardo, vídeo do andar: braços abertos "de avião", quase sem balanço, passo curto e rápido — "procura no unity
        /// assets essa animação base e use o que temos no unity pra esse andar"): Walk_Loop da Quaternius (Quaternius_UAL.fbx), copiado
        /// para Resources/AnimacoesJogadorGenies pelo ExtrairAndarQuaternius (editor). Ciclo de 1,333 s (30 fps, 40 quadros) = 90
        /// passos/min a 1×, braço solto rente ao corpo.
        /// Velocidade natural ESTIMADA no FBX (sem Unity aberto): tornozelo do pé de apoio, chapado no chão, recua a 1,05 (E) / 1,13 (D)
        /// m/s no manequim da Quaternius (perna 0,830 m, quadril a 0,92 m) → 1,09 m/s; no Genies (perna 0,668 m, quadril 0,745 m) a
        /// passada encolhe ×0,80 → 0,88 m/s. 04/12/2026 (item 11): CONFIRMADO pelas curvas do clipe — pé no apoio recua 1,20 u/s × humanScale
        /// 0,745 = 0,89 m/s. O correr usado é 6,2 m/s (VEL_CLIPE_CORRER, NaturalGenies["correr"]). A 1,6 m/s (andar) toca a 1,8× (~164
        /// passos/min, pé parado no apoio).
        /// </summary>
        public const string ANDAR_NATURAL = "andar_natural";
        public const float VEL_CLIPE_ANDAR_NATURAL = 0.88f;
        static int andarNovo = -1, andarNatural = -1;
        static bool TemAndarNovo { get { if (andarNovo < 0) andarNovo = Resources.Load<AnimationClip>("AnimacoesJogadorGenies/" + ANDAR_NOVO) != null ? 1 : 0; return andarNovo == 1; } }
        /// <summary>01/12/2026: o andar_natural está em Resources (o ExtrairAndarQuaternius já rodou no editor).</summary>
        public static bool TemAndarNatural { get { if (andarNatural < 0) andarNatural = Resources.Load<AnimationClip>("AnimacoesJogadorGenies/" + ANDAR_NATURAL) != null ? 1 : 0; return andarNatural == 1; } }
        /// <summary>Velocidade na escada ao longo do lance (m/s). Correndo: 1,35 (5 passos/s, o máximo real degrau a degrau);
        /// andando: 0,6 (2,2 passos/s). A passada aprovada acelera junto (roda no ritmo da velocidade), sem escorregar.
        /// Na diagonal a passada é mais longa: divide por cos(ângulo).</summary>
        public float andarEscada = 0.6f, correrEscada = 1.35f;
        /// <summary>
        /// 03/11/2026 (Eduardo: "o jogador e os NPCs precisam ANDAR enquanto empinam"): com a pipa no ar o jogador anda com WASD
        /// nesta velocidade (m/s, sem correr). O tronco e os braços ficam na pose aprovada de empinar (Jogo.PosePipa) e as pernas
        /// fazem a caminhada (PesoPernas → 0 em <see cref="misturaPernasPipa"/> s). A mão da linha é puxada para o lado da pipa
        /// pela varredura aprovada (empinar_lados, quadro 0 = direita … 30 = esquerda): <see cref="arcoVarreduraPipa"/> graus
        /// entre o corpo e a pipa levam a mão até o fim da varredura (só andando; parado o corpo vira para a pipa, como antes).
        /// </summary>
        public float andarEmpinando = 1.3f, misturaPernasPipa = 0.2f, arcoVarreduraPipa = 60f;
        /// <summary>A pipa está no ar e o jogador empinando (o Jogo põe a cada passo): limita a velocidade a andarEmpinando.</summary>
        [System.NonSerialized] public bool comPipaNoAr;
        /// <summary>
        /// 11/11/2026 (Eduardo, item 10: "pulo perto da parede no quarto leva para cima do teto"): sem pulo. O Espaço junto à parede
        /// do quarto achava o telhado da sala (2,4–3,25 m acima) como topo de laje e a EscaladaLaje subia o jogador para fora. Com
        /// isto ligado (o Jogo põe a cada passo: salas do Prólogo e salas fechadas) o Espaço não pula nem escala nada.
        /// </summary>
        [System.NonSerialized] public bool semPulo;

        public Personagem personagem;
        public CharacterController cc;
        public bool grounded;
        /// <summary>Guinada (convenção do Three: 0 = +Z).</summary>
        public float facing;
        public float speed;
        public string emote;
        /// <summary>Pose das cenas de loja (sentado, segurando a pipa…): fica nela até voltar a null.</summary>
        public string poseFixa;
        /// <summary>Preso no lugar nas cenas de loja: sem andar nem gravidade; vira para <see cref="facing"/>.</summary>
        public bool congelado;
        /// <summary>
        /// Pés com IK (PesNoChao) no corpo visível: na escada usa a caminhada normal e o IK põe
        /// cada pé no degrau. A animação de escada já sobe/desce os pés e, somada ao IK, agachava.
        /// </summary>
        public bool pesComIK;
        /// <summary>Velocidade vertical suavizada (m/s): positiva subindo escada/rampa.</summary>
        public float climb;
        Escalada escalada;
        public bool Escalando => escalada != null;
        public AcaoPipa AcaoAtualPipa { get; private set; }
        public float PesoMaosEscalada
        {
            get
            {
                if (escalada == null || escalada.fase == "travessia") return 0f;
                var c = escalada;
                if (c.fase == "impulso") return Mathf.SmoothStep(0f, 0.35f, c.t / c.antic);
                if (c.fase == "pular") return Mathf.Lerp(0.35f, 1f, c.t / Mathf.Max(0.1f, c.flight));
                if (c.fase == "subir") return 1f - Mathf.SmoothStep(0f, 1f, (c.t / c.climbDur - 0.6f) / 0.4f);
                return 1f;
            }
        }
        /// <summary>Alvos de mão no topo real detectado para a IK procedural de escalada.</summary>
        public bool AlvosEscalada(out Vector3 esquerda, out Vector3 direita)
        {
            esquerda = direita = Vector3.zero;
            if (escalada == null || escalada.fase == "travessia") return false;
            var c = escalada;
            var apoio = c.contatoTopo - c.dentroParede * 0.035f + Vector3.up * 0.06f;
            // Alvos anatômicos no rig Unity: a convenção espelhada do Three troca esquerda/direita.
            var lado = transform.right * 0.22f;
            esquerda = apoio - lado;
            direita = apoio + lado;
            return true;
        }

        /// <summary>
        /// Travessia: a borda real difere da do clipe em altura. Enquanto a mão está apoiada, ela sobe/desce exatamente
        /// a parte dessa diferença que o corpo ainda não absorveu (o resto já foi pelo ajuste vertical da raiz).
        /// </summary>
        public bool CorrecaoMaosTravessia(out Vector3 delta, out float pesoE, out float pesoD)
        {
            delta = Vector3.zero; pesoE = pesoD = 0f;
            if (!ApoiosTravessia(out var a)) return false;
            delta = a.deltaMao; pesoE = a.maoE; pesoD = a.maoD;
            return pesoE > 0f || pesoD > 0f;
        }

        public struct Apoios
        {
            /// <summary>Pesos (0..1) dos apoios neste instante.</summary>
            public float maoE, maoD, peChaoE, peChaoD, peTopoE, peTopoD;
            /// <summary>Correção das mãos apoiadas (diferença de altura ainda não absorvida pela raiz).</summary>
            public Vector3 deltaMao;
            /// <summary>Superfícies reais: chão de partida e topo do obstáculo (y no mundo).</summary>
            public float yChao, yTopo;
            /// <summary>Ponto da borda real e direção horizontal para dentro do obstáculo.</summary>
            public Vector3 borda, dentro;
        }

        /// <summary>Apoios da travessia neste quadro, para a IK de mãos e pés cravar nas superfícies reais.</summary>
        public bool ApoiosTravessia(out Apoios a)
        {
            a = default;
            var c = escalada;
            if (c == null || c.fase != "travessia") return false;
            var mt = c.meta;
            float q = c.t * mt.fps;
            a.maoE = mt.Amostra(mt.apoioE, q); a.maoD = mt.Amostra(mt.apoioD, q);
            a.peChaoE = mt.Amostra(mt.peChaoE, q); a.peChaoD = mt.Amostra(mt.peChaoD, q);
            a.peTopoE = mt.Amostra(mt.peTopoE, q); a.peTopoD = mt.Amostra(mt.peTopoD, q);
            a.deltaMao = Vector3.up * (c.difAltura * (1f - mt.Amostra(mt.ajusteV, q)));
            a.yChao = c.start.y - folgaChao;
            a.yTopo = c.contatoTopo.y;
            a.borda = c.contatoTopo; a.dentro = c.dentroParede;
            return true;
        }

        float verticalSpeed;
        bool naEscada;

        // ---- escada calculada: ciclos de captura (CMU) ajustados no Blender à geometria exata dos lances
        /// <summary>Clipes de ciclo (2 degraus) e posição do quadril no início do ciclo, no referencial do Blender (m).</summary>
        const string CLIPE_SUBIR = "escada_genies", CLIPE_DESCER = "descer_genies";
        const float QUINA_BLENDER = 0.6f;
        EscadaDef escada, escadaAnt; float sEscada, tEscada; int sentidoEscada = 1;
        bool correndoNaEscada;
        // ---- ciclos aprovados (01/10/2026): retas, diagonais (25°/45° subindo, 25° descendo) e viradas no meio do lance
        const float FPS_POSE = 30f;
        /// <summary>Ângulo da passada em relação ao eixo do lance (graus, + = para a direita), já limitado ao que tem animação.</summary>
        float anguloEscada, anguloEscadaAlvo;
        /// <summary>Andando ao longo do degrau (mais de 65° do eixo): usa a caminhada normal.</summary>
        bool lateralNaEscada;
        /// <summary>Meio ciclo (um degrau) de defasagem por sentido, depois de uma virada (0 ou 0,5).</summary>
        float faseOffSubir, faseOffDescer, faseAnt = -1f;
        bool viraPendente, virando;
        string viraClipe; float viraT, viraFaseFim, viraYaw0, viraGiro; int viraQuadros, viraSentidoNovo;
        Vector3 viraOrigem; Quaternion viraRot;
        /// <summary>Segundo ciclo misturado (diagonal) e o peso dele; quadril alinhado à linha do jogador.</summary>
        public string PoseClipe2 { get; private set; }
        public float PoseMistura { get; private set; }
        public bool PoseZerarLateral { get; private set; }
        /// <summary>Transição suave entre duas animações em referenciais próprios (ciclo da escada &lt;-&gt; virada).</summary>
        public bool PoseTransicao { get; private set; }
        /// <summary>Giro extra do corpo em volta do quadril (escada): o corpo olha para onde o jogador olha, como no plano.</summary>
        public Quaternion PoseGiro { get; private set; } = Quaternion.identity;
        /// <summary>Tempo parado na escada: na inversão a velocidade passa por zero; mantém a pose da escada um instante.</summary>
        float escadaParadoT;
        int sentidoAnim;
        /// <summary>Fase da passada (0..1), rodando pelo tempo no ritmo da velocidade; -1 = recomeçar pela posição.</summary>
        float faseLivre = -1f, trocaT = 99f, fracaoAxial;
        const float TROCA_SENTIDO = 0.25f;
        public float PoseQuadro2 { get; private set; }
        public Vector3 PoseOrigem2 { get; private set; }
        public Quaternion PoseRot2 { get; private set; }
        /// <summary>Duração da transição entre o ciclo e a virada (s): o corpo desacelera/acelera em vez de parar seco.</summary>
        const float TRANS_VIRADA = 0.3f;
        /// <summary>Diferença entre a cápsula e o quadril da virada no início: some aos poucos (sem salto de posição).</summary>
        Vector3 viraDesvio;
        /// <summary>Progresso da virada (0..1) = quanto o corpo já girou de 180°; resposta do giro igual à do chão.</summary>
        float viraU;
        const float GIRO_VIRADA = 9f;
        string entClipe, saiClipe; float entFase0, saidaT = 99f; int entQuadros, entSentido, saiQuadro;
        Vector3 entOrigem, saiOrigem; Quaternion entRot, saiRot;
        /// <summary>Tocando o ciclo calculado da escada (pés exatos: o IK de pés fica desligado).</summary>
        public bool EscadaCalculada { get; private set; }
        /// <summary>Pose calculada a aplicar no Genies (PoseCalculadaGenies): recurso, quadro e referencial da animação no mundo.</summary>
        public string PoseClipe { get; private set; }
        public float PoseQuadro { get; private set; }
        public Vector3 PoseOrigem { get; private set; }
        public Quaternion PoseRot { get; private set; }
        /// <summary>Pose calculada de uma cena (cadeira, muro…) comandada de fora, quadro a quadro.</summary>
        public bool PoseCenaAtiva { get; private set; }
        /// <summary>Alguma pose calculada deve ser aplicada no Genies neste quadro.</summary>
        public bool PoseAtiva => PoseCenaAtiva || PosePeso > 0.001f;
        /// <summary>Peso da pose calculada sobre a animação normal (0..1): entra e sai da escada em 0,15 s, sem corte.</summary>
        public float PosePeso { get; private set; }
        /// <summary>O avatar do jogador é o mesmo corpo do Blender: quadril sem escala.</summary>
        public float PoseEscala => 1f;
        public void PoseCena(string clipe, float quadro, Vector3 origem, Quaternion rot)
        {
            PoseClipe = clipe; PoseQuadro = quadro; PoseOrigem = origem; PoseRot = rot; PoseCenaAtiva = true; cenaSaindo = false;
            PoseClipe2 = null; PoseMistura = 0f; PoseZerarLateral = false; PoseTransicao = false; PoseGiro = Quaternion.identity;
        }
        public void FimPoseCena() { PoseCenaAtiva = false; cenaSaindo = true; }
        /// <summary>29/10 T32: pose de cena (laje, escada de agarrar...) some no último quadro dela; antes a saída de escada
        /// fazia o quadro dar a volta (119 → 0/48 da subida da laje) durante os 0,15 s do fade.</summary>
        bool cenaSaindo;
        /// <summary>
        /// Pose de cena saindo de outra (ex.: empinar -> recolher): a anterior continua no quadro dela e some com
        /// <paramref name="pesoAnterior"/> (1 -> 0), as duas no mesmo referencial.
        /// </summary>
        public void PoseCenaTransicao(string clipe, float quadro, Vector3 origem, Quaternion rot, string anterior, float quadroAnterior, float pesoAnterior)
        {
            PoseCena(clipe, quadro, origem, rot);
            if (string.IsNullOrEmpty(anterior) || pesoAnterior <= 0.001f) return;
            PoseTransicao = true; PoseClipe2 = anterior; PoseQuadro2 = quadroAnterior;
            PoseOrigem2 = origem; PoseRot2 = rot; PoseMistura = pesoAnterior;
        }
        /// <summary>t02 15/11 rodada13: igual, com a anterior no PRÓPRIO referencial (ex.: pedalar → bunny hop: o pedalar vai com a
        /// bike que arfa e sobe, as mãos na manopla e os pés nos pedais).</summary>
        public void PoseCenaTransicao(string clipe, float quadro, Vector3 origem, Quaternion rot, string anterior, float quadroAnterior, float pesoAnterior, Vector3 origemAnterior, Quaternion rotAnterior)
        {
            PoseCenaTransicao(clipe, quadro, origem, rot, anterior, quadroAnterior, pesoAnterior);
            if (PoseTransicao) { PoseOrigem2 = origemAnterior; PoseRot2 = rotAnterior; }
        }
        /// <summary>Peso da pose de cena (entrada suave, ex.: engatar na escada de agarrar). 1 = pose inteira.</summary>
        public float PesoCena = 1f;
        /// <summary>Fração da pose de cena no quadril e nas pernas (08/10/2026: soco andando = 0, as pernas seguem a caminhada).</summary>
        public float PesoPernas = 1f;
        public float PosePesoPernas => PesoPernas;
        /// <summary>02/12/2026 (lote 02/12, item 10): golpe só no tronco e nos braços por cima da pose de cena (soco em cima do skate;
        /// quadril e pernas ficam na pose do skate). Comandado pelo Golpes quadro a quadro; peso 0 = desligado.</summary>
        public string TroncoClipe { get; private set; }
        public float TroncoQuadro { get; private set; }
        public float TroncoPeso { get; private set; }
        public void PoseTronco(string clipe, float quadro, float peso) { TroncoClipe = clipe; TroncoQuadro = quadro; TroncoPeso = Mathf.Clamp01(peso); }
        public void FimPoseTronco() { TroncoClipe = null; TroncoPeso = 0f; }
        /// <summary>Velocidade horizontal com inércia (m/s): acelera e freia em vez de mudar no ato.</summary>
        Vector3 velH;

        // ---- água (lago/riacho, 05/10/2026): na água rasa anda devagar; do peito para cima nada (nadar_APROVADA) ou boia
        //      parado (boiar_APROVADA), sem gravidade, com o corpo na altura da linha d'água das animações do Blender
        bool nadando;
        /// <summary>Está nadando/boiando (água acima do peito).</summary>
        public bool Nadando => nadando;
        const float AGUA_BOIAR = 1.007f, AGUA_NADAR = 0.845f, QUADRIL_BLENDER = 0.745f;   // linha d'água acima dos pés (Blender) e quadril em repouso
        // quadril abaixo da linha d'água nas animações aprovadas (Blender): boiar 0,262 m, nadar 0,03 m. O corpo é posto pelo
        // quadril REAL do avatar (no Unity ele fica ~0,12 m mais baixo em relação aos pés do que no Blender: a cabeça afundava)
        const float QUADRIL_SOB_AGUA_BOIAR = 0.262f, QUADRIL_SOB_AGUA_NADAR = 0.03f;
        float offQuadrilAgua = -1f;
        // velocidades do nado: AjustesNado (Resources/ajustes_nado.json). 12/11/2026 (Eduardo: "muito lento"): eram 1,3 / 1,9 m/s
        /// <summary>Altura do corpo do avatar em relação ao do Blender (o humanoide reaplica a pose pela altura do quadril).</summary>
        float EscalaCorpo => personagem != null && personagem.Animator != null && personagem.Animator.isHuman ? personagem.Animator.humanScale / QUADRIL_BLENDER : 1f;
        static float FundoAgua(Vector3 p, float agua) =>
            Physics.Raycast(new Vector3(p.x, agua + 0.3f, p.z), Vector3.down, out var h, 40f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : agua - 40f;

        /// <summary>Nado: entra com 1,10 m de água (escala do corpo) e sai abaixo de 0,95 m (histerese). Devolve true se nadou este passo.</summary>
        bool PassoAgua(float dt, Intencao intent)
        {
            var p = transform.position;
            float? nivel = AguaMundo.Nivel(p);
            if (nivel == null) { if (nadando) SairDaAgua(); return false; }
            float agua = nivel.Value, k = EscalaCorpo;
            float fundo = FundoAgua(p, agua), prof = agua - fundo;
            if (!nadando && prof >= 1.10f * k && agua - p.y > 0.85f * k) { nadando = true; verticalSpeed = 0f; }
            else if (nadando && prof < 0.95f * k) { SairDaAgua(); return false; }
            if (!nadando) return false;
            var dir = new Vector3(intent.dir.x, 0f, intent.dir.z);
            var aNado = AjustesNado.Atual;
            float vel = intent.run ? aNado.superficieSprint : aNado.superficie;
            velH = Vector3.MoveTowards(velH, dir * vel, (dir.sqrMagnitude > 0.0004f ? aNado.aceleracao : aNado.frenagem) * dt);
            float mov = Mathf.Clamp01(velH.magnitude / 0.6f);                    // 0 = boiando, 1 = nadando
            float alvoY = agua - Mathf.Lerp(AGUA_BOIAR, AGUA_NADAR, mov) * k;
            var an = personagem != null ? personagem.Animator : null;
            var bq = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Hips) : null;
            if (bq != null)
            {
                float hq = bq.position.y - p.y;                                   // quadril acima dos pés neste quadro
                offQuadrilAgua = offQuadrilAgua < 0f ? hq : Mathf.Lerp(offQuadrilAgua, hq, Mathf.Min(1f, dt * 1.2f));   // média suave: mantém o sobe-e-desce
                alvoY = agua - Mathf.Lerp(QUADRIL_SOB_AGUA_BOIAR, QUADRIL_SOB_AGUA_NADAR, mov) * k - offQuadrilAgua;
            }
            alvoY = Mathf.Max(alvoY, fundo + 0.02f);
            float dy = (alvoY - p.y) * Mathf.Min(1f, dt * 3f);
            var antes = transform.position;
            cc.Move(new Vector3(velH.x * dt, dy, velH.z * dt));
            var moved = transform.position - antes;
            speed = new Vector2(moved.x, moved.z).magnitude / dt;
            grounded = false; verticalSpeed = 0f; climb = 0f; escada = null; naEscada = false;
            if (dir.sqrMagnitude > 0.0004f) facing = Tri.DampAngle(facing, Tri.YawDe(dir), 5f, dt);
            transform.rotation = Tri.Rot(facing);
            return true;
        }

        void SairDaAgua() { nadando = false; verticalSpeed = 0f; offQuadrilAgua = -1f; }

        /// <summary>Depois de uma animação na água (ex.: Afundar), segue nadando com esta velocidade horizontal.</summary>
        public void ContinuarNado(Vector3 vel) { velH = new Vector3(vel.x, 0f, vel.z); }

        /// <summary>Passa a nadar na superfície (fim do mergulho de cabeça / subir à tona).</summary>
        public void EntrarNaAgua() { nadando = true; verticalSpeed = 0f; offQuadrilAgua = -1f; }

        /// <summary>Na água rasa (abaixo do nado) a velocidade cai com a profundidade: 1 seco, 0,45 com a água no peito.</summary>
        float FatorAguaRasa()
        {
            var n = AguaMundo.Nivel(transform.position);
            if (n == null) return 1f;
            float d = n.Value - transform.position.y;
            return d <= 0.05f ? 1f : Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(d / (0.9f * EscalaCorpo)));
        }
        /// <summary>Aceleração ao sair / frenagem ao parar no chão, e controle no ar (m/s²).</summary>
        const float CONTROLE_AR = 3.5f;
        public float aceleracao = 14f, frenagem = 20f, respostaGiro = 12f;   // GTA4 JOG-01: AplicadorMovimento escreve aqui
        bool jumpRunning;
        /// <summary>09/12/2026: pulo duplo agora — o Animar recomeça o clipe do pulo (mesma animação aprovada, do impulso).</summary>
        bool recomecarPulo;
        float idleTime, nextFidget = 8f, fidgetTime;
        string fidget;

        /// <summary>Posição dos pés.</summary>
        public Vector3 Posicao => transform.position;

        public void Configurar()
        {
            personagem = GetComponentInChildren<Personagem>();
            gameObject.layer = Tri.CamadaJogador;
            cc = GetComponent<CharacterController>();
            if (cc == null) cc = gameObject.AddComponent<CharacterController>();
            cc.radius = RAIO;
            cc.height = 2f * CENTRO_AOS_PES;
            cc.center = new Vector3(0, CENTRO_AOS_PES, 0);
            // 20 cm: meio-fio passa. Laje baixa, capô e mureta deixam de ser degrau automático.
            cc.stepOffset = 0.2f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.02f;
            cc.minMoveDistance = 0f;
            facing = Tri.YawDe(transform);
        }

        /// <summary>A última intenção recebida (o Planador lê a direção das teclas enquanto o Jogador está congelado).</summary>
        public Intencao UltimaIntencao { get; private set; }

        public void PassoFixo(float dt, Intencao intent)
        {
            if (semPulo) intent.jump = false;   // 11/11/2026 (item 10): no quarto o Espaço não pula nem escala
            UltimaIntencao = intent;
            if (congelado)
            {
                speed = 0f;
                grounded = true;
                verticalSpeed = 0f;
                velH = Vector3.zero;
                transform.rotation = Tri.Rot(facing);
                return;
            }
            if (escalada != null)
            {
                PassoEscalada(dt);
                return;
            }
            // afundar (mergulho de canivete, afundar_APROVADA 06/10): clique esquerdo do mouse enquanto nada
            if (nadando && intent.mergulhar && GetComponent<Afundar>() is Afundar af && af.Comecar()) return;
            if (PassoAgua(dt, intent)) return;                  // nadando/boiando (lago, riacho)
            // mergulho de cabeça em pé (06/10): na quina de frente para água funda, ou andando dentro do lago — clique esquerdo
            if (intent.mergulhar && grounded && GetComponent<Mergulho>() is Mergulho mb && mb.ComecarEmPe()) return;
            // 03/11/2026 (Eduardo: "não tá dando pra pular na escada"): o espelho do degrau seguinte passava no teste de muro e o
            // Espaço virava travessia de degrau alto. Na escada o Espaço é sempre pulo.
            if (intent.jump && grounded && escada == null && TentarEscalar()) return;
            // no ar: salto duplo ou queda de alto → tira a pipa e plana (Planador, aprovado no Blender em 05/10)
            // 09/12/2026 (Eduardo): o 2º toque no ar é o pulo duplo; o planador só abre segurando o Espaço desse 2º toque (ou caindo de alto)
            if (GetComponent<Planador>() is Planador pl)
            {
                if (grounded) pl.puloDuplo.NoChao();
                else
                {
                    if (pl.TentarComecar(intent, velH, verticalSpeed, dt, out bool puloDuploAgora)) return;
                    if (puloDuploAgora)
                    {
                        verticalSpeed = Mathf.Max(verticalSpeed, pl.ImpulsoPuloDuplo);
                        jumpRunning = (intent.run && speed > 0.3f) || speed > andar + 0.5f;
                        recomecarPulo = true;   // Animar: o clipe do pulo volta ao começo (2º impulso)
                    }
                }
            }
            // rolar (botão): cambalhota de parkour para onde está indo
            if (intent.rolar && grounded && GetComponent<Rolamento>() is Rolamento rb && rb.Comecar(intent.dir, speed)) return;
            // soco (botão): direto, e o segundo toque vira cruzado (Golpes)
            if (intent.soco && grounded && GetComponent<Golpes>() is Golpes gp && !gp.Ativo && gp.Socar()) return;
            // chute (botão B / Y do controle)
            if (intent.chute && grounded && GetComponent<Golpes>() is Golpes gc && !gc.Ativo && gc.Chutar()) return;
            // escada com histerese: entra acima de 0,25 m/s de subida/descida, só sai abaixo de 0,12
            // (sem isso, numa ladeira leve correndo, acelerava e freava em ciclos)
            naEscada = grounded && Mathf.Abs(climb) > (naEscada ? 0.12f : 0.25f);
            bool onStairs = naEscada;
            correndoNaEscada = intent.run && escada != null;
            if (virando) { PassoVirada(dt); return; }
            // no lance com ciclo calculado a velocidade é a do ciclo desde o 1º degrau (antes, só depois de detectar
            // a subida/descida: os primeiros passos saíam na velocidade do chão e a animação acelerava)
            // só na parte com degraus (passou do último degrau, em cima ou embaixo, já é o plano: acelera normal)
            bool cicloAqui = EscadaDoCiclo(escada) && NoLanceQuer(escada, intent);
            // velocidade da escada só nos degraus do lance com ciclo; fora deles (inclusive logo depois do último degrau,
            // quando a velocidade vertical ainda não zerou) é a do plano
            float vel = cicloAqui ? (correndoNaEscada ? correrEscada : andarEscada)
                      : onStairs && !EscadaDoCiclo(escada) && escada != null ? (intent.run ? correr : andar) * 0.32f
                      : (intent.run ? correr : andar);
            // na escada é igual ao plano: anda para onde o comando/câmera aponta e o corpo gira junto. A passada (ciclo
            // aprovado) é escolhida pela direção em relação ao lance: subir/descer e a diagonal mais próxima (até 45°
            // subindo, 25° descendo); o resto do giro o corpo faz em volta do quadril (PoseGiro)
            var dirIntent = new Vector3(intent.dir.x, 0f, intent.dir.z);
            lateralNaEscada = false;
            viraPendente = false;
            if (cicloAqui && dirIntent.sqrMagnitude > 0.0004f)
            {
                float da = Vector3.Dot(dirIntent.normalized, escada.Dir);
                int sentidoQuer = da >= 0f ? 1 : -1;
                float ang = Vector3.SignedAngle(escada.Dir * sentidoQuer, dirIntent, Vector3.up);
                // em qualquer ângulo a passada da escada continua (nunca congela): a diagonal mais próxima, e o resto
                // do giro o corpo faz em volta do quadril
                float lim = sentidoQuer > 0 ? 45f : 25f;
                anguloEscadaAlvo = Mathf.Clamp(ang, -lim, lim);
                // mesmo avanço ao longo do lance (o ritmo do ciclo), andando na diagonal a passada é mais longa
                vel /= Mathf.Cos(Mathf.Min(Mathf.Abs(ang), 60f) * Mathf.Deg2Rad);
            }
            anguloEscada = Mathf.MoveTowards(anguloEscada, anguloEscadaAlvo, 240f * dt);

            if (grounded)
            {
                verticalSpeed = intent.jump ? pulo : 0f;
                // 20/10/2026: pulo correndo só correndo (andando a velocidade já é 2,0 > 1,5 e o pulo andando virava o correndo);
                // o mesmo critério que escolhe a animação "correr"
                if (intent.jump) jumpRunning = (intent.run && speed > 0.3f) || speed > andar + 0.5f;
            }
            else
            {
                verticalSpeed -= gravidade * dt;
            }

            if (comPipaNoAr) vel = Mathf.Min(vel, andarEmpinando);   // 03/11/2026: andando com a pipa no ar
            // inércia: no chão acelera/freia rápido; no ar quase só mantém o impulso do pulo
            vel *= FatorAguaRasa();                             // água rasa: anda mais devagar
            var alvoVel = dirIntent * vel;
            float taxa = !grounded ? CONTROLE_AR : alvoVel.sqrMagnitude >= velH.sqrMagnitude ? aceleracao : frenagem;
            // entrando na escada vindo correndo do plano: desacelera em ~0,5 s (já subindo os primeiros degraus), sem tranco
            if (grounded && cicloAqui && alvoVel.sqrMagnitude < velH.sqrMagnitude && alvoVel.sqrMagnitude > 0.01f) taxa = 8f;
            correndoIntencao = intent.run;
            velH = Vector3.MoveTowards(velH, alvoVel, taxa * dt);
            var desired = new Vector3(velH.x * dt, verticalSpeed * dt, velH.z * dt);
            // no chão, um empurrão para baixo mantém o pé colado em rampas e degraus (snap)
            if (grounded && verticalSpeed <= 0f) desired.y = -0.35f;

            var antes = transform.position;
            var flags = cc.Move(desired);
            var moved = transform.position - antes;

            bool wasGrounded = grounded;
            grounded = cc.isGrounded;
            speed = new Vector2(moved.x, moved.z).magnitude / dt;
            if (grounded && !wasGrounded)
            {
                climb = 0f;
                // caiu de alto (mais de ~3 m): rola no pouso para amortecer
                if (verticalSpeed < -Mathf.Sqrt(2f * gravidade * 3f) && GetComponent<Rolamento>() is Rolamento rp)
                    rp.Comecar(velH.sqrMagnitude > 0.01f ? velH : Tri.Frente(facing), velH.magnitude);
            }
            else
            {
                float vy = grounded ? moved.y / dt : 0f;
                climb += (vy - climb) * Mathf.Min(1f, dt * 8f);
            }
            if (verticalSpeed > 0f && (flags & CollisionFlags.Above) != 0) verticalSpeed = 0f;
            // bateu de lado (parede, poste): a velocidade vira a que de fato andou, sem acumular contra o muro
            if ((flags & CollisionFlags.Sides) != 0) velH = new Vector3(moved.x, 0f, moved.z) / dt;

            AssentarNoChao(dt);
            escada = grounded ? Escadas.Achar(transform.position, out sEscada, out tEscada) : null;
            if (escada != escadaAnt) { faseOffSubir = faseOffDescer = 0f; faseAnt = -1f; faseLivre = -1f; viraPendente = false; escadaAnt = escada; }
            // quanto do movimento é ao longo do lance (1 = subindo/descendo reto, 0 = de lado): encaixe dos pés no degrau
            fracaoAxial = escada != null && speed > 0.05f ? Mathf.Abs(Vector3.Dot(new Vector3(moved.x, 0f, moved.z).normalized, escada.Dir)) : 0f;
            if (escada != null && speed > 0.15f)
            {
                float v = Vector3.Dot(new Vector3(moved.x, 0f, moved.z), escada.Dir);
                if (Mathf.Abs(v) > 0.001f) sentidoEscada = v > 0f ? 1 : -1;
            }
            float targetYaw = intent.faceYaw ?? (intent.dir.sqrMagnitude > 0.0004f ? Tri.YawDe(intent.dir) : facing);
            facing = Tri.DampAngle(facing, targetYaw, respostaGiro, dt);
            transform.rotation = Tri.Rot(facing);
        }

        public void Animar(float dt, AcaoPipa kite, Vector3? lookAt)
        {
            AcaoAtualPipa = kite;
            escadaParadoT = speed > 0.15f ? 0f : escadaParadoT + dt;
            PosePeso = PoseCenaAtiva ? PesoCena : Mathf.MoveTowards(PosePeso, EscadaCalculada ? 1f : 0f, dt / 0.15f);
            var m = personagem;
            if (m == null) return;
            // Toda escada com o degrau padrão da 1461 (ruas, lajes, ferro): degrau a degrau pelas animações aprovadas
            if (escada != null && poseGenies && poseFixa == null && escalada == null && grounded && kite == AcaoPipa.Nenhuma
                && DegrauPadrao(escada) && NoLance(escada) && (virando || ((speed > 0.15f || escadaParadoT < 0.12f) && !lateralNaEscada)))
            {
                AnimarEscada(dt, m);
                m.alvoOlhar = null;
                return;
            }
            // não está no ciclo da escada neste quadro (passou do último degrau, parou, pulou...): a pose da escada sai já,
            // continuando a andar enquanto some (antes ficava ativa e congelada até sair da área do lance)
            SairDaEscada(dt);
            if (!EscadaCalculada && PosePeso > 0.001f && !PoseCenaAtiva && !string.IsNullOrEmpty(PoseClipe)) ContinuarPoseSaindo(dt);
            if (poseFixa != null)
            {
                m.Tocar(m.Tem(poseFixa) ? poseFixa : "idle", 0.35f);
                m.alvoOlhar = null;
                return;
            }
            if (escalada != null)
            {
                // travessia: o clipe e o instante dele são comandados pelo PassoEscalada (sincronia com o ajuste da raiz)
                if (escalada.fase == "travessia") { m.alvoOlhar = null; return; }
                if (poseGenies) m.Tocar("idle", 0.12f);
                else
                {
                    var c = escalada;
                    string anim = c.fase == "impulso" || c.fase == "pular" ? "escalar_pular" : c.fase == "pendurado" ? "escalar_pendurado" : "escalar_subir";
                    m.Tocar(anim, 0.1f, c.fase == "subir" ? c.climbScale : c.jumpScale);
                }
                m.alvoOlhar = null;
                return;
            }            if (emote != null)
            {
                // 02/12/2026 (item 08): a provocação da roda a pé (Demo.RodaApe, clipe AnimacoesJogadorGenies/prov_*) toca UMA vez e acaba no
                // fim do clipe; sem o clipe de verdade (o Personagem cairia em idle_peso) acaba na hora — nada de gesto "fantasma"
                bool done = m.Animacao == emote && (m.Terminou() || m.ClipeReal != emote || m.Progresso >= 0.999f);
                if (speed > 0.3f || !grounded || kite != AcaoPipa.Nenhuma || done)
                {
                    emote = null;
                }
                else
                {
                    m.Tocar(emote, 0.25f);
                    m.alvoOlhar = null;
                    return;
                }
            }
            if (m.Ocupado && m.Animacao != "pular" && m.Animacao != "pular_correndo" && speed < 0.3f && grounded)
            {
                m.alvoOlhar = lookAt;
                return;
            }
            if (nadando)                                        // natação aprovada no Blender (05/10)
            {
                bool nadaAgora = speed > 0.35f;
                var aNado = AjustesNado.Atual;   // ritmo do crawl = velocidade / velocidade sem a mão escorregar (12/11/2026)
                m.Tocar(nadaAgora ? "nadar" : "boiar", 0.35f, nadaAgora ? Mathf.Clamp(speed / (aNado.naturalCrawl * EscalaCorpo), aNado.ritmoMin, aNado.ritmoMax) : 1f);
                m.alvoOlhar = null;
                return;
            }
            string a;
            bool parado = grounded && speed <= 0.3f && kite == AcaoPipa.Nenhuma;
            if (!parado)
            {
                idleTime = 0f;
                fidget = null;
            }
            if (!grounded) a = jumpRunning && m.Tem("pular_correndo") ? "pular_correndo" : "pular";
            // 03/11/2026: andando com a pipa no ar, as pernas fazem a caminhada (o tronco fica na pose de empinar, Jogo.PosePipa)
            else if ((kite == AcaoPipa.Segurar || kite == AcaoPipa.Puxar) && speed > 0.3f) a = "andar";
            else if (kite == AcaoPipa.Puxar) a = "puxar_linha";
            else if (kite == AcaoPipa.Recolher) a = "recolher";
            else if (kite == AcaoPipa.Segurar) a = "pipa_parado";
            // (as animações antigas "escada"/"escada_descer" não entram mais: fora dos lances medidos é andar normal)
            else if (speed > andar + 0.5f || (correndoIntencao && speed > 0.3f)) a = "correr";
            else if (speed > 0.3f) a = "andar";
            else a = AnimParado(dt, m);

            if (a == "andar" && TemAndarNovo) a = ANDAR_NOVO;   // 13/11 (t17 rodada6): ciclo novo de 2,6 m/s só do jogador; 01/12: andar_natural (Quaternius, 0,88 m/s) quando existe
            float scale = 1f;
            if (a == "andar" || a == ANDAR_NOVO || a == "correr")
            {
                float natural = m.VelocidadeNatural(a) ?? (a == ANDAR_NOVO ? VEL_CLIPE_ANDAR_NOVO : a == "andar" ? VEL_CLIPE_ANDAR : VEL_CLIPE_CORRER);   // 12/11 (t17): passada do clipe, não a velocidade pedida
                scale = Mathf.Clamp(speed / natural, a == "correr" ? 0.6f : PipaVerse.Demo.PersonagemMovel.RITMO_MIN, 2.2f);   /* 26/11 ANDAR_NPCS: andando, o piso é o dos NPCs (0,08; era 0,6): a 0,81 m/s o pé ia a 0,64 m/s. O correr mantém 0,6 */
            }
            bool quick = a == "pular" || a == "pular_correndo";
            m.Tocar(a, quick ? 0.08f : 0.3f, scale);
            if (recomecarPulo) { recomecarPulo = false; if (quick) m.DefinirTempo(0f); }
            m.alvoOlhar = lookAt;
        }

        /// <summary>
        /// Escada: a fase do ciclo vem da POSIÇÃO no lance (2 degraus por ciclo), não do relógio, e o
        /// corpo visível segue a linha exata do lance (a cápsula sobe aos saltos de degrau em degrau).
        /// Referencial do ciclo (Blender): 1ª quina a 0,6 m da origem, piso k a espelho·k (subindo) ou
        /// -espelho·k a partir do patamar de cima (descendo).
        /// </summary>
        void AnimarEscada(float dt, Personagem m)
        {
            cenaSaindo = false;
            var e = escada;
            // o motor (invisível com o Genies) segue andando ou correndo (o mesmo que vai continuar ao sair da escada);
            // a pose visível vem do PoseCalculadaGenies
            m.Tocar(correndoIntencao ? "correr" : "andar", 0.2f, 1f);
            EscadaCalculadaAntes = EscadaCalculada;
            EscadaCalculada = true;
            if (virando)
            {
                PoseClipe = viraClipe; PoseClipe2 = null; PoseMistura = 0f; PoseZerarLateral = false; PoseTransicao = false;
                PoseGiro = Quaternion.identity;
                PoseQuadro = viraU * (viraQuadros - 1);
                PoseOrigem = viraOrigem; PoseRot = viraRot;
                if (viraT < TRANS_VIRADA && !string.IsNullOrEmpty(entClipe))
                {
                    // entrada: o ciclo continua andando no seu ritmo enquanto a virada entra (o corpo desacelera)
                    float faseEnt = entFase0 + viraT * FPS_POSE / Mathf.Max(1, entQuadros - 1);
                    var o = entOrigem;
                    if (faseEnt >= 1f)
                    {
                        faseEnt -= 1f;
                        float cicloEnt = 2f * escada.piso, sobe = 2f * escada.espelho * (entSentido > 0 ? 1f : -1f);
                        o += entRot * new Vector3(0f, sobe, cicloEnt);
                    }
                    PoseTransicao = true; PoseClipe2 = entClipe; PoseQuadro2 = faseEnt * (entQuadros - 1);
                    PoseOrigem2 = o; PoseRot2 = entRot;
                    PoseMistura = 1f - Mathf.SmoothStep(0f, 1f, viraT / TRANS_VIRADA);
                }
                return;
            }
            bool subir = sentidoEscada > 0;
            // a passada roda pelo TEMPO, no ritmo da velocidade (como a caminhada no plano): nunca congela quando o
            // jogador gira a câmera, anda de lado ou inverte. Só é puxada aos poucos para a fase da posição (pés no degrau)
            // na proporção em que anda ao longo do lance.
            float ciclo = 2f * e.piso;
            string cRef = ClipeBase(e, sentidoEscada);
            float off = subir ? faseOffSubir : faseOffDescer;
            float totalPos = FaseBruta(e, sentidoEscada, cRef) - off;
            float fasePos = totalPos - Mathf.Floor(totalPos);
            // trocou de subir para descer (ou o contrário): a passada do novo sentido continua da MESMA fase (escolhe o
            // meio ciclo da grade que encaixa), as duas seguem andando juntas e a anterior sai em 0,25 s
            if (sentidoAnim != 0 && sentidoAnim != sentidoEscada && EscadaCalculadaAntes && faseLivre >= 0f)
            {
                trocaT = 0f;
                float bruto = FaseBruta(e, sentidoEscada, cRef);
                float novoOff = Mathf.Repeat(Mathf.Round(Mathf.Repeat(bruto - faseLivre, 1f) * 2f) / 2f, 1f);
                if (subir) faseOffSubir = novoOff; else faseOffDescer = novoOff;
                off = novoOff; totalPos = bruto - off; fasePos = totalPos - Mathf.Floor(totalPos);
            }
            if (faseLivre < 0f) faseLivre = fasePos;
            else
            {
                float avanco = speed * dt / ciclo;
                float erro = Mathf.DeltaAngle(faseLivre * 360f, fasePos * 360f) / 360f;
                // subindo/descendo de frente: a fase É a da posição no lance (encaixe exato do pé no degrau, como no
                // Blender) — contínua porque ele avança; girando/de lado: roda pelo tempo e vai voltando ao encaixe
                float travar = Mathf.SmoothStep(0f, 1f, (fracaoAxial - 0.75f) / 0.2f);
                float passo = avanco + erro * Mathf.Clamp01(dt * 4f * fracaoAxial);
                float livre = Mathf.Repeat(faseLivre + Mathf.Clamp(passo, avanco * 0.75f, avanco * 1.35f + 0.002f), 1f);
                float alvo = Mathf.Repeat(livre + Mathf.DeltaAngle(livre * 360f, fasePos * 360f) / 360f * Mathf.Clamp01(dt * 14f), 1f);
                faseLivre = Mathf.Abs(erro) < 0.2f ? Mathf.Lerp(livre, alvo, travar) : livre;
                if (travar > 0.98f && Mathf.Abs(erro) < 0.03f) faseLivre = fasePos;
            }
            sentidoAnim = sentidoEscada;
            string c1 = cRef, c2 = null; float mist = 0f;
            // diagonal: os dois ciclos vizinhos (reta/25°/45°) misturados pela tangente do ângulo, que é o quanto a
            // passada anda de lado por metro do lance (pés no mesmo ponto do degrau nos dois ciclos: não escorregam)
            if (Mathf.Abs(anguloEscada) > 0.5f)
            {
                float a = Mathf.Abs(anguloEscada); string lado = anguloEscada > 0f ? "_d" : "_e";
                if (!subir) a = Mathf.Min(a, 25f);
                float lo = a <= 25f ? 0f : 25f, hi = a <= 25f ? 25f : 45f;
                c1 = lo == 0f ? cRef : cRef + lado + "25"; c2 = cRef + lado + (hi == 25f ? "25" : "45");
                float tl = Mathf.Tan(lo * Mathf.Deg2Rad), th = Mathf.Tan(hi * Mathf.Deg2Rad);
                mist = Mathf.Clamp01((Mathf.Tan(a * Mathf.Deg2Rad) - tl) / (th - tl));
            }
            CicloEm(e, sentidoEscada, faseLivre, out var origem, out var rot);
            PoseOrigem = origem; PoseRot = rot;
            PoseClipe = c1; PoseClipe2 = c2; PoseMistura = mist; PoseZerarLateral = true; PoseTransicao = false;
            PoseQuadro = faseLivre * (Mathf.Max(2, PoseCalculadaGenies.Quadros(c1)) - 1);
            // o corpo olha para onde o jogador olha (como no plano): o que a passada escolhida não gira, gira em volta do quadril
            float angClipe = subir ? Mathf.Clamp(anguloEscada, -45f, 45f) : Mathf.Clamp(anguloEscada, -25f, 25f);
            PoseGiro = Tri.Rot(facing) * Quaternion.Inverse(PoseRot * Quaternion.AngleAxis(angClipe, Vector3.up));
            if (trocaT < TROCA_SENTIDO)
            {
                // passada do sentido anterior, na mesma fase, saindo aos poucos
                string cAnt = ClipeBase(e, -sentidoEscada);
                CicloEm(e, -sentidoEscada, faseLivre, out var o2, out var r2);
                var hl = PoseCalculadaGenies.QuadrilEm(cAnt, faseLivre * (Mathf.Max(2, PoseCalculadaGenies.Quadros(cAnt)) - 1));
                var hl0 = hl; hl0.x = 0f;
                var r2g = Tri.Rot(facing) * Quaternion.Inverse(r2);
                PoseTransicao = true; PoseClipe2 = cAnt; PoseQuadro2 = faseLivre * (Mathf.Max(2, PoseCalculadaGenies.Quadros(cAnt)) - 1);
                PoseRot2 = r2g * r2; PoseOrigem2 = (o2 + r2 * hl0) - PoseRot2 * hl;
                PoseMistura = 1f - Mathf.SmoothStep(0f, 1f, trocaT / TROCA_SENTIDO);
                trocaT += dt;
            }
            faseAnt = faseLivre;
            capsulaPoseAnt = transform.position;
        }

        /// <summary>Referencial do ciclo no sentido dado para a fase dada: a origem fica no degrau certo (grade do lance)
        /// mais perto de onde o jogador está.</summary>
        void CicloEm(EscadaDef e, int sentido, float fase, out Vector3 origem, out Quaternion rot)
        {
            float ciclo = 2f * e.piso;
            float off = sentido > 0 ? faseOffSubir : faseOffDescer;
            float total = FaseBruta(e, sentido, ClipeBase(e, sentido)) - off;
            // contínuo: o quadril fica sempre onde o jogador está (andando reto, coincide com o encaixe exato no degrau;
            // girando a câmera não pula de degrau)
            float k = (total - fase) + off;
            if (sentido > 0)
            {
                origem = e.Ponto(e.sIni - QUINA_BLENDER + ciclo * k, tEscada, e.baseY + 2f * e.espelho * k);
                rot = Quaternion.LookRotation(e.Dir, Vector3.up);
            }
            else
            {
                float sTopo = e.sIni + e.piso * (e.degraus - 1);       // borda do patamar de cima
                origem = e.Ponto(sTopo + QUINA_BLENDER - ciclo * k, tEscada, e.Topo - 2f * e.espelho * k);
                rot = Quaternion.LookRotation(-e.Dir, Vector3.up);
            }
        }

        /// <summary>Dentro da parte com degraus: subindo, até a borda de cima; descendo, até a borda do último degrau.
        /// Fora disso (patamar de cima, chão de baixo) é a caminhada normal.</summary>
        bool NoLance(EscadaDef e)
        {
            float sTopo = e.sIni + e.piso * (e.degraus - 1);
            return sentidoEscada > 0 ? sEscada <= sTopo + 0.05f : sEscada >= e.sIni - 0.05f;
        }

        /// <summary>Como NoLance, mas pelo sentido que o jogador está pedindo agora (vale também ao começar a andar).</summary>
        bool NoLanceQuer(EscadaDef e, Intencao intent)
        {
            if (e == null) return false;
            var d = new Vector3(intent.dir.x, 0f, intent.dir.z);
            int sentido = d.sqrMagnitude > 0.0004f ? (Vector3.Dot(d, e.Dir) >= 0f ? 1 : -1) : sentidoEscada;
            float sTopo = e.sIni + e.piso * (e.degraus - 1);
            return sentido > 0 ? sEscada <= sTopo + 0.05f : sEscada >= e.sIni - 0.05f;
        }

        bool EscadaDoCiclo(EscadaDef e) => e != null && poseGenies && DegrauPadrao(e);
        /// <summary>Degrau da 1461 (piso 27 cm, espelho 18,75 cm; a 1466 tem 19 cm): os ciclos aprovados no Blender servem.</summary>
        static bool DegrauPadrao(EscadaDef e) => e != null && Mathf.Abs(e.piso - 0.27f) < 0.006f && e.espelho > 0.18f && e.espelho < 0.195f;
        bool TemVirada() => escada != null && PoseCalculadaGenies.Quadros("pose_escada_virar_subir_descer_andar_d") > 1;

        /// <summary>Ciclo reto do sentido (andando ou correndo). Todas as escadarias de rua têm o piso da 1461 (27 cm).</summary>
        string ClipeBase(EscadaDef e, int sentido)
        {
            return "pose_escada_" + (sentido > 0 ? "subir_" : "descer_") + (correndoNaEscada ? "correr" : "andar");
        }

        /// <summary>Ciclos (2 degraus cada) percorridos desde o começo do lance no sentido dado, pela posição do jogador
        /// (referencial do Blender: 1ª quina a 0,6 m da origem do ciclo; descendo, a partir da borda de cima).</summary>
        float FaseBruta(EscadaDef e, int sentido, string clipe)
        {
            float ciclo = 2f * e.piso, z0 = PoseCalculadaGenies.QuadrilInicial(clipe).z;
            if (sentido > 0) return (sEscada - e.sIni + QUINA_BLENDER - z0) / ciclo;
            float sTopo = e.sIni + e.piso * (e.degraus - 1);
            return (sTopo - sEscada + QUINA_BLENDER - z0) / ciclo;
        }

        void IniciarVirada(string variante, bool proximoCiclo)
        {
            string modo = correndoNaEscada ? "correr" : "andar";
            viraClipe = "pose_escada_virar_" + (sentidoEscada > 0 ? "subir_descer_" : "descer_subir_") + modo + "_" + variante;
            viraQuadros = PoseCalculadaGenies.Quadros(viraClipe);
            if (viraQuadros < 2) { viraPendente = false; return; }
            // a virada foi feita no Blender no mesmo referencial do ciclo: começa exatamente neste pouso
            viraOrigem = PoseOrigem; viraRot = PoseRot;
            if (proximoCiclo)    // o pouso mais próximo é o do começo do próximo ciclo (2 degraus adiante)
                viraOrigem += viraRot * new Vector3(0f, 2f * escada.espelho * (sentidoEscada > 0 ? 1f : -1f), 2f * escada.piso);
            entClipe = PoseClipe; entQuadros = Mathf.Max(2, PoseCalculadaGenies.Quadros(PoseClipe));
            entFase0 = PoseQuadro / (entQuadros - 1); entOrigem = PoseOrigem; entRot = PoseRot; entSentido = sentidoEscada;
            saidaT = 99f;
            viraSentidoNovo = -sentidoEscada;
            viraFaseFim = variante == "d" ? 0f : 0.5f;          // termina no pouso correspondente do outro sentido
            viraYaw0 = Tri.YawDe(escada.Dir * sentidoEscada);   // o corpo olhava para o eixo do lance
            viraGiro = variante == "d" ? -Mathf.PI : Mathf.PI;   // direita = horário
            virando = true; viraPendente = false; viraT = 0f; viraU = 0f; faseAnt = -1f;
            var h0 = viraOrigem + viraRot * PoseCalculadaGenies.QuadrilEm(viraClipe, 0f);
            viraDesvio = transform.position - h0; viraDesvio.y = 0f;
        }

        /// <summary>Durante a virada o corpo gira com a mesma resposta do chão (segue a direção do comando/câmera) e o quadro
        /// da virada acompanha o quanto já girou; a cápsula segue o quadril da animação.</summary>
        void PassoVirada(float dt)
        {
            viraT += dt;
            float alvoYaw = viraYaw0 + viraGiro;
            // giro sempre no sentido da virada (direita/esquerda), com a mesma resposta exponencial do chão
            float girado = viraU * viraGiro;
            girado += (viraGiro - girado) * (1f - Mathf.Exp(-GIRO_VIRADA * dt));
            viraU = Mathf.Clamp01(girado / viraGiro);
            facing = viraYaw0 + viraU * viraGiro;
            if (viraU > 0.985f) viraU = 1f;
            float q = viraU * (viraQuadros - 1);
            var alvo = viraOrigem + viraRot * PoseCalculadaGenies.QuadrilEm(viraClipe, q)
                       + viraDesvio * (1f - Mathf.SmoothStep(0f, 1f, viraT / TRANS_VIRADA));
            var d = alvo - transform.position;
            var antes = transform.position;
            cc.Move(new Vector3(d.x, -0.35f, d.z));
            var moved = transform.position - antes;
            grounded = cc.isGrounded; verticalSpeed = 0f; velH = Vector3.zero;
            speed = new Vector2(moved.x, moved.z).magnitude / Mathf.Max(dt, 1e-4f);
            AssentarNoChao(dt);
            var e = Escadas.Achar(transform.position, out float s, out float t);
            if (e == escada) { sEscada = s; tEscada = t; }
            transform.rotation = Tri.Rot(facing);
            if (viraU >= 1f) { facing = alvoYaw; transform.rotation = Tri.Rot(facing); FimVirada(); }
        }

        void FimVirada()
        {
            virando = false; viraPendente = false;
            saiClipe = viraClipe; saiQuadro = viraQuadros - 1; saiOrigem = viraOrigem; saiRot = viraRot; saidaT = 0f;
            sentidoEscada = viraSentidoNovo;
            anguloEscada = anguloEscadaAlvo = 0f;
            var e = escada; if (e == null) return;
            // o pouso final da virada é o pouso do ciclo do outro sentido: acerta a fase em meio ciclo (um degrau) se preciso
            float bruto = FaseBruta(e, sentidoEscada, ClipeBase(e, sentidoEscada));
            float dif = Mathf.Repeat(bruto - viraFaseFim, 1f);
            float off = Mathf.Repeat(Mathf.Round(dif * 2f) / 2f, 1f);
            if (sentidoEscada > 0) faseOffSubir = off; else faseOffDescer = off;
            faseAnt = -1f;
        }

        Transform modelo;
        float folgaChao;
        /// <summary>
        /// A cápsula (CharacterController) repousa a skinWidth (~2 cm) acima do chão; o modelo animado (filho, que o
        /// avatar Genies copia) desce exatamente a folga medida por raio, para os pés tocarem o chão de verdade.
        /// </summary>
        void AssentarNoChao(float dt)
        {
            if (modelo == null && personagem != null)
            {
                var an = personagem.GetComponentInChildren<Animator>(true);
                if (an != null && an.transform != transform) modelo = an.transform;
            }
            if (modelo == null) return;
            float alvo = 0f;
            if (grounded && Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, out var h, 0.25f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore))
                alvo = Mathf.Clamp(transform.position.y - h.point.y, 0f, 0.06f);
            folgaChao = Mathf.MoveTowards(folgaChao, alvo, dt * 0.5f);
            var lp = modelo.localPosition; lp.y = -folgaChao; modelo.localPosition = lp;
        }

        /// <summary>Fora da escada, o corpo visível volta para a cápsula.</summary>
        bool EscadaCalculadaAntes;
        bool correndoIntencao;
        Vector3 capsulaPoseAnt;
        /// <summary>Saindo da escada (pose sumindo em 0,15 s): a passada continua andando no ritmo da velocidade e o quadril
        /// acompanha o jogador, em vez de congelar a última pose.</summary>
        void ContinuarPoseSaindo(float dt)
        {
            if (cenaSaindo) return;
            int q = Mathf.Max(2, PoseCalculadaGenies.Quadros(PoseClipe));
            float ciclo = escadaAnt != null ? 2f * escadaAnt.piso : 0.54f;
            float fase = Mathf.Repeat(PoseQuadro / (q - 1) + speed * dt / ciclo, 1f);
            PoseQuadro = fase * (q - 1); PoseClipe2 = null; PoseMistura = 0f; PoseTransicao = false;
            var hl = PoseCalculadaGenies.QuadrilEm(PoseClipe, PoseQuadro); hl.x = 0f;
            var o = transform.position - PoseRot * hl;                     // quadril sobre o jogador
            o.y = PoseOrigem.y + (transform.position.y - capsulaPoseAnt.y); // altura acompanha o jogador
            PoseOrigem = o; capsulaPoseAnt = transform.position;
        }
        void SairDaEscada(float dt)
        {
            EscadaCalculada = false; sentidoAnim = 0; faseLivre = -1f; trocaT = 99f;
            saidaT = 99f;                                   // transição de saída da virada só vale logo em seguida
        }

        string AnimParado(float dt, Personagem m)
        {
            string basico = m.Tem("idle_peso") ? "idle_peso" : "idle";
            idleTime += dt;
            if (fidget != null)
            {
                fidgetTime += dt;
                bool loop = fidget == "idle_feliz";
                bool done = loop ? fidgetTime > 5f : m.Animacao == fidget && m.Terminou();
                if (!done) return fidget;
                fidget = null;
                idleTime = 0f;
                nextFidget = 7f + Random.value * 6f;
            }
            if (idleTime > nextFidget)
            {
                var opcoes = new System.Collections.Generic.List<string>();
                foreach (var f in Fidgets) if (m.Tem(f)) opcoes.Add(f);
                if (opcoes.Count > 0)
                {
                    fidget = opcoes[Random.Range(0, opcoes.Count)];
                    fidgetTime = 0f;
                    return fidget;
                }
            }
            return basico;
        }

        // ------------------------------------------------------------ escalar
        bool TentarEscalar()
        {
            var m = personagem;
            if (m == null || (!poseGenies && (!m.Tem("escalar_pular") || !m.Tem("escalar_subir")))) return false;
            var p = transform.position;
            var f = Tri.Frente(facing);
            RaycastHit wall = default;
            bool achouParede = false;
            foreach (float alt in new[] { 0.28f, 0.5f, 0.85f, 1.25f, 1.6f })
            {
                if (!Physics.Raycast(p + Vector3.up * alt, f, out wall, ALCANCE_MURO, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore)) continue;
                achouParede = true;
                break;
            }
            if (!achouParede) return false;
            var n = wall.normal;
            float nl = new Vector2(n.x, n.z).magnitude;
            if (nl < 0.7f) return false;
            var w = new Vector3(-n.x / nl, 0f, -n.z / nl); // para dentro da parede
            float hitX = wall.point.x, hitZ = wall.point.z;
            float top0 = p.y + EscaladaLaje.MAX + 0.4f;
            if (!Physics.Raycast(new Vector3(hitX + w.x * 0.35f, top0, hitZ + w.z * 0.35f), Vector3.down, out var top, EscaladaLaje.MAX + 0.4f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore)) return false;
            float topY = top.point.y;
            float h = topY - p.y;
            if (h < ESCALAR_MIN || h > EscaladaLaje.MAX) return false;
            if (Physics.Raycast(new Vector3(hitX + w.x * 0.6f, topY + 0.05f, hitZ + w.z * 0.6f), Vector3.up, 1.8f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore)) return false;
            // laje de um andar (2,4 a 3,2 m): passo na parede + agarra a quina (animação aprovada 05/10)
            if (h > ESCALAR_MAX)
            {
                var el = GetComponent<EscaladaLaje>();
                return poseGenies && el != null && el.Comecar(p, new Vector3(hitX, topY, hitZ), w, topY);
            }

            float yaw = Tri.YawDe(w);
            if (poseGenies)
            {
                var mt = MetaTravessia.MaisProxima(h, m);
                if (mt != null) return ComecarTravessia(mt, p, w, yaw, new Vector3(hitX, topY, hitZ), h);
            }
            facing = yaw;
            transform.rotation = Tri.Rot(yaw);
            // Geometria e caminho são calculados em tempo real para cada superfície.
            float reachUp = 1.95f, reachFwd = 0.35f;
            if (poseGenies && m.Animator != null && m.Animator.isHuman)
            {
                m.TocarAgora("idle");
                reachFwd = Mathf.Max(0.34f, (cc != null ? cc.radius : RAIO) + 0.02f);
                reachUp = float.MaxValue;
                var coluna = m.Animator.GetBoneTransform(HumanBodyBones.Spine);
                var rotColuna = coluna != null ? coluna.rotation : Quaternion.identity;
                if (coluna != null) coluna.rotation = Quaternion.AngleAxis(35f, transform.right) * rotColuna;
                for (int lado = 0; lado < 2; lado++)
                {
                    var a = m.Animator.GetBoneTransform(lado == 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                    var b = m.Animator.GetBoneTransform(lado == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                    var c = m.Animator.GetBoneTransform(lado == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                    if (a == null || b == null || c == null) { reachUp = float.NaN; break; }
                    float comprimento = (Vector3.Distance(a.position, b.position) + Vector3.Distance(b.position, c.position)) * 0.92f;
                    var ombro = a.position - p;
                    float horizontal = reachFwd - 0.035f - Vector3.Dot(ombro, w);
                    float lateral = (lado == 0 ? -0.22f : 0.22f) - Vector3.Dot(ombro, transform.right);
                    float vertical2 = comprimento * comprimento - horizontal * horizontal - lateral * lateral;
                    if (vertical2 <= 0f) { reachUp = float.NaN; break; }
                    // Reserva vertical para a distância horizontal do braço; o pulso apoia 6 cm acima da borda.
                    reachUp = Mathf.Min(reachUp, ombro.y + Mathf.Sqrt(vertical2) - 0.06f);
                }
                if (coluna != null) coluna.rotation = rotColuna;
                if (float.IsNaN(reachUp)) return false;
            }
            else
            {
                m.TocarAgora("escalar_pendurado");
                if (m.PosicaoMaoDireita(out var hand))
                {
                    var local = hand - transform.position;
                    reachUp = local.y;
                    reachFwd = local.x * w.x + local.z * w.z;
                }
            }
            var hang = new Vector3(hitX - w.x * Mathf.Max(0.2f, reachFwd), topY - reachUp, hitZ - w.z * Mathf.Max(0.2f, reachFwd));
            if (hang.y < p.y) hang.y = p.y;
            float rise = hang.y - p.y;
            if (rise > PULO_SUBIDA_MAX) return false;
            if (!CapsulaLivre(hang)) return false;
            if (!PontoDeSaidaLivre(hitX, hitZ, w, topY, out float saida)) return false;
            var destinoEscalada = new Vector3(hitX + w.x * saida, topY + 0.02f, hitZ + w.z * saida);
            if (!CriarCaminhoEscalada(hang, destinoEscalada, out var caminhoSeguro)) return false;
            float g = GRAVIDADE_ESCALAR;
            float vy0 = Mathf.Sqrt(2f * g * Mathf.Max(0.3f, rise));
            float flight = vy0 / g;
            float antic = 0.28f;
            float jumpClip = Mathf.Max(0.5f, m.Duracao("escalar_pular"));
            float climbClip = Mathf.Max(0.6f, m.Duracao("escalar_subir"));
            escalada = new Escalada
            {
                fase = "impulso", t = 0f, yaw = yaw, start = p, hang = hang, end = destinoEscalada,
                contatoTopo = new Vector3(hitX, topY, hitZ), dentroParede = w,
                caminho = caminhoSeguro,
                antic = antic, flight = flight, vy0 = vy0,
                climbDur = poseGenies ? Mathf.Clamp(h / 1.35f, 0.65f, 1.8f) : climbClip / VEL_ESCALAR,
                climbRoot = m.MovimentoRaiz("escalar_subir"),
                jumpScale = (jumpClip * 0.8f) / (antic + flight),
                climbScale = VEL_ESCALAR,
            };
            verticalSpeed = 0f;
            return true;
        }

        bool PontoDeSaidaLivre(float hitX, float hitZ, Vector3 dentro, float topY, out float distancia, float folgaRaio = 0.92f)
        {
            const float passo = 0.12f;
            const float maximo = 2.5f;
            float raio = (cc != null ? cc.radius : RAIO) * folgaRaio;
            float altura = cc != null ? cc.height : 2f * CENTRO_AOS_PES;
            for (distancia = 0.55f; distancia <= maximo; distancia += passo)
            {
                var pes = new Vector3(hitX + dentro.x * distancia, topY + 0.03f, hitZ + dentro.z * distancia);
                var baseCapsula = pes + Vector3.up * raio;
                var topoCapsula = pes + Vector3.up * (altura - raio);
                if (!Physics.CheckCapsule(baseCapsula, topoCapsula, raio, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore))
                    return true;
            }
            distancia = 0f;
            return false;
        }

        bool CriarCaminhoEscalada(Vector3 inicio, Vector3 fim, out Vector3[] caminho)
        {
            caminho = null;
            float raio = (cc != null ? cc.radius : RAIO) * 0.92f;
            float altura = cc != null ? cc.height : 2f * CENTRO_AOS_PES;
            const float passo = 0.1f;
            const float maximo = 8f;
            var w = Tri.Frente(facing);
            w.y = 0f;
            w.Normalize();

            Vector3 fora = inicio;
            for (float d = 0f; d <= maximo; d += passo)
            {
                var baseFora = inicio - w * d;
                if (!TrechoEscaladaLivre(fora, baseFora, raio, altura)) break;
                fora = baseFora;
                var topoFora = fora;
                topoFora.y = fim.y;
                if (!TrechoEscaladaLivre(fora, topoFora, raio, altura) ||
                    !TrechoEscaladaLivre(topoFora, fim, raio, altura)) continue;

                var pontos = new List<Vector3> { inicio };
                if ((fora - inicio).sqrMagnitude > 1e-6f) pontos.Add(fora);
                if ((topoFora - pontos[pontos.Count - 1]).sqrMagnitude > 1e-6f) pontos.Add(topoFora);
                if ((fim - pontos[pontos.Count - 1]).sqrMagnitude > 1e-6f) pontos.Add(fim);
                caminho = pontos.ToArray();
                return caminho.Length > 1;
            }
            return false;
        }

        bool TrechoEscaladaLivre(Vector3 inicio, Vector3 fim, float raio, float altura)
        {
            float distancia = Vector3.Distance(inicio, fim);
            int amostras = Mathf.Max(1, Mathf.CeilToInt(distancia / 0.08f));
            for (int i = 0; i <= amostras; i++)
            {
                var pes = Vector3.Lerp(inicio, fim, i / (float)amostras);
                var baseCapsula = pes + Vector3.up * raio;
                var topoCapsula = pes + Vector3.up * (altura - raio);
                if (Physics.CheckCapsule(baseCapsula, topoCapsula, raio, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore))
                    return false;
            }
            return true;
        }

        static Vector3 PosicaoNoCaminho(Escalada c, float progresso)
        {
            if (c.caminho == null || c.caminho.Length == 0) return c.end;
            progresso = Mathf.Clamp01(progresso) * c.caminhoComprimento;
            for (int i = 1; i < c.caminho.Length; i++)
            {
                if (progresso > c.caminhoDistancia[i]) continue;
                float trecho = c.caminhoDistancia[i] - c.caminhoDistancia[i - 1];
                float t = trecho > 1e-5f ? (progresso - c.caminhoDistancia[i - 1]) / trecho : 1f;
                return Vector3.Lerp(c.caminho[i - 1], c.caminho[i], t);
            }
            return c.caminho[c.caminho.Length - 1];
        }

        static void MedirCaminho(Escalada c)
        {
            c.caminhoDistancia = new float[c.caminho.Length];
            for (int i = 1; i < c.caminho.Length; i++)
                c.caminhoDistancia[i] = c.caminhoDistancia[i - 1] + Vector3.Distance(c.caminho[i - 1], c.caminho[i]);
            c.caminhoComprimento = c.caminhoDistancia[c.caminhoDistancia.Length - 1];
        }

        bool CapsulaLivre(Vector3 pes, float folgaRaio = 0.9f)
        {
            float raio = (cc != null ? cc.radius : RAIO) * folgaRaio;
            float altura = cc != null ? cc.height : 2f * CENTRO_AOS_PES;
            var baixo = pes + Vector3.up * (raio + 0.02f);
            var cima = pes + Vector3.up * Mathf.Max(raio + 0.08f, altura - raio);
            return !Physics.CheckCapsule(baixo, cima, raio, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
        }

        /// <summary>
        /// Travessia calculada (como o motion warping dos jogos atuais): o clipe do Blender da faixa de altura mais
        /// próxima toca quadro a quadro, e a raiz é deslocada para que a borda do clipe coincida com a borda real —
        /// na horizontal até o primeiro apoio, na vertical na proporção em que o quadril sobe. Nada é esticado:
        /// o esqueleto só recebe a pose do clipe e a IK de duas juntas das mãos (limitada ao comprimento dos ossos).
        /// </summary>
        bool ComecarTravessia(MetaTravessia mt, Vector3 p, Vector3 w, float yaw, Vector3 borda, float h)
        {
            var rot = Tri.Rot(yaw);
            // altura real medida do chão visível (a cápsula flutua a folga da skinWidth acima dele)
            float alturaReal = h + folgaChao;
            float difBorda = Vector3.Dot(new Vector3(borda.x - p.x, 0f, borda.z - p.z), w) - mt.bordaZ;
            float difAltura = alturaReal - mt.altura;
            var direita = rot * Vector3.right;
            var fim = p + w * (difBorda + mt.quadrilFim.z) + direita * mt.quadrilFim.x;
            fim.y = borda.y + folgaChao;
            // chegada livre para a cápsula inteira e espaço para o corpo passar agachado sobre a borda
            if (!CapsulaLivre(fim)) return false;
            if (!CapsulaLivre(borda + w * 0.12f + Vector3.up * 0.03f, 0.6f)) return false;
            facing = yaw;
            transform.rotation = rot;
            escalada = new Escalada
            {
                fase = "travessia", t = 0f, yaw = yaw, start = p, end = fim, contatoTopo = borda, dentroParede = w,
                meta = mt, difBorda = difBorda, difAltura = difAltura,
            };
            // sem fusão com a espera: a raiz já salta ORIGEM_FBX para a frente, e a pose da espera apareceria dentro do muro
            personagem.TocarAgora(mt.clipe);
            personagem.DefinirTempo(0f);
            verticalSpeed = 0f;
            velH = Vector3.zero;
            return true;
        }

        void PassoTravessia(Escalada c, float dt)
        {
            var mt = c.meta;
            c.t += dt * VELOCIDADE_TRAVESSIA;
            float q = Mathf.Min(c.t * mt.fps, mt.quadros - 1);
            // a raiz do clipe fica na borda (origem do FBX) e o corpo começa ORIGEM_FBX atrás dela
            var pos = c.start
                + c.dentroParede * (MetaTravessia.ORIGEM_FBX + c.difBorda * mt.Amostra(mt.ajusteH, q))
                + Vector3.up * (c.difAltura * mt.Amostra(mt.ajusteV, q));
            personagem.Tocar(mt.clipe, 0.12f, 0f);
            personagem.DefinirTempo(q / mt.fps);
            facing = c.yaw; speed = 0f; climb = 0f;
            if (q >= mt.quadros - 1)
            {
                // último quadro do clipe = de pé no topo: a cápsula vai para debaixo do quadril e o corpo passa para a espera
                pos = c.end;
                escalada = null;
                personagem.TocarAgora(personagem.Tem("idle_peso") ? "idle_peso" : "idle");
                grounded = true;
                verticalSpeed = 0f;
                velH = Vector3.zero;
                idleTime = 0f;
            }
            MoverEscalada(pos);
            transform.rotation = Tri.Rot(facing);
        }

        void PassoEscalada(float dt)
        {
            var c = escalada;
            if (c.fase == "travessia") { PassoTravessia(c, dt); return; }
            if (c.caminhoDistancia == null) MedirCaminho(c);
            c.t += dt;
            Vector3 pos;
            if (c.fase == "calculada")
            {
                float q = c.t * 30f;
                // a diferença entre a altura real e a da animação (até 2,5 cm) entra depois que os pés saem do chão
                float k = Mathf.SmoothStep(0f, 1f, (q - 8f) / 8f);
                float u = Mathf.Clamp01(q / (c.quadros - 1));
                float suave = Mathf.SmoothStep(0f, 1f, u);
                pos = PosicaoNoCaminho(c, suave);
                var origem = c.origem + Vector3.up * (c.ajusteY * k) + c.rot * Vector3.forward * (c.ajusteS * k);
                origem += pos - Vector3.Lerp(c.start, c.end, suave);
                PoseCena(c.clipe, Mathf.Min(q, c.quadros - 1), origem, c.rot);
                if (u >= 1f)
                {
                    pos = c.end;
                    escalada = null;
                    FimPoseCena();
                    grounded = true;
                    verticalSpeed = 0f;
                    velH = Vector3.zero;
                    idleTime = 0f;
                }
                facing = c.yaw; speed = 0f; climb = 0f;
                MoverEscalada(pos);
                transform.rotation = Tri.Rot(facing);
                return;
            }
            if (c.fase == "impulso")
            {
                pos = c.start;
                if (c.t >= c.antic) { c.fase = "pular"; c.t = 0f; }
            }
            else if (c.fase == "pular")
            {
                float t = Mathf.Min(c.t, c.flight);
                float k = t / c.flight;
                float y = c.start.y + c.vy0 * t - 0.5f * GRAVIDADE_ESCALAR * t * t;
                pos = new Vector3(c.start.x + (c.hang.x - c.start.x) * k, Mathf.Min(y, c.hang.y), c.start.z + (c.hang.z - c.start.z) * k);
                if (c.t >= c.flight) { pos = c.hang; c.fase = "pendurado"; c.t = 0f; }
            }
            else if (c.fase == "pendurado")
            {
                pos = c.hang;
                if (c.t >= TEMPO_PENDURADO) { c.fase = "subir"; c.t = 0f; }
            }
            else
            {
                float k = Mathf.Min(1f, c.t / c.climbDur);
                pos = PosicaoNoCaminho(c, Mathf.SmoothStep(0f, 1f, k));
                if (k >= 1f)
                {
                    escalada = null;
                    grounded = true;
                    verticalSpeed = 0f;
                    velH = Vector3.zero;
                    climb = 0f;
                    idleTime = 0f;
                }
            }
            facing = c.yaw;
            speed = 0f;
            climb = 0f;
            MoverEscalada(pos);
            transform.rotation = Tri.Rot(facing);
        }

        void MoverEscalada(Vector3 destino)
        {
            // Every segment was checked with the full player capsule before the climb starts.
            // Follow that validated path exactly; CharacterController.Move can otherwise stop
            // short at a projecting ledge after the visual pose has reached its final frame.
            // 29/10 T32: no último passo (escalada já terminou) a cápsula vai junto — com autoSyncTransforms desligado o
            // CharacterController ficava na posição antiga e o próximo Move devolvia o jogador ao pé do muro/parede
            bool soltar = escalada == null && cc != null && cc.enabled;
            if (soltar) cc.enabled = false;
            transform.position = destino;
            if (soltar) cc.enabled = true;
        }

        /// <summary>Fração (0..1) do deslocamento de raiz do clipe no instante k, num eixo (1 = y, 2 = z).</summary>
        static float Perfil(Personagem.MovRaiz root, float k, int eixo)
        {
            if (root == null || root.pontos.Count < 2) return Tri.Smooth(k);
            var pts = root.pontos;
            float first = pts[0][eixo];
            float last = pts[pts.Count - 1][eixo];
            float total = last - first;
            if (Mathf.Abs(total) < 0.05f) return Tri.Smooth(k);
            float x = k * (pts.Count - 1);
            int i = Mathf.Min(pts.Count - 2, Mathf.FloorToInt(x));
            float a = pts[i][eixo];
            float b = pts[i + 1][eixo];
            float v = a + (b - a) * (x - i);
            return Mathf.Clamp((v - first) / total, 0f, 1.15f);
        }

        /// <summary>Posição da mão que segura a linha.</summary>
        public Vector3 PosicaoMao()
        {
            if (personagem != null && personagem.PosicaoMaoDireita(out var h))
            {
                // O ponto do rig é o centro da mão; a linha sai dos dedos, fora do eixo do tronco.
                var paraFora = h - transform.position;
                paraFora.y = 0f;
                if (paraFora.sqrMagnitude < 1e-6f) paraFora = Tri.Frente(facing);
                return h + paraFora.normalized * 0.35f;
            }
            var p = transform.position;
            return p + Tri.Frente(facing) * 0.4f + Tri.Direita(facing) * 0.25f + Vector3.up * 1.3f;
        }

        /// <summary>Leva o personagem para um ponto (pés) instantaneamente.</summary>
        /// <summary>Yaw do Tri (0 = +Z). A revisão usa isto para o rosto olhar para a câmera.</summary>
        public void Virar(float yaw)
        {
            facing = yaw;
            transform.rotation = Tri.Rot(yaw);
        }

        /// <summary>
        /// 07/12/2026 (teleporte, medido no Play: moradores a 16–59 m na tela apareciam do nada depois de o jogador ser levado de
        /// repente para outro lugar — o corpo Genies deles ainda não estava montado). Avisado a cada <see cref="Teleportar"/> com salto
        /// maior que <see cref="SALTO_AVISO_M"/> (de, para), no mesmo quadro, já com o jogador no destino: a fila de montagem dos NPCs
        /// (Avatares.NpcsGenies) monta na hora, com prioridade, os corpos em volta do destino.
        /// </summary>
        public static event System.Action<Vector3, Vector3> AoTeleportar;
        /// <summary>Salto (m) a partir do qual o <see cref="Teleportar"/> avisa <see cref="AoTeleportar"/> (descer da bike, escada etc. não avisam).</summary>
        public const float SALTO_AVISO_M = 40f;

        public void Teleportar(Vector3 pes)
        {
            // montado na bike: desce antes (a bike fica estacionada onde estava; a missão não leva a bike junto)
            if (GetComponent<Pedalar>() is Pedalar pd && pd.Ativo) pd.Desmontar();
            if (GetComponent<Skate>() is Skate sk && sk.Ativo) sk.Desmontar();
            var de = transform.position;
            bool on = cc.enabled;
            cc.enabled = false;
            transform.position = pes;
            velH = Vector3.zero;
            cc.enabled = on;
            verticalSpeed = 0f;
            if ((pes - de).sqrMagnitude > SALTO_AVISO_M * SALTO_AVISO_M) AoTeleportar?.Invoke(de, pes);
        }

        public void Visivel(bool v)
        {
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = v;
        }
    }
}











