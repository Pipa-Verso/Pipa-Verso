using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// 30/10/2026 (Eduardo APROVOU o Digo novo — cabeça do Meshy no corpo Genies, roupa 0 e os 3 conjuntos): o Digo da cena passa
    /// a aparecer com o modelo novo (Resources/DigoGenies2/Digo_genies2, malhas presas ao esqueleto padrão dos avatares).
    /// O modelo antigo continua por baixo, invisível, como "motor": o Personagem dele segue tocando as animações feitas à mão
    /// para o Digo (acenar, falar, comemorar, pipa, BMX) e o olhar; a pose humanoide é copiada a cada quadro para o modelo novo
    /// (<see cref="EspelhoHumanoide"/>, o mesmo caminho dos moradores antigos). Assim tudo que procura o Digo, a mão dele ou o
    /// Personagem continua igual. Rosto: piscar e olhar pela <see cref="ExpressaoFacial"/> (formas EYES_* da cabeça nova).
    /// </summary>
    public class DigoNovoVisual : MonoBehaviour
    {
        public const string Caminho = "DigoGenies2/Digo_genies2";

        static readonly Dictionary<string, Avatar> avataresMotor = new Dictionary<string, Avatar>();

        public Transform Visual { get; private set; }
        public Transform Motor { get; private set; }
        readonly List<Renderer> antigos = new List<Renderer>();
        EspelhoHumanoide espelho;
        CarretelNaMao carretelVisto;

        GameObject prefab;

        IEnumerator Start()
        {
            // 05/11/2026 (agente HH, ativação travada): o Resources.Load síncrono do Digo novo lia malhas e texturas do disco num
            // quadro da barra (~200–500 ms). Agora o prefab vem em segundo plano (LoadAsync) enquanto o Personagem prepara o modelo
            // antigo, e a montagem (igual à de antes) entra na FilaCarga — a tela de carregamento espera por ela.
            var rq = Resources.LoadAsync<GameObject>(Caminho);
            // espera o Personagem preparar o modelo antigo (Animator e clipes)
            for (int i = 0; i < 3; i++) yield return null;
            while (!rq.isDone) yield return null;
            prefab = rq.asset as GameObject;
            FilaCarga.Pedir(this, "DigoNovoVisual.Montar", Montar);
        }

        /// <summary>Raiz do modelo antigo ativo (a que tem a malha e o "Hips"); os desligados (Digo_antigo_desligado_*) ficam de fora.</summary>
        Transform AcharMotor()
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                if (!c.gameObject.activeInHierarchy || c == Visual) continue;
                if (c.GetComponentInChildren<SkinnedMeshRenderer>(false) == null) continue;
                if (Achar(c, "Hips") != null) return c;
            }
            return null;
        }

        static Transform Achar(Transform t, string nome)
        {
            if (t.name == nome) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var r = Achar(t.GetChild(i), nome);
                if (r != null) return r;
            }
            return null;
        }

        void Montar()
        {
            var pf = prefab != null ? prefab : Resources.Load<GameObject>(Caminho);
            if (pf == null) { Debug.LogWarning("DigoNovoVisual: prefab ausente (Resources/" + Caminho + ")"); return; }
            Motor = AcharMotor();
            if (Motor == null) { Debug.LogWarning("DigoNovoVisual: modelo antigo do Digo não achado"); return; }
            string chave = Motor.name;
            if (!avataresMotor.TryGetValue(chave, out var av) || av == null)
                avataresMotor[chave] = av = EsqueletoHumano.Construir(Motor);
            if (av == null) { Debug.LogWarning("DigoNovoVisual: sem avatar humanoide do modelo antigo"); return; }
            var go = Instantiate(pf, transform, false);
            go.name = "Digo_visual_novo";
            Visual = go.transform;
            Visual.localPosition = Vector3.zero; Visual.localRotation = Quaternion.identity; Visual.localScale = Vector3.one;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = gameObject.layer;
            var anim = go.GetComponent<Animator>();
            anim.runtimeAnimatorController = null;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            espelho = go.AddComponent<EspelhoHumanoide>();
            espelho.Configurar(av, Motor, anim, Visual);
            if (!espelho.Ativo)
            {
                Debug.LogWarning("DigoNovoVisual: cópia de pose não montou; fica o modelo antigo");
                Destroy(go); Visual = null; return;
            }
            espelho.ajustarPose = MaoRelaxada;
            espelho.depoisDeCopiar = PesNaLargura;
            // 25/11/2026 (P04 DIGO): o Digo flutuava +15…+33 mm em pé (sem PesNoChaoNpc): a mesma física dos pés dos moradores no visível
            { var pes = GetComponent<PesNoChaoNpc>(); if (pes == null) pes = gameObject.AddComponent<PesNoChaoNpc>(); pes.Usar(anim); }
            if (go.GetComponent<ExpressaoFacial>() == null) go.AddComponent<ExpressaoFacial>();
            antigos.Clear();
            antigos.AddRange(Motor.GetComponentsInChildren<SkinnedMeshRenderer>(true));
            Esconder();
            // 01/12/2026 (bug 11, Eduardo: "o Digo parado fica duro, robótico, diferente de todos os outros NPCs"): parado e andando o corpo
            // visível toca os MESMOS clipes dos moradores — AnimacoesJogadorGenies/idle_peso com o balanço do quadril do próprio clipe e o
            // andar dos NPCs (Personagem.ANDAR_NOVO_NPC) — por cima da cópia do motor (AndarGenies, ordem 10001, logo depois do espelho). O
            // motor segue tocando as ações especiais (acenar, falar, comemorar, frustrado, pipa, BMX, tropeço, correr) e o olhar para o jogador
            // (pescoço e cabeça do motor enquanto ele olha). Sentado fica com o clipe do motor.
            andarGenies = GetComponent<AndarGenies>();
            if (andarGenies == null) andarGenies = gameObject.AddComponent<AndarGenies>();
            andarGenies.andarDosNpcs = true; andarGenies.balancoParado = true; andarGenies.sentadoDoMotor = true; andarGenies.olharDoMotor = true;
            andarGenies.UsarVisual(Visual);
            Debug.Log($"DIGO_NOVO: visual montado sobre {Motor.name} (conjunto {go.GetComponent<DigoRoupaDoDia>()?.Atual}; parado/andar dos NPCs: {andarGenies.Pronto})");
        }
        AndarGenies andarGenies;

        // ---- 11/11/2026 (item 3; Eduardo: "mão de macaco" e pés quase colados parado) ----
        // Mão: o motor (Digo Meshy) não tem ossos de dedo, então a pose copiada traz todos os músculos dos dedos em 0 — no esqueleto
        // do avatar visível isso é a mão aberta em leque, dedos esticados e afastados (no "falar", palmas para cima, a mão parecia
        // gigante). A malha e os ossos continuam os aprovados (nenhuma escala); aqui os dedos só recebem a curva de mão relaxada.
        // Pés: o quadril do corpo Genies é estreito (juntas das coxas a 12 cm) e as pernas do clipe vêm retas → tornozelos a 13 cm e
        // os tênis quase encostando. Parado, cada perna abre poucos graus no quadril (pé mantém a mesma orientação do clipe, sola
        // no chão) até os tornozelos ficarem na largura natural.
        [Header("Mão relaxada (músculos do Mecanim, -1..1)")]
        // valores escolhidos no Play de 11/11 (fotos em production/qa/evidence/digo-maos-2026-11-11): -0,45/-0,6 fechava a mão em
        // garra; -0,25/-0,3 = dedos juntos, curva leve, como mão parada de verdade
        [Range(-1f, 1f)] public float dedosDobra = -0.25f;
        [Range(-1f, 1f)] public float dedosAbertura = -0.3f;
        [Range(-1f, 1f)] public float polegarDobra = -0.1f;
        [Range(-1f, 1f)] public float polegarAbertura = -0.1f;
        // 11/11/2026, 2ª rodada (Eduardo: mãos "gigantes"; "deixa mais afastada da coxa"): na malha aprovada a mão mede 0,265 m do
        // punho à ponta do dedo médio = 17,2 % da altura (adulto: 10–11 %), igual à do Blender aprovado (a forma "mãos gordas" do
        // corpo). A pele da mão e os dedos encolhem no osso *HandBind (filho do osso da mão: punho, antebraço e o osso que o carretel
        // usa não mudam de escala).
        [Header("Mão (tamanho) e braço parado")]
        // NEUTRO (1) por ora: no Play de 11/11, 0,8 comprimia bordas do punho até 0,64 (esperado ≥ 0,80; 0 triângulos virados) e
        // afastava a borda da mão 19 mm do tambor do carretel (CarretelNaMao põe o carretel a distância fixa do centro da pegada).
        [Range(0.6f, 1f)] public float escalaMao = 1f;
        // 14°: medido no Play de 11/11 com a mão no tamanho aprovado, folga malha×malha (mão/dedos × bermuda, camiseta e corpo) em
        // todas as amostras: idle_peso 42 mm, falar 33, acenar 21, frustrado 23, comemorar 56 (10° deixava 1–3 mm no falar/acenar).
        // Não vale nos clipes da pipa: lá a mão segura a linha junto ao corpo.
        // 11/11/2026, mãos menores (aprovadas no Blender, punho→ponta 0,265 → 0,180 m): remedido no Play com a mão nova, folga
        // malha×malha mão × bermuda/camiseta/corpo: 10° → idle_peso 47 mm, falar 46, acenar 37, frustrado 51, comemorar 67, 0 vért.
        // por dentro; 8° → 22–50 mm mas 8 vért. dentro da camiseta no frustrado; 5° → 1 mm e 82 por dentro. Fica 10°.
        [Tooltip("graus que cada braço abre no ombro com o Digo parado (mão longe da bermuda)")] public float aberturaBraco = 10f;
        // 12/11/2026, juntas do braço na pele (APROVADAS no Blender): remedido no Play, malha×malha. Andando, a ponta do indicador
        // entrava na bermuda (7 vért.) → abre 10° também no andar: 72 mm, 0 por dentro. Nos clipes da pipa a mão esquerda encostava
        // na camiseta (11 vért.); abrir para o lado não resolve (3 mm, 10 dentro) → o braço vai para a FRENTE no ombro:
        // 6° → 11 mm, 10° → 20 mm, 14° → 27 mm, todos 0 por dentro. Fica 10°.
        [Tooltip("graus que cada braço abre no ombro com o Digo andando (dedos longe da bermuda)")] public float aberturaBracoAndar = 10f;
        [Tooltip("graus que cada braço vai para a frente no ombro nos clipes da pipa (mão longe do peito)")] public float frenteBracoPipa = 10f;
        [Header("Pés parado")]
        [Tooltip("m entre os tornozelos com o Digo parado")] public float larguraPes = 0.20f;
        [Tooltip("graus máximos que cada perna abre no quadril")] public float aberturaMaxPerna = 6f;

        static readonly HashSet<string> ClipesParado = new HashSet<string>
            { "idle", "idle_peso", "acenar", "falar", "frustrado", "comemorar", "pipa_parado", "puxar_linha" };
        static readonly HashSet<string> ClipesPipa = new HashSet<string> { "pipa_parado", "puxar_linha" };
        static int[] musDobra, musAbertura, musPolDobra, musPolAbertura;
        Personagem personagem;
        Transform coxaE, coxaD, peE, peD, bracoE, bracoD, maoE, maoD, maoBindE, maoBindD;
        static readonly HashSet<string> ClipesAndar = new HashSet<string> { "andar" };
        float pesoPes, pesoBraco, pesoAndar, pesoPipa;

        static void IndicesDedos()
        {
            if (musDobra != null) return;
            var dob = new List<int>(); var abe = new List<int>(); var pdob = new List<int>(); var pabe = new List<int>();
            for (int i = 0; i < HumanTrait.MuscleCount; i++)
            {
                var n = HumanTrait.MuscleName[i];
                bool pol = n.Contains("Thumb");
                bool dedo = pol || n.Contains("Index") || n.Contains("Middle") || n.Contains("Ring") || n.Contains("Little");
                if (!dedo) continue;
                if (n.EndsWith("Stretched")) (pol ? pdob : dob).Add(i);
                else if (n.EndsWith("Spread")) (pol ? pabe : abe).Add(i);
            }
            musDobra = dob.ToArray(); musAbertura = abe.ToArray(); musPolDobra = pdob.ToArray(); musPolAbertura = pabe.ToArray();
        }

        void MaoRelaxada(ref HumanPose p)
        {
            if (p.muscles == null || p.muscles.Length < HumanTrait.MuscleCount) return;
            IndicesDedos();
            foreach (var i in musDobra) p.muscles[i] = dedosDobra;
            foreach (var i in musAbertura) p.muscles[i] = dedosAbertura;
            foreach (var i in musPolDobra) p.muscles[i] = polegarDobra;
            foreach (var i in musPolAbertura) p.muscles[i] = polegarAbertura;
        }

        void PesNaLargura()
        {
            if (personagem == null) personagem = GetComponent<Personagem>();
            if (coxaE == null)
            {
                var an = Visual != null ? Visual.GetComponent<Animator>() : null;
                if (an == null) return;
                coxaE = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg); coxaD = an.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                peE = an.GetBoneTransform(HumanBodyBones.LeftFoot); peD = an.GetBoneTransform(HumanBodyBones.RightFoot);
                if (coxaE == null || coxaD == null || peE == null || peD == null) { coxaE = null; return; }
                bracoE = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); bracoD = an.GetBoneTransform(HumanBodyBones.RightUpperArm);
                maoE = an.GetBoneTransform(HumanBodyBones.LeftHand); maoD = an.GetBoneTransform(HumanBodyBones.RightHand);
                maoBindE = maoE != null ? maoE.Find("LeftHandBind") : null; maoBindD = maoD != null ? maoD.Find("RightHandBind") : null;
                if (maoBindE == null || maoBindD == null) maoBindE = maoBindD = null;
                if (bracoE == null || bracoD == null || maoE == null || maoD == null) bracoE = null;
            }
            if (maoBindE != null) { var e = Vector3.one * escalaMao; if (maoBindE.localScale != e) { maoBindE.localScale = e; maoBindD.localScale = e; } }
            string anim = personagem != null ? personagem.Animacao : null;
            // 01/12/2026 (bug 11): parado ("idle"/"idle_peso") e andando ("andar…") quem anima o corpo visível são os clipes dos NPCs
            // (AndarGenies): sem braço aberto no ombro nem pés afastados nesses — o clipe dos moradores já traz braço, mão e base naturais
            // (a mão relaxada forçada do MaoRelaxada só vale na parte do motor da mistura de 0,3 s). Os ajustes medidos contra a malha ficam
            // nos clipes feitos à mão do motor (acenar, falar, frustrado, comemorar, pipa) e de reserva se o AndarGenies não montar.
            bool dosNpcs = anim != null && andarGenies != null && andarGenies.Pronto && (anim == "idle" || anim == "idle_peso" || anim.StartsWith("andar"));
            bool parado = !dosNpcs && anim != null && ClipesParado.Contains(anim);
            pesoPes = Mathf.MoveTowards(pesoPes, parado ? 1f : 0f, Time.deltaTime * 3f);
            pesoBraco = Mathf.MoveTowards(pesoBraco, parado && !ClipesPipa.Contains(anim) ? 1f : 0f, Time.deltaTime * 3f);
            pesoAndar = Mathf.MoveTowards(pesoAndar, !dosNpcs && anim != null && ClipesAndar.Contains(anim) ? 1f : 0f, Time.deltaTime * 3f);
            pesoPipa = Mathf.MoveTowards(pesoPipa, anim != null && ClipesPipa.Contains(anim) ? 1f : 0f, Time.deltaTime * 3f);
            if (pesoPes <= 0f && pesoBraco <= 0f && pesoAndar <= 0f && pesoPipa <= 0f) return;
            var cima = transform.up; var frente = transform.forward; var direita = Vector3.Cross(cima, frente);
            if (bracoE != null && aberturaBracoAndar > 0f && pesoAndar > 0f)
            {
                AbrirBraco(bracoE, maoE, -direita, frente, aberturaBracoAndar * pesoAndar);
                AbrirBraco(bracoD, maoD, direita, frente, aberturaBracoAndar * pesoAndar);
            }
            if (bracoE != null && frenteBracoPipa > 0f && pesoPipa > 0f)
            {
                AbrirBraco(bracoE, maoE, frente, direita, frenteBracoPipa * pesoPipa);
                AbrirBraco(bracoD, maoD, frente, direita, frenteBracoPipa * pesoPipa);
            }
            // braço: abre no ombro (abdução leve) em volta do eixo frente-trás; cotovelo, punho e torção ficam como no clipe
            if (bracoE != null && aberturaBraco > 0f && pesoBraco > 0f)
            {
                AbrirBraco(bracoE, maoE, -direita, frente, aberturaBraco * pesoBraco);
                AbrirBraco(bracoD, maoD, direita, frente, aberturaBraco * pesoBraco);
            }
            if (pesoPes <= 0f) return;
            float sep = Vector3.Dot(peE.position - peD.position, -direita);
            float falta = Mathf.Max(0f, larguraPes - sep) * pesoPes;
            if (falta < 1e-4f) return;
            Abrir(coxaE, peE, -direita, frente, falta * 0.5f);
            Abrir(coxaD, peD, direita, frente, falta * 0.5f);
        }

        /// <summary>Abre o braço <paramref name="graus"/> no ombro, para o lado de fora (a mão se afasta do corpo).</summary>
        static void AbrirBraco(Transform braco, Transform mao, Vector3 fora, Vector3 eixo, float graus)
        {
            if (graus <= 0f) return;
            var rel = mao.position - braco.position;
            var q = Quaternion.AngleAxis(graus, eixo);
            if (Vector3.Dot(q * rel - rel, fora) < 0f) q = Quaternion.AngleAxis(-graus, eixo);
            braco.rotation = q * braco.rotation;
        }

        /// <summary>Gira a coxa em volta do eixo frente-trás do corpo até o pé sair <paramref name="desloc"/> m para fora; o pé guarda a
        /// rotação que tinha (sola como no clipe).</summary>
        void Abrir(Transform coxa, Transform pe, Vector3 fora, Vector3 eixo, float desloc)
        {
            var rel = pe.position - coxa.position;
            float comp = rel.magnitude; if (comp < 0.1f) return;
            float ang = Mathf.Min(Mathf.Asin(Mathf.Clamp01(desloc / comp)) * Mathf.Rad2Deg, aberturaMaxPerna);
            var q = Quaternion.AngleAxis(ang, eixo);
            if (Vector3.Dot(q * rel - rel, fora) < 0f) q = Quaternion.AngleAxis(-ang, eixo);
            var rotPe = pe.rotation;
            coxa.rotation = q * coxa.rotation;
            pe.rotation = rotPe;
        }

        void Esconder()
        {
            foreach (var r in antigos) if (r != null && r.enabled) r.enabled = false;
        }

        void LateUpdate()
        {
            if (Visual == null) return;
            Esconder();   // quem religar a malha antiga (LOD, cena) não pode mostrar os dois Digos
            // a linha do carretel sai da mão do modelo novo, não da do motor escondido (o carretel nasce quando o Digo empina)
            var car = GetComponent<CarretelNaMao>();
            if (car != carretelVisto) { carretelVisto = car; if (car != null) car.UsarVisual(Visual); }
        }

        // ------------------------------------------------------------ 10/12/2026: o Digo empinando no desafio da Praça do Vento
        // Eduardo: "as animações do avatar dele precisam ser as mesmas dos npcs que empinam pipa". Durante o relô o Personagem do Digo
        // anima DIRETO o esqueleto do corpo novo com as animações do jogador (AnimacoesJogadorGenies), exatamente como o AvatarJogador
        // faz nos NPCs (npcGenies + UsarHumanoide); a cópia do motor (espelho) fica desligada. No fim volta ao motor de sempre.
        Animator motorAntes; AnimationClip[] clipesAntes; TextAsset metaAntes; string inicialAntes; bool animVisivelAntes;
        /// <summary>O corpo novo está sendo animado direto pelo Personagem (desafio da praça).</summary>
        public bool AnimandoComoNpc { get; private set; }

        /// <summary>Passa o Personagem do Digo para o corpo novo, com as animações do jogador (igual aos NPCs que empinam).</summary>
        public bool AnimarComoNpc(Personagem p)
        {
            if (AnimandoComoNpc) return true;
            if (p == null || Visual == null || espelho == null) return false;
            var an = Visual.GetComponent<Animator>();
            if (an == null || an.avatar == null || !an.avatar.isValid || !an.avatar.isHuman) return false;
            var clipes = Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies");
            if (clipes.Length == 0) return false;
            motorAntes = p.Animator; clipesAntes = p.clipes; metaAntes = p.metaJson; inicialAntes = p.animacaoInicial;
            animVisivelAntes = an.enabled;
            espelho.enabled = false;
            an.enabled = true;
            p.npcGenies = true;
            p.UsarHumanoide(an, clipes);
            AnimandoComoNpc = true;
            return true;
        }

        /// <summary>Fim do desafio: o Personagem volta ao motor (as animações feitas à mão do Digo) e o espelho volta a copiar a pose.</summary>
        public void VoltarAoMotor(Personagem p)
        {
            if (!AnimandoComoNpc || p == null) return;
            AnimandoComoNpc = false;
            p.empinaPipa = false;
            p.VoltarAoRig(motorAntes, clipesAntes, metaAntes, inicialAntes);
            var an = Visual != null ? Visual.GetComponent<Animator>() : null;
            if (an != null) an.enabled = animVisivelAntes;
            if (espelho != null) espelho.enabled = true;
        }

        void OnDestroy()
        {
            foreach (var r in antigos) if (r != null) r.enabled = true;
        }
    }
}
