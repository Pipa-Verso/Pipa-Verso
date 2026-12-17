using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Gari da praça (30/09/2026): varre o pé das muretas que cercam a laje da praça, sem parar —
    /// mureta leste até o canto, mureta norte até a casa azul, anda com a vassoura na mão pela
    /// abertura da escada, varre a outra mureta norte até o fim e volta andando ao começo.
    ///
    /// 29/10/2026 (Eduardo: "a animação ta rodando num avatar do meshy e fizemos ela para o avatar genies"; "nem segurando a
    /// vassoura ele tá"): antes os clipes Humanoid tocavam no modelo Meshy invisível e o avatar Genies que se vê ficava no
    /// idle_peso, com a vassoura passando sozinha ao lado. Agora não há Meshy nenhum: as animações APROVADAS no Blender
    /// (Animacoes/Blender/gari_varrer_2026-10-29.blend) vão DIRETO para os ossos do avatar Genies do morador pelo
    /// <see cref="PoseCalculadaGenies"/> (Resources/Varrer/pose_gari_*.json: rotação de cada osso + quadril, sem retarget):
    ///  • gari_varrer: varre andando, 2 varridas + um passo de cada pé por ciclo; o avanço (0,27 m) está dentro da pose;
    ///  • gari_andar_vassoura: anda com a vassoura no lugar; a raiz anda 0,839 m por ciclo;
    ///  • gari_varrer_para_andar / gari_andar_para_varrer: as trocas (mãos refeitas no cabo no Blender), raiz a 0,0055 m/quadro.
    /// A vassoura é a do mesmo arquivo (cabo de 12,5 mm de raio; Resources/Varrer/vassoura_gari.json) e vem quadro a quadro na
    /// matriz gravada no Blender, no referencial do corpo — nada é corrigido aqui. Enquanto o Genies não chega, o gari espera
    /// (vassoura guardada).
    /// </summary>
    [DefaultExecutionOrder(25000)]   // depois do PoseCalculadaGenies (20000): a vassoura vai para a pose já aplicada
    public class VarredorPraca : MonoBehaviour, IPoseVisual, IFontePose, IFontePosePernas
    {
        [System.Serializable]
        class Dados
        {
            public int quadros; public float perna, raiz_m_por_quadro, avanco_ciclo;
            public float[] vassoura_pos, vassoura_rot, vassoura_esc;
        }

        [System.Serializable]
        class MalhaJson { public float[] vertices, normais, uv; public int[] triangulos; }

        class Clipe
        {
            public string recurso;                  // Resources (PoseCalculadaGenies)
            public int n; public float duracao, raizPorQuadro, avancoCiclo, perna;
            public Vector3[] vPos; public Quaternion[] vRot; public float[] vEsc;   // vassoura no referencial do corpo (m do Blender)
        }

        struct Trecho { public Vector3 a, b; public bool varrer; }

        // Pontos em coordenadas da Unity (Blender (x, y, z) → Unity (−x, z, −y)); faces das muretas medidas no
        // Blender: leste x = −46,0 (z −12 a −40), norte z = −40,0 (x −46 a −30 e −22 a −6). Caminho a 0,62 m da face
        // (no Blender do gari a mureta também fica à direita, a 0,62 m).
        static readonly Trecho[] Rota =
        {
            new Trecho { a = new Vector3(-45.38f, 6.02f, -12.6f),  b = new Vector3(-45.38f, 6.02f, -38.9f),  varrer = true  },
            new Trecho { a = new Vector3(-45.38f, 6.02f, -39.38f), b = new Vector3(-30.5f, 6.02f, -39.38f),  varrer = true  },
            new Trecho { a = new Vector3(-30.5f, 6.02f, -39.38f),  b = new Vector3(-21.7f, 6.02f, -39.38f),  varrer = false },
            new Trecho { a = new Vector3(-21.7f, 6.02f, -39.38f),  b = new Vector3(-6.5f, 6.02f, -39.38f),   varrer = true  },
            new Trecho { a = new Vector3(-6.5f, 6.02f, -39.38f),   b = new Vector3(-45.38f, 6.02f, -12.6f),  varrer = false },
        };

        public static bool EhDaPraca(Morador m) => m != null && m.name.Contains("Gari varrendo");

        /// <summary>As duas mãos estão no cabo (gesto de conversa não pode tirar os braços da vassoura).</summary>
        public bool MaosOcupadas => isActiveAndEnabled && pose != null;

        Morador morador;
        Transform vassoura, raizVisual;
        PoseCalculadaGenies pose;
        Clipe varrer, andar, varrerParaAndar, andarParaVarrer;
        float escala = 1f;        // esqueleto deste morador ÷ esqueleto do Blender (pela perna)

        // sequência do trecho atual: (clipe, ciclos)
        readonly List<(Clipe c, int ciclos)> passos = new List<(Clipe, int)>();
        int trecho, passo, ciclo;
        Clipe atual;
        float tAtual;
        Vector3 inicioCiclo, dir;  // raiz no começo do ciclo de varrer; direção do trecho
        float guinada, guinadaDe, tGiro;

        public void Configurar(Morador m, Transform broom, float comp)
        {
            morador = m;
            vassoura = broom;
            varrer = Carregar("pose_gari_varrer");
            andar = Carregar("pose_gari_andar_vassoura");
            varrerParaAndar = Carregar("pose_gari_varrer_para_andar");
            andarParaVarrer = Carregar("pose_gari_andar_para_varrer");
            if (varrer == null || andar == null || varrerParaAndar == null || andarParaVarrer == null)
            { Debug.LogWarning("VarredorPraca: poses do gari ausentes em Resources/Varrer"); enabled = false; return; }
            m.rotaPropria = true;
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            TrocarMalhaDaVassoura();
            trecho = 0;
            ComecarTrecho(NoChao(Rota[0].a), true);
            transform.SetPositionAndRotation(inicioCiclo, Tri.Rot(guinada));
            // sem o avatar Genies ainda: nada de vassoura solta no ar (vai para as mãos quando o Genies chega — UsarVisual)
            vassoura.gameObject.SetActive(false);
        }

        static Clipe Carregar(string nome)
        {
            var ta = Resources.Load<TextAsset>("Varrer/" + nome);
            if (ta == null) return null;
            var d = JsonUtility.FromJson<Dados>(ta.text);
            if (d == null || d.quadros < 2 || d.vassoura_pos == null || d.vassoura_pos.Length < 3 * d.quadros || d.vassoura_rot.Length < 4 * d.quadros) return null;
            var c = new Clipe
            {
                recurso = "Varrer/" + nome, n = d.quadros, duracao = (d.quadros - 1) / 30f, raizPorQuadro = d.raiz_m_por_quadro,
                avancoCiclo = d.avanco_ciclo, perna = d.perna > 0.3f ? d.perna : 0.668f,
                vPos = new Vector3[d.quadros], vRot = new Quaternion[d.quadros], vEsc = new float[d.quadros],
            };
            for (int i = 0; i < d.quadros; i++)
            {
                c.vPos[i] = new Vector3(d.vassoura_pos[3 * i], d.vassoura_pos[3 * i + 1], d.vassoura_pos[3 * i + 2]);
                c.vRot[i] = new Quaternion(d.vassoura_rot[4 * i], d.vassoura_rot[4 * i + 1], d.vassoura_rot[4 * i + 2], d.vassoura_rot[4 * i + 3]);
                c.vEsc[i] = d.vassoura_esc != null && d.vassoura_esc.Length > i ? d.vassoura_esc[i] : 1f;
            }
            return c;
        }

        /// <summary>
        /// A vassoura do gari é a do Blender aprovado (cabo afinado): a malha antiga do objeto sai (apagada) e entra a do json,
        /// com o mesmo material/textura (vassoura_tex0). O pivô passa a ser a origem do objeto do Blender (ponta das cerdas).
        /// </summary>
        void TrocarMalhaDaVassoura()
        {
            var ta = Resources.Load<TextAsset>("Varrer/vassoura_gari");
            if (ta == null) { Debug.LogWarning("VarredorPraca: Resources/Varrer/vassoura_gari ausente"); return; }
            var d = JsonUtility.FromJson<MalhaJson>(ta.text);
            Material[] mats = null;
            foreach (var r in vassoura.GetComponentsInChildren<MeshRenderer>(true)) if (r.sharedMaterials.Length > 0) { mats = r.sharedMaterials; break; }
            for (int i = vassoura.childCount - 1; i >= 0; i--) Destroy(vassoura.GetChild(i).gameObject);
            int nv = d.vertices.Length / 3;
            var vs = new Vector3[nv]; var ns = new Vector3[nv]; var uv = new Vector2[nv];
            for (int i = 0; i < nv; i++)
            {
                vs[i] = new Vector3(d.vertices[3 * i], d.vertices[3 * i + 1], d.vertices[3 * i + 2]);
                ns[i] = new Vector3(d.normais[3 * i], d.normais[3 * i + 1], d.normais[3 * i + 2]);
                uv[i] = new Vector2(d.uv[2 * i], d.uv[2 * i + 1]);
            }
            var malha = new Mesh { name = "vassoura_gari" };
            malha.vertices = vs; malha.normals = ns; malha.uv = uv; malha.triangles = d.triangulos;
            malha.RecalculateBounds(); malha.RecalculateTangents();
            var go = new GameObject("vassoura_gari");
            go.layer = vassoura.gameObject.layer;
            go.transform.SetParent(vassoura, false);
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            var mr = go.AddComponent<MeshRenderer>();
            // a textura da vassoura (vassoura_tex0, a mesma do Blender) num material Lit: o material glTF antigo saía cinza, sem ela
            Texture tex = null;
            if (mats != null && mats[0] != null)
                foreach (var nome in new[] { "baseColorTexture", "_BaseMap", "_MainTex" })
                    if (mats[0].HasProperty(nome) && mats[0].GetTexture(nome) != null) { tex = mats[0].GetTexture(nome); break; }
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null && tex != null)
            {
                var m = new Material(lit) { name = "vassoura_gari" };
                m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Smoothness", 0.2f); m.SetFloat("_Metallic", 0f);
                m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.4f); m.EnableKeyword("_ALPHATEST_ON");   // pontas das cerdas
                mr.sharedMaterial = m;
            }
            else if (mats != null) mr.sharedMaterials = new[] { mats[0] };
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11)
        }

        /// <summary>O avatar Genies do morador ficou pronto: a animação do Blender passa a ir direto para os ossos dele.</summary>
        public void UsarVisual(Transform r)
        {
            if (r == null || varrer == null) return;
            Animator a = null;
            foreach (var x in r.GetComponentsInChildren<Animator>(true))
                if (x.avatar != null && x.avatar.isValid && x.avatar.isHuman) { a = x; break; }
            if (a == null) { Debug.LogWarning("VarredorPraca: avatar Genies sem esqueleto humano"); return; }
            raizVisual = r;
            var p = GetComponent<Personagem>();
            if (p != null) p.Pausar();      // o Personagem tocava idle_peso/andar neste mesmo esqueleto
            // escala: perna (coxa + canela) deste avatar ÷ a do Genies do Blender
            var coxa = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var joelho = a.GetBoneTransform(HumanBodyBones.LeftLowerLeg); var pe = a.GetBoneTransform(HumanBodyBones.LeftFoot);
            float perna = coxa != null && joelho != null && pe != null ? Vector3.Distance(coxa.position, joelho.position) + Vector3.Distance(joelho.position, pe.position) : 0f;
            escala = perna > 0.3f ? perna / varrer.perna : 1f;
            pose = r.GetComponent<PoseCalculadaGenies>();
            if (pose == null) pose = r.gameObject.AddComponent<PoseCalculadaGenies>();
            pose.enabled = true;
            pose.Configurar(this, r);
            sola = 0f; solaMedida = false; quadrosComPose = 0;
            ComecarTrecho(transform.position, true);
            vassoura.gameObject.SetActive(true);
            Debug.Log($"VarredorPraca: animação aprovada do Blender direto no Genies {a.name} (avatar {a.avatar.name}); perna {perna:F3} m, escala {escala:F3}");
        }

        void OnEnable()
        {
            // a reação a golpe (ReacaoNpc) usa o mesmo PoseCalculadaGenies e me desliga enquanto dura: na volta, a pose é minha de novo
            if (pose != null && raizVisual != null) { pose.enabled = true; pose.Configurar(this, raizVisual); }
        }

        /// <summary>
        /// Monta a sequência do trecho: varrer = ciclos de gari_varrer; andar = troca (se veio varrendo) + ciclos de
        /// gari_andar_vassoura + troca (se vai varrer depois).
        /// </summary>
        void ComecarTrecho(Vector3 de, bool primeiro)
        {
            var t = Rota[trecho];
            var d = t.b - de; d.y = 0f;
            float len = d.magnitude;
            dir = len > 1e-3f ? d / len : transform.forward;
            passos.Clear();
            if (t.varrer)
                passos.Add((varrer, Mathf.Max(1, Mathf.FloorToInt(len / (varrer.avancoCiclo * escala)))));
            else
            {
                bool deVarrer = Rota[(trecho + Rota.Length - 1) % Rota.Length].varrer, praVarrer = Rota[(trecho + 1) % Rota.Length].varrer;
                float troca = (varrerParaAndar.n - 1) * varrerParaAndar.raizPorQuadro * escala;
                float resto = len - (deVarrer ? troca : 0f) - (praVarrer ? troca : 0f);
                if (deVarrer) passos.Add((varrerParaAndar, 1));
                passos.Add((andar, Mathf.Max(1, Mathf.RoundToInt(resto / ((andar.n - 1) * andar.raizPorQuadro * escala)))));
                if (praVarrer) passos.Add((andarParaVarrer, 1));
            }
            passo = 0; ciclo = 0; atual = passos[0].c;
            inicioCiclo = de;
            guinadaDe = primeiro ? Tri.YawDe(dir) : Tri.YawDe(transform.forward);
            guinada = Tri.YawDe(dir);
            tGiro = primeiro ? 1f : 0f;
        }

        Vector3 NoChao(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var h, 4f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                p.y = h.point.y;
            return p;
        }

        void Update()
        {
            if (pose == null || atual == null) return;
            float dt = Time.deltaTime;
            tGiro = Mathf.Min(1f, tGiro + dt / 1.2f);
            float g = Mathf.LerpAngle(guinadaDe * Mathf.Rad2Deg, guinada * Mathf.Rad2Deg, Mathf.SmoothStep(0f, 1f, tGiro)) * Mathf.Deg2Rad;
            var frente = Tri.Rot(g) * Vector3.forward;
            // raiz que anda (andar e trocas): para a frente do corpo, na velocidade gravada no Blender
            if (atual.raizPorQuadro > 0f) inicioCiclo += frente * (atual.raizPorQuadro * 30f * escala * dt);
            float t = tAtual + dt;
            while (t >= atual.duracao)
            {
                t -= atual.duracao;
                if (atual.avancoCiclo > 0f) inicioCiclo += frente * (atual.avancoCiclo * escala);   // o passo do ciclo vira raiz
                ciclo++;
                if (ciclo >= passos[passo].ciclos)
                {
                    ciclo = 0; passo++;
                    if (passo >= passos.Count)
                    {
                        // próximo trecho começa onde o corpo está
                        trecho = (trecho + 1) % Rota.Length;
                        ComecarTrecho(inicioCiclo, false);
                    }
                    atual = passos[passo].c;
                }
            }
            tAtual = t;
            var pos = NoChao(inicioCiclo);
            inicioCiclo.y = pos.y;
            transform.SetPositionAndRotation(pos, Tri.Rot(g));
        }

        // ------------------------------------------------ IFontePose: a pose do Blender neste quadro
        public bool PoseAtiva => pose != null && atual != null && isActiveAndEnabled;
        public string PoseClipe => atual.recurso;
        public float PosePeso => 1f;
        public float PoseQuadro => tAtual * 30f;
        public Vector3 PoseOrigem => transform.position + Vector3.up * sola;   // corpo sobre a sola do calçado (o Genies do Blender é descalço)
        public Quaternion PoseRot => transform.rotation;
        public string PoseClipe2 => null;
        public float PoseMistura => 0f;
        public bool PoseZerarLateral => false;
        public bool PoseTransicao => false;
        public Quaternion PoseGiro => Quaternion.identity;
        public float PoseQuadro2 => 0f;
        public Vector3 PoseOrigem2 => Vector3.zero;
        public Quaternion PoseRot2 => Quaternion.identity;
        public float PoseEscala => escala;
        public float PosePesoPernas => 1f;

        // vassoura na matriz gravada no Blender, no mesmo referencial e escala da pose já aplicada neste quadro
        void LateUpdate()
        {
            if (pose == null || atual == null) return;
            var c = atual;
            float f = Mathf.Clamp(tAtual * 30f, 0f, c.n - 1.001f); int i = (int)f; float k = f - i;
            var p = Vector3.Lerp(c.vPos[i], c.vPos[i + 1], k);
            var q = Quaternion.Slerp(c.vRot[i], c.vRot[i + 1], k);
            float e = Mathf.Lerp(c.vEsc[i], c.vEsc[i + 1], k) * escala;
            var r = transform;
            var pai = vassoura.parent; float escPai = pai != null ? pai.lossyScale.x : 1f;
            vassoura.localScale = Vector3.one * (e / Mathf.Max(1e-6f, escPai));
            var rot = r.rotation * q;
            var pos = r.position + r.rotation * (p * escala);
            if (sola > 0f)
            {
                // o corpo subiu a sola; a vassoura sobe junto e escorrega no próprio cabo até as cerdas voltarem à altura do Blender:
                // as mãos continuam no cabo (só a pega anda alguns cm ao longo dele)
                var eixo = rot * Vector3.up;
                pos += Vector3.up * sola - eixo * Mathf.Min(sola / Mathf.Max(0.2f, eixo.y), 0.08f);
            }
            vassoura.SetPositionAndRotation(pos, rot);
            if (!solaMedida && ++quadrosComPose > 5) MedirSola();
        }

        float sola; bool solaMedida; int quadrosComPose;

        /// <summary>
        /// Espessura da sola do calçado (uma vez, na pose do Blender): a pele do pé descalço está no chão como no Blender; o que
        /// o calçado desce abaixo dela é a sola, e o corpo inteiro sobe essa altura (senão o chinelo entra 2 cm no chão).
        /// </summary>
        void MedirSola()
        {
            solaMedida = true;
            if (raizVisual == null) return;
            float pele = float.MaxValue, tudo = float.MaxValue;
            var malha = new Mesh();
            foreach (var smr in raizVisual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr.sharedMesh == null || !smr.enabled) continue;
                var ossos = smr.bones; var bw = smr.sharedMesh.boneWeights; if (bw.Length == 0) continue;
                bool temPe = false; foreach (var b in ossos) if (b != null && (b.name.Contains("Foot") || b.name.Contains("Toe"))) { temPe = true; break; }
                if (!temPe) continue;
                smr.BakeMesh(malha, true);
                var vs = malha.vertices; var m = smr.transform.localToWorldMatrix;   // BakeMesh devolve no espaço do próprio SMR
                bool corpo = smr.name.StartsWith("AvatarBase");
                for (int i = 0; i < vs.Length && i < bw.Length; i++)
                {
                    var b = bw[i].boneIndex0 >= 0 && bw[i].boneIndex0 < ossos.Length ? ossos[bw[i].boneIndex0] : null;
                    if (b == null || !(b.name.Contains("Foot") || b.name.Contains("Toe"))) continue;
                    float y = m.MultiplyPoint3x4(vs[i]).y;
                    tudo = Mathf.Min(tudo, y); if (corpo) pele = Mathf.Min(pele, y);
                }
            }
            Destroy(malha);
            if (pele < float.MaxValue && tudo < pele) sola = Mathf.Min(0.05f, pele - tudo);
            Debug.Log($"VarredorPraca: sola do calçado {sola * 1000f:F1} mm (corpo sobe essa altura)");
        }
    }
}
