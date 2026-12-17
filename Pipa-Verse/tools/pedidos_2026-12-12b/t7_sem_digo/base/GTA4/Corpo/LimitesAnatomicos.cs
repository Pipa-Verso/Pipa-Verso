using System;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // LEI DE BIOMECÂNICA no ragdoll ativo (EXE-16: "os limites de junta do ragdoll precisam passar no biomecanica.py").
    // Valores = tabela LIMITES de tools/animacao/biomecanica.py (AAOS/Kapandji) + leis do Eduardo:
    // tornozelo ≤20° p/ cima, ≤35° p/ baixo, inversão ±30°; punho ±80°/±30°; joelho 0…140° só p/ trás; cotovelo 0…145°;
    // torção do antebraço ≤36°. Zero de cada junta = pose T montada a partir da bindpose (pernas retas, braços na horizontal).
    //  flex  = giro em volta do eixo de flexão (+ = flexão: coxa à frente, canela p/ trás, pé p/ baixo, antebraço à frente)
    //  torcao = giro em volta do próprio osso
    //  lateral = inclinação para o lado (abdução, desvio do punho, inclinação da coluna)
    [Serializable]
    public struct LimiteJunta
    {
        public float flexMin, flexMax;   // graus (flexMin negativo = extensão)
        public float torcao;             // ± graus
        public float lateral;            // ± graus
        public bool ombro;               // ombro: a pose visível usa o CONE anatômico (sem singularidade com o braço caído)
        public LimiteJunta(float fMin, float fMax, float tor, float lat, bool omb = false) { flexMin = fMin; flexMax = fMax; torcao = tor; lateral = lat; ombro = omb; }
        // ombro: a.x = elevação à frente(+)/atrás(−) do plano frontal, a.z = quanto cruza a linha do meio (+)
        public bool Dentro(Vector3 a, float folga = 0.5f) => ombro
            ? a.x >= -LimitesAnatomicos.OMBRO_TRAS - folga && a.z <= LimitesAnatomicos.OMBRO_CRUZA + folga && Mathf.Abs(a.y) <= torcao + folga
            : a.x >= flexMin - folga && a.x <= flexMax + folga && Mathf.Abs(a.y) <= torcao + folga && Mathf.Abs(a.z) <= lateral + folga;
    }

    public static class LimitesAnatomicos
    {
        // ombro (biomecanica.py): ombro_flex −55 (braço atrás do tronco ≤ 55°), ombro_abd −30 (cruzar a linha do meio ≤ 30°)
        public const float OMBRO_TRAS = 55f, OMBRO_CRUZA = 30f;

        // Tabela por osso (Humanoid/Genies). Índice = ParteCorpo. Quadril é a raiz (sem junta).
        public static readonly LimiteJunta[] Tabela =
        {
            new LimiteJunta(0, 0, 0, 0),          // Quadril (raiz livre)
            new LimiteJunta(-15, 30, 22, 15),     // Lombar: coluna_flex (−30,60)/2, coluna_rot ±45/2, coluna_lat ±30/2
            new LimiteJunta(-15, 30, 22, 15),     // Peito: a outra metade da coluna
            new LimiteJunta(-60, 50, 70, 40),     // Cabeça+pescoço: pescoco_flex (−90,50) com extensão conservadora −60, rot ±70, lat ±40
            new LimiteJunta(-20, 120, 45, 25),    // CoxaE: quadril_flex (−20,125), rot ±60→45, abd/adução −25…60 → ±25 (simétrico, o menor)
            new LimiteJunta(0, 140, 5, 5),        // CanelaE: joelho 0…140 só p/ trás; hiperextensão 0; torção/lado ≤5 (folga numérica)
            new LimiteJunta(-20, 35, 30, 10),     // PeE: dorsiflexão ≤20, plantar ≤35, inversão/eversão ±30, abdução do pé ±10
            new LimiteJunta(-20, 120, 45, 25),    // CoxaD
            new LimiteJunta(0, 140, 5, 5),        // CanelaD
            new LimiteJunta(-20, 35, 30, 10),     // PeD
            new LimiteJunta(-40, 120, 70, 90, true), // BracoE (ombro, zero em T). Junta física: plano horizontal −40…120, vertical ±90, rot ±70.
                                                     // Pose visível: cone — atrás do tronco ≤55°, cruzar a linha do meio ≤30°, rot ±70.
            new LimiteJunta(0, 145, 36, 5),       // AntebracoE: cotovelo 0…145; torção do antebraço ≤36 (lei 13/10)
            new LimiteJunta(-80, 80, 5, 30),      // MaoE: punho ±80 (flexão/extensão), desvio ±30; torção fica no antebraço
            new LimiteJunta(-40, 120, 70, 90, true), // BracoD
            new LimiteJunta(0, 145, 36, 5),       // AntebracoD
            new LimiteJunta(-80, 80, 5, 30),      // MaoD
        };

        // Ângulos anatômicos (x = flex, y = torção, z = lateral) da rotação 'D' (giro do filho, no espaço do pai, a partir do zero),
        // num referencial 'F' (colunas: x = eixo de flexão, y = osso, z = sentido da flexão). Decomposição torção–balanço.
        public static Vector3 Angulos(Quaternion D, Quaternion F, bool ombro = false)
        {
            var q = Quaternion.Inverse(F) * D * F;
            float n = Mathf.Sqrt(q.y * q.y + q.w * q.w);
            var tor = n < 1e-6f ? Quaternion.identity : new Quaternion(0f, q.y / n, 0f, q.w / n);
            var bal = q * Quaternion.Inverse(tor);
            var y = bal * Vector3.up;
            float flex = Mathf.Atan2(y.z, y.y) * Mathf.Rad2Deg;
            float lat = Mathf.Asin(Mathf.Clamp(-y.x, -1f, 1f)) * Mathf.Rad2Deg;
            float twist = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(tor.y, tor.w) * Mathf.Rad2Deg);
            // ombro: no referencial, y = braço em T (para fora), z = frente. Elevação à frente/atrás e quanto cruza o meio.
            if (ombro) return new Vector3(Mathf.Asin(Mathf.Clamp(y.z, -1f, 1f)) * Mathf.Rad2Deg, twist, Mathf.Asin(Mathf.Clamp(-y.y, -1f, 1f)) * Mathf.Rad2Deg);
            return new Vector3(flex, twist, lat);
        }

        // Prende 'D' dentro do limite. Devolve true se precisou mexer (só então a rotação é refeita).
        public static bool Prender(ref Quaternion D, Quaternion F, LimiteJunta L)
        {
            var a = Angulos(D, F, L.ombro);
            if (L.Dentro(a, 0f)) return false;
            if (L.ombro) return PrenderOmbro(ref D, F, L, a.y);
            float flex = Mathf.Clamp(a.x, L.flexMin, L.flexMax) * Mathf.Deg2Rad;
            float lat = Mathf.Clamp(a.z, -L.lateral, L.lateral) * Mathf.Deg2Rad;
            float tor = Mathf.Clamp(a.y, -L.torcao, L.torcao);
            var y = new Vector3(-Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Cos(flex), Mathf.Cos(lat) * Mathf.Sin(flex));
            var qc = Quaternion.FromToRotation(Vector3.up, y) * Quaternion.AngleAxis(tor, Vector3.up);
            D = F * qc * Quaternion.Inverse(F);
            return true;
        }

        // ombro: projeta a direção do braço para dentro do cone (atrás ≤55°, cruzando ≤30°) e prende a rotação do braço
        static bool PrenderOmbro(ref Quaternion D, Quaternion F, LimiteJunta L, float torcao)
        {
            var y = Direcao(D, F);
            float minZ = -Mathf.Sin(OMBRO_TRAS * Mathf.Deg2Rad), minY = -Mathf.Sin(OMBRO_CRUZA * Mathf.Deg2Rad);
            for (int k = 0; k < 2; k++)
            {
                if (y.z < minZ) { var r = new Vector2(y.x, y.y); float s = Mathf.Sqrt(Mathf.Max(0f, 1f - minZ * minZ)); r = r.sqrMagnitude > 1e-8f ? r.normalized * s : new Vector2(s, 0f); y = new Vector3(r.x, r.y, minZ); }
                if (y.y < minY) { var r = new Vector2(y.x, y.z); float s = Mathf.Sqrt(Mathf.Max(0f, 1f - minY * minY)); r = r.sqrMagnitude > 1e-8f ? r.normalized * s : new Vector2(s, 0f); y = new Vector3(r.x, minY, r.y); }
            }
            var qc = Quaternion.FromToRotation(Vector3.up, y.normalized) * Quaternion.AngleAxis(Mathf.Clamp(torcao, -L.torcao, L.torcao), Vector3.up);
            D = F * qc * Quaternion.Inverse(F);
            return true;
        }

        static Vector3 Direcao(Quaternion D, Quaternion F) => (Quaternion.Inverse(F) * D * F) * Vector3.up;

        // ------------------------------------------------------------------ limites da ConfigurableJoint (física)
        // 15/10 (conserto do atropelamento): antes a junta usava o eixo de FLEXÃO como eixo de torção do PhysX (twist) e a lei mede
        // a torção em volta do OSSO — duas decomposições diferentes: uma pose legal para o PhysX lia "torção −118" no ombro e a pose
        // visível era presa contra a física (corpo distorcido). Agora: torção do PhysX = em volta do osso (igual à lei) e o cone de
        // balanço (swing elíptico) fica CENTRADO no meio da faixa de flexão (o zero da junta é criado nessa pose). O tamanho do cone e
        // a torção são encolhidos numericamente até TODO ponto da borda do cone do PhysX ficar dentro da tabela da lei
        // (subconjunto garantido, inclusive o acoplamento torção×balanço da composição com o centro).
        public struct LimiteFisico
        {
            public Quaternion centro;          // giro do zero da junta (centro da faixa) no referencial F
            public float centroFlex, centroLado; // graus (lado no sinal do referencial F)
            public float meiaFlex, meiaLado;   // semi-eixos do cone (graus) → angularYLimit / angularZLimit
            public float torcao;               // ± graus → low/highAngularXLimit
        }

        /// <summary>Rotação anatômica no referencial F (colunas: x = eixo de flexão, y = osso, z = sentido da flexão).</summary>
        public static Quaternion RotAnat(float flex, float ladoF, float torcao)
        {
            float f = flex * Mathf.Deg2Rad, l = ladoF * Mathf.Deg2Rad;
            var y = new Vector3(-Mathf.Sin(l), Mathf.Cos(l) * Mathf.Cos(f), Mathf.Cos(l) * Mathf.Sin(f));
            return Quaternion.FromToRotation(Vector3.up, y) * Quaternion.AngleAxis(torcao, Vector3.up);
        }

        static readonly LimiteFisico[] cacheFisico = new LimiteFisico[32];
        static readonly bool[] temCacheFisico = new bool[32];

        /// <summary>Limite físico da parte 'parte' (sinalBaixo = +1/−1: para que lado do F o osso desce). Calculado 1× e guardado.</summary>
        public static LimiteFisico Fisico(int parte, float sinalBaixo)
        {
            int k = parte * 2 + (sinalBaixo >= 0f ? 0 : 1);
            if (temCacheFisico[k]) return cacheFisico[k];
            var L = Tabela[parte];
            var r = new LimiteFisico();
            if (L.ombro)
            {
                // braço: cone em volta de "à frente e para baixo" (flex 35°, 40° abaixo do T) — cobre braço caído, à frente e aberto
                r.centroFlex = 35f; r.centroLado = 40f * sinalBaixo; r.meiaFlex = 75f; r.meiaLado = 80f;
            }
            else
            {
                r.centroFlex = (L.flexMin + L.flexMax) * 0.5f; r.centroLado = 0f;
                r.meiaFlex = (L.flexMax - L.flexMin) * 0.5f; r.meiaLado = L.lateral;
            }
            r.torcao = L.torcao;
            r.centro = RotAnat(r.centroFlex, r.centroLado, 0f);
            // encolhe até a borda do cone do PhysX (forma exata: tan(θ/4) elíptico) ficar dentro da lei, com torção ±
            for (int it = 0; it < 80; it++)
            {
                bool torcaoFora, balancoFora;
                Conferir(L, r, out torcaoFora, out balancoFora);
                if (!torcaoFora && !balancoFora) break;
                if (balancoFora) { r.meiaFlex *= 0.97f; r.meiaLado *= 0.97f; }
                // torção passou: tira da torção até 30 % dela; depois disso a sobra vem do acoplamento com o lado → encolhe o lado
                if (torcaoFora) { if (r.torcao > L.torcao * 0.3f + 0.01f) r.torcao = Mathf.Max(L.torcao * 0.3f, r.torcao - 1f); else r.meiaLado *= 0.9f; }
            }
            r.meiaFlex = Mathf.Max(1f, r.meiaFlex); r.meiaLado = Mathf.Max(1f, r.meiaLado); r.torcao = Mathf.Max(1f, r.torcao);
            cacheFisico[k] = r; temCacheFisico[k] = true;
            return r;
        }

        // amostra a borda do cone (24 direções) com torção 0 e ±torção; 'D' = balanço × centro × torção, no referencial F
        static void Conferir(LimiteJunta L, LimiteFisico r, out bool torcaoFora, out bool balancoFora)
        {
            torcaoFora = balancoFora = false;
            var xJ = r.centro * Vector3.up;              // eixo de torção da junta (o osso no centro)
            var yJ = r.centro * Vector3.right;           // eixo secundário (flexão)
            var zJ = Vector3.Cross(xJ, yJ);
            float tY = Mathf.Tan(r.meiaFlex * Mathf.Deg2Rad * 0.25f), tZ = Mathf.Tan(r.meiaLado * Mathf.Deg2Rad * 0.25f);
            for (int s = 0; s <= 24; s++)
            {
                Quaternion sw = Quaternion.identity;
                if (s < 24)
                {
                    float fi = s * Mathf.PI * 2f / 24f, c = Mathf.Cos(fi), sn = Mathf.Sin(fi);
                    float tq = 1f / Mathf.Sqrt(c * c / (tY * tY) + sn * sn / (tZ * tZ));
                    float th = 4f * Mathf.Atan(tq) * Mathf.Rad2Deg;
                    sw = Quaternion.AngleAxis(th, (yJ * c + zJ * sn).normalized);
                }
                for (int t = -1; t <= 1; t++)
                {
                    var D = sw * r.centro * Quaternion.AngleAxis(t * r.torcao, Vector3.up);
                    var a = Angulos(D, Quaternion.identity, L.ombro);
                    if (Mathf.Abs(a.y) > L.torcao + 0.25f) torcaoFora = true;
                    var semTorcao = a; semTorcao.y = 0f;
                    if (!L.Dentro(semTorcao, 0.25f)) balancoFora = true;
                }
            }
        }

        // LEI DO EDUARDO (CLAUDE.md, 14/10): confere a tabela inteira. Usado pelo gerador (menu) e pode ser chamado em Play.
        public static bool ConferirLei(out string relatorio)
        {
            var T = Tabela; var sb = new System.Text.StringBuilder("Limites do corpo ativo (flex mín…máx, ±torção, ±lado):\n"); bool ok = true;
            for (int i = 1; i < T.Length; i++) sb.AppendLine($"{(ParteCorpo)i,-11} {T[i].flexMin,5}…{T[i].flexMax,-5} ±{T[i].torcao,-4} ±{T[i].lateral}{(T[i].ombro ? $"  (cone: atrás ≤{OMBRO_TRAS}, cruza ≤{OMBRO_CRUZA})" : "")}");
            void Exigir(bool cond, string msg) { if (!cond) { ok = false; sb.AppendLine("FORA DA LEI: " + msg); } }
            foreach (var p in new[] { ParteCorpo.CanelaE, ParteCorpo.CanelaD }) { var L = T[(int)p]; Exigir(L.flexMin >= 0 && L.flexMax <= 140 && L.torcao <= 5 && L.lateral <= 5, p + " joelho 0…140 só para trás (sem torção/lado)"); }
            foreach (var p in new[] { ParteCorpo.PeE, ParteCorpo.PeD }) { var L = T[(int)p]; Exigir(L.flexMin >= -20 && L.flexMax <= 35 && L.torcao <= 30 && L.lateral <= 45, p + " tornozelo ≤20 cima, ≤35 baixo, inversão ±30, fora do plano da perna ≤45"); }
            foreach (var p in new[] { ParteCorpo.MaoE, ParteCorpo.MaoD }) { var L = T[(int)p]; Exigir(L.flexMin >= -80 && L.flexMax <= 80 && L.lateral <= 30 && L.torcao <= 5, p + " punho ±80/±30 (torção fica no antebraço)"); }
            foreach (var p in new[] { ParteCorpo.AntebracoE, ParteCorpo.AntebracoD }) { var L = T[(int)p]; Exigir(L.flexMin >= 0 && L.flexMax <= 145 && L.torcao <= 36 && L.lateral <= 5, p + " cotovelo 0…145, torção do antebraço ≤36"); }
            foreach (var p in new[] { ParteCorpo.BracoE, ParteCorpo.BracoD }) { var L = T[(int)p]; Exigir(L.ombro && OMBRO_TRAS <= 55 && OMBRO_CRUZA <= 30 && L.torcao <= 70, p + " ombro: atrás ≤55, cruzar ≤30, rotação ±70"); }
            foreach (var p in new[] { ParteCorpo.Lombar, ParteCorpo.Peito }) { var L = T[(int)p]; Exigir(L.flexMin >= -15 && L.flexMax <= 30 && L.torcao <= 22.5f && L.lateral <= 15, p + " coluna (metade de −30…60, ±45, ±30)"); }
            { var L = T[(int)ParteCorpo.Cabeca]; Exigir(L.flexMin >= -90 && L.flexMax <= 50 && L.torcao <= 70 && L.lateral <= 40, "pescoço −90…50, ±70, ±40"); }
            for (int i = 1; i < T.Length; i++) Exigir(T[i].flexMax > T[i].flexMin && T[i].torcao > 0 && T[i].lateral > 0, (ParteCorpo)i + " sem junta livre (todos os eixos limitados)");
            // a junta física (cone centrado + torção no osso) tem de caber inteira na tabela (subconjunto), para os dois lados
            sb.AppendLine("Junta física (centro flex/lado · cone ±flex/±lado · torção ±):");
            for (int i = 1; i < T.Length; i++)
                for (int sg = 0; sg < 2; sg++)
                {
                    var r = Fisico(i, sg == 0 ? 1f : -1f);
                    Conferir(T[i], r, out bool tf, out bool bf);
                    if (sg == 0) sb.AppendLine($"  {(ParteCorpo)i,-11} {r.centroFlex,5:F1}/{r.centroLado,5:F1} · ±{r.meiaFlex:F1}/±{r.meiaLado:F1} · ±{r.torcao:F1}");
                    Exigir(!tf && !bf, (ParteCorpo)i + " junta física sai da tabela da lei");
                }
            sb.AppendLine(ok ? "LEI OK — todas as juntas limitadas e dentro dos valores" : "HÁ JUNTA FORA DA LEI");
            relatorio = sb.ToString();
            return ok;
        }
    }
}
