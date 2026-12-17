using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Rolamento de parkour com a animação aprovada no Blender em 05/10/2026 ("rolar_APROVADA" → Resources/pose_rolar.json,
    /// 27 quadros): mergulho com as mãos no chão, rola na diagonal encolhido e levanta correndo. O clipe é no lugar; aqui a
    /// cápsula anda para a frente (com colisão) enquanto a pose toca. Usado pelo botão de rolar (C / Ctrl / botão B do
    /// controle) e automaticamente ao cair de alto (Jogador, no pouso).
    /// </summary>
    public class Rolamento : MonoBehaviour
    {
        const string CLIPE = "pose_rolar";
        const float VEL_MIN = 3.6f, VEL_MAX = 5.2f;
        Jogador j; CharacterController cc;
        Quaternion rot; Vector3 frente; float t, vel; bool ativo;
        public bool Ativo => ativo;

        void Awake() { j = GetComponent<Jogador>(); cc = GetComponent<CharacterController>(); }

        /// <summary>Rola na direção 'dir' (horizontal; se zero, para onde o avatar olha) com a velocidade que vinha.</summary>
        public bool Comecar(Vector3 dir, float velAtual)
        {
            if (ativo || j == null || j.congelado || j.Escalando || PoseCalculadaGenies.Quadros(CLIPE) == 0) return false;
            var d = new Vector3(dir.x, 0f, dir.z);
            frente = d.sqrMagnitude > 0.01f ? d.normalized : Tri.Frente(j.facing);
            rot = Quaternion.LookRotation(frente, Vector3.up);
            vel = Mathf.Clamp(velAtual, VEL_MIN, VEL_MAX);
            t = 0f; ativo = true;
            j.congelado = true; j.poseFixa = "idle"; j.PesoCena = 1f;
            j.facing = Tri.YawDe(frente); j.transform.rotation = Tri.Rot(j.facing);
            j.PoseCena(CLIPE, 0f, transform.position, rot);
            return true;
        }

        void Update()
        {
            if (!ativo) return;
            float dt = Time.deltaTime; t += dt;
            int q = PoseCalculadaGenies.Quadros(CLIPE);
            float quadro = Mathf.Min(t * 30f, q - 1);
            // anda para a frente com colisão (encosta no chão); no fim desacelera um pouco até a corrida
            float v = vel * (quadro < q - 6 ? 1f : Mathf.Lerp(1f, 0.85f, (quadro - (q - 6)) / 6f));
            if (cc != null && cc.enabled) cc.Move(frente * v * dt + Vector3.down * 3f * dt);
            else transform.position += frente * v * dt;
            j.PoseCena(CLIPE, quadro, transform.position, rot);
            if (quadro >= q - 1)
            {
                ativo = false;
                j.FimPoseCena(); j.PesoCena = 1f; j.poseFixa = null; j.congelado = false;
            }
        }
    }
}
