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
        public const float ENTRA_NY = 0.9f, SAI_NY = 0.9995f;
        /// <summary>Já no pé da rampa (chão a mais de ~3,6°) entra se há rampa de verdade (&gt; ~26°) logo à frente: a parte baixa da
        /// curva também vai colada (a leitura vertical antiga deixava as rodas 2–14 cm fora da malha ali).</summary>
        public const float ENTRA_PE_NY = 0.998f;
        /// <summary>Saiu da superfície subindo com a tangente mais em pé que isto (y) = passou do lábio: sobe reto (vert).</summary>
        public const float LIP_TY = 0.35f;
        /// <summary>P01 23/11: até esta velocidade (m/s) o veículo acompanha uma borda convexa que desce para uma rampa (drop-in).</summary>
        public const float ROLL_IN_VMAX = 7.5f;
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

        /// <summary>Altura (m) acima do lábio em que o corpo já está todo em pé no vert.</summary>
        public const float VERT_EM_PE = 0.6f;
        /// <summary>Rotação no vert: frente = rumo girado giroGraus em volta da normal do lábio; o "cima" vai da normal do lábio
        /// (rente ao lábio) à vertical do mundo (a VERT_EM_PE m acima), suave. Perto do lábio nada gira (nada entra no deck).</summary>
        public static Quaternion RotVert(Vector3 rumo, Vector3 nLip, float giroGraus, float altura)
        {
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(altura / VERT_EM_PE));
            var up = Vector3.Slerp(nLip, Vector3.up, w).normalized;
            var fw = Vector3.ProjectOnPlane(Quaternion.AngleAxis(giroGraus, nLip) * rumo, up);
            if (fw.sqrMagnitude < 1e-6f) fw = Vector3.ProjectOnPlane(rumo, up);
            if (fw.sqrMagnitude < 1e-6f) fw = Vector3.Cross(up, Vector3.right);
            return Quaternion.LookRotation(fw.normalized, up);
        }

        /// <summary>Há chão mais inclinado que ny (normal.y abaixo) na vertical de algum ponto até 'alcance' m à frente (a cada 0,25 m)?</summary>
        public static bool RampaAFrente(Vector3 p, Vector3 dir, float alcance, float ny)
        {
            dir.y = 0f; if (dir.sqrMagnitude < 1e-6f) return false; dir.Normalize();
            for (float x = 0.25f; x <= alcance + 1e-4f; x += 0.25f)
                if (ChaoVertical(p + dir * x, out _, out var n) && n.y < ny) return true;
            return false;
        }

        /// <summary>Empurra o centro de uma roda (raio r) para fora da malha: leque de raios no plano da roda (frente f, cima up);
        /// o mais curto que r manda sair o que falta. Numa rampa de facetas a roda toca duas faces na quina e não entra em nenhuma.</summary>
        /// <summary>P01 V6: as duas rodas (centro = origem + up·r + frente·z) fora da malha; devolve a origem empurrada pelo que a roda
        /// mais funda precisa (até 3 passadas). Usado depois do Assentar, na entrada do vert e em cada quadro do vert.</summary>
        public static Vector3 TirarRodasDaMalha(Vector3 origem, Quaternion rot, float zTras, float zFrente, float r, float baixoTabua = -1f)
        {
            var f = rot * Vector3.forward; var up = rot * Vector3.up;
            for (int it = 0; it < 6; it++)                                                      // P01 V8: 6 passadas, leque plano + 26 direções no espaço
            {
                var cT = origem + up * r + f * zTras; var cT2 = cT; Afastar(ref cT2, f, up, r + 0.002f); Afastar3D(ref cT2, r + 0.002f);
                var cF = origem + up * r + f * zFrente; var cF2 = cF; Afastar(ref cF2, f, up, r + 0.002f); Afastar3D(ref cF2, r + 0.002f);
                var desl = (cT2 - cT).sqrMagnitude >= (cF2 - cF).sqrMagnitude ? cT2 - cT : cF2 - cF;
                if (desl.sqrMagnitude < 1e-8f) break;
                origem += desl;
            }
            if (baixoTabua > 0f)                                                                // P01 V8e: baixo do shape varrido EXATO (BoxCast por trecho) — a quina do coping não cai entre amostras
            {
                for (int pas = 0; pas < 4; pas++)
                {
                    float sobe = 0f;
                    for (int s = 0; s < 3; s++)                                                     // tail (com kick), meio reto, nose (com kick)
                    {
                        float za = s == 0 ? zTras - 0.2f : s == 1 ? zTras - 0.05f : zFrente + 0.05f, zb = s == 0 ? zTras - 0.05f : s == 1 ? zFrente + 0.05f : zFrente + 0.2f;
                        var pa = origem + f * za + up * (baixoTabua + (s == 0 ? 0.15f * 0.364f : 0f));
                        var pb = origem + f * zb + up * (baixoTabua + (s == 2 ? 0.15f * 0.364f : 0f));
                        var dir = pb - pa; float len = dir.magnitude; if (len < 1e-4f) continue; dir /= len;
                        var upT = Vector3.ProjectOnPlane(up, dir); if (upT.sqrMagnitude < 1e-8f) continue; var rotT = Quaternion.LookRotation(dir, upT.normalized);
                        int m = Physics.BoxCastNonAlloc((pa + pb) * 0.5f + up * 0.25f, new Vector3(0.08f, 0.001f, len * 0.5f), -up, hits, rotT, 0.25f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                        for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider) || h.distance <= 0f) continue; sobe = Mathf.Max(sobe, 0.25f - h.distance); }
                    }
                    if (sobe <= 0.0005f) break;
                    origem += up * (sobe + 0.0005f);
                }
            }
            return origem;
        }

        static readonly Vector3[] DIR3D = MontarDir3D();
        static Vector3[] MontarDir3D() { var l = new System.Collections.Generic.List<Vector3>(); for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) if (x != 0 || y != 0 || z != 0) l.Add(new Vector3(x, y, z).normalized); return l.ToArray(); }
        /// <summary>P01 V8: tira o centro c da malha procurando em 26 direções no espaço (malha fora do plano da roda: bike rolada no vert).</summary>
        static void Afastar3D(ref Vector3 c, float r)
        {
            for (int it = 0; it < 4; it++)
            {
                float pior = 0f; Vector3 dp = Vector3.zero;
                foreach (var d in DIR3D)
                {
                    int m = Physics.RaycastNonAlloc(c, d, hits, r, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider)) continue; if (r - h.distance > pior) { pior = r - h.distance; dp = d; } }
                }
                if (pior <= 0.0003f) break;
                c -= dp * (pior + 0.0005f);
            }
        }

        static void Afastar(ref Vector3 c, Vector3 f, Vector3 up, float r)
        {
            for (int it = 0; it < 4; it++)
            {
                float pior = 0f; Vector3 dp = Vector3.zero; float t0 = float.MaxValue, th0 = 0f;
                for (int k = -12; k <= 12; k++)
                {
                    float th = k * 7.5f * Mathf.Deg2Rad; var d = (-up * Mathf.Cos(th) + f * Mathf.Sin(th)).normalized;
                    int m = Physics.RaycastNonAlloc(c, d, hits, r + 0.1f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);   // P01 V8d: alcance r + 10 cm acha a direção da quina
                    for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider)) continue; if (h.distance < t0) { t0 = h.distance; th0 = th; } if (r - h.distance > pior) { pior = r - h.distance; dp = d; } }
                }
                if (t0 < r + 0.1f)                                                                  // P01 V8d: quina convexa (coping): refina ±7,5° de 0,5° em volta da mais perto
                    for (int k = -15; k <= 15; k++)
                    {
                        float th = th0 + k * 0.5f * Mathf.Deg2Rad; var d = (-up * Mathf.Cos(th) + f * Mathf.Sin(th)).normalized;
                        int m = Physics.RaycastNonAlloc(c, d, hits, r, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                        for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider)) continue; if (r - h.distance > pior) { pior = r - h.distance; dp = d; } }
                    }
                if (pior <= 0.0003f) break;
                c -= dp * (pior + 0.0005f);
            }
        }

        /// <summary>
        /// Assenta um veículo de dois eixos (roda de trás em zTras, da frente em zFrente, metros ao longo da frente a partir da
        /// origem; raio r) na superfície perto de p (ponto da superfície sob a origem), rumo t, normal n. Cada roda é sondada pela
        /// normal e o centro dela fica a r da malha; duas passadas (a segunda sonda onde as rodas ficaram). Devolve o ponto do
        /// plano de baixo das rodas sob a origem e a rotação (frente = da roda de trás para a da frente).
        /// </summary>
        public static void Assentar(Vector3 p, Vector3 t, Vector3 n, float zTras, float zFrente, float r, out Vector3 origem, out Quaternion rot, float baixoTabua = -1f)
        {
            origem = p; rot = Quaternion.LookRotation(t, n);
            Vector3 f = t, up = n, baseP = p;
            for (int passada = 0; passada < 2; passada++)
            {
                var qb = baseP + f * zTras; var qf = baseP + f * zFrente;
                if (!Sondar(qb + up * r, up, out var pb, out var nb, 0.5f, 1.4f) || Vector3.Angle(nb, up) > NORMAL_MAX || (pb - qb).magnitude > 0.35f) { pb = qb; nb = up; }
                if (!Sondar(qf + up * r, up, out var pf, out var nf, 0.5f, 1.4f) || Vector3.Angle(nf, up) > NORMAL_MAX || (pf - qf).magnitude > 0.35f) { pf = qf; nf = up; }
                var cb = pb + nb * r; var cf = pf + nf * r;
                Afastar(ref cb, f, up, r);                                                        // roda de trás encostada, nunca dentro
                // roda da frente a EXATAMENTE o entre-eixos da de trás (o veículo é rígido): gira em volta da de trás até encostar
                float L = zFrente - zTras;
                var d = cf - cb; if (d.sqrMagnitude < 1e-6f) d = f; d.Normalize();
                float desceu = 0f;
                for (int it = 0; it < 10; it++)
                {
                    var upP = Vector3.ProjectOnPlane(up, d); if (upP.sqrMagnitude < 1e-6f) break; upP.Normalize();
                    float fo = Folga(cb + d * L, d, upP, r);
                    float ang = fo > 0.05f ? -0.05f / L : -fo / L;                                // dentro → sobe; solta → desce até tocar
                    if (Mathf.Abs(ang) < 0.0003f / L) break;
                    if (ang < 0f && (desceu -= ang) > 0.35f) break;                                  // nada embaixo (passou da borda): no máx. ~20°
                    d = (d * Mathf.Cos(ang) + upP * Mathf.Sin(ang)).normalized;
                }
                cf = cb + d * L;
                { var cf2 = cf; Afastar(ref cf2, d, Vector3.ProjectOnPlane(up, d).normalized, r); if ((cf2 - cf).sqrMagnitude > 1e-8f) { d = (cf2 - cb).normalized; cf = cb + d * L; } }   // P01 V2: a roda da frente também sai da malha
                var u = Vector3.ProjectOnPlane(nb + nf, d); if (u.sqrMagnitude < 1e-6f) u = up; u.Normalize();
                f = d; up = u; baseP = cb - f * zTras - u * r;                                      // modelo: centro da roda de trás = origem + up·r + f·zTras
            }
            // P01 23/11: borda convexa entre os eixos (lábio do bowl, topo da funbox): o shape é rígido e apoia NA quina (como no
            // drop-in de verdade); antes as rodas ficavam dos dois lados e o meio do shape entrava na quina. Sonda o baixo do shape
            // (baixoTabua acima do plano das rodas) em 7 pontos entre os eixos e sobe o veículo o que entrou.
            if (baixoTabua > 0f)
            {
                float L2 = zFrente - zTras, sobe = 0f;
                // P01 23/11: também o nose e o tail (até 20 cm além dos eixos, com o kick de 20° depois de 5 cm além do eixo)
                for (int k = -4; k <= 12; k++)
                {
                    float z = zTras + L2 * k / 8f, alem = Mathf.Max(0f, Mathf.Max(zTras - z, z - zFrente) - 0.05f);
                    var q = baseP + f * z + up * (baixoTabua + alem * 0.364f);
                    int m = Physics.RaycastNonAlloc(q + up * 0.25f, -up, hits, 0.25f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider) || h.distance <= 0f) continue; sobe = Mathf.Max(sobe, 0.25f - h.distance); }
                }
                if (sobe > 0f) baseP += up * (sobe + 0.001f);
            }
            origem = baseP; rot = Quaternion.LookRotation(f, up);
        }

        /// <summary>Folga (m) da roda de centro c e raio r até a malha, no plano (frente f, cima up); negativa = dentro; 1 = nada perto.</summary>
        /// <summary>P01 23/11: folga (m) de uma roda até a malha (negativa = dentro), para a bike no chão.</summary>
        public static float FolgaRoda(Vector3 c, Vector3 f, Vector3 up, float r) => Folga(c, f, up, r);

        static float Folga(Vector3 c, Vector3 f, Vector3 up, float r)
        {
            float menor = 1f + r, th0 = 0f;
            for (int k = -12; k <= 12; k++)
            {
                float th = k * 7.5f * Mathf.Deg2Rad; var d = (-up * Mathf.Cos(th) + f * Mathf.Sin(th)).normalized;
                int m = Physics.RaycastNonAlloc(c, d, hits, r + 0.1f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider)) continue; if (h.distance < menor) { menor = h.distance; th0 = th; } }
            }
            if (menor < r + 0.1f)                                                                   // P01 V8d: a quina convexa exata (±7,5° de 0,5°)
                for (int k = -15; k <= 15; k++)
                {
                    float th = th0 + k * 0.5f * Mathf.Deg2Rad; var d = (-up * Mathf.Cos(th) + f * Mathf.Sin(th)).normalized;
                    int m = Physics.RaycastNonAlloc(c, d, hits, r + 0.1f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider)) continue; menor = Mathf.Min(menor, h.distance); }
                }
            return Mathf.Min(menor, r + 0.06f) - r;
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
            {
                // P01 23/11: borda convexa descendo (a entrada do bowl, o "drop-in"): logo abaixo do alvo, na vertical, há uma rampa
                // que DESCE no rumo (normal virada para a frente, até ~75°) e perto (≤ 0,35 m + v·dt) → a roda acompanha a borda e o
                // skate/bike desce a rampa ganhando velocidade. Antes voava por cima da transição e caía 2 m no fundo do bowl sem
                // ganhar nada (e depois não tinha velocidade para sair). Acima de ROLL_IN_VMAX sai no ar como antes.
                if (t.y <= 0.1f && v <= ROLL_IN_VMAX && ChaoVertical(alvo, out var p2, out var n2) && alvo.y - p2.y <= 0.35f + v * dt
                    && n2.y >= 0.25f && Vector3.Dot(n2, t) > 0.05f)
                {
                    var t2 = Vector3.ProjectOnPlane(t, n2); if (t2.sqrMagnitude > 1e-6f) { p = p2; n = n2; t = t2.normalized; return 0; }
                }
                return t.y > LIP_TY ? 1 : 2;
            }
            var t1 = Vector3.ProjectOnPlane(t, n1); if (t1.sqrMagnitude > 1e-6f) t = t1.normalized;
            p = p1; n = n1;
            return 0;
        }
    }
}
