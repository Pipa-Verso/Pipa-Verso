using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>Quem diz qual animação calculada tocar e onde (o Jogador; os NPCs pela ReacaoNpc).</summary>
    public interface IFontePose
    {
        bool PoseAtiva { get; }
        string PoseClipe { get; }
        float PosePeso { get; }
        float PoseQuadro { get; }
        Vector3 PoseOrigem { get; }
        Quaternion PoseRot { get; }
        string PoseClipe2 { get; }
        float PoseMistura { get; }
        bool PoseZerarLateral { get; }
        bool PoseTransicao { get; }
        Quaternion PoseGiro { get; }
        float PoseQuadro2 { get; }
        Vector3 PoseOrigem2 { get; }
        Quaternion PoseRot2 { get; }
        /// <summary>Escala da posição do quadril (corpo de outra altura que o do Blender; 1 = o mesmo).</summary>
        float PoseEscala { get; }
    }

    /// <summary>
    /// Fonte que pode deixar as pernas com a animação normal (08/10/2026, Eduardo: "bater andando"): o soco vale só da cintura
    /// para cima e as pernas/quadril continuam andando. 1 = pose inteira; 0 = pernas e quadril da animação normal.
    /// </summary>
    public interface IFontePosePernas { float PosePesoPernas { get; } }

    /// <summary>
    /// 02/12/2026 (lote 02/12, item 10 — Eduardo: "nao da de socar quando to em cima do skate"): golpe só no TRONCO e nos BRAÇOS por
    /// cima da pose de cena que já está tocando (o skate). Quadril e pernas ficam com a pose do skate; da coluna para cima cada osso
    /// recebe a rotação do golpe aprovado RELATIVA ao osso pai do mesmo golpe (as juntas ficam como no clipe aprovado). Peso 0 = desligado.
    /// </summary>
    public interface IFontePoseTronco { string TroncoClipe { get; } float TroncoQuadro { get; } float TroncoPeso { get; } }

    /// <summary>
    /// 19/10/2026: componente no mesmo objeto da fonte que ajusta o corpo logo DEPOIS da pose aplicada nos ossos, no mesmo quadro
    /// (o Skate encosta a sola na lixa medindo os ossos já posados — sem atraso de um quadro).
    /// </summary>
    public interface IAjusteDepoisDaPose { void AjustarDepoisDaPose(Transform quadril); }

    /// <summary>
    /// Aplica DIRETO nos ossos do avatar Genies uma animação feita no Blender sobre o mesmo esqueleto
    /// (Resources/pose_*.json: rotação de cada osso relativa ao repouso, no espaço do Genies, e posição
    /// do quadril no referencial da cena da animação). Sem retarget Humanoid: o que se vê no jogo é o
    /// que foi medido no Blender. O referencial (origem, rotação) e o quadro vêm do Jogador, que os
    /// calcula pela geometria real do lugar (escada, cadeira…). Roda depois do espelho da pose.
    /// </summary>
    [DefaultExecutionOrder(20000)]
    public class PoseCalculadaGenies : MonoBehaviour
    {
        [System.Serializable]
        class Dados { public string acao; public int fps; public int quadros; public string[] ossos; public float[] rot; public float[] quadril; }

        class Clipe
        {
            public int quadros; public Transform[] alvo; public Quaternion[] repouso;
            public Quaternion[] rot; public Vector3[] quadril; public int nOssos;
            public bool[] perna;   // quadril e pernas (máscara do "só tronco")
            public int[] ancestral;   // 02/12 item 10: índice do osso-pai mais próximo que está no clipe (-1 = nenhum)
        }

        IFontePose jogador;
        Transform raiz;
        readonly Dictionary<string, Clipe> cache = new Dictionary<string, Clipe>();
        Dictionary<Transform, Quaternion> repousoRaiz;
        Transform[] snapshotAlvos;
        Vector3[] snapshotPosicoes;
        Quaternion[] snapshotRotacoes;
        bool temSnapshot;

        [System.Serializable] class Cabecalho { public int quadros; public float altura; public float fim_s; public float[] quadril; }
        static readonly Dictionary<string, Cabecalho> cabecalhos = new Dictionary<string, Cabecalho>();
        /// <summary>Número de quadros de uma animação calculada (0 se não existir).</summary>
        public static int Quadros(string nome) => Cab(nome)?.quadros ?? 0;
        /// <summary>Quadril no 1º quadro, no referencial da animação (x direita, y cima, z frente).</summary>
        public static Vector3 QuadrilInicial(string nome)
        {
            var c = Cab(nome);
            return c != null && c.quadril != null && c.quadril.Length >= 3 ? new Vector3(c.quadril[0], c.quadril[1], c.quadril[2]) : Vector3.zero;
        }
        /// <summary>Quadril no quadro q (interpolado), no referencial da animação (x direita, y cima, z frente).</summary>
        public static Vector3 QuadrilEm(string nome, float q)
        {
            var c = Cab(nome);
            if (c == null || c.quadril == null || c.quadril.Length < 3) return Vector3.zero;
            int n = c.quadril.Length / 3; q = Mathf.Clamp(q, 0f, n - 1);
            int a = Mathf.FloorToInt(q), b = Mathf.Min(a + 1, n - 1); float w = q - a;
            var pa = new Vector3(c.quadril[3 * a], c.quadril[3 * a + 1], c.quadril[3 * a + 2]);
            var pb = new Vector3(c.quadril[3 * b], c.quadril[3 * b + 1], c.quadril[3 * b + 2]);
            return Vector3.Lerp(pa, pb, w);
        }
        /// <summary>Distância (m) à frente da face do muro em que a escalada termina de pé.</summary>
        public static float FimS(string nome) => Cab(nome)?.fim_s ?? 0.4f;
        static Cabecalho Cab(string nome)
        {
            lock (trava) if (cabecalhos.TryGetValue(nome, out var c0)) return c0;
            var ta = Resources.Load<TextAsset>(nome);
            var c = ta != null ? JsonUtility.FromJson<Cabecalho>(ta.text) : null;
            lock (trava) cabecalhos[nome] = c;
            return c;
        }

        // ------------------------------------------------ dados das animações, lidos UMA vez por sessão (04/11/2026, agente E)
        // Antes cada NPC que acenava/mexia no celular fazia Resources.Load + JsonUtility.FromJson do pose_gesto_*.json inteiro
        // (200–420 KB) no próprio LateUpdate. As rotações e o quadril são só leitura: ficam num cache estático compartilhado;
        // por instância só se resolvem os ossos (alvo/repouso). Os gestos dos moradores são pré-carregados fora do quadro.
        class Bruto { public int quadros; public string[] ossos; public Quaternion[] rot; public Vector3[] quadril; }
        static readonly object trava = new object();
        static readonly Dictionary<string, Bruto> brutos = new Dictionary<string, Bruto>();
        static readonly HashSet<string> pedidos = new HashSet<string>();

        static Bruto Converter(Dados d)
        {
            if (d == null || d.ossos == null || d.rot == null || d.quadril == null) return null;
            int n = d.ossos.Length;
            var b = new Bruto { quadros = d.quadros, ossos = d.ossos, rot = new Quaternion[d.quadros * n], quadril = new Vector3[d.quadros] };
            for (int i = 0; i < b.rot.Length; i++) b.rot[i] = new Quaternion(d.rot[4 * i], d.rot[4 * i + 1], d.rot[4 * i + 2], d.rot[4 * i + 3]);
            for (int i = 0; i < d.quadros; i++) b.quadril[i] = new Vector3(d.quadril[3 * i], d.quadril[3 * i + 1], d.quadril[3 * i + 2]);
            return b;
        }

        static bool LerBruto(string nome, out Bruto b)
        {
            lock (trava) if (brutos.TryGetValue(nome, out b)) return true;
            var ta = Resources.Load<TextAsset>(nome);
            if (ta == null) { b = null; return false; }
            b = Converter(JsonUtility.FromJson<Dados>(ta.text));
            lock (trava) { if (brutos.TryGetValue(nome, out var ja)) b = ja; else brutos[nome] = b; }
            return true;
        }

        /// <summary>
        /// Lê as animações em segundo plano (Resources.LoadAsync + JSON em outra thread), para o primeiro uso não travar o quadro.
        /// Quem pedir antes de terminar lê na hora, como antes.
        /// </summary>
        public static void PreCarregar(params string[] nomes)
        {
            foreach (var nome in nomes)
            {
                if (string.IsNullOrEmpty(nome)) continue;
                lock (trava) { if (brutos.ContainsKey(nome) || !pedidos.Add(nome)) continue; }
                var req = Resources.LoadAsync<TextAsset>(nome);
                var n = nome;
                req.completed += _ =>
                {
                    var ta = req.asset as TextAsset;
                    if (ta == null) return;
                    var texto = ta.text;
                    void Ler()
                    {
                        Bruto b = null; Cabecalho cab = null;
                        try { b = Converter(JsonUtility.FromJson<Dados>(texto)); cab = JsonUtility.FromJson<Cabecalho>(texto); }
                        catch (System.Exception e) { Debug.LogWarning($"PoseCalculada: pré-carga de {n} falhou ({e.Message})"); return; }
                        lock (trava) { if (!brutos.ContainsKey(n)) brutos[n] = b; if (!cabecalhos.ContainsKey(n)) cabecalhos[n] = cab; }
                    }
#if UNITY_WEBGL && !UNITY_EDITOR
                    Ler();
#else
                    System.Threading.Tasks.Task.Run(Ler);
#endif
                };
            }
        }

        PesNoChao pesSola;
        /// <summary>16/11/2026 (t17 rodada14): a pose do Blender pisa com o calçado do Blender; o do avatar do jogo é mais fundo — sobe o
        /// quadril o <see cref="PesNoChao.ExtraSola"/> do PesNoChao deste avatar (0 se não houver).</summary>
        float SolaExtra() { if (pesSola == null && raiz != null) pesSola = raiz.GetComponent<PesNoChao>(); return pesSola != null ? pesSola.ExtraSola : 0f; }

        public void Configurar(IFontePose j, Transform raizGenies)
        {
            jogador = j; raiz = raizGenies; ossoCabeca = null; ossoPeito = null; temRepPeito = false; bracos[0] = bracos[1] = null; cache.Clear(); pontasMedidas.Clear(); pesMedidos.Clear(); repousoRaiz = null; localRepouso = null; temSnapshot = false;
        }

        /// <summary>Rotação de repouso (pose de ligação da pele) de cada osso, no espaço da raiz do Genies.</summary>
        void MedirRepouso()
        {
            repousoRaiz = new Dictionary<Transform, Quaternion>();
            var inv = Quaternion.Inverse(raiz.rotation);
            foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                var bp = smr.sharedMesh.bindposes; var ossos = smr.bones;
                var smrRaiz = inv * smr.transform.rotation;
                for (int i = 0; i < ossos.Length && i < bp.Length; i++)
                {
                    if (ossos[i] == null || repousoRaiz.ContainsKey(ossos[i])) continue;
                    repousoRaiz[ossos[i]] = smrRaiz * bp[i].inverse.rotation;
                }
            }
        }

        Transform Achar(string nome)
        {
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) if (t.name == nome) return t;
            return null;
        }

        /// <summary>
        /// Repouso de um osso: o da pele, se ele tiver; senão, o do descendente mais próximo que a pele usa
        /// (…Bind, torções), descontando as rotações locais de repouso do caminho (esqueleto do avatar).
        /// </summary>
        bool Repouso(Transform osso, out Quaternion r)
        {
            if (repousoRaiz.TryGetValue(osso, out r)) return true;
            if (localRepouso == null)
            {
                localRepouso = new Dictionary<string, Quaternion>();
                var an = raiz.GetComponentInChildren<Animator>(true);
                if (an != null && an.avatar != null)
                    foreach (var b in an.avatar.humanDescription.skeleton) localRepouso[b.name] = b.rotation;
            }
            // busca em largura por um descendente com pose de ligação
            var fila = new Queue<(Transform t, Quaternion caminho)>();
            foreach (Transform c in osso) fila.Enqueue((c, Local(c)));
            while (fila.Count > 0)
            {
                var (t, q) = fila.Dequeue();
                if (repousoRaiz.TryGetValue(t, out var rb)) { r = rb * Quaternion.Inverse(q); return true; }
                foreach (Transform c in t) fila.Enqueue((c, q * Local(c)));
            }
            return false;
        }
        Dictionary<string, Quaternion> localRepouso;
        Quaternion Local(Transform t) => localRepouso != null && localRepouso.TryGetValue(t.name, out var q) ? q : t.localRotation;

        Clipe Carregar(string nome)
        {
            if (cache.TryGetValue(nome, out var c)) return c;
            if (!LerBruto(nome, out var d) || d == null) { cache[nome] = null; return null; }
            if (repousoRaiz == null) MedirRepouso();
            c = new Clipe { quadros = d.quadros, nOssos = d.ossos.Length };
            c.alvo = new Transform[c.nOssos]; c.repouso = new Quaternion[c.nOssos];
            // ossos por nome numa passada só (antes: um GetComponentsInChildren inteiro por osso); o 1º de cada nome, como o Achar
            var porNomeOsso = new Dictionary<string, Transform>();
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) if (!porNomeOsso.ContainsKey(t.name)) porNomeOsso[t.name] = t;
            for (int i = 0; i < c.nOssos; i++)
            {
                c.alvo[i] = porNomeOsso.TryGetValue(d.ossos[i], out var ot) ? ot : null;
                if (c.alvo[i] == null || !Repouso(c.alvo[i], out c.repouso[i])) { Debug.LogWarning($"PoseCalculada: osso sem repouso {d.ossos[i]}"); c.alvo[i] = null; }
            }
            c.rot = d.rot;           // compartilhados (só leitura)
            c.quadril = d.quadril;
            cache[nome] = c;
            return c;
        }

        void Update() => RestaurarPoseAnimada();
        // 04/12/2026 (ep. 6): o LOD desliga este componente no meio de um gesto; sem restaurar, o snapshot velho voltava ao religar.
        void OnDisable() => RestaurarPoseAnimada();

        void LateUpdate()
        {
            if (jogador == null || raiz == null) return;
            if (!jogador.PoseAtiva || string.IsNullOrEmpty(jogador.PoseClipe))
            {
                RestaurarPoseAnimada();
                RestaurarTronco();   // 02/12 item 10: a pose de cena acabou com o golpe no tronco ligado
                return;
            }
            var c = Carregar(jogador.PoseClipe);
            if (c == null) { RestaurarPoseAnimada(); return; }
            CapturarPoseAnimada(c);
            // peso da pose: mistura com a pose da animação normal que já está nos ossos (entrada/saída da escada)
            float peso = Mathf.Clamp01(jogador.PosePeso);
            Vector3 quadrilAnim = c.alvo[0] != null ? c.alvo[0].position : Vector3.zero;
            if (rotAnim == null || rotAnim.Length != c.nOssos) rotAnim = new Quaternion[c.nOssos];
            for (int i = 0; i < c.nOssos; i++) if (c.alvo[i] != null) rotAnim[i] = c.alvo[i].rotation;
            float q = Mathf.Clamp(jogador.PoseQuadro, 0f, c.quadros - 1);
            int a = Mathf.FloorToInt(q), b = Mathf.Min(a + 1, c.quadros - 1); float w = q - a;
            var R = jogador.PoseRot; var O = jogador.PoseOrigem;
            // segundo ciclo misturado (diagonais da escada: mesmos pés no degrau, mesma fase; só o lado e o giro mudam)
            Clipe c2 = null; float m2 = jogador.PoseMistura;
            if (m2 > 0.001f && !string.IsNullOrEmpty(jogador.PoseClipe2))
            {
                c2 = Carregar(jogador.PoseClipe2);
                if (c2 != null && !jogador.PoseTransicao && (c2.nOssos != c.nOssos || c2.quadros != c.quadros)) c2 = null;
            }
            if (jogador.PoseTransicao && c2 != null && c2.nOssos == c.nOssos)
            {
                // transição entre duas animações em referenciais diferentes (ex.: ciclo da escada -> virada):
                // cada uma no seu lugar do mundo, misturadas pelo peso
                float q2 = Mathf.Clamp(jogador.PoseQuadro2, 0f, c2.quadros - 1);
                int a2 = Mathf.FloorToInt(q2), b2 = Mathf.Min(a2 + 1, c2.quadros - 1); float w2 = q2 - a2;
                var R2 = jogador.PoseRot2; var O2 = jogador.PoseOrigem2;
                var ql = Vector3.Lerp(c.quadril[a], c.quadril[b], w) * jogador.PoseEscala;
                if (jogador.PoseZerarLateral) ql.x = 0f;
                var p1 = O + R * ql;
                var G1 = jogador.PoseGiro;
                var p2 = O2 + R2 * Vector3.Lerp(c2.quadril[a2], c2.quadril[b2], w2) * jogador.PoseEscala;
                if (c.alvo[0] != null) c.alvo[0].position = Vector3.Lerp(p1, p2, m2) + Vector3.up * SolaExtra();   // 16/11 t17 r14
                for (int i = 0; i < c.nOssos; i++)
                {
                    if (c.alvo[i] == null) continue;
                    var r1 = G1 * R * Quaternion.Slerp(c.rot[a * c.nOssos + i], c.rot[b * c.nOssos + i], w) * c.repouso[i];
                    var r2 = R2 * Quaternion.Slerp(c2.rot[a2 * c.nOssos + i], c2.rot[b2 * c.nOssos + i], w2) * c.repouso[i];
                    c.alvo[i].rotation = Quaternion.Slerp(r1, r2, m2);
                }
                // 07/12/2026 (npcs4): na troca de pose (pinça ↔ girar ↔ puxada, 0,3 s, a cada comando da pipa) o peso das pernas não era passado
                // (= 1): a criança andando ficava com as pernas PARADAS da pose por 0,3 s e o corpo arrastava os pés. Agora vale o mesmo da pose única.
                float ppT = jogador is IFontePosePernas fpT ? Mathf.Clamp01(fpT.PosePesoPernas) : 1f;
                AplicarPeso(c, peso, quadrilAnim, ppT);
                AplicarTronco(c);   // 02/12 item 10: soco no skate (antes do ajuste da sola)
            AfastarPunhosDoRosto();   // 02/12 item 10: punho da guarda fora do rosto (a pé e no skate)
                DepoisDaPose(c);
                return;
            }
            // 07/12/2026 (teste do .exe 1.1.18, 22× IndexOutOfRange aqui): com PoseTransicao ligada e a 2ª pose de outro tamanho
            // (as poses têm 52, 58, 70… ossos), o bloco da transição acima é pulado e a 2ª pose era usada com os índices da 1ª
            // (c2.rot[a * c.nOssos + i], c2.quadril[a]) — fora do vetor. Sem o mesmo tamanho, vale só a pose principal.
            if (c2 != null && (c2.nOssos != c.nOssos || c2.quadros != c.quadros)) c2 = null;
            var quadril = Vector3.Lerp(c.quadril[a], c.quadril[b], w);
            if (c2 != null) quadril = Vector3.Lerp(quadril, Vector3.Lerp(c2.quadril[a], c2.quadril[b], w), m2);
            // na escada o lado do corpo segue o jogador: o quadril fica na linha dele (os pés vão junto, no mesmo degrau)
            quadril *= jogador.PoseEscala;
            if (jogador.PoseZerarLateral) quadril.x = 0f;
            // quadril primeiro (posição), depois as rotações de pai para filho; o giro extra (PoseGiro) é em volta do quadril
            if (c.alvo[0] != null) c.alvo[0].position = O + R * quadril + Vector3.up * SolaExtra();   // 16/11 t17 r14: calçado do jogo
            var G = jogador.PoseGiro;
            for (int i = 0; i < c.nOssos; i++)
            {
                if (c.alvo[i] == null) continue;
                // pose completa do Blender (quadril, coluna, pernas, braços)
                var D = Quaternion.Slerp(c.rot[a * c.nOssos + i], c.rot[b * c.nOssos + i], w);
                if (c2 != null) D = Quaternion.Slerp(D, Quaternion.Slerp(c2.rot[a * c.nOssos + i], c2.rot[b * c.nOssos + i], w), m2);
                c.alvo[i].rotation = G * R * D * c.repouso[i];
            }
            float pp = jogador is IFontePosePernas fp ? Mathf.Clamp01(fp.PosePesoPernas) : 1f;
            AplicarPeso(c, peso, quadrilAnim, pp);
            AplicarTronco(c);   // 02/12 item 10: soco no skate (antes do ajuste da sola)
            AfastarPunhosDoRosto();   // 02/12 item 10: punho da guarda fora do rosto (a pé e no skate)
            DepoisDaPose(c);
        }

        /// <summary>03/11/2026: TODOS os ajustes do objeto da fonte rodam (Skate encosta a sola, Planador encaixa a pipa nas mãos);
        /// antes o TryGetComponent chamava só o primeiro.</summary>
        readonly List<IAjusteDepoisDaPose> ajustes = new List<IAjusteDepoisDaPose>();
        void DepoisDaPose(Clipe c)
        {
            if (c.alvo[0] == null || !(jogador is Component comp)) return;
            comp.GetComponents(ajustes);
            for (int i = 0; i < ajustes.Count; i++) ajustes[i].AjustarDepoisDaPose(c.alvo[0]);
        }

        /// <summary>
        /// 02/12/2026 (item 10): golpe por cima da pose de cena, só da coluna para cima (<see cref="IFontePoseTronco"/>). Para cada osso
        /// do golpe que não é quadril nem perna, a rotação de mundo vira (osso-pai já posado) × (rotação dele relativa ao pai NO GOLPE):
        /// entre um osso e o pai fica exatamente o ângulo do clipe aprovado (cotovelo, punho, torção nos Twist, pescoço), e o tronco
        /// sai do quadril do skate como saía do quadril do golpe. Ossos na ordem do clipe (pai antes do filho).
        /// </summary>
        void AplicarTronco(Clipe c)
        {
            if (!(jogador is IFontePoseTronco ft)) { RestaurarTronco(); return; }
            float p = Mathf.Clamp01(ft.TroncoPeso);
            if (p <= 0.001f || string.IsNullOrEmpty(ft.TroncoClipe)) { RestaurarTronco(); return; }
            var g = Carregar(ft.TroncoClipe);
            if (g == null || g.quadros < 1) { RestaurarTronco(); return; }
            MascaraPernas(g);
            // ossos do golpe que a pose de cena NÃO escreve (os ForeArmTwist*Bind: os clipes do skate não os têm e o Animator não os
            // move): guarda a rotação local de antes do golpe, parte dela a cada quadro e devolve no fim (senão a torção do soco
            // ficaria presa no antebraço depois que o soco acaba)
            if (troncoGolpe != g) { RestaurarTronco(); troncoGolpe = g; }
            for (int i = 1; i < g.nOssos; i++)
            {
                var t = g.alvo[i];
                if (t == null || g.perna[i] || System.Array.IndexOf(c.alvo, t) >= 0) continue;
                if (troncoBase.TryGetValue(t, out var b0)) t.localRotation = b0; else troncoBase[t] = t.localRotation;
            }
            if (g.ancestral == null)
            {
                g.ancestral = new int[g.nOssos];
                for (int i = 0; i < g.nOssos; i++)
                {
                    g.ancestral[i] = -1;
                    if (g.alvo[i] == null) continue;
                    for (var t = g.alvo[i].parent; t != null && g.ancestral[i] < 0; t = t.parent)
                        for (int k = 0; k < i; k++) if (g.alvo[k] == t) { g.ancestral[i] = k; break; }
                }
            }
            float q = Mathf.Clamp(ft.TroncoQuadro, 0f, g.quadros - 1);
            int a = Mathf.FloorToInt(q), b = Mathf.Min(a + 1, g.quadros - 1); float w = q - a;
            for (int i = 1; i < g.nOssos; i++)
            {
                int k = g.ancestral[i];
                if (g.perna[i] || g.alvo[i] == null || k < 0 || g.alvo[k] == null) continue;
                var Wi = Quaternion.Slerp(g.rot[a * g.nOssos + i], g.rot[b * g.nOssos + i], w) * g.repouso[i];
                var Wk = Quaternion.Slerp(g.rot[a * g.nOssos + k], g.rot[b * g.nOssos + k], w) * g.repouso[k];
                var alvoRot = g.alvo[k].rotation * (Quaternion.Inverse(Wk) * Wi);
                g.alvo[i].rotation = p >= 0.999f ? alvoRot : Quaternion.Slerp(g.alvo[i].rotation, alvoRot, p);
            }
            RepartirTorcao(g, Mathf.Clamp01(p * 4f));
        }

        /// <summary>
        /// 02/12/2026 (item 10, lei: torção do antebraço repartida nos Twist, cada pedaço ≤ 36°): na mistura skate × soco a mão vem
        /// meio do skate (cujos clipes não têm os ForeArmTwist: a torção inteira ficava entre o último Twist e a mão, até 55° com peso 0,25)
        /// e meio do golpe. Depois da mistura, a torção REAL mão × antebraço (em volta do eixo do antebraço, descontado o repouso) é
        /// repartida em ¼, ½, ¾ nos ForeArmTwist1/2/3, como no exportador dos golpes aprovados. 'f' (0..1) entra junto com o peso do golpe.
        /// </summary>
        void RepartirTorcao(Clipe g, float f)
        {
            if (f <= 0.001f || raiz == null) return;
            var rr = raiz.rotation;
            for (int lado = 0; lado < 2; lado++)
            {
                string l = lado == 0 ? "Left" : "Right";
                int iA = -1, iM = -1; int[] iT = { -1, -1, -1 };
                for (int i = 0; i < g.nOssos; i++)
                {
                    var t = g.alvo[i]; if (t == null) continue;
                    if (t.name == l + "ForeArm") iA = i; else if (t.name == l + "Hand") iM = i;
                    else for (int k = 0; k < 3; k++) if (t.name == l + "ForeArmTwist" + (k + 1) + "Bind") iT[k] = i;
                }
                if (iA < 0 || iM < 0 || iT[0] < 0 || iT[1] < 0 || iT[2] < 0) continue;
                Transform A = g.alvo[iA], M = g.alvo[iM];
                var devA = A.rotation * Quaternion.Inverse(rr * g.repouso[iA]);
                var devM = M.rotation * Quaternion.Inverse(rr * g.repouso[iM]);
                var eixo = (M.position - A.position); if (eixo.sqrMagnitude < 1e-8f) continue; eixo.Normalize();
                var q = devM * Quaternion.Inverse(devA);                       // giro da mão além do antebraço (mundo)
                var v = Vector3.Project(new Vector3(q.x, q.y, q.z), eixo);
                var tw = new Quaternion(v.x, v.y, v.z, q.w); float n = Mathf.Sqrt(v.sqrMagnitude + q.w * q.w);
                if (n < 1e-6f) continue;
                tw = new Quaternion(tw.x / n, tw.y / n, tw.z / n, tw.w / n);
                tw.ToAngleAxis(out float ang, out var ax); if (ang > 180f) ang -= 360f;
                for (int k = 0; k < 3; k++)
                {
                    var alvo = Quaternion.AngleAxis(ang * (k + 1) / 4f, ax) * devA * rr * g.repouso[iT[k]];
                    var t = g.alvo[iT[k]];
                    t.rotation = f >= 0.999f ? alvo : Quaternion.Slerp(t.rotation, alvo, f);
                }
            }
        }

        // ------------------------------------------------ 02/12/2026 (item 10): punho da guarda fora do rosto (lei do corpo, item 4)
        /// <summary>Liga a folga punho × rosto nos golpes do jogador (pose_kb_*, a pé e no skate).</summary>
        public static bool PUNHO_LONGE_DO_ROSTO = true;
        /// <summary>Rosto do avatar do jogador (Digo_genies2, malha Digo2_cabeca medida no repouso, tools/ue/rs/i10_cabeca_digo.cs):
        /// centro e semieixos de um elipsoide no referencial do osso Head (m). Semieixos = meia caixa da malha × 1,15: o elipsoide CONTÉM a
        /// cabeça inteira (com 1,10 o queixo e a bochecha ainda passavam dele e o punho encostava na boca nos prints).</summary>
        public static Vector3 ROSTO_CENTRO = new Vector3(0.001f, 0.088f, -0.015f), ROSTO_SEMI = new Vector3(0.180f, 0.204f, 0.205f);
        /// <summary>Raio (m) em volta dos pontos do punho (nós dos dedos, polegar) e do antebraço que fica fora do rosto.</summary>
        /// 02/12 (coordenador: "folga visível, uns 4–6 cm à frente do queixo"): o punho fica a 5 cm FORA do elipsoide (que já contém a cabeça).
        public static float FOLGA_PUNHO = 0.05f, FOLGA_ANTEBRACO = 0.045f;
        /// <summary>Quanto do empurrão vai na direção do olhar (frente do rosto) além da normal do elipsoide.</summary>
        public static float EMPURRA_FRENTE = 0.8f;
        /// <summary>Pontos do antebraço conferidos contra o rosto (0 = cotovelo, 1 = punho).</summary>
        static readonly float[] AMOSTRAS_ANTEBRACO = { 0.15f, 0.35f, 0.55f, 0.75f, 0.9f };
        /// <summary>Flexão máxima do cotovelo na correção (lei: 0–145°).</summary>
        const float COTOVELO_MAX = 145f;
        Transform ossoCabeca; readonly Transform[][] bracos = new Transform[2][];
        static readonly string[] PONTOS_PUNHO = { "HandIndex1", "HandIndex2", "HandIndex3", "HandMiddle1", "HandMiddle2", "HandMiddle3",
            "HandRing1", "HandRing2", "HandRing3", "HandPinky1", "HandPinky2", "HandPinky3", "HandThumb2", "HandThumb3" };

        /// <summary>
        /// 02/12/2026 (item 10): nos golpes aprovados (pose_kb_*) do jogador, a guarda punha o punho dentro do rosto do Digo (cabeça maior que
        /// a do corpo em que o golpe foi aprovado). Depois da pose, cada braço é conferido contra o elipsoide do rosto: se um ponto do punho
        /// ou do antebraço entra, o punho é levado para fora (ombro e cotovelo por IK de dois ossos, a mão mantém o giro de mundo; flexão do
        /// cotovelo ≤ 145°). O clipe aprovado não muda: é uma correção por cima, só onde encosta.
        /// </summary>
        void AfastarPunhosDoRosto()
        {
            if (!PUNHO_LONGE_DO_ROSTO || !(jogador is IFontePoseTronco ft) || raiz == null) return;
            bool golpe = (jogador.PoseClipe != null && jogador.PoseClipe.StartsWith("pose_kb_"))
                         || (ft.TroncoPeso > 0.001f && ft.TroncoClipe != null && ft.TroncoClipe.StartsWith("pose_kb_"));
            if (!golpe) return;
            if (ossoCabeca == null) ossoCabeca = Achar("Head");
            if (ossoCabeca == null) return;
            for (int lado = 0; lado < 2; lado++)
            {
                string l = lado == 0 ? "Left" : "Right";
                if (bracos[lado] == null || bracos[lado][0] == null)
                {
                    var t = new Transform[3 + PONTOS_PUNHO.Length];
                    t[0] = Achar(l + "Arm"); t[1] = Achar(l + "ForeArm"); t[2] = Achar(l + "Hand");
                    for (int k = 0; k < PONTOS_PUNHO.Length; k++) t[3 + k] = Achar(l + PONTOS_PUNHO[k]);
                    bracos[lado] = t;
                }
                var b = bracos[lado];
                if (b[0] == null || b[1] == null || b[2] == null) continue;
                LimitarAducaoOmbro(b[0], b[1], lado == 0);
                for (int it = 0; it < 8; it++)
                {
                    var empurra = Vector3.zero;
                    for (int k = 3; k < b.Length; k++) if (b[k] != null) Maior(ref empurra, ForaDoRosto(b[k].position, FOLGA_PUNHO));
                    Maior(ref empurra, ForaDoRosto(b[2].position, FOLGA_PUNHO));
                    foreach (float f in AMOSTRAS_ANTEBRACO) Maior(ref empurra, ForaDoRosto(Vector3.Lerp(b[1].position, b[2].position, f), FOLGA_ANTEBRACO));
                    if (empurra.sqrMagnitude < 1e-8f) break;
                    GiroUmeroECotovelo(b[0], b[1], b[2], b[2].position + empurra * 1.05f);
                }
            }
        }

        static void Maior(ref Vector3 atual, Vector3 novo) { if (novo.sqrMagnitude > atual.sqrMagnitude) atual = novo; }

        /// <summary>Quanto (mundo) o ponto com raio r precisa andar para ficar fora do elipsoide do rosto (zero se já está fora).</summary>
        Vector3 ForaDoRosto(Vector3 p, float r)
        {
            var q = ossoCabeca.InverseTransformPoint(p) - ROSTO_CENTRO;
            var A = ROSTO_SEMI + Vector3.one * r;
            var n = new Vector3(q.x / A.x, q.y / A.y, q.z / A.z);
            float s = n.magnitude;
            if (s >= 1f || s < 1e-4f) return Vector3.zero;
            // para fora pela normal e para a FRENTE do rosto (direção do olhar = +z do osso Head): a guarda fica à frente do queixo
            var sai = q / s - q; float m = sai.magnitude; if (m < 1e-6f) return Vector3.zero;
            var dir = (sai / m + Vector3.forward * EMPURRA_FRENTE).normalized;
            return ossoCabeca.TransformVector(dir * m * 1.2f);
        }

        /// <summary>Adução máxima do ombro (braço cruzando o corpo, Biomecanica "ombro_abd" ≥ −30°).</summary>
        const float OMBRO_ADUCAO_MAX = 30f;
        Transform ossoPeito; Quaternion repPeito; bool temRepPeito;

        /// <summary>
        /// 02/12/2026 (item 10, conferência de juntas): no direto (q6–q8) o braço da guarda cruzava o corpo até −34,5° de abdução, além do
        /// limite da Biomecanica (−30°). Se o braço passa do limite, gira o braço inteiro (o antebraço e a mão vão junto, sem mudar cotovelo,
        /// punho nem torção) para fora até −30°, no referencial do peito como na Biomecanica (direita do peito = Spine2 descontado o repouso).
        /// </summary>
        void LimitarAducaoOmbro(Transform braco, Transform ante, bool esquerdo)
        {
            if (ossoPeito == null) { ossoPeito = Achar("Spine2"); temRepPeito = ossoPeito != null && Repouso(ossoPeito, out repPeito); }
            if (!temRepPeito) return;
            var dev = ossoPeito.rotation * Quaternion.Inverse(raiz.rotation * repPeito);
            var fora = dev * (esquerdo ? Vector3.left : Vector3.right);
            var a = ante.position - braco.position; if (a.sqrMagnitude < 1e-8f) return; a.Normalize();
            float abd = Mathf.Asin(Mathf.Clamp(Vector3.Dot(a, fora), -1f, 1f)) * Mathf.Rad2Deg;
            if (abd >= -OMBRO_ADUCAO_MAX) return;
            var eixo = Vector3.Cross(a, fora); if (eixo.sqrMagnitude < 1e-8f) return;
            braco.rotation = Quaternion.AngleAxis(-OMBRO_ADUCAO_MAX - abd, eixo.normalized) * braco.rotation;
        }

        /// <summary>Giro máximo do úmero em volta do próprio eixo (rotação interna/externa do ombro) usado na correção.</summary>
        const float UMERO_GIRO_MAX = 45f;

        /// <summary>
        /// Leva o punho em direção a 'alvo' SEM mudar a direção do braço (ombro: flexão e abdução ficam as do clipe aprovado):
        /// gira o úmero em volta do próprio eixo até o plano de dobra do cotovelo passar pelo alvo (≤ <see cref="UMERO_GIRO_MAX"/>) e dobra o
        /// cotovelo nesse plano (dobradiça, só para o lado da palma; flexão 0…<see cref="COTOVELO_MAX"/>). A mão vai junto com o antebraço:
        /// punho e torção nos Twist não mudam.
        /// </summary>
        static void GiroUmeroECotovelo(Transform braco, Transform ante, Transform mao, Vector3 alvo)
        {
            Vector3 S = braco.position, E = ante.position, W = mao.position;
            var a = E - S; if (a.sqrMagnitude < 1e-8f) return; a.Normalize();
            var c = W - E; var d = alvo - E; if (c.sqrMagnitude < 1e-8f || d.sqrMagnitude < 1e-8f) return;
            var pc = Vector3.ProjectOnPlane(c, a); var pd = Vector3.ProjectOnPlane(d, a);
            if (pc.sqrMagnitude > 1e-8f && pd.sqrMagnitude > 1e-8f)
            {
                float phi = Mathf.Clamp(Vector3.SignedAngle(pc, pd, a), -UMERO_GIRO_MAX, UMERO_GIRO_MAX);
                braco.rotation = Quaternion.AngleAxis(phi, a) * braco.rotation;       // o cotovelo fica no lugar (está no eixo)
            }
            var c2 = (mao.position - ante.position).normalized;
            var n = Vector3.Cross(a, c2); if (n.sqrMagnitude < 1e-8f) return; n.Normalize();   // eixo da dobradiça
            var dPlano = Vector3.ProjectOnPlane(d, n); if (dPlano.sqrMagnitude < 1e-8f) return;
            float flexAlvo = Vector3.SignedAngle(a, dPlano.normalized, n);            // flexão no plano, mesmo sentido da atual
            float flexAtual = Vector3.SignedAngle(a, c2, n);
            float flex = Mathf.Clamp(flexAlvo, 0f, COTOVELO_MAX);
            if (flexAtual > COTOVELO_MAX) flex = Mathf.Min(flex, flexAtual);           // nunca piora o que o clipe já tinha
            ante.rotation = Quaternion.AngleAxis(flex - flexAtual, n) * ante.rotation;
        }

        Clipe troncoGolpe;
        readonly Dictionary<Transform, Quaternion> troncoBase = new Dictionary<Transform, Quaternion>();
        /// <summary>02/12/2026 (item 10): golpe no tronco desligado — os ossos que só o golpe mexia voltam à rotação de antes dele.</summary>
        void RestaurarTronco()
        {
            if (troncoBase.Count == 0) { troncoGolpe = null; return; }
            foreach (var kv in troncoBase) if (kv.Key != null) kv.Key.localRotation = kv.Value;
            troncoBase.Clear(); troncoGolpe = null;
        }

        /// <summary>Quadril e pernas do clipe (máscara do "só tronco").</summary>
        static void MascaraPernas(Clipe c)
        {
            if (c.perna != null) return;
            c.perna = new bool[c.nOssos];
            for (int i = 0; i < c.nOssos; i++)
            {
                var n = c.alvo[i] != null ? c.alvo[i].name : "";
                c.perna[i] = i == 0 || n.Contains("UpLeg") || n.EndsWith("Leg") || n.Contains("Foot") || n.Contains("Toe");
            }
        }

        Quaternion[] rotAnim;
        /// <summary>Peso &lt; 1: volta parte do caminho para a pose da animação normal (rotações de pai para filho).</summary>
        /// <param name="pesoPernas">Fração da pose no quadril e nas pernas (só tronco = 0: as pernas seguem andando).</param>
        void AplicarPeso(Clipe c, float peso, Vector3 quadrilAnim, float pesoPernas = 1f)
        {
            if (peso >= 0.999f && pesoPernas >= 0.999f) return;
            MascaraPernas(c);
            var alvoRot = new Quaternion[c.nOssos];
            for (int i = 0; i < c.nOssos; i++) if (c.alvo[i] != null) alvoRot[i] = c.alvo[i].rotation;
            if (c.alvo[0] != null) c.alvo[0].position = Vector3.Lerp(quadrilAnim, c.alvo[0].position, peso * pesoPernas);
            // de pai para filho, em rotação de mundo: o tronco guarda a direção do golpe mesmo com o quadril da caminhada
            for (int i = 0; i < c.nOssos; i++)
                if (c.alvo[i] != null) c.alvo[i].rotation = Quaternion.Slerp(rotAnim[i], alvoRot[i], c.perna[i] ? peso * pesoPernas : peso);
        }

        static bool EhBraco(string nome) => nome == "LeftArm" || nome == "LeftForeArm" || nome == "LeftHand"
                                            || nome == "RightArm" || nome == "RightForeArm" || nome == "RightHand";

        void CapturarPoseAnimada(Clipe c)
        {
            if (snapshotAlvos == null || snapshotAlvos.Length != c.nOssos)
            {
                snapshotAlvos = new Transform[c.nOssos];
                snapshotPosicoes = new Vector3[c.nOssos];
                snapshotRotacoes = new Quaternion[c.nOssos];
            }
            for (int i = 0; i < c.nOssos; i++)
            {
                var alvo = c.alvo[i];
                snapshotAlvos[i] = alvo;
                if (alvo == null) continue;
                snapshotPosicoes[i] = alvo.localPosition;
                snapshotRotacoes[i] = alvo.localRotation;
            }
            temSnapshot = true;
        }

        void RestaurarPoseAnimada()
        {
            if (!temSnapshot) return;
            for (int i = 0; i < snapshotAlvos.Length; i++)
            {
                var alvo = snapshotAlvos[i];
                if (alvo == null) continue;
                alvo.localPosition = snapshotPosicoes[i];
                alvo.localRotation = snapshotRotacoes[i];
            }
            temSnapshot = false;
        }

        // ------------------------------------------------ luta (09/10/2026): onde a ponta do golpe chega
        static readonly string[] PONTAS = { "LeftHandMiddle1", "RightHandMiddle1", "LeftToeBase", "RightToeBase", "LeftLeg", "RightLeg" };
        readonly Dictionary<string, (Vector3 local, string osso)> pontasMedidas = new Dictionary<string, (Vector3, string)>();

        /// <summary>
        /// Ponta que golpeia (nós dos dedos, ponta do pé ou joelho: a que vai mais à frente) no quadro q da animação, medida no
        /// esqueleto DESTE avatar: aplica a pose num referencial neutro (origem 0, sem giro), lê a posição e devolve os ossos como
        /// estavam. 'local' fica no referencial da animação (x direita, y cima, z frente), já com a escala do quadril.
        /// </summary>
        public bool PontaDoGolpe(string clipe, float q, float escala, out Vector3 local, out string osso)
        {
            local = Vector3.zero; osso = null;
            if (raiz == null) return false;
            string chave = clipe + "@" + Mathf.RoundToInt(q) + "@" + escala.ToString("0.000");
            if (pontasMedidas.TryGetValue(chave, out var m)) { local = m.local; osso = m.osso; return osso != null; }
            var c = Carregar(clipe);
            if (c == null || c.alvo[0] == null) return false;
            int f = Mathf.Clamp(Mathf.RoundToInt(q), 0, c.quadros - 1);
            var pos = new Vector3[c.nOssos]; var rot = new Quaternion[c.nOssos];
            for (int i = 0; i < c.nOssos; i++) if (c.alvo[i] != null) { pos[i] = c.alvo[i].localPosition; rot[i] = c.alvo[i].localRotation; }
            c.alvo[0].position = c.quadril[f] * escala;
            for (int i = 0; i < c.nOssos; i++) if (c.alvo[i] != null) c.alvo[i].rotation = c.rot[f * c.nOssos + i] * c.repouso[i];
            float melhor = float.MinValue;
            foreach (var n in PONTAS)
            {
                var t = Achar(n); if (t == null) continue;
                var p = t.position;
                if (p.z > melhor) { melhor = p.z; local = p; osso = n; }
            }
            for (int i = 0; i < c.nOssos; i++) if (c.alvo[i] != null) { c.alvo[i].localPosition = pos[i]; c.alvo[i].localRotation = rot[i]; }
            pontasMedidas[chave] = (local, osso);
            return osso != null;
        }

        /// <summary>t02 16/11 rodada15: posição e rotação (mundo) dos ossos <paramref name="nomes"/> no quadro <paramref name="q"/> do
        /// clipe, NESTE avatar, no referencial da animação (origem 0, sem giro) — como o <see cref="PontaDoGolpe"/>: aplica a pose, lê e
        /// devolve os ossos como estavam. Ex.: a pegada das mãos na manopla no fim do montar da BMX (Pedalar).</summary>
        public bool OssosNoQuadro(string clipe, int q, string[] nomes, Vector3[] pos, Quaternion[] rot)
        {
            if (raiz == null || nomes == null || pos == null || rot == null) return false;
            var c = Carregar(clipe);
            if (c == null || c.alvo[0] == null) return false;
            int f = Mathf.Clamp(q, 0, c.quadros - 1);
            var p0 = new Vector3[c.nOssos]; var r0 = new Quaternion[c.nOssos];
            for (int i = 0; i < c.nOssos; i++) if (c.alvo[i] != null) { p0[i] = c.alvo[i].localPosition; r0[i] = c.alvo[i].localRotation; }
            c.alvo[0].position = c.quadril[f];
            for (int i = 0; i < c.nOssos; i++) if (c.alvo[i] != null) c.alvo[i].rotation = c.rot[f * c.nOssos + i] * c.repouso[i];
            bool ok = true;
            for (int k = 0; k < nomes.Length && k < pos.Length && k < rot.Length; k++)
            {
                var t = Achar(nomes[k]); if (t == null) { ok = false; continue; }
                pos[k] = t.position; rot[k] = t.rotation;
            }
            for (int i = 0; i < c.nOssos; i++) if (c.alvo[i] != null) { c.alvo[i].localPosition = p0[i]; c.alvo[i].localRotation = r0[i]; }
            return ok;
        }

        /// <summary>22/11/2026 (T23): vértices da MALHA visível do pé direito (sapato incluso) no quadro <paramref name="q"/> do clipe, neste
        /// avatar, no referencial da animação (origem 0, sem giro; y = 0 é o chão) — como o <see cref="PontaDoGolpe"/>: aplica a pose, assa
        /// a malha, lê e devolve os ossos como estavam. Medido 1 vez por clipe/quadro (cache; limpo no Configurar). Usado no golpe no chão
        /// para o pé encostar na malha de quem está deitado sem entrar nela.</summary>
        public List<Vector3> MalhaPeNoQuadro(string clipe, int q)
        {
            if (raiz == null) return null;
            string chave = clipe + "@" + q;
            if (pesMedidos.TryGetValue(chave, out var pronto) && pronto.Count > 0) return pronto;
            var c = Carregar(clipe);
            if (c == null || c.alvo[0] == null) return null;
            int f = Mathf.Clamp(q, 0, c.quadros - 1);
            var p0 = new Vector3[c.nOssos]; var r0 = new Quaternion[c.nOssos];
            for (int i = 0; i < c.nOssos; i++) if (c.alvo[i] != null) { p0[i] = c.alvo[i].localPosition; r0[i] = c.alvo[i].localRotation; }
            c.alvo[0].position = c.quadril[f] * (jogador != null ? jogador.PoseEscala : 1f) + Vector3.up * SolaExtra();   // como no jogo (escala da pose + sola do calçado): na r8 o pé assado ficava 22 mm abaixo do que se vê
            for (int i = 0; i < c.nOssos; i++) if (c.alvo[i] != null) c.alvo[i].rotation = c.rot[f * c.nOssos + i] * c.repouso[i];
            var lista = new List<Vector3>();
            var pe = Achar("RightFoot"); var dedos = Achar("RightToeBase"); var canela = Achar("RightLeg");
            if (pe != null && canela != null)
            {
                var centro = dedos != null ? (pe.position + dedos.position) * 0.5f : pe.position;
                float teto = Mathf.Lerp(pe.position.y, canela.position.y, 0.35f);
                var mesh = new Mesh();
                foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(false))
                {
                    if (!smr.enabled || smr.sharedMesh == null) continue;
                    smr.BakeMesh(mesh, true); var m = smr.transform.localToWorldMatrix; var v = mesh.vertices;
                    for (int i = 0; i < v.Length; i += 2)   // metade dos vértices basta (malha densa do sapato)
                    {
                        var w = m.MultiplyPoint3x4(v[i]);
                        if ((w - centro).sqrMagnitude < 0.17f * 0.17f && w.y < teto) lista.Add(w);
                    }
                }
                Destroy(mesh);
            }
            for (int i = 0; i < c.nOssos; i++) if (c.alvo[i] != null) { c.alvo[i].localPosition = p0[i]; c.alvo[i].localRotation = r0[i]; }
            pesMedidos[chave] = lista;
            return lista;
        }
        readonly Dictionary<string, List<Vector3>> pesMedidos = new Dictionary<string, List<Vector3>>();

        /// <summary>Osso do avatar pelo nome (para seguir a ponta do golpe no mundo).</summary>
        public Transform Osso(string nome) => raiz != null ? Achar(nome) : null;
    }
}
