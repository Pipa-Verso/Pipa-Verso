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
            // T01 26/11/2026: chão/obstáculo do skate = máscara do ChaoMundo (cenário SEM a camada 13 do corpo físico CorpoAtivo). Com a máscara crua do Tri os raios acertavam os pés do próprio jogador em cima do shape (raiz "CorpoAtivo_<nome>", fora do filtro de Jogador) e a remada ficava em loop sem sair do lugar.
            int k = Physics.RaycastNonAlloc(p + n * acima, -n, hits, alcance, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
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
            int k = Physics.RaycastNonAlloc(q + Vector3.up * 0.6f, Vector3.down, hits, 1.6f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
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

        /// <summary>01/12/2026 (bug do meio-fio): face inclinada mínima (m, de altura OU de comprimento) para ser rampa de transição.</summary>
        public const float RAMPA_MINIMA = 0.3f;
        /// <summary>
        /// 01/12/2026 (bug do meio-fio, vídeo do Eduardo: o skate encosta no meio-fio e segue ANDANDO AO LONGO da borda): há rampa de
        /// verdade perto de p na direção dir — um trecho contínuo de chão inclinado (normal.y abaixo de <paramref name="ny"/>, sondado na
        /// vertical a cada 10 cm, de <paramref name="atras"/> m atrás até <paramref name="alcance"/> m à frente) com pelo menos
        /// <paramref name="minimo"/> m de comprimento ou de altura? Antes o shape inclinado por uma roda no meio-fio (ou o chanfro de
        /// 10 cm da quina) bastava para entrar no modo rampa, que puxa o rumo para "morro abaixo" e alinhava o skate com a borda.
        /// </summary>
        public static bool RampaDeVerdade(Vector3 p, Vector3 dir, float minimo = RAMPA_MINIMA, float ny = 0.97f, float atras = 0.6f, float alcance = 2.0f)
        {
            dir.y = 0f; if (dir.sqrMagnitude < 1e-6f) return false; dir.Normalize();
            const float PASSO = 0.1f;
            int nTrecho = 0; float yMin = 0f, yMax = 0f;
            for (float x = -atras; x <= alcance + 1e-4f; x += PASSO)
            {
                bool inclinado = ChaoVertical(p + dir * x, out var pt, out var n) && n.y < ny;
                if (!inclinado) { nTrecho = 0; continue; }
                if (nTrecho == 0) { yMin = yMax = pt.y; }
                nTrecho++; yMin = Mathf.Min(yMin, pt.y); yMax = Mathf.Max(yMax, pt.y);
                if ((nTrecho - 1) * PASSO >= minimo - 1e-4f || yMax - yMin >= minimo) return true;   // extensão entre a 1ª e a última amostra
            }
            return false;
        }

        /// <summary>Empurra o centro de uma roda (raio r) para fora da malha: leque de raios no plano da roda (frente f, cima up);
        /// o mais curto que r manda sair o que falta. Numa rampa de facetas a roda toca duas faces na quina e não entra em nenhuma.</summary>
        /// <summary>P01 V6: as duas rodas (centro = origem + up·r + frente·z) fora da malha; devolve a origem empurrada pelo que a roda
        /// mais funda precisa (até 3 passadas). Usado depois do Assentar, na entrada do vert e em cada quadro do vert.</summary>
        public static Vector3 TirarRodasDaMalha(Vector3 origem, Quaternion rot, float zTras, float zFrente, float r, float baixoTabua = -1f)
        {
            var f = rot * Vector3.forward; var up = rot * Vector3.up;
            for (int it = 0; it < 3; it++)
            {
                var cT = origem + up * r + f * zTras; var cT2 = cT; Afastar(ref cT2, f, up, r + 0.002f);
                var cF = origem + up * r + f * zFrente; var cF2 = cF; Afastar(ref cF2, f, up, r + 0.002f);
                var desl = (cT2 - cT).sqrMagnitude >= (cF2 - cF).sqrMagnitude ? cT2 - cT : cF2 - cF;
                if (desl.sqrMagnitude < 1e-8f) break;
                origem += desl;
            }
            if (baixoTabua > 0f)                                                                // P01 skate/bowl: baixo do shape varrido EXATO (BoxCast por trecho: tail, meio, nose)
            {
                for (int pas = 0; pas < 4; pas++)
                {
                    float sobe = 0f;
                    for (int s = 0; s < 3; s++)
                    {
                        float za = s == 0 ? zTras - 0.2f : s == 1 ? zTras - 0.05f : zFrente + 0.05f, zb = s == 0 ? zTras - 0.05f : s == 1 ? zFrente + 0.05f : zFrente + 0.2f;
                        var pa = origem + f * za + up * (baixoTabua + (s == 0 ? 0.15f * 0.364f : 0f));
                        var pb = origem + f * zb + up * (baixoTabua + (s == 2 ? 0.15f * 0.364f : 0f));
                        var dir = pb - pa; float len = dir.magnitude; if (len < 1e-4f) continue; dir /= len;
                        var upT = Vector3.ProjectOnPlane(up, dir); if (upT.sqrMagnitude < 1e-8f) continue; var rotT = Quaternion.LookRotation(dir, upT.normalized);
                        int m = Physics.BoxCastNonAlloc((pa + pb) * 0.5f + up * 0.25f, new Vector3(0.08f, 0.001f, len * 0.5f), -up, hits, rotT, 0.25f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
                        for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider) || h.distance <= 0f) continue; sobe = Mathf.Max(sobe, 0.25f - h.distance); }
                    }
                    if (sobe <= 0.0005f) break;
                    origem += up * (sobe + 0.0005f);
                }
            }
            return origem;
        }

        static void Afastar(ref Vector3 c, Vector3 f, Vector3 up, float r)
        {
            for (int it = 0; it < 4; it++)
            {
                float pior = 0f; Vector3 dp = Vector3.zero;
                for (int k = -12; k <= 12; k++)
                {
                    float th = k * 7.5f * Mathf.Deg2Rad; var d = (-up * Mathf.Cos(th) + f * Mathf.Sin(th)).normalized;
                    int m = Physics.RaycastNonAlloc(c, d, hits, r, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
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
        public static void Assentar(Vector3 p, Vector3 t, Vector3 n, float zTras, float zFrente, float r, out Vector3 origem, out Quaternion rot, float baixoTabua = -1f, bool apoioDeck = false)
        {
            origem = p; rot = Quaternion.LookRotation(t, n);
            Vector3 f = t, up = n, baseP = p;
            for (int passada = 0; passada < 2; passada++)
            {
                var qb = baseP + f * zTras; var qf = baseP + f * zFrente;
                if (!Sondar(qb + up * r, up, out var pb, out var nb, 0.5f, 1.4f) || Vector3.Angle(nb, up) > NORMAL_MAX || (pb - qb).magnitude > 0.35f)
                {   // i10 29/11: entrando no bowl pela borda (apoioDeck), a roda de trás apoia no deck atrás da quina
                    if (!(apoioDeck && ApoioNoDeck(qb, up, r, zFrente - zTras, out pb, out nb))) { pb = qb; nb = up; }
                }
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
                // P01 skate/bowl (S3): baixo do shape varrido EXATO (BoxCast por trecho: tail, meio, nose) — a quina do lábio/coping não cai entre raios
                for (int pas = 0; pas < 4; pas++)
                {
                    float sobe = 0f;
                    for (int s = 0; s < 3; s++)
                    {
                        float za = s == 0 ? zTras - 0.2f : s == 1 ? zTras - 0.05f : zFrente + 0.05f, zb = s == 0 ? zTras - 0.05f : s == 1 ? zFrente + 0.05f : zFrente + 0.2f;
                        var pa = baseP + f * za + up * (baixoTabua + (s == 0 ? 0.15f * 0.364f : 0f));
                        var pb = baseP + f * zb + up * (baixoTabua + (s == 2 ? 0.15f * 0.364f : 0f));
                        var dir = pb - pa; float len = dir.magnitude; if (len < 1e-4f) continue; dir /= len;
                        var upT = Vector3.ProjectOnPlane(up, dir); if (upT.sqrMagnitude < 1e-8f) continue; var rotT = Quaternion.LookRotation(dir, upT.normalized);
                        int m = Physics.BoxCastNonAlloc((pa + pb) * 0.5f + up * 0.25f, new Vector3(0.08f, 0.001f, len * 0.5f), -up, hits, rotT, 0.25f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
                        for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider) || h.distance <= 0f) continue; sobe = Mathf.Max(sobe, 0.25f - h.distance); }
                    }
                    if (sobe <= 0.0005f) break;
                    baseP += up * (sobe + 0.001f);
                }
            }
            origem = baseP; rot = Quaternion.LookRotation(f, up);
        }

        /// <summary>Folga (m) da roda de centro c e raio r até a malha, no plano (frente f, cima up); negativa = dentro; 1 = nada perto.</summary>
        /// <summary>P01 23/11: folga (m) de uma roda até a malha (negativa = dentro), para a bike no chão.</summary>
        public static float FolgaRoda(Vector3 c, Vector3 f, Vector3 up, float r) => Folga(c, f, up, r);

        static float Folga(Vector3 c, Vector3 f, Vector3 up, float r)
        {
            float menor = 1f + r;
            for (int k = -12; k <= 12; k++)
            {
                float th = k * 7.5f * Mathf.Deg2Rad; var d = (-up * Mathf.Cos(th) + f * Mathf.Sin(th)).normalized;
                int m = Physics.RaycastNonAlloc(c, d, hits, r + 0.06f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider)) continue; menor = Mathf.Min(menor, h.distance); }
            }
            return menor - r;
        }

        /// <summary>i10 29/11/2026: face de onde a quina é conferida (normal.y acima disto = rampa inclinada, não vertical) e face que
        /// conta como "em pé" (normal.y abaixo disto: o coping, o beiral embaixo dele, o muro).</summary>
        public const float QUINA_NY_RAMPA = 0.2f, QUINA_NY_FACE = 0.05f;
        /// <summary>i10 29/11/2026: o último <see cref="Passo"/> desceu pela borda em pé do bowl (<see cref="QuinaParaDentro"/>).</summary>
        public static bool UltimoPassoBorda { get; private set; }

        /// <summary>
        /// i10 29/11/2026 — entrar no bowl pela borda (drop-in): saindo do deck (normal quase em pé para cima) e com transição de verdade
        /// logo à frente (chão de 0,25 ≤ normal.y &lt; ENTRA_NY descendo no rumo, até 1 m adiante), acha a parede logo abaixo da quina com
        /// raios horizontais de volta para a borda (a cada 4 cm, de 2 a 62 cm abaixo). Se uma face de rampa (normal.y ≥ 0,25) aparece
        /// até 0,3 m abaixo, é ela (quarter); senão é a primeira face em pé (coping/muro de 10 cm do bowl). O rumo vira para baixo na
        /// face o quanto ia contra ela; a parte de lado fica.
        /// </summary>
        static bool QuinaParaDentro(Vector3 p, Vector3 n, Vector3 t, float v, float dt, out Vector3 pW, out Vector3 nW, out Vector3 tW)
        {
            pW = p; nW = n; tW = t;
            if (n.y < 0.9f) return false;                                                       // só do deck/chão quase plano
            var th = t; th.y = 0f; if (th.sqrMagnitude < 1e-4f) return false; th.Normalize();
            bool transicao = false;
            for (float x = 0.25f; x <= 1.0f + 1e-4f && !transicao; x += 0.25f)
            {
                int k = Physics.RaycastNonAlloc(p + th * x + Vector3.up * 0.3f, Vector3.down, hits, 3f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
                float alto = float.MinValue; Vector3 nc = Vector3.up;
                for (int i = 0; i < k; i++) { var h = hits[i]; if (Ignorar(h.collider) || h.distance <= 0f) continue; if (h.point.y > alto) { alto = h.point.y; nc = h.normal; } }
                if (alto > float.MinValue && nc.y >= 0.25f && nc.y < ENTRA_NY && Vector3.Dot(nc, th) > 0.05f) transicao = true;
            }
            if (!transicao) return false;                                                       // muro do fundo do deck, degrau: não é entrada de rampa
            float alcance = 0.35f + v * dt; bool achou = false; Vector3 pP = p, nP = n;
            for (float h = 0.02f; h <= 0.62f + 1e-4f; h += 0.04f)
            {
                var o = p + th * (alcance + 0.3f) - Vector3.up * h;
                int k = Physics.RaycastNonAlloc(o, -th, hits, alcance + 0.4f, ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
                float melhor = float.MaxValue; RaycastHit hb = default; bool ok = false;
                for (int i = 0; i < k; i++) { var hh = hits[i]; if (Ignorar(hh.collider) || hh.distance <= 0f) continue; if (hh.distance < melhor) { melhor = hh.distance; hb = hh; ok = true; } }
                if (!ok) continue;
                if (Vector3.Dot(hb.normal, th) < 0.25f || hb.normal.y < -0.2f) { if (!achou) return false; break; }   // o 1º sólido não é a parede da transição
                if (hb.normal.y >= 0.25f) { pP = hb.point; nP = hb.normal; achou = true; break; }    // face de rampa logo abaixo: é ela
                if (!achou) { pP = hb.point; nP = hb.normal; achou = true; }                          // 1ª face em pé (coping/muro)
                if (h > 0.3f) break;
            }
            if (!achou) return false;
            var lat = t - nP * Vector3.Dot(t, nP);
            var desce = Vector3.ProjectOnPlane(Vector3.down, nP);
            var t2 = lat + (desce.sqrMagnitude > 1e-6f ? desce.normalized : Vector3.zero) * Mathf.Max(0f, Vector3.Dot(t, nP));
            if (t2.sqrMagnitude < 1e-6f) return false;
            pW = pP; nW = nP; tW = t2.normalized;
            return true;
        }

        /// <summary>i10 29/11/2026: entrando no bowl pela borda, a roda de trás ainda está no deck ATRÁS da face em pé (a sonda pela
        /// normal da face, horizontal, passa por cima dele): procura o deck na vertical, um raio de roda para trás da face.</summary>
        static bool ApoioNoDeck(Vector3 qb, Vector3 up, float r, float L, out Vector3 pb, out Vector3 nb)
        {
            pb = qb; nb = up;
            if (up.y > 0.5f) return false;
            var atras = up; atras.y = 0f; if (atras.sqrMagnitude < 1e-4f) return false; atras = -atras.normalized;
            if (!Sondar(qb + atras * r + Vector3.up * r, Vector3.up, out var p2, out var n2, 0.5f, 1.4f) || n2.y < 0.9f || (p2 - qb).magnitude > L) return false;
            pb = p2; nb = n2; return true;
        }

        /// <summary>
        /// Um passo na superfície. p = ponto da superfície sob a origem, n = normal, t = rumo (unitário, no plano), v ≥ 0 (m/s).
        /// Gravidade ao longo da superfície, atrito de rolamento (·g) e de ar (·v²), giro (rad/s, + = direita) da componente de
        /// lado da gravidade e de giroExtra (guidão/trucks). Se a velocidade inverteu (parou no alto e voltou), t e v são virados e
        /// inverteu = true. Devolve 0 = seguiu na superfície, 1 = saiu subindo pelo lábio (vert), 2 = perdeu a superfície (beirada).
        /// </summary>
        public static int Passo(ref Vector3 p, ref Vector3 n, ref Vector3 t, ref float v, float g, float atrito, float arrasto, float giroExtra, float dt, out bool inverteu, bool quinaBike = false)
        {
            inverteu = false; UltimoPassoBorda = false;
            var gp = Vector3.down * g; var ap = gp - n * Vector3.Dot(gp, n);
            v += Vector3.Dot(ap, t) * dt;
            v = Mathf.MoveTowards(v, 0f, atrito * g * dt);
            v -= arrasto * v * Mathf.Abs(v) * dt;
            if (v < 0f) { v = -v; t = -t; inverteu = true; }
            var lado = Vector3.Cross(n, t);
            float giro = Vector3.Dot(ap, lado) / Mathf.Max(v, 1.5f) + giroExtra;
            t = (Quaternion.AngleAxis(giro * dt * Mathf.Rad2Deg, n) * t).normalized;
            var alvo = p + t * v * dt;
            bool segue = Sondar(alvo, n, out var p1, out var n1) && Vector3.Angle(n1, n) <= NORMAL_MAX && (p1 - alvo).magnitude <= 0.3f + v * dt;
            // i10 29/11/2026 (bike): saindo de uma face que NÃO é vertical (topo do quarter, 67°: normal.y 0,39), a face em pé do coping
            // (normal.y 0: a 23° da face, dentro dos 50° de NORMAL_MAX) era aceita como "continuação da rampa": a bike passava para a
            // face de 7 cm do coping (deitada, de lado: normal horizontal), andava ao longo dela e o vert saía com essa normal (o
            // personagem "deitado na quina"). Face em pé depois de face inclinada = a quina, não a rampa.
            if (segue && quinaBike && n.y > QUINA_NY_RAMPA && n1.y < QUINA_NY_FACE) segue = false;
            if (!segue)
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
                // i10 29/11/2026 (bike, vídeo 35–45 s): borda do BOWL. Ali a transição termina em 10 cm em pé + coping (normal.y < 0,25
                // até 0,6 m abaixo da borda) e o raio vertical acima não acha "rampa a até 0,35 m": voltava 2 sem mover e o Pedalar
                // entrava de novo na rampa no quadro seguinte — a bike ficava parada na borda, de frente para dentro.
                if (quinaBike && t.y <= 0.1f && v <= ROLL_IN_VMAX && QuinaParaDentro(p, n, t, v, dt, out var pW, out var nW, out var tW))
                { p = pW; n = nW; t = tW; UltimoPassoBorda = true; return 0; }
                return t.y > LIP_TY ? 1 : 2;
            }
            var t1 = Vector3.ProjectOnPlane(t, n1); if (t1.sqrMagnitude > 1e-6f) t = t1.normalized;
            p = p1; n = n1;
            return 0;
        }
    }
}
