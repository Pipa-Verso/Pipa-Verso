using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// IK de dois ossos no braço direito, aplicado DEPOIS da animação (ajuste fino ao objeto real):
    /// leva a mão até <see cref="alvo"/> com peso <see cref="peso"/> (0..1), mantendo o plano do cotovelo
    /// da animação. Usado no "pegar do chão": a mão chega exatamente na pipa caída onde ela estiver.
    /// </summary>
    [DefaultExecutionOrder(10005)]   // depois do IK de pés (PesNoChao, 10001)
    public class MaoAlcanca : MonoBehaviour
    {
        public Transform ombro, cotovelo, mao;
        public Vector3 alvo;
        [Range(0f, 1f)] public float peso;
        /// <summary>Modelo animado (filho): desce o que falta para o braço alcançar o alvo; os pés ficam no chão pelo IK de pés.</summary>
        public Transform corpo;
        /// <summary>Distância mão→alvo (m) no último quadro de pega registrado (verificação).</summary>
        public static float distanciaNaPega = -1f;
        float descida;
        /// <summary>Quanto o corpo desce no instante da pega (m): altura da mão na animação − altura do alvo.</summary>
        public float descidaAlvo;

        public static MaoAlcanca Em(GameObject go)
        {
            var m = go.GetComponent<MaoAlcanca>();
            if (m == null) m = go.AddComponent<MaoAlcanca>();
            if (m.ombro == null)
            {
                m.ombro = Tri.Achar(go.transform, "RightArm");
                m.cotovelo = Tri.Achar(go.transform, "RightForeArm");
                m.mao = Tri.Achar(go.transform, "RightHand");
                var an = go.GetComponentInChildren<Animator>(true);
                m.corpo = an != null && an.transform != go.transform ? an.transform : null;
            }
            return m;
        }

        void LateUpdate()
        {
            if (ombro == null || cotovelo == null || mao == null) return;
            Vector3 S = ombro.position, E = cotovelo.position, H = mao.position;
            float l1 = Vector3.Distance(S, E), l2 = Vector3.Distance(E, H);
            // descida do corpo: a medida (descidaAlvo) com o peso da pega
            descida = descidaAlvo * peso;
            if (corpo != null) { var lp = corpo.localPosition; lp.y = -descida; corpo.localPosition = lp; }
            if (peso <= 0f) return;
            var d = alvo - S; float dist = Mathf.Min(d.magnitude, l1 + l2 - 1e-4f); var dn = d.normalized;
            // plano de dobra: o do cotovelo na pose animada
            var polo = E - S; var n = polo - dn * Vector3.Dot(polo, dn);
            n = n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.Cross(dn, transform.right).normalized;
            float ca = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            var En = S + dn * (l1 * ca) + n * (l1 * Mathf.Sqrt(1f - ca * ca));
            var r0 = ombro.rotation;
            var r1 = Quaternion.FromToRotation(E - S, En - S) * r0;
            ombro.rotation = Quaternion.Slerp(r0, r1, peso);
            var E2 = cotovelo.position; var H2 = mao.position;
            var q0 = cotovelo.rotation;
            var q1 = Quaternion.FromToRotation(H2 - E2, (S + dn * dist) - E2) * q0;
            cotovelo.rotation = Quaternion.Slerp(q0, q1, peso);
        }
    }
}
