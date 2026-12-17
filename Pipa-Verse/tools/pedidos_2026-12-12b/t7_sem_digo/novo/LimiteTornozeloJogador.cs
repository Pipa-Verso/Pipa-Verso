using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>25/11/2026 (P04 FIX4): LEI do tornozelo (−35…+20°) no JOGADOR DEPOIS da pose calculada (PoseCalculadaGenies, 20000), que reescreve
    /// os ossos depois do PesNoChao (10001) e apagava o limite. Só chama PesNoChao.LimitarTornozelos (gira só o pé, o mínimo).
    /// <para>25/11/2026 (JOGADOR-BIO, LEI DO EDUARDO — CLAUDE.md): também as juntas da PERNA que os clipes passam do limite humano, com a MESMA
    /// medida da classe Biomecanica (tools/animacao/biomecanica.py): extensão do quadril (correr: −21,4°, limite −20), rotação do quadril e
    /// pé fora do plano da perna. Só age no quadro em que a medida passa do limite EXATO da lei (sem margem), gira só o osso necessário e só o
    /// que falta para voltar ao limite; quem está dentro da lei fica exatamente como estava. Os clipes não são tocados.</para></summary>
    [DefaultExecutionOrder(20100)]
    public class LimiteTornozeloJogador : MonoBehaviour
    {
        public PesNoChao pes;
        /// <summary>Animator humanoide do avatar visível (o PesNoChao.Configurar entrega).</summary>
        public Animator an;

        /// <summary>Chave dos limites da perna (quadril e pé fora do plano). O limite do tornozelo não depende dela.</summary>
        public static bool Ligado = true;
        /// <summary>Extensão máxima do quadril (coxa para trás), em graus da classe Biomecanica: o limite exato da lei (−20).</summary>
        public static float QUADRIL_EXT = -20f;
        /// <summary>Rotação máxima do quadril (giro da coxa em volta dela), em graus: o limite exato da lei (±60).</summary>
        public static float QUADRIL_ROT = 60f;
        /// <summary>Pé fora do plano quadril–joelho–tornozelo (joelho_rot da classe), em graus: o limite exato da lei (±45).</summary>
        public static float JOELHO_ROT = 45f;
        /// <summary>Quantas vezes cada limite agiu (medida em Play).</summary>
        public static int CorrecoesQuadrilExt, CorrecoesQuadrilRot, CorrecoesJoelhoRot;
        /// <summary>Correções feitas num quadro cujo valor cru JÁ estava dentro da lei (−20, ±60, ±45). Tem de ficar em 0 (medida em Play).</summary>
        public static int CorrecoesComCruDentro;
        /// <summary>Quadros em que um limite quis agir e não achou solução (medida em Play).</summary>
        public static int SemSolucao;
        protected const float LEI_QUADRIL_EXT = -20f, LEI_QUADRIL_ROT = 60f, LEI_JOELHO_ROT = 45f;

        // repouso do Avatar no referencial da raiz do Animator (a classe Biomecanica compara tudo com o repouso)
        Animator pronto;
        protected Quaternion quadril0; protected Vector3 frente0, direita0, cima0;
        protected readonly float[] joelhoRot0 = new float[2];
        protected readonly Transform[] osso = new Transform[9];   // 0 quadril; 1–4 direita (coxa, canela, pé, dedos); 5–8 esquerda

        /// <summary>Os limites da perna agem neste quadro? (jogador: a chave <see cref="Ligado"/>; NPC: LimitePernasNpc)</summary>
        protected virtual bool Agir => Ligado;

        void LateUpdate()
        {
            bool agir = an != null && Agir;
            if (agir) LimitarPernas(true);
            if (pes != null && pes.isActiveAndEnabled) pes.LimitarTornozelos();
            // o pé fora do plano gira em volta da canela (não muda o ângulo do tornozelo): depois do tornozelo
            if (agir) LimitarPernas(false);
        }

        protected bool Preparar()
        {
            if (pronto == an) return osso[0] != null;
            pronto = an; osso[0] = null;
            if (an.avatar == null || !an.avatar.isHuman) return false;
            var hb = new[] { HumanBodyBones.Hips, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes,
                HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes };
            var t = new Transform[9];
            for (int i = 0; i < 9; i++) { t[i] = an.GetBoneTransform(hb[i]); if (t[i] == null) return false; }
            var pescoco = an.GetBoneTransform(HumanBodyBones.Neck); if (pescoco == null) return false;
            var sk = new Dictionary<string, SkeletonBone>();
            foreach (var b in an.avatar.humanDescription.skeleton) sk[b.name] = b;
            Matrix4x4 Repouso(Transform x0)
            {
                var cadeia = new List<Transform>(); for (var x = x0; x != null && x != an.transform; x = x.parent) cadeia.Add(x);
                var m = Matrix4x4.identity;
                for (int i = cadeia.Count - 1; i >= 0; i--) { var x = cadeia[i]; m = sk.TryGetValue(x.name, out var b) ? m * Matrix4x4.TRS(b.position, b.rotation, b.scale) : m * Matrix4x4.TRS(x.localPosition, x.localRotation, x.localScale); }
                return m;
            }
            var p = new Vector3[9]; for (int i = 0; i < 9; i++) p[i] = Repouso(t[i]).GetColumn(3);
            quadril0 = Repouso(t[0]).rotation;
            cima0 = ((Vector3)Repouso(pescoco).GetColumn(3) - p[0]).normalized;
            direita0 = p[1] - p[5]; direita0 = (direita0 - cima0 * Vector3.Dot(direita0, cima0)).normalized;
            frente0 = Vector3.Cross(direita0, cima0).normalized;
            if (Vector3.Dot(p[4] - p[3], frente0) < 0f) { frente0 = -frente0; direita0 = -direita0; }
            for (int k = 0; k < 2; k++)
            {
                int b = 1 + 4 * k; var fora = k == 0 ? direita0 : -direita0;
                Vector3 coxa = (p[b + 1] - p[b]).normalized, canela = (p[b + 2] - p[b + 1]).normalized, pe = (p[b + 3] - p[b + 2]).normalized;
                joelhoRot0[k] = ForaDoPlano(coxa, canela, pe, fora);
            }
            for (int i = 0; i < 9; i++) osso[i] = t[i];
            return true;
        }

        /// <summary>Eixos da pelve agora (frente, direita, cima), no mundo: o repouso girado pelo giro do osso do quadril desde o repouso.</summary>
        protected void EixosDaPelve(out Vector3 frente, out Vector3 direita, out Vector3 cima)
        {
            var raiz = an.transform.rotation;
            var d = (Quaternion.Inverse(raiz) * osso[0].rotation) * Quaternion.Inverse(quadril0);
            frente = raiz * (d * frente0); direita = raiz * (d * direita0); cima = raiz * (d * cima0);
        }

        /// <summary>Normal do plano da perna (classe Biomecanica: coxa × canela; perna esticada: coxa × pé), virada para fora do corpo.</summary>
        protected static Vector3 NormalDaPerna(Vector3 coxa, Vector3 canela, Vector3 pe, Vector3 fora)
        {
            var n = Vector3.Angle(coxa, canela) > 15f ? Vector3.Cross(coxa, canela) : Vector3.Cross(coxa, pe);
            if (n.magnitude < 1e-6f) n = fora;
            n.Normalize();
            return Vector3.Dot(n, fora) < 0f ? -n : n;
        }
        protected static float ForaDoPlano(Vector3 coxa, Vector3 canela, Vector3 pe, Vector3 fora)
            => Mathf.Asin(Mathf.Clamp(Vector3.Dot(pe, NormalDaPerna(coxa, canela, pe, fora)), -1f, 1f)) * Mathf.Rad2Deg;
        protected static float RotacaoDoQuadril(Vector3 coxa, Vector3 canela, Vector3 pe, Vector3 fora)
        {
            var n = NormalDaPerna(coxa, canela, pe, fora);
            Vector3 a = fora - coxa * Vector3.Dot(fora, coxa), b = n - coxa * Vector3.Dot(n, coxa);
            if (a.magnitude < 1e-6f || b.magnitude < 1e-6f) return 0f;
            return Vector3.SignedAngle(a, b, coxa);
        }
        /// <summary>Flexão do quadril da classe Biomecanica: atan2(coxa·frente, −coxa·cima) da pelve (− = coxa para trás).</summary>
        protected static float FlexaoDoQuadril(Vector3 coxa, Vector3 frente, Vector3 cima)
            => Mathf.Atan2(Vector3.Dot(coxa, frente), -Vector3.Dot(coxa, cima)) * Mathf.Rad2Deg;

        /// <summary>quadril = true: extensão e rotação do quadril (gira a coxa); false: pé fora do plano da perna (gira o pé em volta da canela).</summary>
        protected virtual void LimitarPernas(bool quadril)
        {
            if (!Preparar()) return;
            EixosDaPelve(out var frente, out var direita, out var cima);
            for (int k = 0; k < 2; k++)
            {
                int b = 1 + 4 * k; var fora = k == 0 ? direita : -direita;
                Vector3 coxa = (osso[b + 1].position - osso[b].position).normalized;
                if (quadril)
                {
                    // extensão: volta até QUADRIL_EXT no plano sagital da pelve (abdução igual)
                    float cf = Vector3.Dot(coxa, frente), cb = -Vector3.Dot(coxa, cima), cl = Vector3.Dot(coxa, direita);
                    float flex = Mathf.Atan2(cf, cb) * Mathf.Rad2Deg;
                    if (flex < QUADRIL_EXT && flex > -90f)
                    {
                        float m = Mathf.Sqrt(cf * cf + cb * cb), q = QUADRIL_EXT * Mathf.Deg2Rad;
                        var nova = (frente * (m * Mathf.Sin(q)) - cima * (m * Mathf.Cos(q)) + direita * cl).normalized;
                        osso[b].rotation = Quaternion.FromToRotation(coxa, nova) * osso[b].rotation; CorrecoesQuadrilExt++; if (flex >= LEI_QUADRIL_EXT) CorrecoesComCruDentro++;
                        coxa = (osso[b + 1].position - osso[b].position).normalized;
                    }
                    // rotação: gira a coxa em volta dela mesma só o que passa de ±QUADRIL_ROT
                    Vector3 canela = (osso[b + 2].position - osso[b + 1].position).normalized, pe = (osso[b + 3].position - osso[b + 2].position).normalized;
                    float rot = RotacaoDoQuadril(coxa, canela, pe, fora);
                    if (Mathf.Abs(rot) > QUADRIL_ROT)
                    {
                        float volta = Mathf.Sign(rot) * QUADRIL_ROT - rot;   // em volta da coxa, o plano da perna gira junto
                        osso[b].rotation = Quaternion.AngleAxis(volta, coxa) * osso[b].rotation; CorrecoesQuadrilRot++; if (Mathf.Abs(rot) <= LEI_QUADRIL_ROT) CorrecoesComCruDentro++;
                    }
                }
                else
                {
                    Vector3 canela = (osso[b + 2].position - osso[b + 1].position).normalized, pe = (osso[b + 3].position - osso[b + 2].position).normalized;
                    float jr = ForaDoPlano(coxa, canela, pe, fora) - joelhoRot0[k];
                    if (Mathf.Abs(jr) <= JOELHO_ROT) continue;
                    // gira o pé em volta da canela até a medida voltar a ±JOELHO_ROT: o menor giro que resolve (procura de 0,25 em 0,25°)
                    float quer = Mathf.Sign(jr) * JOELHO_ROT, melhor = 0f; bool achou = false;
                    for (float g = 0.25f; g <= 60f && !achou; g += 0.25f)
                        for (int s = -1; s <= 1 && !achou; s += 2)
                        {
                            var pe2 = Quaternion.AngleAxis(g * s, canela) * pe;
                            float j2 = ForaDoPlano(coxa, canela, pe2, fora) - joelhoRot0[k];
                            if (Mathf.Abs(j2) <= JOELHO_ROT && Mathf.Sign(j2) == Mathf.Sign(quer)) { melhor = g * s; achou = true; }
                        }
                    if (achou) { osso[b + 2].rotation = Quaternion.AngleAxis(melhor, canela) * osso[b + 2].rotation; CorrecoesJoelhoRot++; if (Mathf.Abs(jr) <= LEI_JOELHO_ROT) CorrecoesComCruDentro++; }
                    else SemSolucao++;
                }
            }
        }
    }
}
