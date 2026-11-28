using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// LUT-05: encaixe automático no alvo (homing) até o frame do impacto. Só corrige alvos dentro do cone
    /// (AngleRange ±60°), gira no máximo DesiredAngleAndRate (°/s) e aproxima a distância ideal na taxa do IV.
    /// Só a raiz se ajusta; a pose aprovada não muda.
    /// </summary>
    public static class EncaixeNoAlvo
    {
        /// <summary>Escala da "taxa" do IV para m/s (inferido: taxa 30 ≈ 1,5 m/s; contra 80 ≈ 4 m/s).</summary>
        public const float TAXA_PARA_MS = 0.05f;

        /// <summary>Passo horizontal deste quadro e a nova rotação (null = fora do cone, não mexe).</summary>
        public static Vector3 Calcular(Transform quem, Vector3 alvo, ResultadoLuta r, float dt, out Quaternion? novaRot)
        {
            novaRot = null;
            var d = alvo - quem.position; d.y = 0f;
            float dist = d.magnitude;
            if (dist < 1e-3f) return Vector3.zero;
            var f = quem.forward; f.y = 0f;
            float ang = Vector3.SignedAngle(f, d, Vector3.up);
            if (Mathf.Abs(ang) > r.anguloHoming) return Vector3.zero;
            float giro = Mathf.Clamp(ang, -r.giroGrausPorS * dt, r.giroGrausPorS * dt);
            novaRot = Quaternion.AngleAxis(giro, Vector3.up) * quem.rotation;
            float erro = dist - r.distanciaIdeal;
            float vel = r.taxaDistancia * TAXA_PARA_MS;
            float mov = Mathf.Clamp(erro, -vel * dt, vel * dt);
            return d / dist * mov;
        }

        /// <summary>Gira 'yawAtual' (graus) para 'yawAlvo' no máximo 'grausPorS' (para o Golpes, que guarda o facing em radianos).</summary>
        public static float GirarYaw(float yawAtualGraus, float yawAlvoGraus, float grausPorS, float dt)
            => Mathf.MoveTowardsAngle(yawAtualGraus, yawAlvoGraus, grausPorS * dt);
    }
}
