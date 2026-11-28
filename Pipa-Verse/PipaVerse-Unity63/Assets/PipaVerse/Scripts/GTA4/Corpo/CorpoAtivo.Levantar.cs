using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PipaVerse.GTA4
{
    // BlendFromNM (2117) — física → animação para LEVANTAR, como no GTA IV (LUT-22):
    //  1. o corpo para no chão e fica deitado o tempo medido (ParametrosQueda.tempos.tempoDeitado: 1,5–2,2 s; nocaute ×2);
    //  2. posição no chão pela frente do PEITO e eixo do corpo: de bruços / de costas / de lado. De lado o corpo é virado de
    //     bruços pela física (inj_lside/rside_to_default do IV levam 0,6–0,87 s e terminam na família get_up de bruços);
    //  3. raiz alinhada: o quadril e a direção quadril→peito do 1º quadro do clipe ficam em cima do quadril/peito do ragdoll;
    //  4. a pose do ragdoll (congelada) mistura para o 1º quadro do clipe em 0,4 s (GTA: 0,3–0,5 s) e o clipe toca;
    //  5. no fim a raiz vai para baixo do quadril e o dono (Jogador/Morador) volta a mandar.
    // Clipes (frente de animação, Blender): "levantar_de_bruços" e "levantar_de_costas" em Resources/AnimacoesJogadorGenies.
    // Sem o de costas, usa a reacao_levantar APROVADA (começa deitado de costas). Sem clipe nenhum: levantar PROVISÓRIO pelo
    // próprio ragdoll ativo — sem pose inventada: o alvo das molas é o idle aprovado, a "mão invisível" ergue o quadril pela curva
    // medida do get_up_fast do IV (0,26 → 0,61 → 0,99 m em 0 / 0,23 / 1,07 s) e sai em 0,43 s (recuperação do mesmo clipe).
    public partial class CorpoAtivo
    {
        public const string CLIPE_DE_BRUCOS = "levantar_de_bruços", CLIPE_DE_COSTAS = "levantar_de_costas";
        static readonly string[] NomesDeBrucos = { CLIPE_DE_BRUCOS, "levantar_de_brucos" };
        static readonly string[] NomesDeCostas = { CLIPE_DE_COSTAS };
        static readonly string[] NomesReacaoLevantar = { "reacao_levantar" };
        /// <summary>Sem "levantar_de_costas": usar a reacao_levantar aprovada (05/10, começa deitado de costas).</summary>
        public static bool UsarReacaoLevantarDeCostas = true;

        enum FaseLev { Nenhuma, Virando, Misturando, Clipe, Provisorio, Saindo }
        FaseLev faseLev; float tLev, tClipe, durClipe;
        PosicaoChao posChao;
        public PosicaoChao UltimaPosicaoNoChao => posChao;
        public string ClipeLevantar { get; private set; }
        bool clipePeloPersonagem, personagemPausado;
        PlayableGraph grafoLev; AnimationClipPlayable tocaLev;
        Vector3 provQuadrilIni;

        // curva da pelve no get_up_fast do GTA IV (fração da altura em pé): quadros-chave medidos em luta.json
        static float CurvaPelve(float t)
        {
            // (s, fração): (0, 0,26) (0,233, 0,61) (1,067, 0,99)
            if (t <= 0f) return 0.26f;
            if (t < 0.233f) return Mathf.Lerp(0.26f, 0.61f, t / 0.233f);
            if (t < 1.067f) { float u = (t - 0.233f) / 0.834f; return Mathf.Lerp(0.61f, 0.99f, u * u * (3f - 2f * u)); }
            return 1f;
        }

        /// <summary>Como o corpo está no chão agora (frente do peito para cima/baixo; de lado pelo lado que está para baixo).</summary>
        public PosicaoChao PosicaoNoChao()
        {
            var frente = partes[2].rb.rotation * frenteLocalPeito;
            float d = Vector3.Dot(frente, cimaMundo);
            if (d > 0.45f) return PosicaoChao.DeCostas;
            if (d < -0.45f) return PosicaoChao.DeBrucos;
            var eixo = (partes[2].rb.position - partes[0].rb.position).normalized;
            var direita = Vector3.Cross(eixo, frente);
            return Vector3.Dot(direita, cimaMundo) > 0f ? PosicaoChao.DeLadoE : PosicaoChao.DeLadoD;
        }

        void IniciarLevantar()
        {
            Estado = EstadoCorpo.Levantando; tEstado = 0f; tLev = 0f; suporte = 0f;
            SoltarAlvos();
            posChao = PosicaoNoChao();
            if (posChao == PosicaoChao.DeLadoE || posChao == PosicaoChao.DeLadoD) { faseLev = FaseLev.Virando; return; }
            Escolher();
        }

        AnimationClip AcharClipe(string[] nomes, out string nome, out bool noPersonagem)
        {
            noPersonagem = false; nome = null;
            foreach (var n in nomes)
            {
                if (per != null && per.clipes != null)
                    foreach (var c in per.clipes) if (c != null && c.name == n) { nome = n; noPersonagem = true; return c; }
                var r = Resources.Load<AnimationClip>("AnimacoesJogadorGenies/" + n);
                if (r != null) { nome = n; return r; }
            }
            return null;
        }

        void Escolher()
        {
            var nomes = posChao == PosicaoChao.DeCostas ? NomesDeCostas : NomesDeBrucos;
            var clip = AcharClipe(nomes, out var nome, out bool noPer);
            if (clip == null && posChao == PosicaoChao.DeCostas && UsarReacaoLevantarDeCostas) clip = AcharClipe(NomesReacaoLevantar, out nome, out noPer);
            // o jogador só toca pelo Personagem dele (o Jogador.cs chama Tocar todo quadro); clipe fora do Personagem → provisório
            if (clip != null && (jog == null || noPer)) ComecarClipe(nome, clip);
            else ComecarProvisorio();
        }

        // ------------------------------------------------------------------ com clipe
        void ComecarClipe(string nome, AnimationClip clip)
        {
            ClipeLevantar = nome; durClipe = clip.length; tClipe = 0f;
            CongelarPose();
            var quadrilR = partes[0].rb.position; var peitoR = partes[2].rb.position; var rotQ = partes[0].rb.rotation;
            if (jog != null)
            {
                clipePeloPersonagem = true;
                jog.poseFixa = nome;
                per.TocarAgora(nome);                      // 1º quadro já nos ossos (tempo 0)
            }
            else
            {
                clipePeloPersonagem = false;
                if (per != null && per.enabled) { per.Pausar(); personagemPausado = true; }
                DestruirGrafoLevantar();
                grafoLev = PlayableGraph.Create(name + "_levantar");
                grafoLev.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                tocaLev = AnimationClipPlayable.Create(grafoLev, clip);
                tocaLev.SetApplyFootIK(false);
                AnimationPlayableOutput.Create(grafoLev, "levantar", animator).SetSourcePlayable(tocaLev);
                tocaLev.SetTime(0); grafoLev.Evaluate(0f);
            }
            AlinharRaiz(quadrilR, peitoR, rotQ);
            faseLev = FaseLev.Misturando; tLev = 0f;
            peso = 1f; pesoAlvo = 0f; velPeso = 1f / Mathf.Max(0.05f, MisturaLev);
        }

        // 03/11 (RitmoLuta): mistura e velocidade do levantar (o clipe aprovado é o mesmo, só toca mais rápido)
        float MisturaLev => Mathf.Min(P.tempos.misturaParaLevantar, RitmoLuta.MisturaLevantar);
        static float VelLev => Mathf.Max(0.1f, RitmoLuta.VelocidadeLevantar);

        // o quadril e a direção quadril→peito do 1º quadro do clipe (já avaliado nos ossos) vão para cima dos do ragdoll
        void AlinharRaiz(Vector3 quadrilR, Vector3 peitoR, Quaternion rotQuadrilR)
        {
            var hc = partes[0].osso.position; var cc2 = partes[2].osso.position;
            var dClip = Plano(cc2 - hc); var dRag = Plano(peitoR - quadrilR);
            if (dClip.sqrMagnitude < 1e-4f || dRag.sqrMagnitude < 1e-4f) { dClip = Plano(partes[0].osso.forward); dRag = Plano(rotQuadrilR * (Quaternion.Inverse(partes[0].osso.rotation) * partes[0].osso.forward)); }
            float ang = Vector3.SignedAngle(dClip, dRag, cimaMundo);
            var giro = Quaternion.AngleAxis(ang, cimaMundo);
            var raiz = raizDono.position;
            var nova = quadrilR - giro * (hc - raiz);
            nova.y = ChaoEm(quadrilR, raiz.y);
            MoverRaiz(nova, giro * raizDono.forward);
        }

        // NPC: o clipe é avaliado antes de capturar a pose animada (o Personagem dele está pausado, como no ReacaoNpc)
        void AvaliarClipeLevantar(float dt)
        {
            if (Estado != EstadoCorpo.Levantando || clipePeloPersonagem || !grafoLev.IsValid()) return;
            if (faseLev == FaseLev.Misturando) tocaLev.SetTime(0);
            else if (faseLev == FaseLev.Clipe) { tClipe = Mathf.Min(tClipe + dt * VelLev, durClipe); tocaLev.SetTime(tClipe); }
            grafoLev.Evaluate(0f);
        }

        //
        // jogador: segura o 1º quadro no Personagem durante a mistura; no clipe, a velocidade do RitmoLuta. Roda no Update do
        // CorpoAtivo (ordem 10000), DEPOIS do Jogo.Update → Jogador.Animar, que pede o clipe a 1× todo quadro (Tocar com o mesmo
        // nome só troca a velocidade), e antes de o Animator avaliar.
        void SegurarQuadroJogador()
        {
            if (!clipePeloPersonagem || per == null) return;
            if (faseLev == FaseLev.Misturando) per.DefinirTempo(0f);
            else if (faseLev == FaseLev.Clipe && !string.IsNullOrEmpty(ClipeLevantar) && per.Animacao == ClipeLevantar) per.Tocar(ClipeLevantar, 0f, VelLev);
        }

        // avanço das fases com clipe e saída (no LateUpdate, depois de escrever)
        void PassoLevantar(float dt)
        {
            tLev += dt;
            switch (faseLev)
            {
                case FaseLev.Misturando:
                    if (peso <= 0.001f || tLev >= MisturaLev) { faseLev = FaseLev.Clipe; tLev = 0f; peso = pesoAlvo = 0f; if (clipePeloPersonagem) tClipe = 0f; }
                    break;
                case FaseLev.Clipe:
                    if (clipePeloPersonagem) tClipe = per != null && per.Animacao == ClipeLevantar ? Mathf.Max(tClipe + dt, per.Tempo) : tClipe + dt * VelLev;   // nunca mais lento que 1× (clipe em laço não trava)
                    if (tClipe >= durClipe - 1e-3f) TerminarLevantar();
                    break;
                case FaseLev.Saindo:
                    if (peso <= 0.001f) TerminarLevantar();
                    break;
            }
        }

        // ------------------------------------------------------------------ provisório (sem clipe): o próprio ragdoll ativo levanta
        void ComecarProvisorio()
        {
            ClipeLevantar = null;
            faseLev = FaseLev.Provisorio; tLev = 0f;
            // de bruços levanta olhando para onde está a cabeça; de costas, para onde estão os pés (senta e fica de pé)
            var eixo = Plano(partes[2].rb.position - partes[0].rb.position);
            var frente = posChao == PosicaoChao.DeCostas ? -eixo : eixo;
            var q = partes[0].rb.position;
            MoverRaiz(new Vector3(q.x, ChaoEm(q, raizDono.position.y), q.z), frente);
            provQuadrilIni = q;
            if (jog != null) jog.poseFixa = "idle";
            else if (per != null && per.enabled) per.Tocar(mor != null && mor.info != null && !string.IsNullOrEmpty(mor.info.espera) ? mor.info.espera : "idle_peso", 0.15f);
            for (int i = 1; i < partes.Length; i++) { partes[i].rigidez = 6f; partes[i].mult = partes[i].multAlvo = 1f; }
            pesoAlvo = 1f; peso = 1f;
        }

        // passo fixo das fases físicas (virar de lado, provisório)
        void PassoLevantarFisico(float dt)
        {
            if (faseLev == FaseLev.Virando)
            {
                tLev += dt;
                var frente = partes[2].rb.rotation * frenteLocalPeito;
                var eixo = (partes[2].rb.position - partes[0].rb.position).normalized;
                var giro = Vector3.Project(Vector3.Cross(frente, -cimaMundo), eixo);   // vira o peito para o chão (família de bruços)
                if (giro.sqrMagnitude > 1e-6f) for (int i = 0; i <= 2; i++) partes[i].rb.AddTorque(giro.normalized * 30f * Mathf.Max(1f, P.tempos.virarDeLado / Mathf.Max(0.1f, Mathf.Min(P.tempos.virarDeLado, RitmoLuta.VirarDeLado))) - Vector3.Project(partes[i].rb.angularVelocity, eixo) * 4f, ForceMode.Acceleration);
                AlvoAnat(ParteCorpo.BracoE, 60f, 0f, 40f); AlvoAnat(ParteCorpo.BracoD, 60f, 0f, 40f);   // mãos a caminho do chão
                if (tLev >= Mathf.Min(P.tempos.virarDeLado, RitmoLuta.VirarDeLado) || Vector3.Dot(frente, cimaMundo) < -0.6f)
                {
                    SoltarAlvos();
                    posChao = PosicaoNoChao();
                    if (posChao == PosicaoChao.DeLadoE || posChao == PosicaoChao.DeLadoD) posChao = PosicaoChao.DeBrucos;
                    Escolher();
                }
                return;
            }
            if (faseLev != FaseLev.Provisorio && faseLev != FaseLev.Saindo) return;   // Saindo: segue sustentado até a mistura acabar
            tLev += dt * VelLev;                                   // 03/11: a curva medida do get_up_fast toca VelLev× mais rápido
            float T = P.tempos.levantarProvisorio;
            for (int i = 1; i < partes.Length; i++) partes[i].rigidez = Mathf.MoveTowards(partes[i].rigidez, 12f, dt * 12f * VelLev);
            // "mão invisível" erguendo o quadril pela curva medida; pés puxados para o lugar do idle
            float f = CurvaPelve(tLev);
            var alvo = partes[0].animPos;
            float chao = ChaoEm(alvo, alvo.y - alturaQuadrilEmPe);
            alvo.y = chao + (alvo.y - chao) * f;
            var horiz = Vector3.Lerp(Plano(provQuadrilIni), Plano(partes[0].animPos), Mathf.Clamp01(tLev / Mathf.Max(0.1f, T)));
            alvo.x = horiz.x; alvo.z = horiz.z;
            float k = pq.suporteQuadril * Mathf.Lerp(1f, 4f, Mathf.Clamp01(tLev / 0.3f)) * VelLev * VelLev, c = 2f * Mathf.Sqrt(k);   // mola × v² segue a curva no tempo menor
            var q = partes[0];
            q.rb.AddForce((alvo - q.rb.position) * k - q.rb.linearVelocity * c, ForceMode.Acceleration);
            (q.animRot * Quaternion.Inverse(q.rb.rotation)).ToAngleAxis(out float ang, out Vector3 ax);
            if (ang > 180f) ang -= 360f;
            float kr = k * 1.25f * f, cr = 2f * Mathf.Sqrt(Mathf.Max(kr, 1e-3f));
            if (ax.sqrMagnitude > 0.5f) q.rb.AddTorque(ax * (ang * Mathf.Deg2Rad * kr) - q.rb.angularVelocity * cr, ForceMode.Acceleration);
            for (int s = 0; s < 2; s++)
            {
                var pe = partes[s == 0 ? (int)ParteCorpo.PeE : (int)ParteCorpo.PeD];
                float kp = k * 1.5f * f, cp = 2f * Mathf.Sqrt(Mathf.Max(kp, 1e-3f));
                pe.rb.AddForce((pe.animPos - pe.rb.position) * kp - pe.rb.linearVelocity * cp, ForceMode.Acceleration);
            }
            if (faseLev == FaseLev.Provisorio && tLev >= T)
            {
                // recuperação do get_up_fast: 1,067 → 1,5 s (0,43 s) — volta para a animação
                faseLev = FaseLev.Saindo; pesoAlvo = 0f; velPeso = VelLev / 0.433f;
            }
        }

        // ------------------------------------------------------------------ fim
        void TerminarLevantar()
        {
            // a raiz vai para baixo do quadril (o clipe pode ter andado), olhando para a frente do quadril
            var h = partes[0].osso;
            var direita = partes[(int)ParteCorpo.CoxaD].osso.position - partes[(int)ParteCorpo.CoxaE].osso.position;
            var frente = Plano(Vector3.Cross(direita, cimaMundo)); if (frente.sqrMagnitude < 1e-4f) frente = raizDono.forward;
            var p = h.position;
            if (faseLev == FaseLev.Clipe) MoverRaiz(new Vector3(p.x, ChaoEm(p, raizDono.position.y), p.z), frente);
            DestruirGrafoLevantar();
            if (personagemPausado && per != null)
            {
                personagemPausado = false;
                per.enabled = true; per.Preparar();
                per.TocarAgora(mor != null && mor.info != null && !string.IsNullOrEmpty(mor.info.espera) ? mor.info.espera : per.animacaoInicial);
            }
            clipePeloPersonagem = false; faseLev = FaseLev.Nenhuma;
            Estado = EstadoCorpo.Animado; peso = pesoAlvo = 0f; inconsciente = false; rollUpEm = -1f;
            FicarCinematico();
            DevolverDono();
            TipoQuedaAtual = TipoQueda.Nenhuma; tInicioQueda = -1f;
            AoLevantar?.Invoke(this);
        }

        /// <summary>Levanta na hora (câmera longe / vaga do teto): sem mistura, a raiz vai para o quadril.</summary>
        public void LevantarImediato()
        {
            if (partes == null) return;
            var q = partes[0].rb.position;
            var eixo = Plano(partes[2].rb.position - q);
            MoverRaiz(new Vector3(q.x, ChaoEm(q, raizDono.position.y), q.z), eixo.sqrMagnitude > 1e-4f ? eixo : raizDono.forward);
            faseLev = FaseLev.Clipe;   // reaproveita o fim (devolve o Personagem e o dono)
            TerminarLevantar();
        }

        void DestruirGrafoLevantar() { if (grafoLev.IsValid()) grafoLev.Destroy(); }

        // apanhou/foi atropelado de novo no meio do levantar: o corpo volta a ser físico e caído (o tempo deitado recomeça)
        void AbortarLevantar()
        {
            DestruirGrafoLevantar();
            if (personagemPausado && per != null) { personagemPausado = false; per.enabled = true; per.Preparar(); per.TocarAgora("idle_peso"); }
            if (jog != null) jog.poseFixa = "idle";
            clipePeloPersonagem = false; faseLev = FaseLev.Nenhuma; ClipeLevantar = null;
            Estado = EstadoCorpo.Caido; tEstado = 0f; tParado = 0f; tDeitado = 0f; peso = pesoAlvo = 1f;
            if (congeladoPose) { congeladoPose = false; foreach (var p in partes) p.rb.isKinematic = false; }
        }
    }
}
