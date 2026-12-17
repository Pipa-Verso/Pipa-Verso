using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Câmera em terceira pessoa (sobre o ombro) e primeira pessoa (CameraRig.ts).
    /// yaw = 0 olha para o norte (−Z); pitch > 0 olha para cima.
    /// </summary>
    public class CameraRig
    {
        const float ALTURA_OLHO = 1.62f;
        const float ALTURA_PIVO = 1.55f;

        public float sensibilidade = 0.0025f;
        public float distancia = 5.5f;
        float distAtual = 5.5f;
        public float atrasoAssistencia = 1.2f;
        public bool primeiraPessoa;
        public float yaw;
        public float pitch = 0.12f;

        public readonly Camera camera;
        float idleTime;

        public CameraRig(Camera camera)
        {
            this.camera = camera;
        }

        public void AplicarMouse(float dx, float dy)
        {
            if (dx == 0f && dy == 0f) return;
            idleTime = 0f;
            yaw -= dx * sensibilidade;
            pitch -= dy * sensibilidade;
            LimitarPitch();
        }

        public void Zoom(float steps)
        {
            distancia = Mathf.Clamp(distancia + steps * 0.6f, 2.5f, 10f);
        }

        public void AlternarModo()
        {
            primeiraPessoa = !primeiraPessoa;
            LimitarPitch();
        }

        /// <summary>Direção horizontal "para frente" da câmera (Three: (−sin, 0, −cos) → X espelhado).</summary>
        public Vector3 Frente() => new Vector3(Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw));
        public Vector3 Direita() => new Vector3(-Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));

        public void Update(float dt, Vector3 feet, Vector3? focus)
        {
            idleTime += dt;
            if (focus.HasValue && idleTime > atrasoAssistencia)
            {
                float eyeY = feet.y + ALTURA_OLHO;
                float dx = focus.Value.x - feet.x;
                float dz = focus.Value.z - feet.z;
                float targetYaw = Mathf.Atan2(dx, -dz);
                float elevation = Mathf.Atan2(focus.Value.y - eyeY, Mathf.Sqrt(dx * dx + dz * dz));
                float k = 1f - Mathf.Exp(-2.5f * dt);
                yaw += Tri.Wrap(targetYaw - yaw) * k;
                pitch += (elevation * 0.75f - pitch) * k;
                LimitarPitch();
            }

            float cp = Mathf.Cos(pitch);
            var look = new Vector3(Mathf.Sin(yaw) * cp, Mathf.Sin(pitch), -Mathf.Cos(yaw) * cp);

            if (primeiraPessoa)
            {
                camera.transform.position = feet + Vector3.up * ALTURA_OLHO;
                camera.transform.rotation = Quaternion.LookRotation(look, Vector3.up);
                return;
            }

            // pivô sobre o ombro: o deslocamento lateral encurta se houver parede ao lado
            var cabeca = new Vector3(feet.x, feet.y + ALTURA_PIVO, feet.z);
            var lado = Direita();
            float ombro = 0.55f;
            if (PipaVerse.GTA4.ColisaoCamera.SphereCast(cabeca, 0.22f, lado, out var hl, ombro, Tri.MascaraCamera, QueryTriggerInteraction.Ignore))
                ombro = Mathf.Max(0f, hl.distance - 0.04f);
            var pivot = cabeca + lado * ombro;
            float elev = Mathf.Clamp(-pitch * 0.9f + 0.2f, -0.22f, 1.1f);
            float back = Mathf.Cos(elev) * distancia;
            var desired = new Vector3(pivot.x - Mathf.Sin(yaw) * back, pivot.y + Mathf.Sin(elev) * distancia, pivot.z + Mathf.Cos(yaw) * back);

            var dir = desired - pivot;
            float len = dir.magnitude;
            dir /= len;
            float d = len;
            // a câmera nunca atravessa parede: esfera do tamanho do plano próximo, sem distância mínima
            if (PipaVerse.GTA4.ColisaoCamera.SphereCast(pivot, 0.22f, dir, out var hit, len, Tri.MascaraCamera, QueryTriggerInteraction.Ignore))
                d = Mathf.Max(0.02f, hit.distance - 0.04f);
            // suaviza só a volta (aproximar é imediato, afastar é gradual)
            if (d > distAtual) d = Mathf.Lerp(distAtual, d, 1f - Mathf.Exp(-6f * dt));
            distAtual = d;
            var pos = pivot + dir * d;
            // o jogador sempre visível: se uma quina fica entre a cabeça e a câmera, a câmera chega mais perto
            var vis = pos - cabeca;
            float lv = vis.magnitude;
            if (lv > 0.05f && PipaVerse.GTA4.ColisaoCamera.SphereCast(cabeca, 0.12f, vis / lv, out var hv, lv, Tri.MascaraCamera, QueryTriggerInteraction.Ignore))
                pos = cabeca + vis / lv * Mathf.Max(0.02f, hv.distance - 0.04f);
            // 18/10/2026: mergulhando, a câmera fica embaixo d'água (antes subia para fora ao olhar para baixo)
            pos = EmbaixoDagua.LimitarCamera(pivot, pos);
            camera.transform.position = pos;
            camera.transform.rotation = Quaternion.LookRotation((pivot + look * 10f) - camera.transform.position, Vector3.up);
        }

        void LimitarPitch()
        {
            float min = primeiraPessoa ? -1.4f : -0.75f;
            float max = primeiraPessoa ? 1.45f : 1.2f;
            pitch = Mathf.Clamp(pitch, min, max);
        }
    }
}
