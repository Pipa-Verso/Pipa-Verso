using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Pés dos moradores colados no chão (05/10/2026, Eduardo: "flutuando nunca").
    ///
    /// Depois de todas as poses do quadro (cópia do motor, caminhada do Blender, IK de
    /// objetos), mede a sola de cada pé do avatar visível — dedos e tornozelo menos a
    /// espessura medida no carregamento — e o chão embaixo de cada um (raio na
    /// MascaraCenario). O pé mais baixo é o de apoio: o quadril sobe ou desce para essa
    /// sola ficar exatamente no chão. A pose é reescrita a cada quadro, então o ajuste
    /// não acumula; ele só é suavizado para não dar trancos em degraus.
    /// </summary>
    [DefaultExecutionOrder(10050)] // depois de EspelhoHumanoide (10000), AndarGenies (10001) e IKs
    public class PesNoChaoNpc : MonoBehaviour
    {
        Animator anim;
        Transform quadril, peE, peD, dedoE, dedoD;
        Transform quadrilMotor;   // quadril do modelo Meshy invisível (onde o morador está de fato)
        float solaDedo = -1f, solaPe = -1f;   // altura do osso acima da sola, com o pé apoiado
        float ajuste, pernaMedida = 0.9f;
        bool primeiro = true;

        /// <summary>Liga ao Animator humanoide visível (avatar Genies ou modelo do morador).</summary>
        public void Usar(Animator a)
        {
            anim = a;
            quadril = peE = peD = dedoE = dedoD = null;
            solaDedo = solaPe = -1f;
            primeiro = true;
            if (anim == null || !anim.isHuman) { anim = null; return; }
            quadril = anim.GetBoneTransform(HumanBodyBones.Hips);
            peE = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
            peD = anim.GetBoneTransform(HumanBodyBones.RightFoot);
            dedoE = anim.GetBoneTransform(HumanBodyBones.LeftToes);
            dedoD = anim.GetBoneTransform(HumanBodyBones.RightToes);
            quadrilMotor = null;
            var p = GetComponent<Personagem>();
            if (p != null && p.Animator != null && p.Animator.transform != anim.transform)
                foreach (var t in p.Animator.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Hips") { quadrilMotor = t; break; }
        }

        /// <summary>Espessura da sola pela anatomia (07/10/2026): pela malha (caixa ou vértices) as do Genies têm pontos bem abaixo
        /// da sola visível e a "sola" saía com 22 cm sob o tornozelo -> morador flutuando 14–20 cm. Agora: tornozelo a 11 % e
        /// dedos a 3,5 % do comprimento da perna (quadril→tornozelo) medido no próprio avatar, em pé.</summary>
        bool Calibrar()
        {
            if (peE == null || peD == null || quadril == null) return false;
            float perna;
            // 08/10/2026: quem anda o tempo todo nunca ficava "em pé com os pés nivelados" e não calibrava (moradores 5–12 cm no
            // ar). Agora a perna vem do comprimento dos ossos (coxa + canela + quadril→coxa), igual em qualquer pose.
            var coxa = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var joelho = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            if (coxa != null && joelho != null)
                perna = Vector3.Distance(coxa.position, joelho.position) + Vector3.Distance(joelho.position, peE.position) + Mathf.Abs(quadril.position.y - coxa.position.y);
            else
            {
                if (Mathf.Abs(peE.position.y - peD.position.y) > 0.04f) return false;          // em pé, não no meio do passo
                perna = quadril.position.y - Mathf.Min(peE.position.y, peD.position.y);
            }
            if (perna < 0.3f || perna > 1.3f) return false;
            pernaMedida = perna;
            solaPe = 0.11f * perna;
            if (dedoE != null && dedoD != null) solaDedo = 0.035f * perna;
            return true;
        }

        /// <summary>
        /// 19/10/2026 (Eduardo: "não deixe passar essas coisas"): o chão de um pé é a superfície mais alta embaixo dele que o corpo
        /// pode ter debaixo dos pés — no máximo <see cref="ALCANCE_QUADRIL"/> × perna abaixo do quadril (ou 25 cm acima da raiz do
        /// morador, que a agenda/NavMesh põe no chão do lugar). Antes valia a 1ª coisa até 1,2 m acima do pé: a ponta do pé embaixo
        /// do tampo do balcão levantava o vendedor 90 cm até o tampo; o pé embaixo do assento punha quem senta no banco 40 cm no ar.
        /// Também ignora os colisores do próprio morador e objetos soltos com física (guarda-chuva largado, lata).
        /// </summary>
        const float ALCANCE_QUADRIL = 0.4f;
        static readonly RaycastHit[] acertos = new RaycastHit[16];
        float limiteChao;

        float Folga(Transform osso, float sola)
        {
            if (osso == null || sola < 0f) return float.MaxValue;
            var p = osso.position;
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 1.2f, Vector3.down, acertos, 60f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            float melhor = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                var h = acertos[i]; var c = h.collider;
                if (c == null || c.transform.IsChildOf(transform)) continue;
                if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) continue;
                if (h.point.y > limiteChao) continue;                    // tampo/assento por cima do pé: não é o chão
                if (h.point.y > melhor) melhor = h.point.y;
            }
            if (melhor == float.MinValue) return float.MaxValue;
            return (p.y - sola) - melhor;   // >0 sola acima do chão, <0 enterrada
        }

        float proximaBusca;

        void LateUpdate()
        {
            if (anim == null || quadril == null)
            {
                // o avatar Genies pode ser remontado (LOD, roupa): pega o visível de novo
                if (Time.time < proximaBusca) return;
                proximaBusca = Time.time + 1f;
                var av = GetComponent<AvatarJogador>();
                if (av != null && av.AnimatorVisivel != null) Usar(av.AnimatorVisivel);
                return;
            }
            if (!anim.gameObject.activeInHierarchy) return;
            // o avatar visível tem de estar onde o morador está: no plano, o quadril dele
            // segue o do motor (05/10: avatares iam parar fora do mapa, a quilômetros)
            if (quadrilMotor != null)
            {
                // em 3D: o quadril do motor está no chão de verdade (CharacterController);
                // a altura fina vem logo abaixo, pela sola (pernas Genies ≠ pernas do motor)
                var d = quadrilMotor.position - quadril.position;
                if (d.sqrMagnitude > 1e-6f) quadril.position += d;
            }
            if (solaPe < 0f && !Calibrar()) return;
            limiteChao = Mathf.Max(quadril.position.y - ALCANCE_QUADRIL * pernaMedida, transform.position.y + 0.25f);
            float f = Mathf.Min(Folga(peE, solaPe), Folga(peD, solaPe), Folga(dedoE, solaDedo), Folga(dedoD, solaDedo));
            if (f == float.MaxValue) return;
            float alvo = -f;
            // exato a cada quadro: a pose é refeita todo quadro, e qualquer suavização deixava
            // o pé fora do chão enquanto o morador anda (05/10: até 2 m de diferença entre quadros)
            ajuste = alvo;
            primeiro = false;
            quadril.position += Vector3.up * ajuste;
            Residuo = f + ajuste;
        }

        /// <summary>Sola mais baixa menos o chão depois do ajuste (m): para conferência.</summary>
        public float Residuo { get; private set; } = float.NaN;
        public float Ajuste => ajuste;
    }
}
