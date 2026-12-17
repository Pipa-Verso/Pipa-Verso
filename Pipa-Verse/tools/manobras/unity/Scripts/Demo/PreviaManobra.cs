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
                // pipa: o caminho gravado no jogo (gravar_previa_pipa.cs), encolhido para a pipa começar a ~6 m da mão
                if (!LerPipa("ManobrasPipa/previa_" + it.uid) || PoseCalculadaGenies.Quadros(CarretelNaMao.ClipeEmpinar) < 2) return false;
                clipe = CarretelNaMao.ClipeEmpinar; quadros = ppN; laco = false;
                escalaPipa = 2.0f / Mathf.Max(1f, ppPos[0].magnitude);   // 19/10: a pipa a 2 m da mão, para o avatar aparecer maior no quadro
                var campo = typeof(Jogo).GetField("pipa", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                var cor = campo?.GetValue(jogo) is Pipa pj ? pj.CorVela : new Color(0.95f, 0.3f, 0.2f);
                pipaVis = Pipa.ConstruirMalha(cor).transform;
                pipaVis.SetParent(transform, false); pipaVis.localScale *= 0.42f;
                var lgo = new GameObject("linha"); lgo.transform.SetParent(transform, false);
                linha = lgo.AddComponent<LineRenderer>();
                linha.positionCount = 2; linha.widthMultiplier = 0.008f; linha.useWorldSpace = true;
                linha.material = new Material(Shader.Find("Universal Render Pipeline/Unlit")); linha.material.SetColor("_BaseColor", new Color(0.92f, 0.92f, 0.88f));
                linha.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // enquadra o corpo (de costas, a câmera atrás) e o caminho inteiro da pipa
                var b = new Bounds(new Vector3(0f, 0.65f, 0f), new Vector3(0.7f, 1.3f, 0.5f));
                var pts = new List<Vector3>();
                for (int k = 0; k < 8; k++) pts.Add(b.center + Vector3.Scale(b.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1)));
                var rv = VISTA_PIPA;
                for (int i = 0; i < ppN; i += 2)
                {
                    var c = new Vector3(0.25f, 1.35f, 0.1f) + rv * (ppPos[i] * escalaPipa);
                    for (int k = 0; k < 4; k++) pts.Add(c + new Vector3(k % 2 == 0 ? -0.2f : 0.2f, k < 2 ? -0.2f : 0.2f, 0f));   // a vela tem ~0,4 m
                    b.Encapsulate(c);
                }
                if (!ClonarAvatar(jogo)) return false;
                Pontos = pts.ToArray();
                FocoLocal = b.center; Raio = b.extents.magnitude;
                // 19/10/2026: 3/4 do ângulo do peito até o meio do caminho da pipa (câmera atrás e abaixo, olhando para cima)
                var meio = Vector3.zero; for (int i = 0; i < ppN; i++) meio += new Vector3(0.25f, 1.35f, 0.1f) + rv * (ppPos[i] * escalaPipa);
                meio /= Mathf.Max(1, ppN);
                var dp = meio - new Vector3(0f, 0.9f, 0f);
                Inclinacao = Mathf.Clamp(0.75f * Mathf.Atan2(dp.y, Mathf.Max(0.1f, new Vector2(dp.x, dp.z).magnitude)) * Mathf.Rad2Deg, 0f, 35f);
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

        /// <summary>Pipa: o jogador de costas para a câmera (um pouco de lado), olhando a pipa no céu.</summary>
        static readonly Quaternion VISTA_PIPA = Quaternion.Euler(0f, 18f, 0f);
        Transform pipaVis, maoLinha; LineRenderer linha; float escalaPipa = 1f;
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
            if (pipaVis != null) { float qs = Mathf.Clamp(q, 0f, ppN - 1); int a = (int)qs; qPose = 15f - 15f * Mathf.Lerp(ppMao[a], ppMao[Mathf.Min(a + 1, ppN - 1)], qs - a); }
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

        /// <summary>Pipa no ponto gravado (em relação à mão da linha), linha da mão até ela; a mão da linha segue a pipa.</summary>
        void ColocarPipa()
        {
            float qs = Mathf.Clamp(q, 0f, ppN - 1); int a = (int)qs, b = Mathf.Min(a + 1, ppN - 1); float w = qs - a;
            var R = transform.rotation * VISTA_PIPA;
            if (maoLinha == null) maoLinha = Achar(transform, "RightHandMiddle1") ?? Achar(transform, "RightHand");
            var mao = maoLinha != null ? maoLinha.position : transform.position + R * new Vector3(0.25f, 1.35f, 0.1f);
            pipaVis.SetPositionAndRotation(mao + R * (Vector3.Lerp(ppPos[a], ppPos[b], w) * escalaPipa), R * Quaternion.Slerp(ppRot[a], ppRot[b], w));
            linha.SetPosition(0, mao); linha.SetPosition(1, pipaVis.position);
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
        public Quaternion PoseRot => transform.rotation * (pipaVis != null ? VISTA_PIPA : VISTA);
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
