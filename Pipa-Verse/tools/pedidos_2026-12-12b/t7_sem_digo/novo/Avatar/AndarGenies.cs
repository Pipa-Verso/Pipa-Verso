using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PipaVerse
{
    /// <summary>
    /// Caminhada dos moradores com avatar Genies (30/09/2026). O "andar" que vinha embutido nos modelos abria os
    /// braços; enquanto o morador anda, a pose do avatar visível passa a vir da caminhada feita no Blender
    /// (Animacoes/Blender/varredor_genies.blend, ação andar_natural: pernas da captura CMU, braços junto ao corpo
    /// balançando em oposição às pernas). A troca é misturada no espaço de músculos do Humanoid em 0,3 s, e a fase
    /// do ciclo avança pela distância realmente percorrida (passo do clipe escalado pela altura do quadril).
    /// 07/10/2026 (Eduardo: "todas as animações do avatar do jogador"): parado em espera e sentado no banco também usam os clipes
    /// do jogador (AnimacoesJogadorGenies/idle_peso e sentado) no avatar visível, com fase própria de cada morador; o resto
    /// (conversar, varrer, amarelinha, telefone…) continua vindo do motor. Sentado, a altura do corpo é a do motor (banco).
    /// 08/10/2026 (Eduardo: "Os npcs estão mal animados, andando de lado"): medido em Play, o quadril e os ombros dos moradores
    /// andando ficavam 80–90° virados em relação à direção do passo (raiz e motor certos). Os clipes do jogador são importados com
    /// KeepOriginalOrientation, então a rotação do corpo lida pelo HumanPoseHandler traz a guinada do arquivo do Blender. Agora a
    /// guinada MÉDIA de cada clipe (8 amostras no ciclo) é medida uma vez e descontada: fica só o balanço natural do quadril.
    /// </summary>
    [DefaultExecutionOrder(10001)] // logo depois da cópia de pose do motor (EspelhoHumanoide, 10000)
    public class AndarGenies : MonoBehaviour, IPoseVisual
    {
        const float PASSO_BLENDER = 1.257f;     // avanço do quadril por ciclo no Blender
        const float QUADRIL_BLENDER = 0.869f;   // altura do quadril do esqueleto usado no Blender
        const float FADE = 0.3f;

        Personagem motor;
        Morador morador;
        Animator anim;
        HumanPoseHandler handler;
        HumanPose poseMotor, poseAndar;
        PlayableGraph graph;
        AnimationClipPlayable clipe, clipeParado, clipeSentado;
        AnimationPlayableOutput saida;
        float duracao, passo, peso, fase, tempoParado, durParado, durSentado;
        int estadoAtual;          // 0 nenhum, 1 andar, 2 parado, 3 sentado
        Vector3 ultimaPos;
        // o HumanPoseHandler guarda os ossos do esqueleto do momento em que foi criado;
        // se a Genies remonta o avatar (LOD, roupa), ler a pose com ossos destruídos
        // derruba o Unity (crash nativo em GetHumanPose, 05/10/2026)
        Transform raizVisual, quadrilUsado;
        readonly System.Collections.Generic.Dictionary<int, Quaternion> correcaoGuinada = new System.Collections.Generic.Dictionary<int, Quaternion>();

        /// <summary>Rotação que leva a guinada média do corpo no clipe para a frente (0°), medida em 8 pontos do ciclo.</summary>
        Quaternion Correcao(AnimationClipPlayable p, float dur, int chave)
        {
            if (correcaoGuinada.TryGetValue(chave, out var c)) return c;
            var soma = Vector3.zero; var hp = new HumanPose();
            saida.SetSourcePlayable(p);
            for (int i = 0; i < 8; i++)
            {
                p.SetTime(dur * i / 8f); graph.Evaluate(0f);
                handler.GetHumanPose(ref hp);
                var f = hp.bodyRotation * Vector3.forward; f.y = 0f;
                if (f.sqrMagnitude > 1e-6f) soma += f.normalized;
            }
            c = soma.sqrMagnitude > 1e-6f ? Quaternion.Inverse(Quaternion.LookRotation(soma.normalized, Vector3.up)) : Quaternion.identity;
            correcaoGuinada[chave] = c;
            return c;
        }
        Avatar avatarUsado;

        // ---- 01/12/2026 (bug 11, Eduardo: "o Digo parado fica duro, robótico, diferente de todos os NPCs"). O Digo (motor invisível com os
        // clipes feitos à mão + corpo Genies que copia a pose) usa este componente para, parado e andando, tocar no corpo visível os MESMOS
        // clipes dos moradores (DigoNovoVisual.Montar liga as opções abaixo). Os moradores de sempre não mudam (tudo desligado por padrão).
        /// <summary>Anda com o clipe de andar dos NPCs (<see cref="Personagem.ANDAR_NOVO_NPC"/>, o mesmo do Personagem.Resolver) em vez do "andar" antigo.</summary>
        public bool andarDosNpcs;
        /// <summary>Parado, o quadril balança como no clipe idle_peso (o peso passando de uma perna para a outra) em vez de ficar preso no
        /// lugar do quadril do motor (o Personagem do modelo antigo trava o quadril dele no lugar).</summary>
        public bool balancoParado;
        /// <summary>Sentado fica com o clipe do próprio motor (não troca pelo "sentado" do jogador).</summary>
        public bool sentadoDoMotor;
        /// <summary>Pescoço e cabeça seguem o motor enquanto ele olha para alguém (<see cref="Personagem.alvoOlhar"/>: o Digo olhando o jogador).</summary>
        public bool olharDoMotor;
        /// <summary>Está aplicando um clipe agora (parado/andando/sentado) por cima da cópia do motor.</summary>
        public bool Pronto => graph.IsValid() && handler != null && enabled;
        float pesoOlhar;
        static int[] musCabeca;

        /// <summary>Clipe de andar do corpo visível (o dos NPCs com <see cref="andarDosNpcs"/>; sem ele em Resources, o "andar").</summary>
        AnimationClip ClipeAndar(out string nome)
        {
            nome = andarDosNpcs && Personagem.NpcAndarNovo ? Personagem.ANDAR_NOVO_NPC : "andar";
            var c = Resources.Load<AnimationClip>("AnimacoesJogadorGenies/" + nome);
            if ((c == null || !c.humanMotion) && nome != "andar") { nome = "andar"; c = Resources.Load<AnimationClip>("AnimacoesJogadorGenies/andar"); }
            return c;
        }

        void Awake()
        {
            motor = GetComponent<Personagem>();
            morador = GetComponent<Morador>();
        }

        /// <summary>Recebe o avatar Genies visível do morador (chamado por NpcsGenies).</summary>
        public void UsarVisual(Transform raiz)
        {
            if (raiz == null) return;
            raizVisual = raiz;
            var andar = ClipeAndar(out var nomeAndar);   // 01/12/2026: "andar", ou o andar dos NPCs (Digo)
            if (andar == null || !andar.humanMotion) { enabled = false; return; }
            Animator a = null;
            foreach (var x in raiz.GetComponentsInChildren<Animator>(true))
                if (x.avatar != null && x.avatar.isValid && x.avatar.isHuman) { a = x; break; }
            if (a == null) return;
            Liberar();
            anim = a;
            avatarUsado = anim.avatar;
            quadrilUsado = anim.GetBoneTransform(HumanBodyBones.Hips);
            if (quadrilUsado == null) { anim = null; return; }
            handler = new HumanPoseHandler(anim.avatar, anim.transform);
            graph = PlayableGraph.Create(name + "_andar");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            clipe = AnimationClipPlayable.Create(graph, andar);
            clipe.SetApplyFootIK(false);
            saida = AnimationPlayableOutput.Create(graph, "andar", anim);
            saida.SetSourcePlayable(clipe);
            var parado = Resources.Load<AnimationClip>("AnimacoesJogadorGenies/idle_peso");
            var sentado = Resources.Load<AnimationClip>("AnimacoesJogadorGenies/sentado");
            if (parado != null && parado.humanMotion) { clipeParado = AnimationClipPlayable.Create(graph, parado); clipeParado.SetApplyFootIK(true); durParado = parado.length; }
            if (sentado != null && sentado.humanMotion) { clipeSentado = AnimationClipPlayable.Create(graph, sentado); clipeSentado.SetApplyFootIK(false); durSentado = sentado.length; }
            tempoParado = Random.value * 30f;                   // cada morador numa fase do ciclo
            duracao = andar.length;
            var quadril = anim.GetBoneTransform(HumanBodyBones.Hips);
            float hq = quadril != null ? quadril.position.y - anim.transform.position.y : 0f;
            passo = PASSO_BLENDER * (hq > 0.3f ? hq / QUADRIL_BLENDER : 1f);
            // 01/12/2026: o andar dos NPCs anda o que o Personagem diz dele (velocidade natural do jogador × escala do corpo, como
            // Personagem.VelocidadeNatural no NPC) por ciclo do clipe
            if (nomeAndar != "andar")
            {
                float nat = nomeAndar == Jogador.ANDAR_NATURAL ? Jogador.VEL_CLIPE_ANDAR_NATURAL : nomeAndar == Jogador.ANDAR_JOGADOR ? Jogador.VEL_CLIPE_ANDAR_JOGADOR : Jogador.VEL_CLIPE_ANDAR_NOVO;
                passo = nat * anim.transform.lossyScale.y * andar.length;
            }
            ultimaPos = transform.position;
            peso = 0f;
        }

        bool Andando => motor != null && motor.Animacao != null && motor.Animacao.StartsWith("andar")
                        && (morador == null || !morador.rotaPropria);

        int Estado()
        {
            if (Andando) return 1;
            if (motor == null || motor.Animacao == null || (morador != null && morador.rotaPropria)) return 0;
            var a = motor.Animacao;
            if (clipeParado.IsValid() && (a == "espera" || a == "espera_b" || a == "idle" || a == "idle_peso" || a == "espera_idoso" || a == "olhar")) return 2;
            if (clipeSentado.IsValid() && a == "sentado" && !sentadoDoMotor) return 3;
            return 0;
        }

        void LateUpdate()
        {
            if (!graph.IsValid() || handler == null) return;
            if (anim == null || anim.avatar != avatarUsado || quadrilUsado == null
                || anim.GetBoneTransform(HumanBodyBones.Hips) != quadrilUsado)
            {
                // esqueleto trocado: refaz tudo a partir do avatar visível atual
                Liberar();
                if (raizVisual != null) UsarVisual(raizVisual);
                return;
            }
            float dt = Time.deltaTime;
            var pos = transform.position;
            var mov = pos - ultimaPos; mov.y = 0f;
            ultimaPos = pos;
            int alvo = Estado();
            // troca de estado: desce até a pose do motor e sobe no clipe novo (sem estalo)
            if (alvo != estadoAtual && peso > 0f) alvo = estadoAtual == 0 ? alvo : (Estado() == estadoAtual ? estadoAtual : -1);
            if (alvo == -1) { peso = Mathf.MoveTowards(peso, 0f, dt / FADE); if (peso <= 0f) estadoAtual = 0; if (peso <= 0f) return; alvo = estadoAtual; }
            else { if (peso <= 0f) estadoAtual = alvo; peso = Mathf.MoveTowards(peso, alvo != 0 ? 1f : 0f, dt / FADE); }
            tempoParado += dt;
            if (peso <= 0f) { fase = 0f; return; }

            handler.GetHumanPose(ref poseMotor);            // pose copiada do motor neste quadro
            var corr = estadoAtual == 1 ? Correcao(clipe, duracao, 1) : estadoAtual == 2 ? Correcao(clipeParado, durParado, 2) : Correcao(clipeSentado, durSentado, 3);
            if (estadoAtual == 1)
            {
                // fase pela distância andada: o pé plantado não escorrega
                fase = Mathf.Repeat(fase + mov.magnitude / Mathf.Max(0.1f, passo), 1f);
                saida.SetSourcePlayable(clipe); clipe.SetTime(fase * duracao);
            }
            else if (estadoAtual == 2) { saida.SetSourcePlayable(clipeParado); clipeParado.SetTime(tempoParado % durParado); }
            else { saida.SetSourcePlayable(clipeSentado); clipeSentado.SetTime(tempoParado % durSentado); }
            graph.Evaluate(0f);
            handler.GetHumanPose(ref poseAndar);
            // o clipe traz o avanço do quadril dentro do ciclo; quem anda é a raiz do morador
            var corpo = poseMotor.bodyPosition;
            corpo.y = Mathf.Lerp(poseMotor.bodyPosition.y, poseAndar.bodyPosition.y, peso);   // 25/11/2026 (P04 FIX8): sentado também na altura do CLIPE (o motor estava em pé)
            if (balancoParado && estadoAtual == 2)
            {
                // 01/12/2026 (bug 11): parado, o quadril vai para os lados como no clipe (o balanço do peso de uma perna para a outra que os
                // moradores têm); o do motor fica travado no lugar. Desvio do clipe na mesma correção de guinada do giro do corpo.
                var lado = corr * new Vector3(poseAndar.bodyPosition.x, 0f, poseAndar.bodyPosition.z);
                corpo.x = Mathf.Lerp(poseMotor.bodyPosition.x, lado.x, peso);
                corpo.z = Mathf.Lerp(poseMotor.bodyPosition.z, lado.z, peso);
            }
            poseAndar.bodyPosition = corpo;
            poseAndar.bodyRotation = Quaternion.Slerp(poseMotor.bodyRotation, corr * poseAndar.bodyRotation, peso);
            for (int i = 0; i < poseAndar.muscles.Length && i < poseMotor.muscles.Length; i++)
                poseAndar.muscles[i] = Mathf.Lerp(poseMotor.muscles[i], poseAndar.muscles[i], peso);
            if (olharDoMotor)
            {
                // 01/12/2026 (bug 11): o motor olhando para alguém (o Digo vira a cabeça para o jogador a até 12 m, nos diálogos): pescoço e
                // cabeça ficam os do motor, com entrada/saída suave; sem alvo, os do clipe
                pesoOlhar = Mathf.MoveTowards(pesoOlhar, motor != null && motor.alvoOlhar.HasValue ? 1f : 0f, dt * 4f);
                if (pesoOlhar > 0f)
                {
                    IndicesCabeca();
                    foreach (var i in musCabeca)
                        if (i < poseAndar.muscles.Length && i < poseMotor.muscles.Length) poseAndar.muscles[i] = Mathf.Lerp(poseAndar.muscles[i], poseMotor.muscles[i], pesoOlhar);
                }
            }
            handler.SetHumanPose(ref poseAndar);
        }

        /// <summary>Músculos do Mecanim do pescoço e da cabeça (Neck…, Head…).</summary>
        static void IndicesCabeca()
        {
            if (musCabeca != null) return;
            var l = new System.Collections.Generic.List<int>();
            for (int i = 0; i < HumanTrait.MuscleCount; i++)
            {
                var n = HumanTrait.MuscleName[i];
                if (n.StartsWith("Neck") || n.StartsWith("Head")) l.Add(i);
            }
            musCabeca = l.ToArray();
        }

        void Liberar()
        {
            if (graph.IsValid()) graph.Destroy();
            handler?.Dispose();
            anim = null;
            handler = null;
        }

        void OnDestroy() => Liberar();
    }
}
