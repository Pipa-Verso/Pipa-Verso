using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Prévia da manobra nas lojas (18/10/2026, Eduardo: "quando selecionarmos a manobra o avatar do jogador deve aparecer
    /// fazendo ela"): no palco da <see cref="VitrinePrevia"/> fica uma cópia do avatar do jogador com a bike ou o skate dele,
    /// repetindo a manobra selecionada com as MESMAS animações do jogo (BMX: Resources/BMX, <see cref="ManobraBmx"/>; skate:
    /// pose_skate_mn_*/skate_mn_*). O corpo é posto pela <see cref="PoseCalculadaGenies"/> (esta prévia é a fonte da pose).
    /// </summary>
    [DefaultExecutionOrder(20001)]   // depois da PoseCalculadaGenies (20000): a linha sai da mão já na pose deste quadro
    public class PreviaManobra : MonoBehaviour, IFontePose
    {
        /// <summary>Vista de 3/4: a frente da manobra vai para a direita da tela, um pouco na direção da câmera.</summary>
        static readonly Quaternion VISTA = Quaternion.Euler(0f, 110f, 0f);
        /// <summary>Pausa no último quadro antes de repetir (manobra de uma vez).</summary>
        const float PAUSA = 0.6f;

        string esporte;
        ManobraBmx.Clipe bmx;
        Bicicleta bici;
        Transform skate; float alturaSkate; Vector3[] skPos; Quaternion[] skRot; int skN;
        string clipe; int quadros; bool laco;
        float t, q;

        /// <summary>Centro do que aparece (no espaço da prévia) e raio que tem de caber na câmera.</summary>
        public Vector3 FocoLocal { get; private set; }
        public float Raio { get; private set; } = 1.4f;
        /// <summary>Pipa: os pontos (no espaço da prévia) que têm de caber no quadro: o corpo e o caminho inteiro da pipa.</summary>
        public Vector3[] Pontos { get; private set; }
        /// <summary>Pipa: quanto a câmera olha para cima (graus), para o corpo e a pipa ficarem em profundidades parecidas e o avatar crescer no quadro.</summary>
        public float Inclinacao { get; private set; }

        /// <summary>É um cartão de manobra (pipa, bike ou skate)?</summary>
        public static bool EhManobra(Catalogo.Item it) => it != null && (it.oferta == "pp_manobra" || it.oferta == "sk_manobra" || (it.oferta == "manobra" && it.tipo == "bike"));

        /// <summary>Monta a prévia da manobra do cartão (null se não há avatar ou animação).</summary>
        public static GameObject Criar(Catalogo.Item it, Jogo jogo)
        {
            if (!EhManobra(it) || jogo == null) return null;
            var raiz = new GameObject("previa_manobra");
            var pm = raiz.AddComponent<PreviaManobra>();
            if (!pm.Montar(it, jogo)) { Destroy(raiz); return null; }
            foreach (var tr in raiz.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = VitrinePrevia.Camada;
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var s in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.updateWhenOffscreen = true;
            return raiz;
        }

        bool Montar(Catalogo.Item it, Jogo jogo)
        {
            esporte = it.oferta == "pp_manobra" ? "pipa" : it.tipo == "bike" ? "bike" : "skate";
            float alturaMax = 0f;
            if (esporte == "bike")
            {
                bmx = ManobraBmx.De(ManobraBmx.IdClipe(it.uid));
                if (bmx == null) return false;
                clipe = bmx.pose; quadros = bmx.quadros; laco = bmx.laco;
                for (int i = 0; i < quadros; i++) alturaMax = Mathf.Max(alturaMax, bmx.Pos(i).y);
                var orig = (GameObject.Find(Jogo.NOME_BIKE_JOGADOR) ?? FindAnyObjectByType<Bicicleta>()?.gameObject)?.GetComponent<Bicicleta>();
                if (orig == null) return false;
                var b = Copia(orig.gameObject, typeof(Bicicleta));
                bici = b.GetComponent<Bicicleta>();
                bici.RepousoDe(orig);
            }
            else if (esporte == "skate")
            {
                string nome = "mn_" + (it.uid == "kickflip_boardslide" ? "boardslide" : it.uid);
                if (PoseCalculadaGenies.Quadros("pose_skate_" + nome) < 2 || !LerSkate("skate_" + nome)) return false;
                clipe = "pose_skate_" + nome; quadros = Mathf.Min(PoseCalculadaGenies.Quadros(clipe), skN); laco = false;
                for (int i = 0; i < skN; i++) alturaMax = Mathf.Max(alturaMax, skPos[i].y);
                var orig = (GameObject.Find(Jogo.NOME_SKATE_JOGADOR) ?? FindAnyObjectByType<Skateboard>()?.gameObject)?.GetComponent<Skateboard>();
                if (orig == null) return false;
                alturaSkate = orig.AlturaOrigem;
                skate = Copia(orig.gameObject, null).transform;
            }
            else
            {
                // pipa: o caminho gravado no jogo (gravar_previa_pipa.cs)
                if (!LerPipa("ManobrasPipa/previa_" + it.uid)) return false;
                // 03/11/2026 (Eduardo: "não mostra a manobra de verdade, sempre a mesma"): o corpo da própria manobra quando existe
                // (Resources/pose_pipa_<uid>.json), senão o empinar de sempre
                string proprio = "pose_pipa_" + it.uid;
                clipeProprio = PoseCalculadaGenies.Quadros(proprio) > 1;
                clipe = clipeProprio ? proprio : CarretelNaMao.ClipeEmpinar;
                quadrosClipe = PoseCalculadaGenies.Quadros(clipe);
                if (quadrosClipe < 2) return false;
                quadros = ppN; laco = false;
                var cfg = ConfigPipa;
                vistaPipa = Quaternion.Euler(0f, cfg.vistaGraus, 0f);
                MontarCaminho(cfg);
                var campo = typeof(Jogo).GetField("pipa", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                var cor = campo?.GetValue(jogo) is Pipa pj ? pj.CorVela : new Color(0.95f, 0.3f, 0.2f);
                pipaVis = Pipa.ConstruirMalha(cor).transform;
                pipaVis.SetParent(transform, false); pipaVis.localScale *= cfg.escalaPipa;
                var lgo = new GameObject("linha"); lgo.transform.SetParent(transform, false);
                linha = lgo.AddComponent<LineRenderer>();
                linha.positionCount = 2; linha.widthMultiplier = 0.008f; linha.useWorldSpace = true;
                linha.material = MaterialLinha(new Color(0.92f, 0.92f, 0.88f));
                linha.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // 03/11/2026: o desenho da manobra — o caminho inteiro apagado e o rastro (até o quadro atual) aceso
                caminho = Traco("caminho", ppVis.Length, cfg.larguraCaminho, Cor(cfg.corCaminho, new Color(0.55f, 0.5f, 0.35f)));
                caminho.SetPositions(ppVis);
                rastro = Traco("rastro", ppVis.Length + 1, cfg.larguraRastro, Cor(cfg.corRastro, new Color(1f, 0.85f, 0.3f)));
                rastro.positionCount = 0;
                rastroPts = new Vector3[ppVis.Length + 1];
                // enquadra o corpo e o caminho inteiro da pipa (com o tamanho da vela)
                var b = new Bounds(new Vector3(0f, 0.65f, 0f), new Vector3(0.7f, 1.3f, 0.5f));
                var pts = new List<Vector3>();
                for (int k = 0; k < 8; k++) pts.Add(b.center + Vector3.Scale(b.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1)));
                float meia = 0.2f * cfg.escalaPipa / 0.42f;   // a vela tem ~0,4 m na escala 0,42
                var meio = Vector3.zero;
                for (int i = 0; i < ppN; i++)
                {
                    var c = ppVis[i]; meio += c;
                    if (i % 2 == 0) for (int k = 0; k < 4; k++) pts.Add(c + new Vector3(k % 2 == 0 ? -meia : meia, k < 2 ? -meia : meia, 0f));
                    b.Encapsulate(c);
                }
                if (!ClonarAvatar(jogo)) return false;
                Pontos = pts.ToArray();
                FocoLocal = b.center; Raio = b.extents.magnitude;
                // 19/10/2026: 3/4 do ângulo do peito até o meio do caminho da pipa (câmera abaixo, olhando para cima)
                meio /= Mathf.Max(1, ppN);
                var dp = meio - new Vector3(0f, 0.9f, 0f);
                Inclinacao = Mathf.Clamp(0.75f * Mathf.Atan2(dp.y, Mathf.Max(0.1f, new Vector2(dp.x, dp.z).magnitude)) * Mathf.Rad2Deg, 0f, cfg.inclinacaoMax);
                t = 0f; Colocar();
                return true;
            }
            if (!ClonarAvatar(jogo)) return false;
            FocoLocal = Vector3.up * (0.75f + alturaMax * 0.5f);
            Raio = 1.25f + alturaMax * 0.55f;
            t = 0f;
            Colocar();
            return true;
        }

        /// <summary>Cópia sem colisor e sem comportamento (só o <paramref name="manter"/>), criada desligada para nada rodar antes.</summary>
        GameObject Copia(GameObject orig, System.Type manter)
        {
            var desligado = new GameObject("desligado"); desligado.SetActive(false);
            var g = Instantiate(orig, desligado.transform);
            foreach (var c in g.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            for (int passo = 0; passo < 3; passo++)
                foreach (var m in g.GetComponentsInChildren<MonoBehaviour>(true))
                    if (m != null && (manter == null || m.GetType() != manter)) { try { DestroyImmediate(m); } catch { } }
            g.transform.SetParent(transform, false);
            g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity;
            Destroy(desligado);
            g.SetActive(true);
            return g;
        }

        /// <summary>Cópia do avatar Genies do jogador (roupa, cabelo, cor), com a pose posta por esta prévia.</summary>
        bool ClonarAvatar(Jogo jogo)
        {
            var av = jogo.GetComponent<Avatares.AvatarJogador>();
            if (av == null || !av.Pronto || av.Raiz == null) return false;
            var corpo = Copia(av.Raiz.gameObject, null);
            foreach (var a in corpo.GetComponentsInChildren<Animator>(true)) a.enabled = false;
            var pose = corpo.AddComponent<PoseCalculadaGenies>();
            pose.Configurar(this, corpo.transform);
            return true;
        }

        /// <summary>
        /// Pipa: o lado de onde se vê o jogador (03/11/2026: quase de perfil por padrão, <see cref="AjustesPipa.vistaGraus"/>). Os
        /// caminhos gravados ficam quase todos no plano vertical da linha (sobe/desce e vem/vai; medido: ≤ 3 m de lado contra 3–27 m
        /// de altura): de costas, como era (18°), todas as manobras pareciam o mesmo sobe-e-desce.
        /// </summary>
        Quaternion vistaPipa = Quaternion.Euler(0f, 18f, 0f);
        Transform pipaVis, maoLinha; LineRenderer linha, caminho, rastro;
        bool clipeProprio; int quadrosClipe;
        /// <summary>Caminho da pipa já posto na prévia (espaço da prévia), um ponto por quadro gravado.</summary>
        Vector3[] ppVis, rastroPts;

        /// <summary>03/11/2026: ajustes da prévia das manobras de pipa (Resources/PegadasPipa/previa_manobras.json).</summary>
        [System.Serializable]
        public class AjustesPipa
        {
            /// <summary>Giro do jogador na prévia (graus; 90 = de perfil, a pipa para a direita da tela; 18 = de costas, o antigo).</summary>
            public float vistaGraus = 80f;
            /// <summary>Distância (m) da mão até o centro do caminho mostrado.</summary>
            public float distanciaCentro = 3.2f;
            /// <summary>Maior medida (m) do caminho mostrado: o desenho da manobra é ampliado/encolhido por igual até ela.</summary>
            public float tamanhoCaminho = 2.6f;
            /// <summary>Realce do movimento de lado (1 = o gravado, sem deformar).</summary>
            public float realceLateral = 1f;
            /// <summary>Escala da pipa da prévia (sobre a do jogo; 0,42 = ~0,4 m de vela, o antigo).</summary>
            public float escalaPipa = 0.55f;
            /// <summary>Largura (m) do caminho inteiro (apagado) e do rastro até o quadro atual (aceso).</summary>
            public float larguraCaminho = 0.012f, larguraRastro = 0.03f;
            /// <summary>Cores RGB(A) 0…1 do caminho e do rastro.</summary>
            public float[] corCaminho, corRastro;
            /// <summary>Mão da linha no corpo (espaço do jogador: x direita, y cima, z frente): âncora fixa do caminho.</summary>
            public float[] mao;
            /// <summary>Maior inclinação da câmera para cima (graus).</summary>
            public float inclinacaoMax = 35f;
        }
        static AjustesPipa ajustesPipa;
        static AjustesPipa ConfigPipa
        {
            get
            {
                if (ajustesPipa != null) return ajustesPipa;
                var ta = Resources.Load<TextAsset>("PegadasPipa/previa_manobras");
                try { ajustesPipa = ta != null ? JsonUtility.FromJson<AjustesPipa>(ta.text) : null; } catch { ajustesPipa = null; }
                if (ajustesPipa == null) { Debug.LogWarning("[PreviaManobra] falta Resources/PegadasPipa/previa_manobras.json; usando os padrões"); ajustesPipa = new AjustesPipa(); }
                return ajustesPipa;
            }
        }
        static Color Cor(float[] c, Color padrao) => c != null && c.Length >= 3 ? new Color(c[0], c[1], c[2], c.Length > 3 ? c[3] : 1f) : padrao;
        static Material MaterialLinha(Color c)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetColor("_BaseColor", c);
            return m;
        }

        /// <summary>Traço no espaço da prévia (segue o palco quando ele se move).</summary>
        LineRenderer Traco(string nome, int n, float largura, Color cor)
        {
            var go = new GameObject(nome); go.transform.SetParent(transform, false);
            var l = go.AddComponent<LineRenderer>();
            l.useWorldSpace = false; l.positionCount = n; l.widthMultiplier = largura;
            l.material = MaterialLinha(cor);
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.numCornerVertices = 2; l.numCapVertices = 2;
            return l;
        }

        /// <summary>
        /// 03/11/2026: o caminho gravado (a ~40 m da mão) posto inteiro perto do corpo SEM achatar o desenho: o centro do caminho na
        /// direção em que ele está, a <see cref="AjustesPipa.distanciaCentro"/> da mão; o desenho ampliado por igual até a maior medida
        /// dar <see cref="AjustesPipa.tamanhoCaminho"/>. (Antes tudo era encolhido por 2 m/|início|: um oito de 19 m virava ~0,9 m.)
        /// </summary>
        void MontarCaminho(AjustesPipa cfg)
        {
            var centro = Vector3.zero; var caixa = new Bounds(ppPos[0], Vector3.zero);
            for (int i = 0; i < ppN; i++) { centro += ppPos[i]; caixa.Encapsulate(ppPos[i]); }
            centro /= ppN;
            float lado = Mathf.Max(0f, cfg.realceLateral);
            var tam = caixa.size; tam.x *= lado;
            float k = cfg.tamanhoCaminho / Mathf.Max(0.5f, Mathf.Max(tam.x, Mathf.Max(tam.y, tam.z)));
            var dir = centro.sqrMagnitude > 1e-4f ? centro.normalized : new Vector3(0f, 0.7f, 0.7f);
            var mao = cfg.mao != null && cfg.mao.Length >= 3 ? new Vector3(cfg.mao[0], cfg.mao[1], cfg.mao[2]) : new Vector3(0.25f, 1.35f, 0.1f);
            ppVis = new Vector3[ppN];
            for (int i = 0; i < ppN; i++)
            {
                var d = ppPos[i] - centro; d.x *= lado;
                ppVis[i] = mao + vistaPipa * (dir * cfg.distanciaCentro + d * k);
            }
        }
        Vector3[] ppPos; Quaternion[] ppRot; float[] ppMao; int ppN;
        [System.Serializable] class DadosPipa { public int quadros; public float[] pos, rot, mao; }
        bool LerPipa(string nome)
        {
            var ta = Resources.Load<TextAsset>(nome);
            var d = ta != null ? JsonUtility.FromJson<DadosPipa>(ta.text) : null;
            if (d == null || d.quadros < 2 || d.pos == null || d.rot == null || d.pos.Length < d.quadros * 3 || d.rot.Length < d.quadros * 4) return false;
            ppN = d.quadros; ppPos = new Vector3[ppN]; ppRot = new Quaternion[ppN]; ppMao = new float[ppN];
            for (int i = 0; i < ppN; i++)
            {
                ppPos[i] = new Vector3(d.pos[3 * i], d.pos[3 * i + 1], d.pos[3 * i + 2]);
                ppRot[i] = Quaternion.Normalize(new Quaternion(d.rot[4 * i], d.rot[4 * i + 1], d.rot[4 * i + 2], d.rot[4 * i + 3]));
                ppMao[i] = d.mao != null && d.mao.Length > i ? d.mao[i] : 0.5f;
            }
            return true;
        }

        [System.Serializable] class DadosSkate { public int quadros; public float[] pos, rot; }
        bool LerSkate(string nome)
        {
            var ta = Resources.Load<TextAsset>(nome);
            var d = ta != null ? JsonUtility.FromJson<DadosSkate>(ta.text) : null;
            if (d == null || d.quadros < 2 || d.pos == null || d.rot == null || d.pos.Length < d.quadros * 3 || d.rot.Length < d.quadros * 4) return false;
            skN = d.quadros; skPos = new Vector3[skN]; skRot = new Quaternion[skN];
            for (int i = 0; i < skN; i++)
            {
                skPos[i] = new Vector3(d.pos[3 * i], d.pos[3 * i + 1], d.pos[3 * i + 2]);
                skRot[i] = Quaternion.Normalize(new Quaternion(d.rot[4 * i], d.rot[4 * i + 1], d.rot[4 * i + 2], d.rot[4 * i + 3]));
            }
            return true;
        }

        void Update()
        {
            t += Time.unscaledDeltaTime;
            float dur = (quadros - 1) / 30f;
            if (laco) q = Mathf.Repeat(t * 30f, quadros - 1);
            else { float u = Mathf.Repeat(t, dur + PAUSA); q = Mathf.Min(u, dur) * 30f; }
            if (pipaVis != null)
            {
                float qs = Mathf.Clamp(q, 0f, ppN - 1); int a = (int)qs;
                // 03/11/2026: corpo próprio da manobra no mesmo tempo do caminho; senão (02/12, item 14) a pinça aprovada em laço —
                // a varredura de lado a lado (empinar_lados) foi substituída pelas animações das mãos e APAGADA
                qPose = clipeProprio ? qs * (quadrosClipe - 1) / Mathf.Max(1f, ppN - 1)
                                     : Mathf.Repeat(t * CarretelNaMao.QPS_I14, quadrosClipe - 1);
            }
            else Colocar();
        }

        void LateUpdate() { if (pipaVis != null) ColocarPipa(); }

        void Colocar()
        {
            if (pipaVis != null) { ColocarPipa(); return; }
            var O = transform.position; var R = transform.rotation * VISTA;
            if (bici != null)
            {
                bici.transform.SetPositionAndRotation(O + R * bmx.Pos(q), R * bmx.Rot(q));
                bici.Girar(bmx.Theta(q), bmx.Roda(q));
                bmx.Pecas(q, bici);
            }
            if (skate != null)
            {
                float qs = Mathf.Clamp(q, 0f, skN - 1); int a = (int)qs, b = Mathf.Min(a + 1, skN - 1); float w = qs - a;
                var rb = R * Quaternion.Slerp(skRot[a], skRot[b], w);
                skate.SetPositionAndRotation(O + R * Vector3.Lerp(skPos[a], skPos[b], w) + rb * Vector3.up * alturaSkate, rb);
            }
        }

        /// <summary>
        /// Pipa no caminho mostrado (<see cref="MontarCaminho"/>), virada como gravada; linha da mão até ela. 03/11/2026: o rastro
        /// aceso vai até o quadro atual (o desenho da manobra aparecendo) e recomeça a cada repetição.
        /// </summary>
        void ColocarPipa()
        {
            float qs = Mathf.Clamp(q, 0f, ppN - 1); int a = (int)qs, b = Mathf.Min(a + 1, ppN - 1); float w = qs - a;
            var R = transform.rotation * vistaPipa;
            if (maoLinha == null) maoLinha = Achar(transform, "RightHandMiddle1") ?? Achar(transform, "RightHand");
            var local = Vector3.Lerp(ppVis[a], ppVis[b], w);
            pipaVis.SetPositionAndRotation(transform.TransformPoint(local), R * Quaternion.Slerp(ppRot[a], ppRot[b], w));
            var mao = maoLinha != null ? maoLinha.position : transform.TransformPoint(ppVis[0]);
            linha.SetPosition(0, mao); linha.SetPosition(1, pipaVis.position);
            if (rastro != null && rastroPts != null)
            {
                int n = Mathf.Min(a + 1, ppVis.Length);
                System.Array.Copy(ppVis, rastroPts, n);
                rastroPts[n] = local;
                rastro.positionCount = n + 1;
                rastro.SetPositions(rastroPts);
            }
        }
        float qPose;

        static Transform Achar(Transform t, string nome)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == nome) return c;
            return null;
        }

        // ------------------------------------------------------------ fonte da pose (o avatar copiado)
        public bool PoseAtiva => clipe != null;
        public string PoseClipe => clipe;
        public float PosePeso => 1f;
        public float PoseQuadro => pipaVis != null ? qPose : q;
        public Vector3 PoseOrigem => transform.position;
        public Quaternion PoseRot => transform.rotation * (pipaVis != null ? vistaPipa : VISTA);
        public string PoseClipe2 => null;
        public float PoseMistura => 0f;
        public bool PoseZerarLateral => false;
        public bool PoseTransicao => false;
        public Quaternion PoseGiro => Quaternion.identity;
        public float PoseQuadro2 => 0f;
        public Vector3 PoseOrigem2 => Vector3.zero;
        public Quaternion PoseRot2 => Quaternion.identity;
        public float PoseEscala => 1f;
    }
}
