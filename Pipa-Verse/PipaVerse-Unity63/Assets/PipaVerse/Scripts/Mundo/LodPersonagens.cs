using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Nível de simulação dos personagens por distância (07/10/2026, Eduardo: "em vez de reduzir quantidade ... tudo vai
    /// carregando conforme o local que estamos"). Ninguém é apagado: moradores, motoristas e cães continuam andando e fazendo
    /// o que fazem; só o acabamento caro é ligado conforme a câmera chega perto.
    ///  • Perto (até <see cref="Perto"/> m e na tela): tudo ligado.
    ///  • Médio (até <see cref="Medio"/> m e na tela): sem rosto animado e sem correção de braço no corpo (o pé colado no chão
    ///    fica ligado até o Médio: desligado, o pé flutuava 15–28 cm).
    ///  • Longe ou fora da tela: também sem cópia de pose para o avatar visível e animador só calcula o necessário
    ///    (Animator.cullingMode = CullCompletely); quando volta à tela, tudo religa no mesmo quadro de verificação (0,2 s).
    /// O jogador e a tela de criação de personagem nunca entram.
    /// </summary>
    // 04/12/2026 (ep. 6, pernas congeladas dos NPCs com gesto — Morador 92/36, Empinador_Caio): o Evaluate manual (Update) rodava na
    // ordem 0, ANTES do PoseCalculadaGenies.Update (20000) devolver aos ossos o snapshot do quadro anterior; com pesoPernas = 0
    // (GestosNpc.PosePesoPernas, EmpinarComoJogador andando) as pernas ficavam paradas com o corpo andando (deslize). Na ordem 20001
    // fica igual ao modo tempo-de-jogo: restaura → anima → captura (LateUpdate) → aplica.
    [DefaultExecutionOrder(20001)]
    public class LodPersonagens : MonoBehaviour
    {
        public float Perto = 35f;
        public float Medio = 90f;
        public float Intervalo = 0.2f;

        // PesNoChaoNpc na camada de pose (07/10): desligado a 35–90 m o pé flutuava 15–28 cm, visível
        // 26/11/2026 (t01, Eduardo: "NPC troca de roupa quando chego perto"): TingirRoupas SAIU da lista. Desligado (a mais de 35 m ou
        // fora da tela) o OnDisable dele devolve os materiais ORIGINAIS do catálogo (TingirRoupas.Restaurar) — a camiseta "#1E50D0" voltava
        // a ser a branca do catálogo, a calça e o tênis também: de longe era outra pessoa, e a 35 m "trocava de roupa". As cores da ficha
        // (tintas do _visual.json) são a identidade do morador: ficam em qualquer distância. Por nível (AplicarTingir): perto, a tingida
        // cheia; longe, a cópia pequena da MESMA tingida (TingirRoupas.Longe) — a memória das grandes fica a de antes.
        static readonly string[] Acabamento = { "ExpressaoFacial", "SemPenetracao" };
        // 08/10/2026: PesNoChaoNpc saiu da lista — desligado a mais de 90 m (ainda na tela) deixava morador afundado/flutuando
        static readonly string[] Pose = { "EspelhoHumanoide", "AndarGenies", "ObjetosNoVisual", "PoseCalculadaGenies" };

        // âncora = onde o personagem REALMENTE está (o motor/Morador). A raiz do avatar Genies não tem pai e só segue o motor
        // enquanto a cópia de pose (EspelhoHumanoide) está ligada; medir pela raiz desligada usava a posição velha e ela nunca
        // religava -> boneco congelado longe do NPC (bug de 07/10, "NPCs sem animação, fantasmas"). Todos os componentes de um
        // personagem decidem juntos pela âncora.
        // 20/10/2026 (Digo flutuando na 1.1): "fixo" = personagem de roteiro (Digo, Marreco, quem o roteiro move pelo PersonagemMovel)
        // — nunca entra no nível por distância nem na animação por distância; fica sempre completo, como o jogador.
        // 20/10/2026 (build: os 115 empinadores têm PersonagemMovel e ficavam todos "fixos" — 122 animados, −10 fps): fixo é o Digo
        // sempre e quem o roteiro move SÓ enquanto anda (movel.Andando); parado no lugar volta à animação por distância.
        class Item { public Behaviour b; public Transform ancora; public Avatares.AvatarJogador av; public int nivel; public bool digo; public Demo.PersonagemMovel movel; public bool fixo => Fixo(digo, movel); }
        // p/clipe (20/10/2026): o Personagem que toca neste Animator e o último clipe aplicado — troca de clipe em modo manual aplica na hora
        // 04/12/2026 (ep. 6, Eduardo: "nenhum NPC deslizando"): maxDt = intervalo MÁXIMO em segundos entre duas avaliações manuais
        // (DecidirAnimacao); com o quadro lento (editor a 72 ms) "cada 4 quadros" virava 0,29 s = 1/3 do ciclo do andar
        class Anim { public Animator a; public AnimatorCullingMode original; public int cada = 1, fase; public float acc, maxDt = 0.25f; public bool meu, digo, fora, distante; public int grafo; public Demo.PersonagemMovel movel; public Personagem p; public string clipe; public bool fixo => Fixo(digo, movel); }
        readonly List<Item> acab = new List<Item>(), pose = new List<Item>();
        // 26/11/2026 (t01): roupa tingida por nível — nunca desligada (a cor da ficha é a identidade); longe usa a cópia pequena
        readonly List<Item> tingir = new List<Item>();
        readonly List<Anim> anims = new List<Anim>();
        // quem EU desliguei (a lista é refeita a cada 5 s; sem isto, o que eu desliguei parecia "desligado por outro" e nunca
        // mais voltava: moradores em pose T e deslizando — bug de 07/10)
        readonly HashSet<Behaviour> desligadosPorMim = new HashSet<Behaviour>();
        float proximo, proximaBusca;
        Camera cam;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            if (FindFirstObjectByType<LodPersonagens>() != null) return;
            var go = new GameObject("LodPersonagens"); DontDestroyOnLoad(go); go.AddComponent<LodPersonagens>();
        }

        static bool DoJogador(Transform t)
        {
            var r = t.root.name;
            return r == "Jogador" || r.Contains("Criacao") || r.Contains("CameraPrincipal") || t.GetComponentInParent<AvatarJogadorMarca>() != null;
        }

        // 06/11/2026 (agente KK, 60 fps): a busca de 5 em 5 s perguntava DoJogador/EDigo/MovelDe várias vezes para o MESMO transform
        // (os 7 componentes de um avatar ficam no mesmo objeto; cada pergunta sobe a hierarquia e lê root.name, que aloca texto) —
        // pico de 5,3 ms num quadro. Agora cada resposta é guardada por transform só durante uma busca (o resultado é o mesmo).
        readonly Dictionary<Transform, bool> memoJogador = new Dictionary<Transform, bool>(), memoDigo = new Dictionary<Transform, bool>();
        readonly Dictionary<Transform, Demo.PersonagemMovel> memoMovel = new Dictionary<Transform, Demo.PersonagemMovel>();
        bool DoJogadorM(Transform t) { if (!memoJogador.TryGetValue(t, out var v)) memoJogador[t] = v = DoJogador(t); return v; }
        bool EDigoM(Transform t) { if (t == null) return false; if (!memoDigo.TryGetValue(t, out var v)) memoDigo[t] = v = EDigo(t); return v; }
        Demo.PersonagemMovel MovelDeM(Transform t) { if (t == null) return null; if (!memoMovel.TryGetValue(t, out var v)) memoMovel[t] = v = MovelDe(t); return v; }
        void LimparMemo() { memoJogador.Clear(); memoDigo.Clear(); memoMovel.Clear(); }

        // 06/11/2026 (agente KK): a busca é fatiada por TEMPO (no máximo ~0,6 ms por quadro), não por tipo — um tipo com centenas de
        // componentes cabia inteiro num quadro só. As listas novas só substituem as velhas no fim, como antes.
        const double ORCAMENTO_BUSCA_MS = 0.6;
        readonly System.Diagnostics.Stopwatch relogio = new System.Diagnostics.Stopwatch();
        bool Estourou() => relogio.Elapsed.TotalMilliseconds > ORCAMENTO_BUSCA_MS;
        static readonly Unity.Profiling.ProfilerMarker PM_Animar = new Unity.Profiling.ProfilerMarker("PV.Lod.AnimarPorDistancia"),
            PM_Busca = new Unity.Profiling.ProfilerMarker("PV.Lod.Busca"), PM_Aplicar = new Unity.Profiling.ProfilerMarker("PV.Lod.Aplicar"),
            PM_Decidir = new Unity.Profiling.ProfilerMarker("PV.Lod.DecidirAnimacao");
        readonly List<Renderer> rendsTmp = new List<Renderer>();

        /// <summary>
        /// 20/10/2026 (Eduardo: "na 1.1 o Digo está flutuando em vez de caminhar"): personagem de cena/missão. O Digo (objeto "Digo",
        /// com PersonagemMovel desde o JogoDemo) e todo NPC que o roteiro move (PersonagemMovel: Marreco, quem corre atrás da pipa,
        /// os do Cap. 2) entravam na animação por distância — o Animator dele era desligado e só andava pelo Animator.Update manual.
        /// </summary>
        // 11/11/2026 (item 3): o Digo passou a morar em "Moradores/Digo" (raiz "Moradores") e deixou de ser reconhecido — longe, o
        // Animator do motor dele era desligado e ele congelava. Agora vale também quem tem o DigoNovoVisual acima (o Digo da cena).
        static bool EDigo(Transform t) => t != null && (t.root.name.StartsWith("Digo", StringComparison.Ordinal) || t.GetComponentInParent<Avatares.DigoNovoVisual>(true) != null);   // 29/10 T30: ordinal (sem o collator de cultura)
        static Demo.PersonagemMovel MovelDe(Transform t) => t != null ? t.GetComponentInParent<Demo.PersonagemMovel>(true) : null;
        static bool Fixo(bool digo, Demo.PersonagemMovel m) => digo || (m != null && m.isActiveAndEnabled && m.Andando);

        // 29/10/2026 (60 fps no PC fraco): a busca de 5 em 5 s fazia 10 varreduras da cena num quadro só (pico de 33 ms, engasgo
        // visível). Agora é a mesma busca, um tipo por quadro (~12 quadros), montando listas novas; só no fim troca pelas velhas.
        // Enquanto isso o LOD segue com as listas antigas — o resultado é o mesmo de antes.
        System.Collections.IEnumerator busca;
        System.Collections.IEnumerator Buscar()
        {
            var nAcab = new List<Item>(); var nPose = new List<Item>(); var nAnims = new List<Anim>();
            var raizes = new Dictionary<Transform, Transform>();          // raiz visível (Genies) -> motor (onde o NPC está)
            var avPorRaiz = new Dictionary<Transform, Avatares.AvatarJogador>();
            LimparMemo(); relogio.Restart();
            foreach (var av in FindObjectsByType<Avatares.AvatarJogador>(FindObjectsSortMode.None))
            {
                if (av != null && av.Raiz != null && av.Raiz != av.transform && !DoJogadorM(av.transform)) { raizes[av.Raiz] = av.transform; avPorRaiz[av.Raiz] = av; }
                if (Estourou()) { yield return null; relogio.Restart(); }
            }
            yield return null; relogio.Restart();
            Transform Ancora(Transform t)
            {
                for (var x = t; x != null; x = x.parent) if (raizes.TryGetValue(x, out var m)) return m;
                return t;
            }
            ResolverTipos();
            foreach (var tp in tipos)
            {
                foreach (var o in FindObjectsByType(tp, FindObjectsSortMode.None))
                {
                    if (Estourou()) { yield return null; relogio.Restart(); }
                    var b = o as Behaviour;
                    if (b == null || DoJogadorM(b.transform)) continue;
                    var n = b.GetType().Name;
                    var anc = Ancora(b.transform);
                    bool digoB = EDigoM(b.transform) || EDigoM(anc); var movB = MovelDeM(b.transform) ?? MovelDeM(anc);   // roteiro: nível 0 (Aplicar)
                    // 29/10/2026: o gari da praça anda e varre pela pose do Blender (VarredorPraca → PoseCalculadaGenies): sem ela, longe ou fora
                    // da tela ele deslizaria parado pela rota — fica sempre completo, como o Digo
                    if (anc != null && anc.TryGetComponent<VarredorPraca>(out _)) digoB = true;   // 29/10 T30: TryGetComponent (GetComponent nulo no editor montava a mensagem de erro: ~5 ms no Deep Profile)
                    if (Array.IndexOf(Acabamento, n) >= 0) nAcab.Add(new Item { b = b, ancora = anc, nivel = -1, digo = digoB, movel = movB });
                    else if (Array.IndexOf(Pose, n) >= 0)
                    {
                        // a cópia de pose da raiz visível também esconde/mostra o avatar: parado longe do motor seria estátua congelada
                        Avatares.AvatarJogador dono = null;
                        if (n == "EspelhoHumanoide") avPorRaiz.TryGetValue(b.transform, out dono);
                        nPose.Add(new Item { b = b, ancora = anc, av = dono, nivel = -1, digo = digoB, movel = movB });
                    }
                }
                yield return null; relogio.Restart();
            }
            // 26/11/2026 (t01): roupas tingidas dos personagens (o jogador fica de fora, como sempre)
            var nTingir = new List<Item>();
            foreach (var tr in FindObjectsByType<Avatares.TingirRoupas>(FindObjectsSortMode.None))
            {
                if (Estourou()) { yield return null; relogio.Restart(); }
                if (tr == null || tr.doJogador || DoJogadorM(tr.transform)) continue;
                var ancT = Ancora(tr.transform);
                nTingir.Add(new Item { b = tr, ancora = ancT, nivel = -1, digo = EDigoM(tr.transform) || EDigoM(ancT), movel = MovelDeM(tr.transform) ?? MovelDeM(ancT) });
            }
            yield return null; relogio.Restart();
            // 20/10/2026: quem toca em cada Animator (Personagem.Animator) — para a troca de clipe em modo manual e para achar o roteiro
            var donoAnim = new Dictionary<Animator, Personagem>();
            foreach (var p in FindObjectsByType<Personagem>(FindObjectsSortMode.None))
                if (p != null && p.Animator != null) donoAnim[p.Animator] = p;
            yield return null; relogio.Restart();
            // 06/11/2026 (KK): a lista de Animators é montada em pedaços (por tempo) ANTES da troca; a troca em si (devolver os que eu
            // desliguei e passar a usar as listas novas) continua num quadro só, como antes — nenhum quadro fica com Animator sem dono
            var todos = FindObjectsByType<Animator>(FindObjectsSortMode.None);
            var candidatos = new List<(Animator a, Personagem dp, bool digo, Demo.PersonagemMovel mov)>(todos.Length);
            foreach (var a in todos)
            {
                if (Estourou()) { yield return null; relogio.Restart(); }
                if (a == null || DoJogadorM(a.transform)) continue;
                donoAnim.TryGetValue(a, out var dp);
                var ancA = Ancora(a.transform);
                bool digoA = EDigoM(a.transform) || EDigoM(ancA) || (dp != null && EDigoM(dp.transform));
                var movA = MovelDeM(a.transform) ?? MovelDeM(ancA) ?? (dp != null ? MovelDeM(dp.transform) : null);
                candidatos.Add((a, dp, digoA, movA));
            }
            LimparMemo();
            // Preserva a fase e o tempo acumulado do mesmo grafo. Reativar todos a cada
            // busca fazia duas trocas de relógio por personagem mesmo sem mudança de LOD.
            var anteriores = new Dictionary<Animator, Anim>(anims.Count);
            foreach (var an in anims) if (an.a != null) anteriores[an.a] = an;
            foreach (var c in candidatos)
            {
                if (c.a == null) continue;
                int grafo = c.dp != null ? c.dp.QuadroGrafo : -1;
                if (!anteriores.TryGetValue(c.a, out var item) || item.p != c.dp || item.grafo != grafo)
                    item = new Anim { a = c.a, original = c.a.cullingMode, fase = nAnims.Count, p = c.dp,
                        grafo = grafo, clipe = c.dp != null ? c.dp.Animacao : null };
                else anteriores.Remove(c.a);
                item.digo = c.digo;
                item.movel = c.mov;
                nAnims.Add(item);
            }
            foreach (var an in anteriores.Values)
                if (an.meu && an.p != null && an.p.Animator == an.a && an.grafo == an.p.QuadroGrafo)
                    an.p.ModoManual(false);
            // componentes destruídos durante a busca em pedaços saem da lista (Aplicar já ignorava b == null)
            nAcab.RemoveAll(x => x.b == null); nPose.RemoveAll(x => x.b == null); nTingir.RemoveAll(x => x.b == null);
            acab.Clear(); acab.AddRange(nAcab); pose.Clear(); pose.AddRange(nPose); tingir.Clear(); tingir.AddRange(nTingir); anims.Clear(); anims.AddRange(nAnims);
            proximo = 0f;   // como antes: a decisão de nível roda logo depois da busca, no quadro seguinte
        }

        // os 7 tipos de Acabamento/Pose, resolvidos pelo nome uma vez (podem estar em assemblies diferentes)
        static Type[] tipos;
        static void ResolverTipos()
        {
            if (tipos != null) return;
            var achados = new List<Type>();
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] ts; try { ts = asm.GetTypes(); } catch (System.Reflection.ReflectionTypeLoadException e) { ts = e.Types; }
                foreach (var t in ts)
                    if (t != null && typeof(Behaviour).IsAssignableFrom(t) && (Array.IndexOf(Acabamento, t.Name) >= 0 || Array.IndexOf(Pose, t.Name) >= 0)) achados.Add(t);
            }
            tipos = achados.ToArray();
        }

        // 20/10/2026 (60 fps na alta, sem tirar ninguém da cidade): animação por distância, como nos jogos de mundo aberto. Até Perto a
        // pose é calculada todo quadro; de Perto a Medio na tela a cada 2; mais longe na tela a cada 3; fora da tela a cada 4 — com o
        // tempo somado (ninguém fica mais lento, só a pose de longe atualiza menos vezes). O Animator fica desligado e é avançado à mão.
        /// <summary>04/12/2026 (ep. 6, ninguém desliza): no modo manual a pose fica parada entre avaliações e o corpo anda — o pé de apoio
        /// anda junto, na velocidade do corpo (vel), e volta na avaliação seguinte: arrasto = vel × T. Limite: T ≤ DESLIZE_MAX_M / vel,
        /// com DESLIZE_MAX_M = 0,25 m/s × 0,25 s (o critério do medidor ep6_pe_apoio). A 1,45 m/s: T ≤ 43 ms (60 fps: a cada 2 quadros,
        /// arrasto 4,8 cm; quadro de 72 ms: todo quadro). O intervalo em QUADROS ("cada") crescia sem limite com o quadro lento.</summary>
        public static float DESLIZE_MAX_M = 0.0625f;
        /// <summary>04/12/2026: intervalo máximo (s) para quem NÃO se desloca (idle, sentado, conversar): sem corpo andando não há arrasto
        /// de pé; só limita a pose "travada" quando o quadro fica lento (4 quadros a 72 ms = 0,29 s).</summary>
        public static float DT_MAX_PARADO = 0.25f;

        void AnimarPorDistancia()
        {
            float dt = Time.deltaTime; int q = Time.frameCount;
            for (int i = 0; i < anims.Count; i++)
            {
                // 06/11/2026 (KK): os testes só de C# primeiro (a maioria está em cada = 1); o "== null" da Unity é chamada nativa
                var an = anims[i]; if (an.cada <= 1 || !an.meu || an.a == null) continue;
                // 03/11/2026: morador desligado (interior aberto, LOD fora) — Animator.Update nele grava um erro com pilha por quadro
                if (!an.a.gameObject.activeInHierarchy) continue;
                an.acc += dt;
                // Fora da distância de desenho, só atualiza a pose em intervalos.
                // A lógica dos NPCs e o relógio da animação continuam independentes.
                if (an.distante && an.acc < DT_MAX_PARADO && !an.fixo && cam != null &&
                    (an.a.transform.position - cam.transform.position).sqrMagnitude > 45f * 45f) continue;
                // 20/10/2026: o Personagem trocou de clipe (andar/parado/correr) enquanto este Animator está em modo manual — aplica no
                // mesmo quadro, sem esperar a vez dele (antes a troca só aparecia 2–4 quadros depois, ou nunca se o Update manual falhasse)
                var clipeAgora = an.p != null ? an.p.Animacao : null;
                bool trocou = an.p != null && clipeAgora != an.clipe;
                // 04/12/2026 (ep. 6): enquanto o mixer mistura dois clipes a raiz pode estar sendo levada junto (troca idle↔cadeira_*): pose todo quadro,
                // senão os pés ficam parados 2–4 quadros e pulam
                bool misturando = an.p != null && an.p.PesoMistura < 1f;
                // 04/12/2026 (ep. 6): além da vez em quadros, avalia quando o tempo somado chega ao máximo em segundos (maxDt)
                // Fora da margem da câmera só a pose perde frequência. O movimento continua.
                // Reconfere antes de pular para recuperar a pose já no quadro da virada.
                if (an.fora && !trocou && !misturando && an.acc + dt <= DT_MAX_PARADO && cam != null)
                {
                    var v = cam.WorldToViewportPoint(an.a.transform.position + Vector3.up);
                    if (v.z <= -2f || v.x <= -0.25f || v.x >= 1.25f || v.y <= -0.4f || v.y >= 1.4f) continue;
                    an.fora = false;
                }
                else if (!trocou && !misturando && (q + an.fase) % an.cada != 0 && an.acc + dt <= an.maxDt) continue;   // avalia já se o próximo quadro passaria do limite
                an.clipe = clipeAgora;
                // 23/11/2026 (P04): o grafo do Personagem em modo manual, com o Animator ligado (Animator.Update com ele desligado não
                // mexia nenhum osso: NPC longe deslizando de pernas paradas e corpo recém-montado em pose T)
                // 04/12/2026 (ep. 6): na troca o tempo somado (até 0,25 s) ia todo para o clipe NOVO (Morador 92: t 0,02 → 0,24 num quadro) e a mistura pulava
                an.p.AvaliarManual(trocou ? Mathf.Min(an.acc, dt) : an.acc); an.acc = 0f; AvaliacoesManuais++;
            }
        }

        /// <summary>26/11/2026 (ANDAR_NPCS, ordem do dono: ninguém desliza): ligada, o personagem que se desloca na tela tem a pose avaliada todo
        /// quadro até <see cref="Medio"/> e a cada 2 além. Desligada = a cadência de 20/10 (2/3/4 para todos além de <see cref="Perto"/>).</summary>
        public static bool AndandoSemprePose = true;
        /// <summary>Medida em Play: quantos personagens além de Perto estão com a pose promovida por estarem andando, e avaliações manuais feitas.</summary>
        public static int PromovidosAndando; public static long AvaliacoesManuais;
        int promovidosAgora; readonly Dictionary<Animator, Vector4> posAndar = new Dictionary<Animator, Vector4>();
        /// <summary>O personagem está se deslocando? Rótulo andar*/correr* do Personagem ou corpo a mais de 0,15 m/s desde a última decisão.</summary>
        // 04/12/2026 (ep. 6): devolve também a velocidade medida do corpo (m/s), para o limite de arrasto do pé (maxDt)
        bool Deslocando(Anim an, Vector3 p, out float vel)
        {
            float t = Time.time; bool veloz = false; vel = 0f; if (posAndar.Count > 4000) posAndar.Clear();   // animadores destruídos não se acumulam
            if (posAndar.TryGetValue(an.a, out var u)) { float dt = t - u.w; if (dt > 0.01f) { float dx = p.x - u.x, dz = p.z - u.z; vel = Mathf.Sqrt(dx * dx + dz * dz) / dt; veloz = vel > 0.15f; } }
            posAndar[an.a] = new Vector4(p.x, p.y, p.z, t);
            var r = an.p != null ? an.p.Animacao : null;
            return veloz || (r != null && (r.StartsWith("andar") || r.StartsWith("correr")));
        }

        void DecidirAnimacao(Vector3 olho)
        {
            promovidosAgora = 0;
            foreach (var an in anims)
            {
                if (an.a == null) continue;
                if (!an.a.enabled && !an.meu) { an.cada = 1; continue; }             // desligado por outro sistema: não mexo
                // 23/11/2026 (P04): só o Animator que o grafo de um Personagem anima entra na animação por distância (grafo em modo
                // manual, Animator sempre LIGADO). Os outros (cães, gatos, galinhas com controlador) ficam como estão, todo quadro:
                // desligá-los congelava o bicho (o "cachorro também zoado" do vídeo)
                if (an.p == null || an.p.Animator != an.a) { if (an.meu) { an.a.enabled = true; an.meu = false; } an.cada = 1; continue; }
                var p = an.a.transform.position; float d = (p - olho).magnitude;
                var v = cam.WorldToViewportPoint(p + Vector3.up);
                bool naTela = v.z > -2f && v.x > -0.25f && v.x < 1.25f && v.y > -0.4f && v.y < 1.4f;
                // 20/10/2026: personagem de cena/missão (Digo e quem o roteiro move) é sempre "perto": Animator sempre ligado, todo quadro
                // 26/11/2026 (ANDAR_NPCS): quem anda/corre NA TELA não fica com a pose parada enquanto a raiz anda (pé deslizando a mais de 35 m)
                // 04/12/2026 (ep. 6): Deslocando é perguntado para todos (dentro e fora da tela) — o limite em segundos vale também fora
                // da tela (corte de câmera do episódio, NPC entrando no quadro). Custo: 1 TryGetValue + 1 escrita no dicionário por
                // personagem a cada 0,2 s.
                an.distante = Mundo.OrcamentoVideo.AndroidLeve && !an.fixo && d > 45f;
                bool desloca = Deslocando(an, p, out float vel);
                bool andaNaTela = AndandoSemprePose && naTela && desloca;
                int cada = an.fixo || d < Perto ? 1 : !naTela ? 4 : andaNaTela ? (d < Medio ? 1 : 2) : d < Medio ? 2 : 3;
                if (an.distante && !naTela && !desloca) cada += 2 * Mundo.CenarioAndroid.Cpu;
                if (andaNaTela && d >= Perto) promovidosAgora++;
                // pose parada entre avaliações + corpo andando a vel → o pé de apoio arrasta vel·T; T ≤ DESLIZE_MAX_M / vel (6,25 cm)
                an.maxDt = desloca ? Mathf.Min(DT_MAX_PARADO, DESLIZE_MAX_M / Mathf.Max(vel, 0.25f)) : DT_MAX_PARADO;
                an.fora = !naTela && cada > 1;
                if (cada == an.cada) continue;
                an.cada = cada;
                if (cada == 1) { if (an.meu) { an.p.ModoManual(false); an.a.enabled = true; an.meu = false; } an.acc = 0f; }
                else if (!an.meu)
                {
                    // 26/11/2026 (t02): grafo recém-montado ainda sem um quadro da animação no tempo do jogo recusa o manual (ficaria em
                    // pose T): fica em 1 (todo quadro) e a decisão seguinte (0,2 s) tenta de novo
                    if (!an.p.ModoManual(true)) { an.cada = 1; continue; }
                    an.a.enabled = true; an.meu = true; an.acc = 0f;
                }
            }
            PromovidosAndando = promovidosAgora;   // 26/11 ANDAR_NPCS
        }

        void Awake()
        {
            if (!Mundo.OrcamentoVideo.AndroidLeve) return;
            Perto = Mathf.Min(Perto, 17.5f);
            Medio = Mathf.Min(Medio, 45f);
        }

        void Update()
        {
            PM_Animar.Begin();
            AnimarPorDistancia();
            PM_Animar.End();
            // NPCs nascem/mudam aos poucos: a cada 5 s a lista é refeita, um pedaço por quadro (29/10/2026)
            if (busca == null && Time.unscaledTime >= proximaBusca) { busca = Buscar(); proximaBusca = Time.unscaledTime + 5f; }
            PM_Busca.Begin();
            relogio.Restart();
            if (busca != null && !busca.MoveNext()) busca = null;
            PM_Busca.End();
            if (Time.unscaledTime < proximo) return;
            proximo = Time.unscaledTime + Intervalo;
            if (cam == null) cam = Camera.main; if (cam == null) return;
            var olho = cam.transform.position;
            PM_Aplicar.Begin();
            foreach (var it in acab) Aplicar(it, olho, false);
            foreach (var it in pose) Aplicar(it, olho, true);
            foreach (var it in tingir) AplicarTingir(it, olho);
            PM_Aplicar.End();
            PM_Decidir.Begin();
            DecidirAnimacao(olho);
            PM_Decidir.End();
            // Animator NÃO é mexido: o "motor" dos moradores é invisível, e com CullCompletely ele parava de animar mesmo perto
        }

        int Nivel(Vector3 p, Vector3 olho)
        {
            float d = (p - olho).magnitude;
            var v = cam.WorldToViewportPoint(p + Vector3.up);
            bool naTela = v.z > -2f && v.x > -0.25f && v.x < 1.25f && v.y > -0.4f && v.y < 1.4f;
            if (d < 8f) return 0;                                            // colado na câmera: sempre completo
            if (!naTela || d > Medio) return 2;
            return d > Perto ? 1 : 0;
        }

        /// <summary>26/11/2026 (t01): a roupa tingida fica ligada sempre; no nível 0 (perto e na tela) com a textura cheia, além disso
        /// com a cópia pequena da MESMA tingida (TingirRoupas.Longe) — mesma cor e mesmo tecido, 1/64 da memória.</summary>
        void AplicarTingir(Item it, Vector3 olho)
        {
            if (it.b == null) return;
            int nv = it.fixo ? 0 : Nivel((it.ancora != null ? it.ancora : it.b.transform).position, olho);
            if (nv == it.nivel) return;
            it.nivel = nv;
            ((Avatares.TingirRoupas)it.b).Longe = nv != 0;
        }

        void Aplicar(Item it, Vector3 olho, bool ePose)
        {
            if (it.b == null) return;
            // 20/10/2026: roteiro (Digo etc.) sempre nível 0 — cópia de pose, rosto e sombra nunca desligam por distância/fora da tela
            int nv = it.fixo ? 0 : Nivel((it.ancora != null ? it.ancora : it.b.transform).position, olho);
            if (nv == it.nivel) return;
            bool ligado = ePose ? nv < 2 : nv == 0;
            if (!it.b.enabled && !desligadosPorMim.Contains(it.b)) { it.nivel = nv; return; }   // desligado por outro sistema: não mexo
            it.b.enabled = ligado; it.nivel = nv;
            if (it.av != null) it.av.Visivel(ligado);
            // 20/10/2026 (60 fps): sombra só de perto (até Perto). De 35 a 90 m a sombra do personagem quase não se vê, mas cada
            // um (~10 partes) era redesenhado em cada cascata de sombra — milhares de chamadas de desenho por quadro
            if (ePose && it.av != null && it.av.Raiz != null)
            {
                var modo = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11): gente não projeta sombra em nenhum nível (era On no nível 0)
                it.av.Raiz.GetComponentsInChildren(true, rendsTmp);   // 06/11/2026 (KK): mesma lista, sem alocar um vetor novo
                foreach (var r in rendsTmp) r.shadowCastingMode = modo;
                rendsTmp.Clear();
            }
            if (ligado) desligadosPorMim.Remove(it.b); else desligadosPorMim.Add(it.b);
        }
    }

    /// <summary>Marca opcional para excluir um objeto (e filhos) do <see cref="LodPersonagens"/>.</summary>
    public class AvatarJogadorMarca : MonoBehaviour { }
}
