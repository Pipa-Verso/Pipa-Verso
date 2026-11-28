using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 03/11/2026 (Eduardo: "aperto para virar e não vira o guidão"): esterça o guidão de verdade — Bars, Stem, Forks, Front
    /// Wheel, manoplas e pegs giram juntos em volta do eixo da caixa de direção — e leva as mãos junto com as manoplas.
    /// O eixo e o ponto foram medidos no clipe aprovado do hop barspin (bmx_hop_barspin_bike.json: o Bars gira em volta de
    /// (0,007; 0,975; −0,222) passando por (−0,01; −0,597; 0,896), espaço da bike, erro 4e-10). As peças são as do mesmo
    /// clipe (as que o barspin gira). Nenhuma pose nova: as mãos recebem só o deslocamento da manopla (IK de dois ossos
    /// limitado ao comprimento dos ossos) e a mão gira o mesmo ângulo do guidão (≤ <see cref="AjustesBike.guidaoVisualMax"/>
    /// = 20°, dentro dos ±30° de desvio do punho da Lei do Eduardo).
    /// </summary>
    public class GuidaoBike
    {
        static readonly Vector3 EIXO = new Vector3(0.007f, 0.975f, -0.222f).normalized;
        static readonly Vector3 PONTO = new Vector3(-0.01f, -0.5967f, 0.8963f);
        static readonly string[] PECAS_PADRAO = { "Bars", "Forks", "Front Wheel", "Grip", "Grip.001", "Peg.002", "Peg.003", "Silver iron", "Stem" };
        const string MANOPLA_E = "Grip", MANOPLA_D = "Grip.001", RODA = "Front Wheel";

        Bicicleta bike;
        string[] nomes; Transform[] ts; Vector3[] pos; Quaternion[] rot;
        Vector3 manoplaE, manoplaD; bool temE, temD;
        /// <summary>Ângulo aplicado agora (°, + = direita).</summary>
        public float Angulo { get; private set; }

        /// <summary>Guarda o repouso das peças da direção (chamar com a bike nas peças de repouso, logo ao montar).</summary>
        public void Capturar(Bicicleta b)
        {
            bike = b; Angulo = 0f; if (b == null) return;
            var clipe = ManobraBmx.De("hop_barspin");
            var lista = clipe != null && clipe.nomesPecas != null && clipe.nomesPecas.Length > 0 ? clipe.nomesPecas : PECAS_PADRAO;
            int n = 0; var tsT = new Transform[lista.Length];
            for (int i = 0; i < lista.Length; i++) { tsT[i] = b.PecaPorNome(lista[i]); if (tsT[i] != null) n++; }   // 12/11 (t31): também Grip.002 etc. (Bicicleta.PECAS_AZUL)
            nomes = new string[n]; ts = new Transform[n]; pos = new Vector3[n]; rot = new Quaternion[n]; temE = temD = false;
            for (int i = 0, k = 0; i < lista.Length; i++)
            {
                if (tsT[i] == null) continue;
                nomes[k] = lista[i]; ts[k] = tsT[i]; pos[k] = tsT[i].localPosition; rot[k] = tsT[i].localRotation;
                var r = tsT[i].GetComponent<Renderer>();
                var centro = r != null ? b.transform.InverseTransformPoint(r.bounds.center) : tsT[i].localPosition;
                if (lista[i] == MANOPLA_E) { manoplaE = centro; temE = true; }
                if (lista[i] == MANOPLA_D) { manoplaD = centro; temD = true; }
                k++;
            }
        }

        /// <summary>Esterça <paramref name="graus"/> (+ = direita). Chamar DEPOIS do Bicicleta.Girar (a roda da frente já girou).
        /// Usa o PorPeca: o PecasNoRepouso (descer, manobra) devolve tudo ao lugar.</summary>
        public void Aplicar(float graus)
        {
            Angulo = graus;
            if (bike == null || ts == null) return;
            var s = Quaternion.AngleAxis(graus, EIXO);
            for (int i = 0; i < ts.Length; i++)
            {
                // a roda: o giro de rolar (Girar) fica dentro do esterço; o resto: sempre a partir do repouso
                var r0 = nomes[i] == RODA ? ts[i].localRotation : rot[i];
                bike.PorPeca(nomes[i], PONTO + s * (pos[i] - PONTO), s * r0);
            }
        }

        /// <summary>Quanto cada manopla andou (mundo) com o esterço atual e o giro do guidão no mundo.</summary>
        public bool Deslocamentos(out Vector3 dE, out Vector3 dD, out Quaternion giroMundo)
        {
            dE = dD = Vector3.zero; giroMundo = Quaternion.identity;
            if (bike == null || Mathf.Abs(Angulo) < 0.05f) return false;
            var s = Quaternion.AngleAxis(Angulo, EIXO); var bt = bike.transform;
            if (temE) dE = bt.TransformPoint(PONTO + s * (manoplaE - PONTO)) - bt.TransformPoint(manoplaE);
            if (temD) dD = bt.TransformPoint(PONTO + s * (manoplaD - PONTO)) - bt.TransformPoint(manoplaD);
            giroMundo = bt.rotation * s * Quaternion.Inverse(bt.rotation);
            return temE || temD;
        }

        /// <summary>Mão junto com a manopla: o pulso vai o deslocamento da manopla (IK de dois ossos, cotovelo no plano em que já
        /// estava) e a mão gira o mesmo do guidão. Nada além do que a manopla andou.</summary>
        public void MaosNasManoplas(Animator an)
        {
            if (an == null || !Deslocamentos(out var dE, out var dD, out var g)) return;
            Mao(an, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, dE, g);
            Mao(an, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, dD, g);
        }

        static void Mao(Animator an, HumanBodyBones o, HumanBodyBones c, HumanBodyBones m, Vector3 d, Quaternion g)
        {
            var ombro = an.GetBoneTransform(o); var cot = an.GetBoneTransform(c); var mao = an.GetBoneTransform(m);
            if (ombro == null || cot == null || mao == null || d.sqrMagnitude < 1e-8f) return;
            var rotMao = g * mao.rotation;
            IK.DoisOssos(ombro, cot, mao, mao.position + d, cot.position + d, 1f);
            mao.rotation = rotMao;
        }
    }
}
