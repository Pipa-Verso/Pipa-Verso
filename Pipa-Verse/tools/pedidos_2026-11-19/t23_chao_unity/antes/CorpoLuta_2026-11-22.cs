using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Contato de verdade na luta (09/10/2026, Eduardo: "os golpes nem sequer estão acertando os NPCs e os golpes deles nem sequer
    /// acertam o corpo do jogador… quero idêntico ao GTA"). Antes o acerto era só "tem alguém a 1,1 m na frente": o punho parava no
    /// ar ou atravessava. Agora, como no GTA:
    ///  • MIRA: socos no rosto, chutes/teep/joelhada no tronco, no corpo de verdade de quem apanha (ossos do avatar Genies);
    ///  • PASSO ATÉ O ALVO: quem bate vira para o alvo e o corpo avança (ou recua) durante a preparação do golpe até a ponta medida
    ///    no esqueleto (<see cref="PoseCalculadaGenies.PontaDoGolpe"/>) chegar à superfície do alvo no quadro do impacto; nunca
    ///    entra no corpo do outro (centros a pelo menos <see cref="DIST_MIN"/>);
    ///  • ACERTO SÓ COM CONTATO: a ponta (nós dos dedos, pé, joelho) precisa encostar na cabeça ou no tronco perto do impacto.
    /// </summary>
    public static class CorpoLuta
    {
        /// <summary>Distância mínima entre os centros dos dois corpos (m): ombro com ombro, nunca um dentro do outro.</summary>
        public const float DIST_MIN = 0.46f;
        /// <summary>Quanto o passo pode avançar/recuar para encaixar o golpe (m).</summary>
        public const float PASSO_MAX = 1.05f, RECUO_MAX = 0.30f;   // investida: de até ~1,7 m o golpe ainda chega (o GTA também avança)
        /// <summary>Quadros antes/depois do impacto em que o contato vale.</summary>
        public const float JANELA_ANTES = 2f, JANELA_DEPOIS = 4f;
        const float RAIO_PUNHO = 0.05f;

        public static Animator Anim(Jogador j) => j != null && j.personagem != null ? j.personagem.Animator : null;

        public static Animator Anim(Morador m)
        {
            if (m == null) return null;
            var av = m.GetComponent<Avatares.AvatarJogador>();
            return av != null && av.Pronto ? av.AnimatorVisivel : null;
        }

        /// <summary>19/11/2026 (T21): o corpo está deitado (pescoço a menos de 30 cm acima do quadril).</summary>
        public static bool Deitado(Animator a)
        {
            if (a == null) return false;
            var q = a.GetBoneTransform(HumanBodyBones.Hips); var n = a.GetBoneTransform(HumanBodyBones.Neck);
            return q != null && n != null && n.position.y - q.position.y < 0.3f;
        }

        /// <summary>
        /// 19/11/2026 (T21): costela de quem está deitado (40 % do quadril ao pescoço) e o LADO do tronco virado para quem chuta
        /// (perpendicular ao corpo, no plano) — quem chuta fica ao lado do tronco, não em cima das pernas.
        /// </summary>
        public static Vector3 CentroDeitado(Animator a, Vector3 deOnde, out Vector3 lado)
        {
            var q = a.GetBoneTransform(HumanBodyBones.Hips).position; var n = a.GetBoneTransform(HumanBodyBones.Neck).position;
            var c = Vector3.Lerp(q, n, 0.4f);
            var eixo = n - q; eixo.y = 0f; eixo = eixo.sqrMagnitude > 1e-4f ? eixo.normalized : Vector3.forward;
            var perp = new Vector3(-eixo.z, 0f, eixo.x);
            var d = deOnde - c; d.y = 0f;
            lado = Vector3.Dot(perp, d) >= 0f ? perp : -perp;
            return c;
        }

        public static bool EhChute(string clipe) => clipe == "pose_kb_circular" || clipe == "pose_kb_teep" || clipe == "pose_kb_joelhada" || clipe == "pose_kb_chute_chao";

        /// <summary>Tamanho do corpo (1 = adulto de quadril a 0,9 m).</summary>
        static float Tamanho(Animator a, Vector3 chao)
        {
            var q = a.GetBoneTransform(HumanBodyBones.Hips);
            return q != null ? Mathf.Clamp((q.position.y - chao.y) / 0.9f, 0.55f, 1.3f) : 1f;
        }

        /// <summary>
        /// Ponto do corpo de quem apanha onde o golpe deve chegar, na altura em que a ponta do golpe passa ('alturaPonta', mundo):
        /// socos no rosto quando a mão chega lá; se quem bate é mais baixo, no queixo/peito (como numa briga de verdade); chutes,
        /// teep e joelhada na barriga/costela na altura do pé/joelho.
        /// </summary>
        public static Vector3 Mira(Animator vitima, Vector3 chaoVitima, string clipe, Vector3 deOnde, float alturaPonta)
        {
            float s = Tamanho(vitima, chaoVitima);
            var cab = vitima.GetBoneTransform(HumanBodyBones.Head);
            var pes = vitima.GetBoneTransform(HumanBodyBones.Neck);
            var qua = vitima.GetBoneTransform(HumanBodyBones.Hips);
            var dir = deOnde - (qua != null ? qua.position : chaoVitima); dir.y = 0f; dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward;
            if (!EhChute(clipe) && cab != null)
            {
                var rosto = cab.position + Vector3.up * (0.05f * s);
                if (alturaPonta > rosto.y - 0.16f * s) return rosto + dir * (0.09f * s);        // alcança o rosto
            }
            if (qua == null || pes == null) return chaoVitima + Vector3.up * 1.1f * s + dir * 0.15f * s;
            // 19/11/2026 (T21): DEITADO (pescoço quase na altura do quadril): a costela mais perto, na lateral do tronco virada para quem chuta
            if (pes.position.y - qua.position.y < 0.3f)
            {
                var c = CentroDeitado(vitima, deOnde, out var lado);
                return c + lado * 0.11f;
            }
            float y = Mathf.Clamp(alturaPonta, qua.position.y + 0.08f * s, pes.position.y - 0.04f * s);
            var eixo = Vector3.Lerp(qua.position, pes.position, Mathf.InverseLerp(qua.position.y, pes.position.y, y)); eixo.y = y;
            return eixo + dir * (0.15f * s);                                                    // superfície do tronco na altura da ponta
        }

        /// <summary>
        /// Deslocamento horizontal (m) que o corpo de quem bate precisa fazer para a ponta do golpe (local, referencial da animação
        /// virado por 'rot' a partir de 'p0') chegar em 'mira'. Limitado ao passo possível e à distância mínima entre os corpos.
        /// </summary>
        public static Vector3 Passo(Vector3 p0, Quaternion rot, Vector3 pontaLocal, Vector3 mira, Vector3 centroAlvo)
        {
            var ponta = p0 + rot * pontaLocal;
            var d = mira - ponta; d.y = 0f;
            var frente = rot * Vector3.forward; frente.y = 0f; frente.Normalize();
            float av = Vector3.Dot(d, frente);
            var lado = d - frente * av;
            av = Mathf.Clamp(av, -RECUO_MAX, PASSO_MAX);
            if (lado.magnitude > 0.25f) lado = lado.normalized * 0.25f;
            var passo = frente * av + lado;
            // nunca dentro do outro corpo
            var depois = p0 + passo - centroAlvo; depois.y = 0f;
            if (depois.magnitude < DIST_MIN)
            {
                var ate = p0 - centroAlvo; ate.y = 0f;
                var sentido = ate.sqrMagnitude > 1e-4f ? ate.normalized : -frente;
                passo = centroAlvo + sentido * DIST_MIN - p0; passo.y = 0f;
            }
            return passo;
        }

        /// <summary>A ponta do golpe encosta no corpo de quem apanha (cabeça ou tronco)? Devolve o ponto de contato e a região.</summary>
        public static bool Contato(Vector3 ponta, Animator vitima, Vector3 chaoVitima, out Vector3 ponto, out string regiao)
        {
            ponto = ponta; regiao = null;
            if (vitima == null) return false;
            float s = Tamanho(vitima, chaoVitima);
            var cab = vitima.GetBoneTransform(HumanBodyBones.Head);
            var pes = vitima.GetBoneTransform(HumanBodyBones.Neck);
            var qua = vitima.GetBoneTransform(HumanBodyBones.Hips);
            if (cab != null)
            {
                var c = cab.position + Vector3.up * (0.07f * s);
                if ((ponta - c).magnitude < 0.12f * s + RAIO_PUNHO) { ponto = c + (ponta - c).normalized * 0.11f * s; regiao = "cabeca"; return true; }
            }
            if (qua != null && pes != null)
            {
                var a = qua.position + Vector3.up * (0.08f * s); var b = pes.position - Vector3.up * (0.04f * s);
                var ab = b - a; float u = Mathf.Clamp01(Vector3.Dot(ponta - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                var c = a + ab * u;
                if ((ponta - c).magnitude < 0.17f * s + RAIO_PUNHO) { ponto = c + (ponta - c).normalized * 0.15f * s; regiao = u > 0.55f ? "peito" : "barriga"; return true; }
            }
            return false;
        }
    }
}
