using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 23/11/2026 (P09): o corpo VISÍVEL de um bicho apoiado no chão real pela física única do mundo (<see cref="ChaoMundo"/>).
    /// A raiz continua com quem a move (NavMeshAgent, passeio próprio do gato/galinha); só o modelo (filho) sobe/desce até as patas
    /// encostarem no chão de verdade e inclina com a rampa (≤ 20°). Os clipes aprovados no Blender têm as patas na altura da raiz
    /// (chão z = 0, inclusive deitado), então raiz visual no chão = patas no chão.
    /// Regras que a foto da capivara mostrou que faltavam:
    ///  • roda TODO quadro e também PARADO: o raio é refeito quando o bicho anda 1 cm ou a cada <see cref="QUADROS_PARADO"/> quadros
    ///    (o colisor do setor pode carregar depois que o bicho nasceu) — nunca congela;
    ///  • não depende do Animator nem do LOD (Animator desligado/culling não para isto);
    ///  • no ar cai com a gravidade até encostar; abaixo do chão sobe na hora;
    ///  • sem colisor nenhum embaixo (setor ainda não carregado) fica onde está e tenta de novo.
    /// </summary>
    [DefaultExecutionOrder(10040)]   // depois da IA e do NavMeshAgent; antes do PesNoChaoNpc (10050)
    public class ApoioNoChao : MonoBehaviour
    {
        /// <summary>Quadros entre dois raios com o bicho parado.</summary>
        public static int QUADROS_PARADO = 15;

        Transform visual;
        Vector3 baseLocalPos; Quaternion baseLocalRot;
        bool inclinar; float meioComprimento;
        float yVis, vy; bool iniciado;
        Quaternion inclinacao = Quaternion.identity;
        Vector3 raioDe; int raioQuadro = -9999;
        float chaoY; Vector3 chaoNormal = Vector3.up; bool temChao;

        /// <summary>Último chão achado (m) e se havia colisor embaixo — lidos pelo censo.</summary>
        public float ChaoY => chaoY;
        public bool TemChao => temChao;
        /// <summary>Altura da raiz do modelo acima do chão real (m; 0 = apoiado). NaN sem chão.</summary>
        public float Folga => temChao && visual != null ? visual.position.y - chaoY : float.NaN;
        public Transform Visual => visual;

        /// <summary>
        /// Liga ao modelo <paramref name="modelo"/> (filho da raiz). <paramref name="quadrupede"/>: inclina com a rampa medindo o chão
        /// na frente e atrás (<paramref name="comprimento"/> m de corpo).
        /// </summary>
        public ApoioNoChao Usar(Transform modelo, bool quadrupede, float comprimento)
        {
            visual = modelo; inclinar = quadrupede; meioComprimento = Mathf.Max(0.05f, comprimento * 0.5f);
            baseLocalPos = modelo.localPosition; baseLocalRot = modelo.localRotation;
            iniciado = false; raioQuadro = -9999;
            return this;
        }

        void LateUpdate()
        {
            if (visual == null) return;
            var raiz = transform; var pos = raiz.position;
            int q = Time.frameCount;
            if (!iniciado || q - raioQuadro >= QUADROS_PARADO || (pos - raioDe).sqrMagnitude > 0.0001f)
            {
                raioDe = pos; raioQuadro = q;
                // o raio parte de cima do corpo visível OU da raiz (o que for mais alto): pega o chão mesmo se um dos dois estiver enterrado
                var de = pos; if (iniciado) de.y = Mathf.Max(pos.y, yVis);
                temChao = ChaoMundo.Medir(de, raiz, out chaoY, out chaoNormal, out _);
                if (temChao && inclinar)
                {
                    var f = raiz.forward; f.y = 0f; f.Normalize();
                    bool a = ChaoMundo.Medir(de + f * meioComprimento, raiz, out var yF, out _, out _);
                    bool b = ChaoMundo.Medir(de - f * meioComprimento, raiz, out var yT, out _, out _);
                    if (a && b && Mathf.Abs(yF - yT) < meioComprimento * 2f)
                    {
                        // inclinação da frente para trás pelos dois raios; o rolamento (de lado) pela normal do centro
                        var dirF = (new Vector3(f.x, 0f, f.z) * meioComprimento * 2f + Vector3.up * (yF - yT)).normalized;
                        var n = Vector3.Cross(dirF, raiz.right).normalized;
                        n += Vector3.Project(chaoNormal, raiz.right);
                        chaoNormal = n.normalized;
                    }
                }
            }
            if (!iniciado) { yVis = temChao ? chaoY : visual.position.y; vy = 0f; iniciado = true; }
            if (temChao) ChaoMundo.Passo(ref yVis, ref vy, chaoY, Time.deltaTime);

            var normal = inclinar && temChao ? ChaoMundo.Limitar(chaoNormal) : Vector3.up;
            var alvoInc = Quaternion.FromToRotation(Vector3.up, raiz.InverseTransformDirection(normal));
            inclinacao = Quaternion.Slerp(inclinacao, alvoInc, 1f - Mathf.Exp(-8f * Time.deltaTime));
            visual.localRotation = inclinacao * baseLocalRot;
            float esc = Mathf.Max(0.0001f, raiz.lossyScale.y);
            visual.localPosition = baseLocalPos + new Vector3(0f, (yVis - pos.y) / esc, 0f);
        }
    }
}
