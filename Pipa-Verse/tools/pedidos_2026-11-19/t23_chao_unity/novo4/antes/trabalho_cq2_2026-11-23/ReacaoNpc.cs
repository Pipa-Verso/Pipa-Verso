using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PipaVerse
{
    /// <summary>
    /// Reação do morador aos golpes do jogador (05/10/2026, aprovadas no Blender no esqueleto Genies):
    /// 1º e 2º golpe = reacao_cambalear_APROVADA (cabeça para trás, passo para trás);
    /// 3º golpe = reacao_cair_APROVADA (cai de costas), fica NO_CHAO s deitado e reacao_levantar_APROVADA.
    /// A contagem zera se passar JANELA s sem apanhar.
    /// Os moradores usam os modelos Meshy (esqueleto Mixamo, sem Humanoid): durante a reação o motor ganha um avatar
    /// Humanoid montado pelos ossos (como o gari da praça) e toca os clipes Humanoid importados do Blender
    /// (Resources/AnimacoesJogadorGenies/reacao_*). No fim o avatar original volta, o morador fica onde a animação
    /// terminou (deslocamento do quadril do Blender, na escala da altura dele) e retoma o que fazia.
    /// </summary>
    // 23/11/2026 (T23 novo4, ORDEM): depois de Jogo/Jogador/Golpes (ordem 0) — o golpe do jogador sempre vê o morador deitado na pose do
    // fim do quadro anterior (a que se vê), antes de o Update daqui reescrever o esqueleto com a pose crua do clipe (graph.Evaluate).
    // Era 0 = ordem indefinida em relação ao golpe (o mapa do deitado podia ser refeito inteiro no golpe).
    [DefaultExecutionOrder(10)]
    public class ReacaoNpc : MonoBehaviour
    {
        const string CAMBALEAR = "reacao_cambalear", CAIR = "reacao_cair", LEVANTAR = "reacao_levantar";
        const float JANELA = 2.5f;          // s entre golpes para contar no mesmo combo
        const float NO_CHAO = 1.0f;         // s deitado antes de levantar
        const float QUADRIL_CLIPE = 0.725f; // altura do quadril no 1º quadro das reações (Blender)

        Morador morador; Personagem motor; Animator anim;
        Avatar avatarOriginal; PlayableGraph graph; AnimationClipPlayable tocando;
        MonoBehaviour[] pausados; bool[] estavamLigados; bool rotaAntes;
        int golpes; float ultimoGolpe = -99f, escala = 1f;
        string clipe; float t, duracao, espera; bool ativo;
        Quaternion rot;

        public bool Ativo => ativo;
        public bool Caido => ativo && (clipe == CAIR || clipe == LEVANTAR);
        /// <summary>23/11/2026 (T23 novo4): já está levantando (o chute/pisão no chão não começa mais nele: o corpo sai do lugar antes do impacto).</summary>
        public bool Levantando => ativo && clipe == LEVANTAR;
        /// <summary>23/11/2026 (T23 novo4): um chute/pisão no chão está a caminho — deitado no fim da queda, continua deitado pelo menos
        /// mais 's' segundos (o impacto renova para NO_CHAO, linha do Atingir). Não faz nada se já está levantando ou ainda caindo.</summary>
        public void SegurarNoChao(float s) { if (ativo && clipe == CAIR && espera > 0f) espera = Mathf.Max(espera, s); }
        public string Clipe => clipe;
        public float Tempo => t;

        void Awake() { morador = GetComponent<Morador>(); motor = GetComponent<Personagem>(); }

        static AnimationClip Carregar(string nome) => Resources.Load<AnimationClip>("AnimacoesJogadorGenies/" + nome);

        /// <summary>O morador pode apanhar agora (tem modelo animado e não está no banco).</summary>
        public bool PodeReagir => morador != null && motor != null && motor.Animator != null && !morador.NoBanco
                                  && Carregar(CAMBALEAR) != null;

        /// <summary>Levou um golpe de quem está em 'atacante'. Devolve false se não reagiu.</summary>
        public bool Atingir(Vector3 atacante)
        {
            var corpoAtivo = GetComponent<PipaVerse.GTA4.CorpoAtivo>();
            if (corpoAtivo != null && corpoAtivo.Ocupado) return true;   // o corpo ativo (GTA IV) já está reagindo
            // 19/11/2026 (T21): chutado no chão (chute no chão do jogador) — continua deitado mais um pouco (não levanta no meio da surra)
            if (Caido) { if (clipe == CAIR && espera > 0f) espera = Mathf.Max(espera, NO_CHAO); ultimoGolpe = Time.time; return true; }
            if (!PodeReagir) return false;
            if (Time.time - ultimoGolpe > JANELA) golpes = 0;
            golpes++; ultimoGolpe = Time.time;
            var d = atacante - transform.position; d.y = 0f;
            var novaRot = d.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(d.normalized, Vector3.up) : transform.rotation;
            // 09/10/2026: larga a lata (física) e tira a mão do telefone/gole; o celular é guardado antes da briga (RevideNpc)
            ObjetosNaBriga.De(gameObject).Apanhou(atacante);
            if (!ativo)
            {
                if (!Montar()) return false;
                Pausar(true);
            }
            else
            {
                // apanhou de novo no meio do cambalear: recomeça de onde o corpo está agora
                Deslocar(PoseCalculadaGenies.QuadrilEm("pose_" + clipe, t * 30f));
            }
            // vira para quem bateu (pelo próprio morador: ele guarda posição e guinada e reaplica a cada passo)
            rot = novaRot; morador.Reposicionar(transform.position, Tri.YawDe(rot * Vector3.forward));
            Comecar(golpes >= 3 ? CAIR : CAMBALEAR);
            return true;
        }

        /// <summary>GTA4 LUT-22: nocaute — cai na hora (reacao_cair) em vez de cambalear.</summary>
        public bool Derrubar(Vector3 atacante) { golpes = Mathf.Max(golpes, 2); ultimoGolpe = Time.time; return Atingir(atacante); }

        /// <summary>Motor Meshy → avatar Humanoid pelos ossos Mixamo e grafo próprio tocando as reações.</summary>
        bool Montar()
        {
            anim = motor.Animator;
            avatarOriginal = anim.avatar;
            var humano = anim.avatar != null && anim.avatar.isValid && anim.avatar.isHuman ? anim.avatar : Avatares.EsqueletoHumano.Construir(anim.transform);
            if (humano == null || !humano.isHuman) { Debug.LogWarning("ReacaoNpc: " + name + " sem esqueleto humano"); return false; }
            motor.Pausar();
            anim.avatar = humano; anim.Rebind();
            var quadril = anim.GetBoneTransform(HumanBodyBones.Hips);
            float h = quadril != null ? quadril.position.y - transform.position.y : QUADRIL_CLIPE;
            escala = h > 0.3f ? Mathf.Clamp(h / QUADRIL_CLIPE, 0.6f, 1.8f) : 1f;
            graph = PlayableGraph.Create(name + "_reacao");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            return true;
        }

        void Comecar(string c)
        {
            var clip = Carregar(c);
            if (clip == null) { Terminar(); return; }
            if (tocando.IsValid()) tocando.Destroy();
            tocando = AnimationClipPlayable.Create(graph, clip);
            tocando.SetApplyFootIK(false);
            AnimationPlayableOutput.Create(graph, "reacao", anim).SetSourcePlayable(tocando);
            clipe = c; t = 0f; espera = 0f; duracao = clip.length; ativo = true;
            tocando.SetTime(0); graph.Evaluate(0f);
        }

        void Update()
        {
            if (!ativo) return;
            float dt = Time.deltaTime;
            if (espera > 0f)
            {
                espera -= dt;
                // 23/11/2026 (T23 novo4): deitado parado — mapa da malha para o chute/pisão montado por partes (≤ 2 ms/quadro), não no golpe.
                // ANTES do Evaluate: aqui o corpo ainda está na pose do fim do quadro anterior (já com a correção do deitado do PesNoChaoNpc)
                if (clipe == CAIR && Jogador.Atual != null) CorpoLuta.PrepararDeitado(CorpoLuta.Anim(morador), Jogador.Atual.transform.position);
                if (espera <= 0f) { var lg = GetComponent<PipaVerse.GTA4.LutadorGTA>(); if (lg != null && lg.Vida != null && lg.Vida.Nocauteado) espera = 0.25f; else Comecar(LEVANTAR); }   // GTA4: nocauteado fica no chão;          // levantar começa na pose final da queda (mesmo lugar)
                graph.Evaluate(0f);
                return;
            }
            t = Mathf.Min(t + dt, duracao);
            tocando.SetTime(t); graph.Evaluate(0f);
            if (t < duracao) return;
            if (clipe == CAIR) { espera = NO_CHAO; return; }  // fica deitado no último quadro
            // terminou de pé: o morador passa a estar onde o corpo acabou e volta a fazer o que fazia
            Deslocar(PoseCalculadaGenies.QuadrilEm("pose_" + clipe, 9999f));
            if (clipe == LEVANTAR) golpes = 0;
            Terminar();
            // 08/10/2026 (Eduardo): apanhou e ficou de pé → vem com raiva para cima do jogador (RevideNpc)
            var jogador = Jogador.Atual;
            // 08/10/2026: quem revida é a ficha (VidaNpc: revida / empurra / chama ajuda / foge), não todo mundo
            var vida = GetComponent<VidaNpc>();
            bool revidar = vida == null || vida.DepoisDeApanhar();
            if (revidar && jogador != null && GetComponent<VarredorPraca>() == null)
            {
                var revide = GetComponent<RevideNpc>();
                if (revide == null) revide = gameObject.AddComponent<RevideNpc>();
                revide.Comecar(jogador);
            }
            if ((GetComponent<RevideNpc>() is not RevideNpc rv || !rv.Ativo) && GetComponent<ObjetosNaBriga>() is ObjetosNaBriga ob) ob.Retomar();   // não vai brigar
        }

        /// <summary>Move o morador pelo deslocamento horizontal do quadril no clipe (referencial do Blender).</summary>
        void Deslocar(Vector3 quadrilClipe)
        {
            quadrilClipe.y = 0f;
            morador.Reposicionar(transform.position + rot * (quadrilClipe * escala), Tri.YawDe(rot * Vector3.forward));
        }

        void Terminar()
        {
            ativo = false; clipe = null;
            if (graph.IsValid()) graph.Destroy();
            if (anim != null) { anim.avatar = avatarOriginal; anim.Rebind(); }
            if (motor != null && GetComponent<VarredorPraca>() == null)   // o gari é animado pelo VarredorPraca
            {
                motor.enabled = true; motor.Preparar();
                var info = morador != null ? morador.info : null;
                motor.TocarAgora(info != null && !string.IsNullOrEmpty(info.espera) ? info.espera : motor.animacaoInicial);
            }
            Pausar(false);
            PipaVerse.GTA4.PonteLuta.FimDaReacao(gameObject);   // GTA4
        }

        /// <summary>Para o morador (rota, varredor da praça) durante a reação e devolve depois.</summary>
        void Pausar(bool p)
        {
            if (morador == null) return;
            if (p)
            {
                rotaAntes = morador.rotaPropria; morador.rotaPropria = true;
                pausados = new MonoBehaviour[] { GetComponent<VarredorPraca>(), GetComponent<Varredor>(), GetComponent<AndarGenies>() };
                estavamLigados = new bool[pausados.Length];
                for (int i = 0; i < pausados.Length; i++)
                    if (pausados[i] != null) { estavamLigados[i] = pausados[i].enabled; pausados[i].enabled = false; }
            }
            else
            {
                morador.rotaPropria = rotaAntes;
                if (pausados != null)
                    for (int i = 0; i < pausados.Length; i++) if (pausados[i] != null) pausados[i].enabled = estavamLigados[i];
            }
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
    }
}
