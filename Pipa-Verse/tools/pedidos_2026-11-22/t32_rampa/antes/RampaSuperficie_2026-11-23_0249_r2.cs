using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// T32 (22/11/2026) — andar colado numa rampa de transição (quarter pipe, half-pipe, bank íngreme), para o
    /// <see cref="Skate"/> e o <see cref="Pedalar"/>. Eduardo: "não dá pra andar direito na rampa da pista nem de skate e nem
    /// de bike ... ele deveria, quando vir na rampa, subir a rampa e descer na mesma rampa".
    /// Antes os dois liam o chão por raios VERTICAIS e se moviam com o CharacterController em pé: na curva da rampa a cápsula
    /// batia como numa parede (slopeLimit 50°, normal.y &lt; 0,6 = parede no skate) e, acima de ~45°, as rodas do skate "saíam do
    /// chão" (o curso de 5 cm é medido na vertical). Aqui a superfície é sondada pela NORMAL dela, a velocidade é um escalar ao
    /// longo da tangente (a gravidade freia subindo e acelera descendo, a componente de lado curva o rumo para baixo) e as
    /// rodas de trás e da frente são assentadas na malha (centro de cada roda a um raio da superfície).
    /// </summary>
    public static class RampaSuperficie
    {
        /// <summary>Entra no modo rampa com o chão a mais de ~26° (normal.y abaixo disto) e volta à física de sempre abaixo
        /// de ~18° (normal.y acima de SAI_NY).</summary>
        public const float ENTRA_NY = 0.9f, SAI_NY = 0.95f;
        /// <summary>Saiu da superfície subindo com a tangente mais em pé que isto (y) = passou do lábio: sobe reto (vert).</summary>
        public const float LIP_TY = 0.35f;
        /// <summary>De um quadro para o outro a normal da superfície não vira mais que isto (graus); mais = outra coisa (guarda-corpo,
        /// deck atrás do lábio), não a rampa.</summary>
        public const float NORMAL_MAX = 50f;
        static readonly RaycastHit[] hits = new RaycastHit[16];

        static bool Ignorar(Collider c) => c == null || c.GetComponentInParent<Skateboard>() != null || c.GetComponentInParent<Bicicleta>() != null || c.GetComponentInParent<Jogador>() != null;

        /// <summary>Superfície mais perto ao longo de −n, a partir de p + n·acima (alcance em m). Só faces viradas para n.</summary>
        public static bool Sondar(Vector3 p, Vector3 n, out Vector3 ponto, out Vector3 normal, float acima = 0.5f, float alcance = 1.2f)
        {
            ponto = p; normal = n;
            int k = Physics.RaycastNonAlloc(p + n * acima, -n, hits, alcance, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            float melhor = float.MaxValue; bool ok = false;
            for (int i = 0; i < k; i++)
            {
                var h = hits[i];
                if (Ignorar(h.collider) || h.distance <= 0f || Vector3.Dot(h.normal, n) < 0.2f) continue;
                if (h.distance < melhor) { melhor = h.distance; ponto = h.point; normal = h.normal; ok = true; }
            }
            return ok;
        }

        /// <summary>Chão embaixo de q na vertical (de 0,6 m acima a 1 m abaixo): o mais alto.</summary>
        public static bool ChaoVertical(Vector3 q, out Vector3 ponto, out Vector3 normal)
        {
            ponto = q; normal = Vector3.up;
            int k = Physics.RaycastNonAlloc(q + Vector3.up * 0.6f, Vector3.down, hits, 1.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            float melhor = float.MinValue; bool ok = false;
            for (int i = 0; i < k; i++)
            {
                var h = hits[i];
                if (Ignorar(h.collider) || h.distance <= 0f) continue;
                if (h.point.y > melhor) { melhor = h.point.y; ponto = h.point; normal = h.normal; ok = true; }
            }
            return ok;
        }

        /// <summary>
        /// Assenta um veículo de dois eixos (roda de trás em zTras, da frente em zFrente, metros ao longo da frente a partir da
        /// origem; raio r) na superfície perto de p (ponto da superfície sob a origem), rumo t, normal n. Cada roda é sondada pela
        /// normal e o centro dela fica a r da malha; duas passadas (a segunda sonda onde as rodas ficaram). Devolve o ponto do
        /// plano de baixo das rodas sob a origem e a rotação (frente = da roda de trás para a da frente).
        /// </summary>
        public static void Assentar(Vector3 p, Vector3 t, Vector3 n, float zTras, float zFrente, float r, out Vector3 origem, out Quaternion rot)
        {
            origem = p; rot = Quaternion.LookRotation(t, n);
            Vector3 f = t, up = n, baseP = p;
            for (int passada = 0; passada < 2; passada++)
            {
                var qb = baseP + f * zTras; var qf = baseP + f * zFrente;
                if (!Sondar(qb + up * r, up, out var pb, out var nb, 0.5f, 1.4f) || Vector3.Angle(nb, up) > NORMAL_MAX || (pb - qb).magnitude > 0.35f) { pb = qb; nb = up; }
                if (!Sondar(qf + up * r, up, out var pf, out var nf, 0.5f, 1.4f) || Vector3.Angle(nf, up) > NORMAL_MAX || (pf - qf).magnitude > 0.35f) { pf = qf; nf = up; }
                var cb = pb + nb * r; var cf = pf + nf * r;
                var d = cf - cb; if (d.sqrMagnitude < 1e-6f) d = f; d.Normalize();
                var u = Vector3.ProjectOnPlane(nb + nf, d); if (u.sqrMagnitude < 1e-6f) u = up; u.Normalize();
                float a = -zTras / Mathf.Max(1e-4f, zFrente - zTras);
                f = d; up = u; baseP = Vector3.Lerp(cb, cf, a) - u * r;
            }
            origem = baseP; rot = Quaternion.LookRotation(f, up);
        }

        /// <summary>
        /// Um passo na superfície. p = ponto da superfície sob a origem, n = normal, t = rumo (unitário, no plano), v ≥ 0 (m/s).
        /// Gravidade ao longo da superfície, atrito de rolamento (·g) e de ar (·v²), giro (rad/s, + = direita) da componente de
        /// lado da gravidade e de giroExtra (guidão/trucks). Se a velocidade inverteu (parou no alto e voltou), t e v são virados e
        /// inverteu = true. Devolve 0 = seguiu na superfície, 1 = saiu subindo pelo lábio (vert), 2 = perdeu a superfície (beirada).
        /// </summary>
        public static int Passo(ref Vector3 p, ref Vector3 n, ref Vector3 t, ref float v, float g, float atrito, float arrasto, float giroExtra, float dt, out bool inverteu)
        {
            inverteu = false;
            var gp = Vector3.down * g; var ap = gp - n * Vector3.Dot(gp, n);
            v += Vector3.Dot(ap, t) * dt;
            v = Mathf.MoveTowards(v, 0f, atrito * g * dt);
            v -= arrasto * v * Mathf.Abs(v) * dt;
            if (v < 0f) { v = -v; t = -t; inverteu = true; }
            var lado = Vector3.Cross(n, t);
            float giro = Vector3.Dot(ap, lado) / Mathf.Max(v, 1.5f) + giroExtra;
            t = (Quaternion.AngleAxis(giro * dt * Mathf.Rad2Deg, n) * t).normalized;
            var alvo = p + t * v * dt;
            if (!Sondar(alvo, n, out var p1, out var n1) || Vector3.Angle(n1, n) > NORMAL_MAX || (p1 - alvo).magnitude > 0.3f + v * dt)
                return t.y > LIP_TY ? 1 : 2;
            var t1 = Vector3.ProjectOnPlane(t, n1); if (t1.sqrMagnitude > 1e-6f) t = t1.normalized;
            p = p1; n = n1;
            return 0;
        }
    }
}
