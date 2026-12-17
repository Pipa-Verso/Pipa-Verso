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
            jogador = j; raiz = raizGenies; cache.Clear(); pontasMedidas.Clear(); pesMedidos.Clear(); repousoRaiz = null; localRepouso = null; temSnapshot = false;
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

        void LateUpdate()
        {
            if (jogador == null || raiz == null) return;
            if (!jogador.PoseAtiva || string.IsNullOrEmpty(jogador.PoseClipe))
            {
                RestaurarPoseAnimada();
                return;
            }
            var c = Carregar(jogador is EmpinarComoJogador ? ClipesPipaNpc.Pose(jogador.PoseClipe) : jogador.PoseClipe);   // 25/11 (P04_PELE_BRACO): pose de NPC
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
                c2 = Carregar(jogador is EmpinarComoJogador ? ClipesPipaNpc.Pose(jogador.PoseClipe2) : jogador.PoseClipe2);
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
                AplicarPeso(c, peso, quadrilAnim);
                DepoisDaPose(c);
                return;
            }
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

        Quaternion[] rotAnim;
        /// <summary>Peso &lt; 1: volta parte do caminho para a pose da animação normal (rotações de pai para filho).</summary>
        /// <param name="pesoPernas">Fração da pose no quadril e nas pernas (só tronco = 0: as pernas seguem andando).</param>
        void AplicarPeso(Clipe c, float peso, Vector3 quadrilAnim, float pesoPernas = 1f)
        {
            if (peso >= 0.999f && pesoPernas >= 0.999f) return;
            if (c.perna == null)
            {
                c.perna = new bool[c.nOssos];
                for (int i = 0; i < c.nOssos; i++)
                {
                    var n = c.alvo[i] != null ? c.alvo[i].name : "";
                    c.perna[i] = i == 0 || n.Contains("UpLeg") || n.EndsWith("Leg") || n.Contains("Foot") || n.Contains("Toe");
                }
            }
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
