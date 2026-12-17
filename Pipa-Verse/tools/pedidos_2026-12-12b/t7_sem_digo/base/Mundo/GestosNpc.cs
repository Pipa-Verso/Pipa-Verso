using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Gestos dos moradores (09/10/2026): os 6 gestos feitos à mão e APROVADOS no Blender (Animacoes/Blender/gestos_genies.blend,
    /// tools/animacao/gestos): acenar, gesticular, celular, beber, apontar, braços cruzados. Tocam pelo PoseCalculadaGenies (os mesmos
    /// pose_*.json dos golpes), SÓ da cintura para cima (IFontePosePernas = 0): quadril e pernas continuam o que o morador estiver
    /// fazendo (andando, parado, sentado). Entrada e saída misturadas em 0,3 s.
    /// Celular e lata vão na mão direita pelo referencial anatômico da mão (punho→médio, mindinho→indicador, palma), medido no Blender
    /// (Resources/Gestos/objeto_*.json) e refeito pelos ossos de cada NPC — mesmo método da vassoura do gari.
    /// Quem decide QUANDO: VidaNpc (cumprimento, conversa, irritação) e AgendaNpc (banco, vitrine, barraca, passeio).
    /// Briga e reação têm prioridade (RevideNpc/ReacaoNpc): o gesto some na hora.
    /// </summary>
    [DefaultExecutionOrder(21000)]
    public class GestosNpc : MonoBehaviour, IFontePose, IFontePosePernas
    {
        public enum Gesto { Nenhum, Acenar, Gesticular, Celular, Beber, Apontar, Cruzar }

        [System.Serializable] class Encaixe { public string objeto; public float[] centro, comprido, frente; public float comprimento_maos; }

        static string Clipe(Gesto g) => g switch
        {
            Gesto.Acenar => "pose_gesto_acenar", Gesto.Gesticular => "pose_gesto_gesticular", Gesto.Celular => "pose_gesto_celular",
            Gesto.Beber => "pose_gesto_beber", Gesto.Apontar => "pose_gesto_apontar", Gesto.Cruzar => "pose_gesto_cruzar", _ => null
        };
        static bool EmLaco(Gesto g) => g == Gesto.Gesticular || g == Gesto.Celular || g == Gesto.Cruzar || g == Gesto.Beber;

        Avatares.AvatarJogador av; Morador m; ReacaoNpc reacao; RevideNpc revide; PoseCalculadaGenies poseNpc;
        Gesto atual = Gesto.Nenhum, pedido = Gesto.Nenhum; float quadro, peso, fimLaco; bool saindo;
        string clipe; int nQuadros;
        GameObject celular, lata; static Encaixe encCel, encLata; static GameObject pfCel, pfLata;

        public Gesto Atual => saindo ? Gesto.Nenhum : atual;
        /// <summary>Celular na mão mesmo sem gesto (ObjetosNaBriga: guardando o celular no bolso antes da briga).</summary>
        [System.NonSerialized] public bool forcarCelular;
        public bool Livre => atual == Gesto.Nenhum || saindo;

        // ------------------------------------------------ IFontePose / IFontePosePernas
        public bool PoseAtiva => atual != Gesto.Nenhum && clipe != null && peso > 0.001f && !Prioridade;
        public string PoseClipe => clipe;
        public float PosePeso => peso;
        public float PoseQuadro => quadro;
        public Vector3 PoseOrigem => transform.position;
        public Quaternion PoseRot => Tri.Rot(m != null ? m.Yaw : Tri.YawDe(transform));
        public string PoseClipe2 => null;
        public float PoseMistura => 0f;
        public bool PoseZerarLateral => false;
        public bool PoseTransicao => false;
        public Quaternion PoseGiro => Quaternion.identity;
        public float PoseQuadro2 => 0f;
        public Vector3 PoseOrigem2 => Vector3.zero;
        public Quaternion PoseRot2 => Quaternion.identity;
        public float PoseEscala => 1f;
        public float PosePesoPernas => 0f;                       // só da cintura para cima

        bool Prioridade
        {
            get
            {
                if (reacao == null) reacao = GetComponent<ReacaoNpc>();     // criadas no 1º golpe
                if (revide == null) revide = GetComponent<RevideNpc>();
                return (reacao != null && reacao.Ativo) || (revide != null && revide.Ativo);
            }
        }

        void Awake()
        {
            av = GetComponent<Avatares.AvatarJogador>(); m = GetComponent<Morador>();
            reacao = GetComponent<ReacaoNpc>(); revide = GetComponent<RevideNpc>();
            PreCarregar();
        }

        // 04/11/2026 (agente E, picos): celular, lata, encaixes e os 6 pose_gesto_*.json eram lidos (Resources.Load síncrono +
        // JSON) no quadro do primeiro gesto, dentro do VidaNpc.Update. Agora o primeiro morador que nasce pede tudo em segundo
        // plano; quem precisar antes de chegar lê na hora, como antes.
        static bool preCarregado;
        static void PreCarregar()
        {
            if (preCarregado) return;
            preCarregado = true;
            PoseCalculadaGenies.PreCarregar(Clipe(Gesto.Acenar), Clipe(Gesto.Gesticular), Clipe(Gesto.Celular), Clipe(Gesto.Beber),
                                            Clipe(Gesto.Apontar), Clipe(Gesto.Cruzar));
            var rc = Resources.LoadAsync<GameObject>("Gestos/Celular");
            rc.completed += _ => { if (pfCel == null) pfCel = rc.asset as GameObject; };
            var rl = Resources.LoadAsync<GameObject>("Gestos/Lata");
            rl.completed += _ => { if (pfLata == null) pfLata = rl.asset as GameObject; };
            var ec = Resources.LoadAsync<TextAsset>("Gestos/objeto_celular");
            ec.completed += _ => { if (encCel == null && ec.asset is TextAsset t) encCel = JsonUtility.FromJson<Encaixe>(t.text); };
            var el = Resources.LoadAsync<TextAsset>("Gestos/objeto_lata");
            el.completed += _ => { if (encLata == null && el.asset is TextAsset t) encLata = JsonUtility.FromJson<Encaixe>(t.text); };
        }

        /// <summary>Toca um gesto. Em laço (gesticular, celular, cruzar, beber) dura 'segundos' (0 = até Parar); os outros, uma vez.</summary>
        public void Tocar(Gesto g, float segundos = 0f)
        {
            if (g == Gesto.Nenhum) { Parar(); return; }
            // 29/10/2026: o gari da praça está com as duas mãos na vassoura (VarredorPraca): gesto de conversa tiraria os braços do cabo
            if (GetComponent<VarredorPraca>() is VarredorPraca vp && vp.MaosOcupadas) return;
            if (Prioridade || av == null || !av.Pronto || av.Raiz == null) return;
            if (atual == g && !saindo) { if (segundos > 0f) fimLaco = Time.time + segundos; return; }
            int n = PoseCalculadaGenies.Quadros(Clipe(g));
            if (n <= 1) return;
            if (poseNpc == null)
            {
                poseNpc = av.Raiz.GetComponent<PoseCalculadaGenies>();
                if (poseNpc == null) poseNpc = av.Raiz.gameObject.AddComponent<PoseCalculadaGenies>();
            }
            poseNpc.enabled = true;
            poseNpc.Configurar(this, av.Raiz);                 // a revide/reação se registram de novo quando começam
            atual = g; clipe = Clipe(g); nQuadros = n; quadro = 0f; saindo = false;
            if (peso > 0.5f && pedido != g) peso = 0.5f;        // troca de um gesto para outro: entra a partir do meio
            fimLaco = segundos > 0f ? Time.time + segundos : float.MaxValue;
            pedido = g;
        }

        Gesto habito = Gesto.Nenhum; float proximoHabito;

        /// <summary>
        /// Morador que, no tempo dos NPCs Meshy, tinha celular/lata na mão (Objetos.cs, animação que não existe no Genies): esconde
        /// o objeto antigo (ficava solto no ar) e passa a usar o gesto aprovado de tempos em tempos (celular em laço; golinhos).
        /// </summary>
        public void HerdarObjetos(Morador mo)
        {
            if (mo == null) return;
            foreach (var pr in mo.props)
            {
                if (pr == null || pr.pivot == null || !pr.naMao || (pr.prop != "celular" && pr.prop != "lata")) continue;
                pr.pivot.gameObject.SetActive(false);
                habito = pr.prop == "celular" ? Gesto.Celular : Gesto.Beber;
            }
            proximoHabito = Time.time + Random.Range(2f, 10f);
        }

        /// <summary>A lata sai da mão (ObjetosNaBriga a larga com física): devolve o objeto e esquece dele.</summary>
        public GameObject TirarLata()
        {
            if (lata == null || !lata.activeSelf) return null;     // só se estava na mão (bebendo)
            var l = lata; lata = null; return l;
        }

        /// <summary>Não volta mais a fazer esse hábito (ex.: largou a lata no chão).</summary>
        public void EsquecerHabito(Gesto g) { if (habito == g) habito = Gesto.Nenhum; }

        /// <summary>Termina o gesto atual (sai misturando em 0,3 s).</summary>
        public void Parar() { if (atual != Gesto.Nenhum) saindo = true; }

        void Update()
        {
            if (habito != Gesto.Nenhum && atual == Gesto.Nenhum && Time.time >= proximoHabito && !Prioridade)
            {
                // hábito: o "ao telefone" vive no celular; quem tinha lata dá golinhos
                Tocar(habito, habito == Gesto.Celular ? Random.Range(15f, 45f) : 5.9f);
                proximoHabito = Time.time + (habito == Gesto.Celular ? Random.Range(20f, 60f) : Random.Range(10f, 25f));
            }
            if (atual == Gesto.Nenhum) { Objetos(forcarCelular, false); return; }
            if (Prioridade) { atual = Gesto.Nenhum; peso = 0f; saindo = false; Objetos(forcarCelular, false); return; }
            float dt = Time.deltaTime;
            quadro += dt * 30f;
            if (quadro >= nQuadros - 1)
            {
                if (EmLaco(atual) && !saindo && Time.time < fimLaco) quadro = Mathf.Repeat(quadro, nQuadros - 1);
                else { quadro = nQuadros - 1; saindo = true; }
            }
            if (!saindo && Time.time >= fimLaco) saindo = true;
            // gesto de uma vez: começa e termina na pose de repouso dos braços; os de laço entram/saem misturando
            peso = Mathf.MoveTowards(peso, saindo ? 0f : 1f, dt / 0.3f);
            if (saindo && peso <= 0.001f) { atual = Gesto.Nenhum; pedido = Gesto.Nenhum; clipe = null; }
            Objetos(forcarCelular || (atual == Gesto.Celular && peso > 0.35f), atual == Gesto.Beber && peso > 0.35f);
        }

        // ------------------------------------------------ objetos na mão
        void Objetos(bool cel, bool lt)
        {
            if (cel && celular == null) celular = Criar("Gestos/Celular", ref pfCel);
            if (lt && lata == null) lata = Criar("Gestos/Lata", ref pfLata);
            if (celular != null && celular.activeSelf != cel) celular.SetActive(cel);
            if (lata != null && lata.activeSelf != lt) lata.SetActive(lt);
        }

        /// <summary>02/12 (lote 01/12, item 06): tira o renderer do corte de malha pequena do GPU Resident Drawer.
        /// MeshRenderer.smallMeshCulling é internal no 6000.3 (error CS1061), por isso vai por reflexão.</summary>
        static readonly System.Reflection.PropertyInfo propCorteMalhaPequena = typeof(MeshRenderer).GetProperty("smallMeshCulling",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        static void SemCorteMalhaPequena(MeshRenderer mr) { if (propCorteMalhaPequena != null && propCorteMalhaPequena.CanWrite) propCorteMalhaPequena.SetValue(mr, false); }

        GameObject Criar(string caminho, ref GameObject pf)
        {
            if (pf == null) pf = Resources.Load<GameObject>(caminho);
            if (pf == null) return null;
            var g = Instantiate(pf, transform);
            foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; if (r is MeshRenderer mr) SemCorteMalhaPequena(mr); }   // T04 (26/11)
            // 02/12/2026 (lote 01/12, item 06 — "um deles ... era pra ter um celular e nao existe"): o celular (11,5 cm) e a lata não
            // entram no corte de malha pequena do GPU Resident Drawer (Horizonte: 1,0 % da tela na máquina fraca, lodBias 0,7 → sumia a
            // ~6,3 m: 0,115·0,7/(0,01·1,274)); o corpo do morador (SkinnedMesh, fora do GRD) continua aparecendo e o objeto segue a mão
            g.SetActive(false); return g;
        }

        static Encaixe Enc(string nome, ref Encaixe e)
        {
            if (e != null) return e;
            var t = Resources.Load<TextAsset>("Gestos/objeto_" + nome);
            if (t != null) e = JsonUtility.FromJson<Encaixe>(t.text);
            return e;
        }

        void LateUpdate()
        {
            // depois do PoseCalculadaGenies (20000): os ossos já estão na pose final
            if ((celular == null || !celular.activeSelf) && (lata == null || !lata.activeSelf)) return;
            var an = av != null ? av.AnimatorVisivel : null; if (an == null) return;
            var mao = an.GetBoneTransform(HumanBodyBones.RightHand); var med = an.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            var ind = an.GetBoneTransform(HumanBodyBones.RightIndexProximal); var min = an.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            if (mao == null || med == null || ind == null || min == null) return;
            var W = mao.position; var e = med.position - W; float Lm = e.magnitude; if (Lm < 1e-4f) return; e /= Lm;
            var lg = ind.position - min.position; lg = (lg - e * Vector3.Dot(lg, e)).normalized;
            var pa = Vector3.Cross(e, lg).normalized;            // palma (espelho do Blender: lá −eixo×larg)
            Vector3 V(float[] c) => e * c[0] + lg * c[1] + pa * c[2];
            if (celular != null && celular.activeSelf && Enc("celular", ref encCel) != null)
            {
                var comp = V(encCel.comprido).normalized; var tela = V(encCel.frente).normalized;
                celular.transform.SetPositionAndRotation(W + V(encCel.centro) * Lm, Quaternion.LookRotation(tela, comp));
                celular.transform.localScale = Vector3.one * (encCel.comprimento_maos * Lm / 2.0f) / Escala(celular.transform.parent);
            }
            if (lata != null && lata.activeSelf && Enc("lata", ref encLata) != null)
            {
                var eixo = V(encLata.comprido).normalized; var fr = V(encLata.frente).normalized;
                float comp = encLata.comprimento_maos * Lm;
                lata.transform.SetPositionAndRotation(W + V(encLata.centro) * Lm - eixo * comp * 0.5f, Quaternion.LookRotation(eixo, Vector3.Cross(eixo, fr)));
                lata.transform.localScale = Vector3.one * (comp / 4.021f) / Escala(lata.transform.parent);
            }
        }

        static float Escala(Transform t) => t != null ? Mathf.Max(1e-4f, t.lossyScale.x) : 1f;

        void OnDisable() { Objetos(false, false); }
    }
}
