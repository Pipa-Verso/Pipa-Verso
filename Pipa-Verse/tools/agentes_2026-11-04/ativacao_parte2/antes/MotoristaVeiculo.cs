#if GENIES_SDK
using System;
using Cysharp.Threading.Tasks;
using PipaVerse.Avatares;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Motorista dentro do veículo do trânsito (06/10/2026, Eduardo: "todo carro que estiver andando precisa ter um npc
    /// dentro"; animações calculadas e aprovadas no Blender, tools/motorista). Um avatar Genies sentado no banco, com as
    /// poses de Resources/Motorista/pose_&lt;clipe&gt;_&lt;carro&gt;.json aplicadas direto nos ossos (PoseCalculadaGenies; o
    /// referencial da pose é a raiz do veículo: frente +Z, no chão) e os pedais e a alavanca girando pelas curvas gravadas
    /// junto (pecas_&lt;clipe&gt;_&lt;carro&gt;.json, graus).
    /// Qual animação toca vem do movimento real do veículo (Motorista do TrafegoCidade):
    ///  • andando: "dirigir" em laço (pé no acelerador, mãos no volante);
    ///  • freando (desacelera) ou parado: "pe_acel_freio" (pé passa do acelerador para o freio) e depois "frear" em laço;
    ///    voltando a acelerar, "pe_acel_freio" de trás para a frente;
    ///  • ao passar da faixa de velocidade de cada marcha: "marcha_1_2", "marcha_2_3", "marcha_3_4" (embreagem + câmbio).
    /// Troca de animação com mistura curta (PoseTransicao) para não dar tranco.
    /// 08/10/2026 (200 carros): os avatares Genies dos motoristas são um GRUPO fixo (<see cref="PoolMotoristas"/>, carregados uma
    /// vez) entregue aos carros mais perto da câmera; o carro que se afasta devolve o avatar. Carregar/destruir um Genies por carro
    /// pesava na memória e destruir avatares Genies já derrubou o Unity (crash nativo em delete_AvatarController).
    /// A animação de cada carro segue rodando sempre (estado próprio); o avatar só aparece onde há alguém para ver.
    /// </summary>
    public class MotoristaVeiculo : MonoBehaviour, IFontePose
    {
        /// <summary>Altura em repouso do avatar em que as poses foram calculadas (Blender, motorista_genies.blend).</summary>
        const float AlturaBlender = 1.1844f;
        /// <summary>Quadril -> tornozelo em repouso no mesmo avatar (0,7448 - 0,0765 m).</summary>
        const float PernaBlender = 0.6683f;
        const float Fps = 30f, Mistura = 0.18f;
        static readonly string[] Fichas = { "pedestre_apressado", "dono_da_oficina__ao_telefone" };
        static int proximaFicha;

        [Serializable] class Pecas { public float[] acel, freio, embr, alav_x, alav_y; }

        Motorista dirige; string carro;
        /// <summary>Carro com motorista animado (pose de Motorista/pose_dirigir_&lt;carro&gt;).</summary>
        public Motorista Dirige => dirige;
        AvatarJogador avatar; bool pronto;
        Transform pAcel, pFreio, pEmbr, pAlav;
        Quaternion bAcel, bFreio, bEmbr, bAlav;            // rotação de cada peça no referencial do veículo, em repouso

        // estado da animação
        enum Estado { Dirigir, Frear, ParaFreio, ParaAcel, Marcha }
        Estado estado = Estado.Dirigir;
        string clipe, clipeAnt; float quadro, quadroAnt, tMistura = 1f;
        int marcha = 1; float vAnt, acel;
        // 04/11/2026 (travadas): curvas dos pedais lidas uma vez para todos os carros (antes cada carro relia e decodificava o JSON)
        static readonly System.Collections.Generic.Dictionary<string, Pecas> pecas = new System.Collections.Generic.Dictionary<string, Pecas>();

        /// <summary>Há animação de motorista para esse modelo de veículo?</summary>
        public static bool Tem(string modelo) => Resources.Load<TextAsset>($"Motorista/pose_dirigir_{modelo.ToLowerInvariant()}") != null;

        public void Configurar(Motorista m, string modelo)
        {
            dirige = m; carro = modelo.ToLowerInvariant();
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == modelo + "_Pedal_Acel") pAcel = t;
                else if (t.name == modelo + "_Pedal_Freio") pFreio = t;
                else if (t.name == modelo + "_Pedal_Embr") pEmbr = t;
                else if (t.name == modelo + "_Alavanca") pAlav = t;
            }
            var inv = Quaternion.Inverse(transform.rotation);
            if (pAcel) bAcel = inv * pAcel.rotation; if (pFreio) bFreio = inv * pFreio.rotation;
            if (pEmbr) bEmbr = inv * pEmbr.rotation; if (pAlav) bAlav = inv * pAlav.rotation;
            Tocar("dirigir", 0f, false);
            PoolMotoristas.Registrar(this);
        }

        /// <summary>O grupo entrega um avatar (já carregado e na escala do Blender): senta no banco deste carro.</summary>
        public void Receber(AvatarJogador av)
        {
            avatar = av; var raiz = av.Raiz;
            av.transform.SetParent(transform, false);
            raiz.SetParent(transform, false); raiz.localPosition = Vector3.zero; raiz.localRotation = Quaternion.identity;
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            var pose = raiz.gameObject.GetComponent<PoseCalculadaGenies>();
            if (pose == null) pose = raiz.gameObject.AddComponent<PoseCalculadaGenies>();
            pose.Configurar(this, raiz);
            pronto = true;
        }

        /// <summary>Devolve o avatar ao grupo (o carro se afastou da câmera).</summary>
        public AvatarJogador Soltar()
        {
            var av = avatar; avatar = null; pronto = false;
            return av;
        }

        public bool TemAvatar => avatar != null;

        void OnDestroy() { if (avatar != null) PoolMotoristas.Devolver(Soltar()); PoolMotoristas.Tirar(this); }

        /// <summary>Carrega um avatar de motorista (ficha alternada) na escala do avatar do Blender; null se falhar.</summary>
        public static async UniTask<AvatarJogador> CarregarAvatar(Transform pai, int layer)
        {
            var ficha = Fichas[proximaFicha++ % Fichas.Length];
            var ta = Resources.Load<TextAsset>("GeniesNpcs/" + ficha);
            if (ta == null || !NpcsGenies.FichaBoa(ta.text)) { Debug.LogWarning("[Motorista] sem ficha " + ficha); return null; }
            var go = new GameObject("MotoristaGenies"); go.transform.SetParent(pai, false); go.layer = layer;
            var avatar = go.AddComponent<AvatarJogador>();
            avatar.Configurar(layer);
            // sem modelo-motor o AvatarJogador nunca fica "Pronto" (é para NPC espelhado): basta a raiz do Genies existir
            // 04/11/2026 (travadas): peças em segundo plano e uma montagem por quadro (NpcsGeniesPreCarga)
            await NpcsGeniesPreCarga.Garantir(ta.text, go);
            await NpcsGeniesPreCarga.Vez();
            if (avatar == null) return null;
            try { await avatar.Carregar(ta.text); if (avatar == null || avatar.Raiz == null) return null; }
            catch (Exception e) { Debug.LogWarning("[Motorista] Genies: " + e.Message); return null; }
            var raiz = avatar.Raiz;
            raiz.SetParent(pai, false); raiz.localPosition = Vector3.zero; raiz.localRotation = Quaternion.identity;
            // mesmo tamanho do avatar do Blender: perna (quadril -> tornozelo) no esqueleto de ligação da pele, que não depende
            // de a malha já estar pronta (a caixa da malha ainda vinha com 0,18 m no 1º quadro)
            float h = PernaRepouso(raiz);
            if (h > 0.2f) raiz.localScale = Vector3.one * (PernaBlender / h);
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.enabled = false; }
            Debug.Log($"[Motorista] grupo: {ficha} carregado (perna {h:F3} m -> {PernaBlender:F3} m, escala {raiz.localScale.x:F2})");
            return avatar;
        }

        static float PernaRepouso(Transform raiz)
        {
            Vector3? quadril = null, pe = null;
            foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                var bp = smr.sharedMesh.bindposes; var ossos = smr.bones;
                for (int i = 0; i < ossos.Length && i < bp.Length; i++)
                {
                    if (ossos[i] == null) continue;
                    var p = smr.transform.localToWorldMatrix.MultiplyPoint3x4(bp[i].inverse.GetColumn(3));
                    if (quadril == null && ossos[i].name.StartsWith("Hips")) quadril = p;
                    if (pe == null && ossos[i].name.StartsWith("LeftFoot")) pe = p;
                }
                if (quadril != null && pe != null) break;
            }
            return quadril != null && pe != null ? Mathf.Abs(quadril.Value.y - pe.Value.y) : 0f;   // vertical, como no Blender
        }

        void Tocar(string nome, float q, bool misturar)
        {
            var c = $"Motorista/pose_{nome}_{carro}";
            if (misturar && clipe != null) { clipeAnt = clipe; quadroAnt = quadro; tMistura = 0f; }
            clipe = c; quadro = q;
        }

        static float Marcha(float v) => v < 2.5f ? 1 : v < 5f ? 2 : v < 7.5f ? 3 : 4;

        void Update()
        {
            if (dirige == null) return;
            float dt = Time.deltaTime; if (dt <= 0f) return;
            float v = dirige.v;
            acel = Mathf.Lerp(acel, (v - vAnt) / dt, 1f - Mathf.Exp(-dt * 4f)); vAnt = v;
            bool freia = acel < -0.5f || v < 0.15f;
            tMistura = Mathf.Min(1f, tMistura + dt / Mistura);
            if (tMistura < 1f) quadroAnt += dt * Fps;
            switch (estado)
            {
                case Estado.Dirigir:
                    quadro = Mathf.Repeat(quadro + dt * Fps, 60f);
                    if (freia) { estado = Estado.ParaFreio; Tocar("pe_acel_freio", 0f, true); break; }
                    int g = (int)Marcha(v);
                    if (g > marcha && marcha < 4) { estado = Estado.Marcha; Tocar($"marcha_{marcha}_{marcha + 1}", 0f, true); marcha++; }
                    else if (g < marcha) marcha = g;
                    break;
                case Estado.Frear:
                    quadro = Mathf.Repeat(quadro + dt * Fps, 60f);
                    marcha = Mathf.Min(marcha, (int)Marcha(v));
                    if (!freia && acel > 0.2f) { estado = Estado.ParaAcel; Tocar("pe_acel_freio", 12f, true); }
                    break;
                case Estado.ParaFreio:
                    quadro += dt * Fps;
                    if (quadro >= 12f) { estado = Estado.Frear; Tocar("frear", 0f, true); }
                    break;
                case Estado.ParaAcel:
                    quadro -= dt * Fps;
                    if (quadro <= 0f) { estado = Estado.Dirigir; Tocar("dirigir", 0f, true); }
                    break;
                case Estado.Marcha:
                    quadro += dt * Fps;
                    if (quadro >= 42f) { estado = Estado.Dirigir; Tocar("dirigir", 0f, true); }
                    break;
            }
            Pedais();
        }

        Pecas LerPecas(string poseClipe)
        {
            if (poseClipe == null) return null;
            if (pecas.TryGetValue(poseClipe, out var p)) return p;
            var ta = Resources.Load<TextAsset>(poseClipe.Replace("/pose_", "/pecas_"));
            p = ta != null ? JsonUtility.FromJson<Pecas>(ta.text) : null; pecas[poseClipe] = p; return p;
        }

        static float Em(float[] a, float q)
        {
            if (a == null || a.Length == 0) return 0f;
            q = Mathf.Clamp(q, 0f, a.Length - 1); int i = Mathf.FloorToInt(q), j = Mathf.Min(i + 1, a.Length - 1);
            return Mathf.Lerp(a[i], a[j], q - i);
        }

        /// <summary>Pedais e alavanca: ângulos do Blender (em volta da direita e da frente do veículo; mão direita -> esquerda: sinal trocado).</summary>
        void Pedais()
        {
            var p = LerPecas(clipe); if (p == null) return;
            var pa = tMistura < 1f ? LerPecas(clipeAnt) : null; float w = tMistura;
            float A(Func<Pecas, float[]> f) { float x = Em(f(p), quadro); return pa != null ? Mathf.Lerp(Em(f(pa), quadroAnt), x, w) : x; }
            var R = transform.rotation;
            if (pAcel) pAcel.rotation = R * Quaternion.AngleAxis(-A(x => x.acel), Vector3.right) * bAcel;
            if (pFreio) pFreio.rotation = R * Quaternion.AngleAxis(-A(x => x.freio), Vector3.right) * bFreio;
            if (pEmbr) pEmbr.rotation = R * Quaternion.AngleAxis(-A(x => x.embr), Vector3.right) * bEmbr;
            if (pAlav) pAlav.rotation = R * Quaternion.AngleAxis(-A(x => x.alav_y), Vector3.forward) * Quaternion.AngleAxis(-A(x => x.alav_x), Vector3.right) * bAlav;
        }

        // ---- IFontePose: referencial da pose = raiz do veículo (o mesmo do Blender: carro na origem, frente do avatar)
        public bool PoseAtiva => pronto && dirige != null;
        public string PoseClipe => clipe;
        public float PosePeso => 1f;
        public float PoseQuadro => quadro;
        public Vector3 PoseOrigem => transform.position;
        public Quaternion PoseRot => transform.rotation;
        public string PoseClipe2 => tMistura < 1f ? clipeAnt : null;
        public float PoseMistura => tMistura < 1f ? 1f - tMistura : 0f;
        public bool PoseZerarLateral => false;
        public bool PoseTransicao => tMistura < 1f;
        public Quaternion PoseGiro => Quaternion.identity;
        public float PoseQuadro2 => quadroAnt;
        public Vector3 PoseOrigem2 => transform.position;
        public Quaternion PoseRot2 => transform.rotation;
        public float PoseEscala => 1f;
    }

    /// <summary>
    /// Grupo de avatares de motorista (08/10/2026): <see cref="Tamanho"/> avatares Genies carregados um por vez no começo; a cada
    /// 0,5 s os carros com motorista mais perto da câmera (até <see cref="Raio"/> m) ficam com um avatar e quem passou de
    /// <see cref="RaioSolta"/> m devolve. Avatar livre fica escondido, longe de tudo (o LodPersonagens não o acende).
    /// </summary>
    public class PoolMotoristas : MonoBehaviour
    {
        public static int Tamanho = 24;
        public const float Raio = 110f, RaioSolta = 140f;
        static PoolMotoristas inst;
        static readonly System.Collections.Generic.List<MotoristaVeiculo> carros = new System.Collections.Generic.List<MotoristaVeiculo>();
        readonly System.Collections.Generic.Stack<AvatarJogador> livres = new System.Collections.Generic.Stack<AvatarJogador>();
        int carregados; float proxima;

        public static void Registrar(MotoristaVeiculo m)
        {
            if (inst == null) inst = new GameObject("PoolMotoristas").AddComponent<PoolMotoristas>();
            if (!carros.Contains(m)) carros.Add(m);
        }
        public static void Tirar(MotoristaVeiculo m) => carros.Remove(m);
        public static void Devolver(AvatarJogador av) { if (inst != null && av != null) inst.Guardar(av); }

        void Awake() { transform.position = new Vector3(0f, -1000f, 0f); }

        async void Start()
        {
            for (int i = 0; i < Tamanho && this != null; i++)
            {
                var av = await MotoristaVeiculo.CarregarAvatar(transform, gameObject.layer);
                if (this == null) return;
                if (av != null) { Guardar(av); carregados++; }
            }
            Debug.Log($"[Motorista] grupo pronto: {carregados} avatares para {carros.Count} carros");
        }

        void Guardar(AvatarJogador av)
        {
            if (av == null || av.Raiz == null) return;
            foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            var pose = av.Raiz.GetComponent<PoseCalculadaGenies>(); if (pose != null) pose.Configurar(null, av.Raiz);
            av.transform.SetParent(transform, false); av.Raiz.SetParent(transform, false); av.Raiz.localPosition = Vector3.zero;
            livres.Push(av);
        }

        readonly System.Collections.Generic.List<(float d, MotoristaVeiculo m)> ordem = new System.Collections.Generic.List<(float, MotoristaVeiculo)>();

        void Update()
        {
            if (Time.unscaledTime < proxima) return;
            proxima = Time.unscaledTime + 0.5f;
            var cam = Camera.main; if (cam == null) return;
            var olho = cam.transform.position;
            ordem.Clear();
            foreach (var c in carros)
            {
                if (c == null) continue;
                float d = (c.transform.position - olho).magnitude;
                if (c.TemAvatar && d > RaioSolta) { Guardar(c.Soltar()); continue; }
                if (!c.TemAvatar && d < Raio) ordem.Add((d, c));
            }
            if (ordem.Count == 0) return;
            ordem.Sort((a, b) => a.d.CompareTo(b.d));
            foreach (var (d, c) in ordem)
            {
                if (livres.Count == 0)
                {
                    // grupo cheio: tira do carro com motorista mais longe, se este estiver bem mais perto
                    MotoristaVeiculo pior = null; float dp = 0f;
                    foreach (var o in carros) if (o != null && o.TemAvatar) { float x = (o.transform.position - olho).magnitude; if (x > dp) { dp = x; pior = o; } }
                    if (pior == null || dp < d + 15f) break;
                    Guardar(pior.Soltar());
                }
                c.Receber(livres.Pop());
            }
        }
    }
}
#endif
