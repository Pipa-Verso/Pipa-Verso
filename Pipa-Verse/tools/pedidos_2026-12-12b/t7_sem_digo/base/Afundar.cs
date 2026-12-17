using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Afundar a partir da superfície (mergulho de canivete), aprovado no Blender em 06/10/2026 ("afundar_APROVADA" →
    /// Resources/pose_afundar.json, 100 quadros): nadando, dobra o quadril, levanta as pernas para fora d'água, desce de
    /// cabeça, puxa com os braços + pernada de rã, nivela ~0,65 m abaixo da superfície e dá uma braçada de peito.
    /// O clipe começa no quadro 0 do nadar_APROVADA e usa a mesma linha d'água (0,845 m acima da origem dos pés).
    /// Botão: o de rolar (C / Ctrl esquerdo / botão 1 do controle) enquanto nada. O quadril da animação é posto no mundo a
    /// partir da linha d'água; a cápsula acompanha o deslocamento do quadril; em lago raso o corpo sobe o necessário para
    /// o ponto mais baixo da malha ("baixo" no JSON, medido no Blender) não atravessar o fundo.
    /// </summary>
    public class Afundar : MonoBehaviour
    {
        const string CLIPE = "pose_afundar";
        [System.Serializable] class Extra { public float[] baixo; public float agua = 0.845f; }
        static Extra extra;
        Jogador j; CharacterController cc;
        Quaternion rot; Vector3 frente, capsula0, xz0, deslFim; float t, agua, origemY, saindo = -1f; bool ativo;
        const float ENTRA = 0.35f, SAI = 0.4f;                           // mistura com a animação de nado/boia (s)
        public bool Ativo => ativo;

        void Awake() { j = GetComponent<Jogador>(); cc = GetComponent<CharacterController>(); }

        static Extra Dados()
        {
            if (extra != null) return extra;
            var ta = Resources.Load<TextAsset>(CLIPE);
            extra = ta != null ? JsonUtility.FromJson<Extra>(ta.text) : new Extra();
            return extra;
        }

        /// <summary>Começa a afundar para onde o jogador olha. Só nadando, com água no ponto.</summary>
        public bool Comecar()
        {
            if (ativo || saindo >= 0f || j == null || !j.Nadando || j.congelado || PoseCalculadaGenies.Quadros(CLIPE) == 0) return false;
            float? n = AguaMundo.Nivel(transform.position);
            if (n == null) return false;
            agua = n.Value;
            frente = Tri.Frente(j.facing); rot = Quaternion.LookRotation(frente, Vector3.up);
            capsula0 = transform.position; xz0 = new Vector3(capsula0.x, 0f, capsula0.z);
            origemY = agua - Dados().agua * j.PoseEscala;
            t = 0f; ativo = true;
            if (GetComponent<Mergulho>() is Mergulho mg0) mg0.ComecouAfundar();
            j.congelado = true; j.PesoCena = 0f;                         // entra suave a partir do nado ou da boia
            j.transform.rotation = Tri.Rot(j.facing);
            j.PoseCena(CLIPE, 0f, new Vector3(xz0.x, origemY, xz0.z), rot);
            return true;
        }

        void Update()
        {
            if (saindo >= 0f)                                              // fim: a pose some aos poucos sobre o nado
            {
                saindo += Time.deltaTime;
                var pc = transform.position; int nf = PoseCalculadaGenies.Quadros(CLIPE);
                j.PoseCena(CLIPE, nf - 1, new Vector3(pc.x - deslFim.x, origemY + (pc.y - (capsula0.y + deslFim.y)), pc.z - deslFim.z), rot);
                j.PesoCena = 1f - Mathf.SmoothStep(0f, 1f, saindo / SAI);
                if (saindo >= SAI) { saindo = -1f; j.FimPoseCena(); j.PesoCena = 1f; }
                return;
            }
            if (!ativo) return;
            if (AguaMundo.Nivel(transform.position) == null)                // tirado da água no meio (teleporte): cancela
            { ativo = false; j.FimPoseCena(); j.PesoCena = 1f; j.congelado = false; return; }
            float dt = Time.deltaTime; t += dt;
            int nq = PoseCalculadaGenies.Quadros(CLIPE);
            float q = Mathf.Min(t * 30f, nq - 1);
            var q0 = PoseCalculadaGenies.QuadrilInicial(CLIPE) * j.PoseEscala;
            var qa = PoseCalculadaGenies.QuadrilEm(CLIPE, q) * j.PoseEscala;
            var desl = rot * (qa - q0);                                    // deslocamento do quadril desde o início (mundo)
            // cápsula acompanha o quadril (com colisão: margem/parede/fundo param a cápsula)
            var alvo = capsula0 + desl;
            if (cc != null && cc.enabled) cc.Move(alvo - transform.position); else transform.position = alvo;
            // origem da animação: horizontal presa à cápsula (se ela parou numa parede, o corpo para junto); altura pela linha
            // d'água, subindo só o necessário para o ponto mais baixo do corpo ficar acima do fundo
            var p = transform.position;
            var o = new Vector3(p.x, 0f, p.z) - new Vector3(desl.x, 0f, desl.z);
            var b = Dados().baixo;
            float baixo = b != null && b.Length > 0 ? b[Mathf.Clamp(Mathf.RoundToInt(q), 0, b.Length - 1)] * j.PoseEscala : 0.9f;
            var quadrilMundo = new Vector3(o.x, 0f, o.z) + rot * new Vector3(qa.x, 0f, qa.z);
            float fundo = Physics.Raycast(new Vector3(quadrilMundo.x, agua + 0.3f, quadrilMundo.z), Vector3.down, out var h, 40f,
                                          Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : agua - 40f;
            float oy = Mathf.Max(agua - Dados().agua * j.PoseEscala, fundo + 0.03f + baixo - qa.y);
            origemY = Mathf.MoveTowards(origemY, oy, 1.5f * dt);
            if (origemY < oy - 0.05f) origemY = oy - 0.05f;              // nunca mais de 5 cm de atraso dentro do fundo
            j.PoseCena(CLIPE, q, new Vector3(o.x, origemY, o.z), rot);
            j.PesoCena = Mathf.SmoothStep(0f, 1f, t / ENTRA);
            if (q >= nq - 1)
            {
                ativo = false;
                if (GetComponent<Mergulho>() is Mergulho mg) { ativo = false; mg.IrSubmerso(new Vector3(o.x, origemY, o.z) + rot * qa); return; }   // segue embaixo d'água
                deslFim = transform.position - capsula0; saindo = 0f;      // a cápsula volta ao nado; a pose sai em SAI s
                j.congelado = false;
                j.ContinuarNado(frente * 1.0f);                             // segue nadando com a velocidade do fim do clipe
            }
        }
    }
}
