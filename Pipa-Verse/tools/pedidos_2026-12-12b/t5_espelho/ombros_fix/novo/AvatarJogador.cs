using System;
using System.Collections.Generic;
using UnityEngine;
using Cysharp.Threading.Tasks;
using PipaVerse.AvatarProprio;
#if GENIES_PACOTE
using Genies.Sdk;
#endif

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Avatar do jogador e dos moradores, com Animator próprio. 13/10/2026: montado pelo catálogo PRÓPRIO (AvatarProprio, engenharia
    /// reversa do Genies) — tudo local, sem SDK e sem internet; as fichas continuam no mesmo formato. O caminho de espelhamento é
    /// exclusivo dos NPCs legados.
    /// </summary>
    public class AvatarJogador : MonoBehaviour
    {
        /// <summary>true quando o catálogo próprio de avatares está no projeto.</summary>
        public static bool Disponivel => CatalogoAvatar.Instancia != null;

        /// <summary>Raiz do avatar visível (null enquanto não houver avatar Genies).</summary>
        public Transform Raiz { get; private set; }
        public Animator AnimatorVisivel { get; private set; }
        public bool Pronto => Raiz != null && (jogador != null
            ? AnimatorVisivel != null && jogador.personagem != null && jogador.personagem.Animator == AnimatorVisivel
            : npcProprio != null ? AnimatorVisivel != null && npcProprio.Animator == AnimatorVisivel
            : espelho != null && espelho.Ativo);

        /// <summary>
        /// NPC só Genies (08/10/2026, Eduardo: "não quero avatar meshy de npc mais, é genies agora"): o Personagem do morador anima
        /// direto o esqueleto do Genies com as animações aprovadas do jogador (AnimacoesJogadorGenies), como no jogador — sem motor
        /// Meshy nem espelho de pose. A raiz do Genies fica presa no morador; a altura vem de <see cref="alturaAlvo"/> (ficha) ou
        /// <paramref name="alturaModelo"/> (o modelo antigo, medido antes de sumir), pela cadeia do esqueleto.
        /// </summary>
        public void UsarRigProprioNpc(Personagem p, float alturaModelo)
        {
            if (Raiz == null || AnimatorVisivel == null || AnimatorVisivel.avatar == null || !AnimatorVisivel.avatar.isValid) return;
            var clipes = Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies");
            if (clipes.Length == 0) return;
            npcProprio = p;
            Raiz.SetParent(p.transform, false);
            Raiz.localPosition = Vector3.zero;
            Raiz.localRotation = Quaternion.identity;
            Raiz.localScale = Vector3.one;
            float alvo = (alturaAlvo > 0.5f ? alturaAlvo : alturaModelo) * escala;
            float cadeia = Cadeia(AnimatorVisivel);               // em metros do mundo (já com a escala do morador)
            if (alvo > 0.5f && cadeia > 0.3f) Raiz.localScale = Vector3.one * Mathf.Clamp(alvo / (cadeia * AlturaPorCadeia), 0.4f, 1.6f);
            // 06/11/2026 (agente VV): o rig de antes (motor do modelo antigo) fica guardado para a desmontagem devolver o morador a ele
            if (p.Animator != null && p.Animator != AnimatorVisivel && !p.npcGenies)
            { rigAntes = p.Animator; clipesAntes = p.clipes; metaAntes = p.metaJson; inicialAntes = p.animacaoInicial; }
            p.npcGenies = true;
            p.UsarHumanoide(AnimatorVisivel, clipes);
            // remontagem: segue a mesma animação (pelo nome) que tocava quando o avatar saiu — nenhuma pose inventada
            if (!string.IsNullOrEmpty(animacaoAoDesmontar)) { p.Tocar(animacaoAoDesmontar, 0f); animacaoAoDesmontar = null; }
            quadrilVinculado = AnimatorVisivel.GetBoneTransform(HumanBodyBones.Hips);
            avatarVinculado = AnimatorVisivel.avatar;
        }

        // ------------------------------------------------------------ desmontagem (06/11/2026, agente VV)
        // Moradores montam perto do jogador (NpcsGenies.Raio) e, longe (Raio + 30 m por 10 s), são DESMONTADOS: a instância visível
        // (malhas na placa, materiais próprios, tingidas só dela) é destruída e o morador volta ao estado de antes da montagem — o
        // motor invisível do modelo antigo, com a rotina (Morador/NavegacaoNpc/AgendaNpc) seguindo. Ao voltar, a mesma ficha monta
        // o mesmo avatar (mesma roupa, mesma cara, mesmo sorriso) e a animação segue pelo nome.
        Animator rigAntes; AnimationClip[] clipesAntes; TextAsset metaAntes; string inicialAntes;
        string animacaoAoDesmontar;
        /// <summary>Sorriso do rosto deste morador (sorteado na 1ª montagem e repetido nas seguintes); &lt; 0 = ainda não sorteado.</summary>
        [NonSerialized] public float sorrisoNpc = -1f;
        /// <summary>Quantas vezes este avatar foi desmontado.</summary>
        public int Desmontagens { get; private set; }
        static readonly List<Material> matsTmp = new List<Material>();

        /// <summary>Morador com avatar montado que pode voltar ao motor (rig de antes guardado, sem carga em andamento).</summary>
        public bool PodeDesmontarNpc => jogador == null && npcProprio != null && Raiz != null && !carregando && rigAntes != null;

        /// <summary>
        /// Desmonta o avatar visível do morador e devolve o <see cref="Personagem"/> ao rig de antes (o mesmo estado de quem ainda não
        /// foi montado). O componente continua no morador (quem guardou a referência a ele vê <see cref="Raiz"/> = null e
        /// <see cref="Pronto"/> = false, como antes da 1ª montagem). false = não era um morador montado.
        /// </summary>
        public bool DesmontarNpc()
        {
            if (!PodeDesmontarNpc) return false;
            var p = npcProprio; var raiz = Raiz;
            animacaoAoDesmontar = p.Animacao;
            // acabamento desligado: o OnDisable devolve os materiais originais e destrói os _tecido/_fosco; depois as tingidas só dele
            var tingir = raiz.GetComponent<TingirRoupas>();
            if (tingir != null) { tingir.enabled = false; tingir.SoltarExclusivas(); }
            // cores da ficha: r.material fez uma cópia por renderer (AvatarMontado.AplicarCores) — não saem sozinhas com o objeto
            var proprios = new HashSet<Material>();
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
            {
                r.GetSharedMaterials(matsTmp);
                foreach (var m in matsTmp) if (m != null && m.name.EndsWith(" (Instance)")) proprios.Add(m);
            }
            matsTmp.Clear();
            if (montado != null) { montado.Remontado -= AoRemontar; montado.CorpoAplicado -= AoMudarCorpo; }
            // fora do morador e desligado já: o Preparar do motor não acha o esqueleto que sai, e nada mais o anima neste quadro
            raiz.SetParent(null, false);
            raiz.gameObject.SetActive(false);
            Raiz = null; AnimatorVisivel = null; montado = null;
            quadrilVinculado = null; avatarVinculado = null; npcProprio = null;
            cabecaOculta.Clear(); sombraAntes.Clear(); cabecaAlheia.Clear(); CabecaEscondida = false; medirEm = 0; cabecaLocalPose = pescocoLocalPose = quadrilLocalPose = null;   // 04/12
            var mor = GetComponent<Morador>(); if (mor != null) mor.VoltarAoMotor();
            // 12/11/2026 (o12b): criança que empina — o carretel (e a linha da pipa) volta à mão do motor
            if (TryGetComponent<CarretelNaMao>(out var car)) car.VoltarAoMotor();
            p.VoltarAoRig(rigAntes, clipesAntes, metaAntes, inicialAntes);
            if (!string.IsNullOrEmpty(animacaoAoDesmontar)) p.Tocar(animacaoAoDesmontar, 0f);
            Destroy(raiz.gameObject);
            foreach (var m in proprios) Destroy(m);
            Desmontagens++;
            return true;
        }

        Personagem npcProprio;
        /// <summary>Chamado quando um avatar novo fica pronto (true) ou falha (false).</summary>
        public event Action<bool> AoCarregar;

        EspelhoHumanoide espelho;
        Transform motor;
        UnityEngine.Avatar avatarMotor;
        readonly List<Renderer> motorRenderers = new List<Renderer>();
        static readonly Dictionary<string, UnityEngine.Avatar> avataresMotor = new Dictionary<string, UnityEngine.Avatar>();
        int camada;
        Jogador jogador;
        Transform quadrilVinculado;
        UnityEngine.Avatar avatarVinculado;

        public void ConfigurarJogador(Jogador alvo)
        {
            jogador = alvo;
            camada = Tri.CamadaJogador;
            Vincular();
        }

        public void Configurar(int camadaJogador) => camada = camadaJogador;

        /// <summary>NPCs: escala o avatar Genies para a altura do modelo original (crianças, adultos).</summary>
        public bool igualarAltura;

        /// <summary>Multiplica a altura igualada (ex.: senhora mais baixa que o modelo original).</summary>
        public float escala = 1f;

        /// <summary>Altura em metros do morador (da imagem de referência). 0 = altura do modelo original.</summary>
        public float alturaAlvo;

        // todos os avatares Genies têm o mesmo esqueleto: 1,183 m de cadeia (quadril→cabeça + perna)
        // para ~1,60 m em pé com cabelo; a cadeia não muda com a pose (sentado, agachado)
        const float AlturaPorCadeia = 1.35f;

        /// <summary>
        /// Vínculo legado usado pelos NPCs. O player não deve depender deste
        /// caminho: suas animações precisam ser aplicadas no esqueleto Genies.
        /// </summary>
        public void DefinirMotor(Transform raizMotor, string chaveModelo)
        {
            if (jogador != null) throw new InvalidOperationException("Player Genies não aceita rig Meshy como motor");
            motor = raizMotor;
            if (!avataresMotor.TryGetValue(chaveModelo, out avatarMotor) || avatarMotor == null)
            {
                avatarMotor = EsqueletoHumano.Construir(raizMotor);
                avataresMotor[chaveModelo] = avatarMotor;
            }
            motorRenderers.Clear();
            // só o corpo do modelo some: objetos na mão (vassoura, lata, celular) continuam
            motorRenderers.AddRange(raizMotor.GetComponentsInChildren<SkinnedMeshRenderer>(true));
            Vincular();
        }

        void Vincular()
        {
            if (jogador != null)
            {
                if (Raiz == null || AnimatorVisivel == null || AnimatorVisivel.avatar == null || !AnimatorVisivel.avatar.isValid) return;
                var clipes = Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies");
                if (clipes.Length == 0) { Debug.LogError("Biblioteca de animações do player Genies ausente"); return; }
                foreach (var c in clipes) if (!c.humanMotion) { Debug.LogError("Clipe não humanoide no player: " + c.name); return; }
                Raiz.SetParent(jogador.transform, false);
                Raiz.localPosition = Vector3.zero;
                Raiz.localRotation = Quaternion.identity;
                var p = jogador.GetComponent<Personagem>();
                jogador.personagem = p;
                p.UsarHumanoide(AnimatorVisivel, clipes);
                quadrilVinculado = AnimatorVisivel.GetBoneTransform(HumanBodyBones.Hips);
                avatarVinculado = AnimatorVisivel.avatar;
                Debug.Log("GENIES_RIG_PROPRIO: Animator e ossos do SDK; nenhum motor Meshy");
                return;
            }
            if (motor == null || avatarMotor == null || Raiz == null || AnimatorVisivel == null) { MostrarMotor(true); return; }
            if (espelho == null) espelho = Raiz.gameObject.AddComponent<EspelhoHumanoide>();
            if (igualarAltura)
            {
                // o motor ainda está visível aqui: a caixa dele está em dia
                if (alturaMotor <= 0f) alturaMotor = Altura(motor, motorRenderers);
                medirEm = 3; // o avatar Genies só tem a caixa certa depois de seguir o motor por uns quadros
            }
            espelho.Configurar(avatarMotor, motor, AnimatorVisivel, Raiz);
            MostrarMotor(!espelho.Ativo);
        }

        float alturaMotor;

        /// <summary>Altura do topo das malhas acima dos pés.</summary>
        static float Altura(Transform raiz, IEnumerable<Renderer> rs)
        {
            float topo = float.MinValue;
            foreach (var r in rs) if (r != null) topo = Mathf.Max(topo, r.bounds.max.y);
            return topo == float.MinValue ? 0f : topo - raiz.position.y;
        }

        int medirEm;

        void LateUpdate()
        {
            if (jogador != null && Raiz != null && (quadrilVinculado == null || AnimatorVisivel == null || AnimatorVisivel.avatar != avatarVinculado))
            {
                foreach (var a in Raiz.GetComponentsInChildren<Animator>(true))
                    if (a.avatar != null && a.avatar.isValid && a.avatar.isHuman) { AnimatorVisivel = a; break; }
                Vincular();
                if (Pronto) AoCarregar?.Invoke(true);
            }
            if (jogador != null && Raiz != null) GarantirDesenho();
            // NPC só Genies: se o Genies remontou o esqueleto, religa o Personagem no Animator novo
            if (npcProprio != null && Raiz != null && (quadrilVinculado == null || AnimatorVisivel == null || AnimatorVisivel.avatar != avatarVinculado))
            {
                foreach (var a in Raiz.GetComponentsInChildren<Animator>(true))
                    if (a.avatar != null && a.avatar.isValid && a.avatar.isHuman) { AnimatorVisivel = a; break; }
                if (AnimatorVisivel != null && AnimatorVisivel.avatar != null && AnimatorVisivel.avatar.isValid)
                {
                    var esc = Raiz.localScale;
                    npcProprio.UsarHumanoide(AnimatorVisivel, Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies"));
                    Raiz.localScale = esc;
                    quadrilVinculado = AnimatorVisivel.GetBoneTransform(HumanBodyBones.Hips);
                    avatarVinculado = AnimatorVisivel.avatar;
                }
            }
            if (medirEm > 0 && --medirEm == 0) IgualarAltura();
            if (jogador != null && Raiz != null)
            {
                MedirOlho();   // 03/11/2026: olho da primeira pessoa (CameraRig)
                // 04/12/2026: com pose calculada (empinar) o olho é medido de novo depois dela (OlhoDepoisDaPose)
                if (olhoDepois == null || olhoDepois.gameObject != jogador.gameObject)
                {
                    if (!jogador.TryGetComponent(out olhoDepois)) olhoDepois = jogador.gameObject.AddComponent<OlhoDepoisDaPose>();
                    olhoDepois.avatar = this;
                }
            }
        }

        bool avisouMalha;

        /// <summary>
        /// A malha nativa nasce depois do esqueleto e o Unity a descarta se a caixa
        /// estiver longe dos ossos. Mantém a camada do jogador e desenha sempre.
        /// </summary>
        void GarantirDesenho()
        {
            if ((Raiz.position - jogador.transform.position).sqrMagnitude > 4f)
            {
                Raiz.SetParent(jogador.transform, false);
                Raiz.localPosition = Vector3.zero;
                Raiz.localRotation = Quaternion.identity;
            }
            int n = 0, verts = 0;
            var shaders = "";
            foreach (var t in Raiz.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "BrilhoOlho") { Destroy(t.gameObject); continue; }
                if (t.gameObject.layer != camada) t.gameObject.layer = camada;
            }
            foreach (var r in Raiz.GetComponentsInChildren<Renderer>(true))
            {
                n++;
                if (visivel && !r.enabled) r.enabled = true;
                if (r is SkinnedMeshRenderer smr)
                {
                    smr.updateWhenOffscreen = true;
                    if (smr.sharedMesh != null) verts += smr.sharedMesh.vertexCount;
                }
                var sh = r.sharedMaterial != null && r.sharedMaterial.shader != null ? r.sharedMaterial.shader.name : "";
                if (sh.Length > 0 && shaders.Length < 180) shaders += sh + ";";
            }
            if (!avisouMalha && (verts > 0 || Time.unscaledTime > 8f))
            {
                avisouMalha = true;
                Debug.Log($"Genies malha: renderers={n} verts={verts} shader={shaders} pos={Raiz.position} escala={Raiz.lossyScale}");
            }
            // O ponto branco na íris lia como defeito na cara. A íris fica a do próprio avatar.
        }

        bool brilhoOlhos;
        int tentativasOlho;

        /// <summary>
        /// O corpo padrão não mapeia osso de olho: a íris é textura chapada.
        /// O brilho fica na superfície da malha, à frente da cabeça, um de cada lado.
        /// </summary>
        void BrilhoNosOlhos()
        {
            tentativasOlho++;
            if (AnimatorVisivel == null || !AnimatorVisivel.isHuman || Raiz == null) return;
            var cabeca = AnimatorVisivel.GetBoneTransform(HumanBodyBones.Head);
            var smr = Raiz.GetComponentInChildren<SkinnedMeshRenderer>();
            if (cabeca == null || smr == null || smr.sharedMesh == null)
            {
                if (tentativasOlho == 180) Debug.Log("BrilhoOlho: sem cabeca");
                return;
            }
            var frente = jogador != null ? jogador.transform.forward : Raiz.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 0.01f) return;
            frente.Normalize();
            var direita = Vector3.Cross(Vector3.up, frente);
            var malha = new Mesh();
            Vector3[] vs = null;
            var mundo = smr.transform.localToWorldMatrix;
            try
            {
                smr.BakeMesh(malha, true);
                vs = malha.vertices;
            }
            finally { Destroy(malha); }
            if (vs == null || vs.Length == 0) return;
            var h = cabeca.position;
            float maxE = -1f, maxD = -1f;
            for (int i = 0; i < vs.Length; i++)
            {
                var v = mundo.MultiplyPoint3x4(vs[i]);
                var d = v - h;
                float f = Vector3.Dot(d, frente);
                float r = Vector3.Dot(d, direita);
                float u = Vector3.Dot(d, Vector3.up);
                if (f < 0.03f || f > 0.20f || u < 0f || u > 0.16f) continue;
                if (r <= -0.08f || r >= 0.08f || Mathf.Abs(r) < 0.012f) continue;
                if (r < 0f) { if (f > maxE) maxE = f; }
                else if (f > maxD) maxD = f;
            }
            if (maxE < 0f || maxD < 0f)
            {
                if (tentativasOlho == 180) Debug.Log("BrilhoOlho: olhos nao achados na malha");
                return;
            }
            Vector3 somaE = Vector3.zero, somaD = Vector3.zero;
            int nE = 0, nD = 0;
            for (int i = 0; i < vs.Length; i++)
            {
                var v = mundo.MultiplyPoint3x4(vs[i]);
                var d = v - h;
                float f = Vector3.Dot(d, frente);
                float r = Vector3.Dot(d, direita);
                float u = Vector3.Dot(d, Vector3.up);
                if (u < 0f || u > 0.16f || Mathf.Abs(r) < 0.012f || Mathf.Abs(r) > 0.08f) continue;
                if (r < 0f && f > maxE - 0.012f) { somaE += v; nE++; }
                else if (r > 0f && f > maxD - 0.012f) { somaD += v; nD++; }
            }
            if (nE == 0 || nD == 0)
            {
                if (tentativasOlho == 180) Debug.Log("BrilhoOlho: amostra vazia");
                return;
            }
            BrilhoNoPonto(cabeca, somaE / nE + frente * 0.009f);
            BrilhoNoPonto(cabeca, somaD / nD + frente * 0.009f);
            brilhoOlhos = true;
            Debug.Log("BrilhoOlho: malha esq=" + nE + " dir=" + nD);
        }

        void BrilhoNoPonto(Transform cabeca, Vector3 mundo)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "BrilhoOlho";
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.layer = camada;
            go.transform.SetParent(cabeca, false);
            go.transform.position = mundo;
            float esc = cabeca.lossyScale.x;
            if (esc < 0.001f) esc = 0.001f;
            go.transform.localScale = Vector3.one * (0.013f / esc);
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(shader != null ? shader : Shader.Find("Standard"));
            mat.SetColor("_BaseColor", Color.white);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.white * 6f);
            mat.renderQueue = 3100;
            var rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        /// <summary>
        /// Escala o avatar para a altura do modelo original. Medido alguns quadros
        /// depois de montar: no quadro da montagem o avatar ainda está na origem e
        /// a caixa da malha não acompanhou a mudança para o lugar do morador (26/09/2026:
        /// todas as crianças ficavam do tamanho de adulto).
        /// </summary>
        void IgualarAltura()
        {
            if (Raiz == null) return;
            float s0 = Mathf.Max(0.01f, Raiz.localScale.y);
            if (alturaAlvo > 0.5f && AnimatorVisivel != null && AnimatorVisivel.isHuman)
            {
                float cadeia = Cadeia(AnimatorVisivel) / s0;
                if (cadeia > 0.3f) { Raiz.localScale = Vector3.one * Mathf.Clamp(alturaAlvo / (cadeia * AlturaPorCadeia) * escala, 0.5f, 1.4f); return; }
            }
            if (alturaMotor <= 0.5f) return;
            float hg = Altura(Raiz, Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) / s0;
            if (hg > 0.5f) Raiz.localScale = Vector3.one * Mathf.Clamp(alturaMotor / hg * escala, 0.5f, 1.4f);
        }

        static readonly HumanBodyBones[][] Cadeias =
        {
            new[] { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head },
            new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot },
        };

        /// <summary>Comprimento do esqueleto (tronco + perna), igual em qualquer pose.</summary>
        static float Cadeia(Animator a)
        {
            float s = 0f;
            foreach (var ch in Cadeias)
            {
                Transform ant = null;
                foreach (var b in ch)
                {
                    var t = a.GetBoneTransform(b);
                    if (t == null) continue;
                    if (ant != null) s += Vector3.Distance(ant.position, t.position);
                    ant = t;
                }
            }
            return s;
        }

        void MostrarMotor(bool v)
        {
            foreach (var r in motorRenderers) if (r != null) r.enabled = v;
        }

        bool visivel = true;
        /// <summary>Mostra/esconde o avatar visível (primeira pessoa esconde).</summary>
        public void Visivel(bool v)
        {
            if (Raiz == null || v == visivel) return;
            visivel = v;
            foreach (var r in Raiz.GetComponentsInChildren<Renderer>(true)) r.enabled = v;
        }

        // 03/11/2026 (primeira pessoa com braços): o corpo continua visível em primeira pessoa e só a cabeça sai da câmera —
        // cabeça, olhos/cílios/sobrancelhas, cabelo, chapéu/boné e óculos ficam "só sombra" (ShadowsOnly: a sombra no chão
        // continua inteira). Mesmo critério do Prólogo (JogoPrologo.EsconderCabeca): renderer com a caixa até 25 cm do osso da
        // cabeça e menor que 25 cm de altura, ou malha com os blendshapes dos olhos, ou nome de peça de cabeça.
        readonly List<Renderer> cabecaOculta = new List<Renderer>();
        readonly List<UnityEngine.Rendering.ShadowCastingMode> sombraAntes = new List<UnityEngine.Rendering.ShadowCastingMode>();
        // BUG2 (28/11/2026): peças da cabeça que OUTRO sistema já tinha escondido (forceRenderingOff — o Prólogo na foto/carretel)
        // quando esta escondeu; se ele as soltar com a cabeça ainda escondida aqui, passam a ser escondidas por esta.
        readonly List<Renderer> cabecaAlheia = new List<Renderer>();
        static readonly string[] NOMES_CABECA = { "hair", "cabelo", "hat", "chapeu", "chapéu", "cap_", "glasses", "oculos", "óculos", "eyebrow", "eyelash", "sobrancelha", "cilio" };
        /// <summary>A cabeça está fora da câmera (primeira pessoa).</summary>
        public bool CabecaEscondida { get; private set; }
        /// <summary>Distância (m) do olho acima do osso da cabeça e à frente dele (a mesma do Prólogo).</summary>
        public float olhoCima = 0.075f, olhoFrente = 0.11f;
        /// <summary>Olho no espaço do jogador, medido no último LateUpdate (null sem avatar humanoide).</summary>
        public Vector3? OlhoLocal { get; private set; }

        /// <summary>Esconde (true) ou mostra (false) só a cabeça do avatar; o resto do corpo fica como está.</summary>
        public void EsconderCabeca(bool esconder)
        {
            if (esconder && CabecaEscondida && Raiz != null)
            {
                // BUG2: o outro sistema soltou a peça (forceRenderingOff = false) e a 1ª pessoa continua: agora é minha
                for (int i = cabecaAlheia.Count - 1; i >= 0; i--)
                {
                    var ra = cabecaAlheia[i];
                    if (ra == null) { cabecaAlheia.RemoveAt(i); continue; }
                    if (ra.forceRenderingOff) continue;
                    ra.forceRenderingOff = true; cabecaOculta.Add(ra); sombraAntes.Add(ra.shadowCastingMode); cabecaAlheia.RemoveAt(i);
                }
                return;
            }
            if (esconder == CabecaEscondida && (!esconder || Raiz != null)) return;
            if (!esconder || Raiz == null)
            {
                for (int i = 0; i < cabecaOculta.Count; i++) if (cabecaOculta[i] != null) cabecaOculta[i].forceRenderingOff = false;   // T04 (26/11)
                cabecaOculta.Clear(); sombraAntes.Clear(); cabecaAlheia.Clear(); CabecaEscondida = false;
                return;
            }
            var cabeca = AnimatorVisivel != null && AnimatorVisivel.isHuman ? AnimatorVisivel.GetBoneTransform(HumanBodyBones.Head) : null;
            if (cabeca == null) return;
            // BUG2 (28/11/2026): limites para as peças grandes da cabeça (cabelo comprido, chapéu, WardrobeGear_* do catálogo)
            var quadril = AnimatorVisivel.GetBoneTransform(HumanBodyBones.Hips);
            var pescoco = AnimatorVisivel.GetBoneTransform(HumanBodyBones.Neck);
            // 04/12/2026: posições da pose final medidas no último quadro (o osso, aqui no Update, pode estar na pose crua do clipe)
            bool medido = jogador != null && cabecaLocalPose.HasValue;
            Vector3 pCab = medido ? jogador.transform.TransformPoint(cabecaLocalPose.Value) : cabeca.position;
            float yQuadril = medido && quadrilLocalPose.HasValue ? jogador.transform.TransformPoint(quadrilLocalPose.Value).y : quadril != null ? quadril.position.y : pCab.y - 0.5f;
            float yPescoco = medido && pescocoLocalPose.HasValue ? jogador.transform.TransformPoint(pescocoLocalPose.Value).y : pescoco != null ? pescoco.position.y : pCab.y - 0.08f;
            CabecaEscondida = true;
            foreach (var r in Raiz.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                var b = r.bounds;
                bool naCabeca = (b.center - pCab).sqrMagnitude < 0.25f * 0.25f && b.extents.y < 0.25f;
                // BUG2: cabelo/chapéu com extents.y ≥ 0,25 — a caixa contém o osso da cabeça (5 cm de folga) e não desce abaixo do
                // quadril (malha de corpo inteiro e roupa do tronco ficam de fora)
                if (!naCabeca) { var bf = b; bf.Expand(0.10f); naCabeca = bf.Contains(pCab) && b.min.y > yQuadril; }
                // BUG2: peça do catálogo (WardrobeGear_*: cabelo, boné, óculos...) só se o centro está acima do pescoço
                if (!naCabeca && b.center.y > yPescoco && r.name.StartsWith("WardrobeGear", System.StringComparison.OrdinalIgnoreCase)) naCabeca = true;
                if (!naCabeca && r is SkinnedMeshRenderer sk && sk.sharedMesh != null && sk.sharedMesh.blendShapeCount > 0
                    && sk.sharedMesh.GetBlendShapeIndex("EYES_CLOSED_L") >= 0 && b.extents.y < 0.3f) naCabeca = true;
                if (!naCabeca)
                {
                    var n = r.name.ToLowerInvariant();
                    foreach (var p in NOMES_CABECA) if (n.Contains(p)) { naCabeca = true; break; }
                }
                if (!naCabeca) continue;
                // T04: já escondido por outro sistema — não é meu para devolver; BUG2: guardo para assumir quando ele soltar
                if (r.forceRenderingOff) { cabecaAlheia.Add(r); continue; }
                cabecaOculta.Add(r); sombraAntes.Add(r.shadowCastingMode);
                r.forceRenderingOff = true;   // T04 (26/11): era ShadowsOnly (cabeça sem desenho mas com sombra)
            }
        }

        /// <summary>Mede o olho (osso da cabeça + olhoCima para cima + olhoFrente para a frente do jogador) no espaço do jogador.</summary>
        void MedirOlho()
        {
            var cabeca = AnimatorVisivel != null && AnimatorVisivel.isHuman ? AnimatorVisivel.GetBoneTransform(HumanBodyBones.Head) : null;
            if (cabeca == null || jogador == null) { OlhoLocal = null; return; }
            var olho = cabeca.position + Vector3.up * olhoCima + Tri.Frente(jogador.facing) * olhoFrente;
            OlhoLocal = jogador.transform.InverseTransformPoint(olho);
            // 04/12/2026: cabeça, pescoço e quadril no espaço do jogador, para o EsconderCabeca (chamado no Update, quando os ossos ainda
            // estão na pose crua do clipe; as caixas dos renderers são as do último desenho, que já tinha a pose final)
            var pesc = AnimatorVisivel.GetBoneTransform(HumanBodyBones.Neck); var quad = AnimatorVisivel.GetBoneTransform(HumanBodyBones.Hips);
            cabecaLocalPose = jogador.transform.InverseTransformPoint(cabeca.position);
            pescocoLocalPose = pesc != null ? jogador.transform.InverseTransformPoint(pesc.position) : (Vector3?)null;
            quadrilLocalPose = quad != null ? jogador.transform.InverseTransformPoint(quad.position) : (Vector3?)null;
        }

        /// <summary>04/12/2026: mede o olho com os ossos já na pose final (chamado por <see cref="OlhoDepoisDaPose"/>).</summary>
        public void MedirDepoisDaPose() { if (jogador != null && Raiz != null) MedirOlho(); }

        OlhoDepoisDaPose olhoDepois;
        Vector3? cabecaLocalPose, pescocoLocalPose, quadrilLocalPose;

        /// <summary>Tira o avatar Genies (volta a mostrar o motor).</summary>
        public void Descartar()
        {
            if (jogador != null && jogador.personagem != null) jogador.personagem.Suspender();
            quadrilVinculado = null; avatarVinculado = null; cabecaLocalPose = pescocoLocalPose = quadrilLocalPose = null;   // 04/12: medidas do avatar que sai
            if (espelho != null) { espelho.Liberar(); espelho = null; }
            montado = null;
            if (Raiz != null) Destroy(Raiz.gameObject);
            Raiz = null;
            AnimatorVisivel = null;
            MostrarMotor(true);
        }

        void OnDestroy() => Descartar();

        AvatarMontado montado;
        /// <summary>Estado do avatar montado (peças, cores, corpo); null enquanto não houver avatar.</summary>
        public AvatarMontado Montado => montado;

#if GENIES_PACOTE
        static bool logado;
        static UniTaskCompletionSource<bool> login;

        /// <summary>Só para as ferramentas de extração do catálogo (editor): login anônimo no SDK Genies.</summary>
        public static UniTask<bool> Entrar()
        {
            if (logado) return UniTask.FromResult(true);
            if (login == null)
            {
                login = new UniTaskCompletionSource<bool>();
                RodarLogin().Forget();
            }
            return login.Task;
        }

        static async UniTaskVoid RodarLogin()
        {
            var fonte = login;
            bool ok = false;
            try
            {
                if (await AvatarSdk.InitializeAsync())
                {
                    if (AvatarSdk.IsLoggedIn) ok = true;
                    else { var (anon, _) = await AvatarSdk.StartLoginAnonymousAsync().Timeout(System.TimeSpan.FromSeconds(25)); ok = anon; }
                }
            }
            catch (Exception e) { Debug.LogWarning("Genies: erro no login: " + e.Message); }
            logado = ok;
            fonte.TrySetResult(ok);
            if (!ok && login == fonte) login = null;
        }
#endif

        // cargas em andamento: a mais nova vale
        int versaoCarga;
        bool carregando;

        /// <summary>Há uma carga do avatar em andamento.</summary>
        public bool Carregando => carregando;

        /// <summary>
        /// Monta o avatar a partir da ficha (vazia = ficha padrão) com o catálogo local e prende ao jogador/morador. Async só para
        /// espalhar as montagens entre quadros quando muitos moradores carregam juntos.
        /// </summary>
        public async UniTask<bool> Carregar(string definicao)
        {
            int minha = ++versaoCarga;
            carregando = true;
            try
            {
                await UniTask.Yield();
                if (this == null || minha != versaoCarga) return this != null && Pronto;
                var faltando = new List<string>();
                GameObject novo = null;
                // como no Genies (09/10/2026): o JOGADOR em qualidade alta; moradores/motoristas na baixa (memória de vídeo com ~118 avatares)
                bool ehJogador = GetComponent<Morador>() == null && GetComponentInParent<Morador>() == null && GetComponentInParent<MotoristaVeiculo>() == null;
                try { novo = MontadorAvatar.Montar(definicao, "AvatarJogador", faltando, !ehJogador); }
                catch (Exception e) { Debug.LogWarning("AvatarProprio: falha ao montar: " + e); }
                if (faltando.Count > 0) Debug.LogWarning("AvatarProprio: peças fora do catálogo local: " + string.Join(", ", faltando));
                if (novo == null) { AoCarregar?.Invoke(false); return false; }
                Descartar();
                Adotar(novo);
                AoCarregar?.Invoke(Pronto);
                return Pronto;
            }
            finally { if (minha == versaoCarga) carregando = false; }
        }

        void Adotar(GameObject novo)
        {
            montado = novo.GetComponent<AvatarMontado>();
            Raiz = novo.transform;
            visivel = true;
            cabecaOculta.Clear(); sombraAntes.Clear(); cabecaAlheia.Clear(); CabecaEscondida = false;   // 03/11/2026: avatar novo, a cabeça é medida de novo
            cabecaLocalPose = pescocoLocalPose = quadrilLocalPose = null;   // 04/12: medidas do avatar anterior
            AnimatorVisivel = novo.GetComponentInChildren<Animator>();
            if (AnimatorVisivel != null)
            {
                // Personagem liga o PlayableGraph diretamente neste Animator.
                AnimatorVisivel.runtimeAnimatorController = null;
                AnimatorVisivel.applyRootMotion = false;
                AnimatorVisivel.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            foreach (var t in Raiz.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = camada;
            foreach (var r in Raiz.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11): o jogador não projeta sombra
            if (montado != null) { montado.Remontado += AoRemontar; montado.CorpoAplicado += AoMudarCorpo; }
            // braços nunca atravessam o corpo (medido na malha do próprio avatar)
            Raiz.gameObject.Garantir<SemPenetracao>().Configurar(AnimatorVisivel);
            // roupas com tecido de verdade, pele e cabelo foscos (NPCs recebem as cores depois)
            Raiz.gameObject.Garantir<TingirRoupas>().doJogador = !igualarAltura;
            // rosto vivo: piscar, olhar, sorriso (NPCs: o sorriso de cada um vem do visual)
            Raiz.gameObject.Garantir<ExpressaoFacial>();
            if (AnimatorVisivel == null || AnimatorVisivel.avatar == null || !AnimatorVisivel.avatar.isHuman)
                Debug.LogWarning("AvatarProprio: avatar sem Animator humanoide");
            Vincular();
        }

        /// <summary>13/12/2026 (T5, Ombros): o corpo mudou (traço do espelho) — o SemPenetracao mede o tronco novo no mesmo quadro.</summary>
        void AoMudarCorpo()
        {
            if (Raiz != null && Raiz.TryGetComponent<SemPenetracao>(out var semPen)) semPen.CorpoMudou();
        }

        /// <summary>Depois de vestir/tirar peça: camada e sombra das partes novas.</summary>
        void AoRemontar()
        {
            if (Raiz == null) return;
            foreach (var t in Raiz.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = camada;
            foreach (var r in Raiz.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11)
                if (!visivel) r.enabled = false;
            }
            Raiz.GetComponent<TingirRoupas>()?.Refazer();   // 20/10/2026: cabelo/roupa novos já foscos neste quadro
            // 01/12/2026 (braço de avião): o perfil do corpo que abre os braços (SemPenetracao) é medido de novo com a roupa nova
            if (Raiz.TryGetComponent<SemPenetracao>(out var semPen)) semPen.Remedir();
            // 03/11/2026: em primeira pessoa, as peças novas da cabeça (chapéu, cabelo) também saem da câmera
            // BUG2: devolve as peças velhas antes de medir de novo (o T04 limpava sem devolver e elas ficavam escondidas para sempre)
            if (CabecaEscondida) { EsconderCabeca(false); EsconderCabeca(true); }
        }

        /// <summary>
        /// Veste uma peça do catálogo pelo id (loja de roupas). Peça da mesma categoria substitui a anterior. Depois,
        /// <see cref="Definicao"/> tem o visual para salvar.
        /// </summary>
        public UniTask<bool> Vestir(string idPeca) => UniTask.FromResult(montado != null && !string.IsNullOrEmpty(idPeca) && montado.Vestir(idPeca));

        /// <summary>Tira uma peça pelo id.</summary>
        public UniTask<bool> Tirar(string idPeca) => UniTask.FromResult(montado != null && !string.IsNullOrEmpty(idPeca) && montado.Tirar(idPeca));

        /// <summary>Definição atual (JSON no formato das fichas) para salvar no progresso.</summary>
        public string Definicao() => montado != null ? montado.Ficha() : "";
    }
}

