using System;
using System.Collections.Generic;
using UnityEngine;
#if GENIES_SDK
using Cysharp.Threading.Tasks;
using Genies.Sdk;
#endif

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Player Genies com Animator próprio. O caminho de espelhamento é exclusivo dos NPCs legados.
    /// </summary>
    public class AvatarJogador : MonoBehaviour
    {
        /// <summary>true quando o SDK está no projeto (símbolo GENIES_SDK).</summary>
        public static bool Disponivel
        {
            get
            {
#if GENIES_SDK
                return true;
#else
                return false;
#endif
            }
        }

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
            p.UsarHumanoide(AnimatorVisivel, clipes);
            quadrilVinculado = AnimatorVisivel.GetBoneTransform(HumanBodyBones.Hips);
            avatarVinculado = AnimatorVisivel.avatar;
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

        /// <summary>Tira o avatar Genies (volta a mostrar o motor).</summary>
        public void Descartar()
        {
            if (jogador != null && jogador.personagem != null) jogador.personagem.Suspender();
            quadrilVinculado = null; avatarVinculado = null;
            if (espelho != null) { espelho.Liberar(); espelho = null; }
#if GENIES_SDK
            if (gerenciado != null && !gerenciado.IsDisposed) gerenciado.Dispose();
            gerenciado = null;
#endif
            if (Raiz != null) Destroy(Raiz.gameObject);
            Raiz = null;
            AnimatorVisivel = null;
            MostrarMotor(true);
        }

        void OnDestroy() => Descartar();

#if GENIES_SDK
        ManagedAvatar gerenciado;
        public ManagedAvatar Gerenciado => gerenciado;
        static bool logado;
        // vários NPCs esperam o mesmo login ao mesmo tempo: a fonte de conclusão aceita
        // vários "await" (a UniTask preservada dava "Already continuation registered")
        static UniTaskCompletionSource<bool> login;

        /// <summary>Login silencioso na conta anônima do app (Client ID do Genies Hub).</summary>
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
            bool ok = await EntrarInterno();
            fonte.TrySetResult(ok);
            if (!ok && login == fonte) login = null; // deixa tentar de novo depois
        }

        static async UniTask<bool> EntrarInterno()
        {
            try
            {
                if (!await AvatarSdk.InitializeAsync()) { Debug.LogWarning("Genies: InitializeAsync falhou"); return false; }
                if (AvatarSdk.IsLoggedIn) return logado = true;
                // direto no login anônimo: o TryInstantLoginAsync não responde quando não há
                // sessão salva e travava o carregamento (diagnóstico de 26/09/2026)
                var (anon, motivo) = await AvatarSdk.StartLoginAnonymousAsync().Timeout(System.TimeSpan.FromSeconds(25));
                if (!anon) Debug.LogWarning("Genies: login anônimo falhou: " + motivo);
                return logado = anon;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Genies: erro no login: " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// Carrega o avatar (definição salva; vazia = avatar padrão; sem login =
        /// avatar de teste) e prende ao motor atual.
        /// </summary>
        // cargas em andamento: a mais nova vale; uma igual à que já está carregando só espera por ela
        int versaoCarga;
        bool carregando;
        string definicaoCarregando;

        /// <summary>Há uma carga do avatar em andamento.</summary>
        public bool Carregando => carregando;

        public async UniTask<bool> Carregar(string definicao, AvatarLods[] lods = null)
        {
            // o jogo começa a carregar o avatar salvo e a tela de criação pedia outro por cima
            // (26/09/2026, executável): as duas cargas brigavam e o avatar visível ficava sem pose
            if (carregando && definicaoCarregando == (definicao ?? ""))
            {
                await UniTask.WaitUntil(() => this == null || !carregando);
                return this != null && Pronto;
            }
            int minha = ++versaoCarga;
            carregando = true;
            definicaoCarregando = definicao ?? "";
            try { return await CarregarInterno(definicao, lods, minha); }
            finally { if (minha == versaoCarga) carregando = false; }
        }

        async UniTask<bool> CarregarInterno(string definicao, AvatarLods[] lods, int minha)
        {
            GeniesCdnLocal.Garantir();
            lods ??= new[] { AvatarLods.Low }; // LOD único: a sequência Low→Medium travava a montagem
            ManagedAvatar novo = null;
            try
            {
                bool ok = await Entrar();
                Debug.Log(ok ? "Genies: login ok, carregando avatar" : "Genies: sem login, avatar de teste");
                // A silhueta fica ligada: desligá-la faz o SDK esperar texturas que nunca terminam
                // e o jogo não passa da tela inicial.
                if (ok && !string.IsNullOrEmpty(definicao))
                    novo = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = definicao, AvatarName = "AvatarJogador", TargetLods = lods });
                else if (ok)
                    novo = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.Default { AvatarName = "AvatarJogador", TargetLods = lods });
                else
                    novo = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.Test { AvatarName = "AvatarJogador", TargetLods = lods });
            }
            catch (Exception e)
            {
                Debug.LogWarning("Genies: falha ao carregar avatar: " + e.Message);
            }
            if (this == null || minha != versaoCarga) { novo?.Dispose(); return this != null && Pronto; } // outra carga mais nova venceu
            if (novo == null || novo.Root == null)
            {
                AoCarregar?.Invoke(false);
                return false;
            }
            // o esqueleto do prefab fica pronto antes da malha. Sem vértices não há corpo na tela.
            float espera = 0f;
            while (novo.Root != null && (!Humanoide(novo) || !TemMalha(novo)) && espera < 90f)
            {
                await UniTask.Yield();
                espera += Time.unscaledDeltaTime;
            }
            if (this == null || minha != versaoCarga) { novo?.Dispose(); return this != null && Pronto; }
            if (!Humanoide(novo)) Debug.LogWarning($"Genies: esqueleto humanoide não ficou pronto em {espera:F1}s");
            if (!TemMalha(novo)) Debug.LogWarning($"Genies: malha do corpo não ficou pronta em {espera:F1}s");
            Descartar();
            Adotar(novo);
            AoCarregar?.Invoke(Pronto);
            return Pronto;
        }

        static Animator AnimatorDe(ManagedAvatar a)
        {
            if (a == null || a.Root == null) return null;
            var an = a.Animator;
            if (an == null || an.avatar == null || !an.avatar.isHuman)
                foreach (var x in a.Root.GetComponentsInChildren<Animator>(true))
                    if (x.avatar != null && x.avatar.isHuman) return x;
            return an;
        }

        static bool Humanoide(ManagedAvatar a)
        {
            var an = AnimatorDe(a);
            return an != null && an.avatar != null && an.avatar.isHuman && an.avatar.isValid;
        }

        static bool TemMalha(ManagedAvatar a)
        {
            if (a == null || a.Root == null) return false;
            foreach (var r in a.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.sharedMesh != null && r.sharedMesh.vertexCount > 50) return true;
            return false;
        }

        void Adotar(ManagedAvatar novo)
        {
            gerenciado = novo;
            Raiz = novo.Root.transform;
            visivel = true;
            AnimatorVisivel = AnimatorDe(novo);
            if (AnimatorVisivel != null)
            {
                // Personagem liga o PlayableGraph diretamente neste Animator para o player.
                AnimatorVisivel.runtimeAnimatorController = null;
                AnimatorVisivel.applyRootMotion = false;
                AnimatorVisivel.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            foreach (var t in Raiz.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = camada;
            foreach (var r in Raiz.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            // braços nunca atravessam o corpo (medido na malha do próprio avatar)
            Raiz.gameObject.Garantir<SemPenetracao>().Configurar(AnimatorVisivel);
            // roupas com tecido de verdade, pele e cabelo foscos (NPCs recebem as cores depois)
            Raiz.gameObject.Garantir<TingirRoupas>().doJogador = !igualarAltura;
            // rosto vivo: piscar, olhar, sorriso (NPCs: o sorriso de cada um vem do visual)
            Raiz.gameObject.Garantir<ExpressaoFacial>();
            if (AnimatorVisivel == null || AnimatorVisivel.avatar == null || !AnimatorVisivel.avatar.isHuman)
                Debug.LogWarning("Genies: avatar sem Animator humanoide; não dá para espelhar a pose");
            Vincular();
        }

        /// <summary>
        /// Veste uma peça Genies pelo id (loja de roupas). Peça da mesma categoria
        /// substitui a anterior. Depois, <see cref="Definicao"/> tem o visual para salvar.
        /// </summary>
        public async UniTask<bool> Vestir(string idPeca)
        {
            if (gerenciado == null || gerenciado.IsDisposed || string.IsNullOrEmpty(idPeca)) return false;
            try { await AvatarSdk.EquipWearableByWearableIdAsync(gerenciado, idPeca); return true; }
            catch (Exception e) { Debug.LogWarning("Genies: não vestiu " + idPeca + ": " + e.Message); return false; }
        }

        /// <summary>Tira uma peça Genies pelo id.</summary>
        public async UniTask<bool> Tirar(string idPeca)
        {
            if (gerenciado == null || gerenciado.IsDisposed || string.IsNullOrEmpty(idPeca)) return false;
            try { await AvatarSdk.UnEquipWearableByWearableIdAsync(gerenciado, idPeca); return true; }
            catch (Exception e) { Debug.LogWarning("Genies: não tirou " + idPeca + ": " + e.Message); return false; }
        }

        /// <summary>Definição atual (JSON) para salvar no progresso.</summary>
        public string Definicao() => gerenciado != null && !gerenciado.IsDisposed ? gerenciado.GetDefinition() : "";
#endif
    }
}

