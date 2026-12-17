using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// 21/10 (T06, Eduardo: "os NPCs estão sendo lançados pra longe"). Impulso realista no esqueleto físico (16 partes, 70 kg):
    /// antes o empurrão punha 60 % do impulso no peito (13,3 kg) e 40 % no quadril (11,2 kg) e o golpe punha TUDO numa parte só
    /// (cabeça 5,6 kg) — 100–150 N·s viravam 5–27 m/s naquela parte e o corpo era arremessado. Corpo de verdade recebe o impulso
    /// pelo corpo inteiro: o centro de massa ganha J / M (M = massa das partes que a física move), com teto do que um
    /// empurrão/soco consegue dar (empurrão medido nas animações shoved_*: 1,5–1,65 m/s; nocaute derruba por perder as pernas,
    /// não pelo empurrão). A parte atingida leva um pouco a mais (a cabeça estala), com teto. Um giro pequeno em volta do centro
    /// de massa faz o corpo TOMBAR em vez de deslizar. O momento linear entregue é exatamente o J (já com o teto).
    /// ATROPELAMENTO (21/10, 2ª correção): o corpo nunca anda mais rápido que o carro e, depois do choque, o centro de massa não
    /// anda mais do que um corpo largado na velocidade do carro e freado pelo asfalto (0,82 g) andaria: a distância de arremesso
    /// fica em v²/(2·0,82 g) ≤ 1,9 m a 20 km/h, 4,3 m a 30, 12,1 m a 50 (Searle, μ 0,7: até 3,3 / 7,5 / 20,9 m). Se o carro
    /// continua empurrando, o corpo vai com o carro (nada entra em nada), nunca mais rápido que ele.
    /// Mesma rotina usada pelo jogo (CorpoAtivo) e pelas simulações de prova (tools/ue/rs/t06_real.cs, com o CorpoAtivo do jogo).
    /// </summary>
    public static class ImpulsoRealista
    {
        public static float DvEmpurraoMax = 1.7f;   // m/s no centro de massa (shoved_* 1,5–1,65 m/s)
        public static float DvGolpeMax = 0.8f;      // soco/chute comum: abaixo do que o soco antigo dava ao centro de massa
        public static float DvNocauteMax = 1.5f;    // golpe forte/nocaute: o corpo desaba, não voa
        public static float DvLocalMax = 2.5f;      // a mais só na parte atingida
        public static float FracaoLocal = 0.3f;     // fração do impulso que fica na parte atingida (antes do teto)
        public static float GiroPorDv = 0.6f;       // rad/s de tombo por m/s de Δv
        public static float DesacelArremesso = 8f;      // m/s²: corpo arrastando/rolando no asfalto, 0,82 g (reconstrução: 0,7–0,9 g); ≥ freio do trânsito (7,5)
        public static float FatorParteAtropelo = 1.2f;  // nenhuma parte passa de 1,2 × a velocidade do carro (a perna varrida gira)
        public static float FolgaJanela = 0.5f;         // s a mais na janela do teto depois que o centro de massa parou
        public static float RaioQuedaMax = 0.5f;        // m: golpe/empurrão — o centro de massa cai a no máximo isto do lugar do golpe
        public static float JanelaQueda = 4f;           // s em que o RaioQuedaMax vale depois do golpe (cambaleio + queda + deitar)

        static bool Move(Rigidbody rb) => rb != null && !rb.isKinematic;

        public static Vector3 CentroDeMassa(Rigidbody[] rbs, out float massa)
        {
            var cm = Vector3.zero; massa = 0f;
            for (int i = 0; i < rbs.Length; i++) { var rb = rbs[i]; if (!Move(rb)) continue; cm += rb.worldCenterOfMass * rb.mass; massa += rb.mass; }
            return massa > 0f ? cm / massa : cm;
        }

        /// <summary>Velocidade do centro de massa das partes que a física move (as cinemáticas não contam).</summary>
        public static Vector3 VelocidadeCentro(Rigidbody[] rbs)
        {
            var p = Vector3.zero; float m = 0f;
            for (int i = 0; i < rbs.Length; i++) { var rb = rbs[i]; if (!Move(rb)) continue; p += rb.linearVelocity * rb.mass; m += rb.mass; }
            return m > 0f ? p / m : p;
        }

        /// <summary>Aplica o impulso J (N·s) ao corpo inteiro. Devolve o Δv do centro de massa (m/s) = |J entregue| / M.</summary>
        public static float Aplicar(Rigidbody[] rbs, Vector3 impulso, Vector3 cima, float dvCentroMax, int atingida = -1,
                                    float fracLocal = 0f, float dvLocalMax = -1f, float giroPorDv = -1f)
        {
            if (dvLocalMax < 0f) dvLocalMax = DvLocalMax; if (giroPorDv < 0f) giroPorDv = GiroPorDv;
            // só as partes que a física move entram na massa e no centro: o momento entregue é exatamente o J (com o teto)
            var cm = CentroDeMassa(rbs, out float M); if (M <= 0f) return 0f;
            impulso = Vector3.ClampMagnitude(impulso, M * dvCentroMax);
            var jLocal = Vector3.zero;
            if (atingida >= 0 && atingida < rbs.Length && Move(rbs[atingida]) && fracLocal > 0f)
                jLocal = Vector3.ClampMagnitude(impulso * fracLocal, rbs[atingida].mass * dvLocalMax);
            var dv = (impulso - jLocal) / M;
            var hor = Vector3.ProjectOnPlane(dv, cima);
            var w = hor.sqrMagnitude > 1e-8f ? Vector3.Cross(cima, hor.normalized) * (hor.magnitude * giroPorDv) : Vector3.zero;
            for (int i = 0; i < rbs.Length; i++)
            {
                var rb = rbs[i]; if (!Move(rb)) continue;
                rb.linearVelocity += dv + Vector3.Cross(w, rb.worldCenterOfMass - cm);   // Σ m·(w × r) = 0: o momento fica J
                rb.angularVelocity += w;
            }
            if (jLocal != Vector3.zero) rbs[atingida].linearVelocity += jLocal / rbs[atingida].mass;
            return impulso.magnitude / M;
        }

        /// <summary>Campo de corpo rígido do atropelamento (fatores do GTA IV por parte, k[i]); devolve o giro aplicado.</summary>
        public static Vector3 CampoAtropelamento(Rigidbody[] rbs, float[] k, float kQ, Vector3 dir, float v, Vector3 cima, float subida)
        {
            var q0 = rbs[0].worldCenterOfMass;
            double num = 0, den = 0;
            for (int i = 1; i < rbs.Length; i++)
            {
                float h = Vector3.Dot(rbs[i].worldCenterOfMass - q0, cima);
                num += rbs[i].mass * (kQ - k[i]) * h; den += rbs[i].mass * h * h;
            }
            float s = den > 1e-6 ? (float)(num / den) : 0f;
            var w = Vector3.Cross(dir, cima) * (s * v);
            for (int i = 0; i < rbs.Length; i++)
            {
                var rb = rbs[i];
                rb.linearVelocity += dir * (v * kQ) + Vector3.Cross(w, rb.worldCenterOfMass - q0) + cima * subida;
                rb.angularVelocity += w;
            }
            return w;
        }

        /// <summary>O centro de massa não anda (na horizontal) mais rápido que vMax: tira o excesso IGUAL de todas as partes
        /// (como um atrito no corpo todo) — o giro/tombo entre as partes continua. Devolve o excesso tirado (m/s).</summary>
        public static float LimitarCentro(Rigidbody[] rbs, Vector3 cima, float vMax)
        {
            var vc = Vector3.ProjectOnPlane(VelocidadeCentro(rbs), cima);
            float m = vc.magnitude; vMax = Mathf.Max(0f, vMax);
            if (m <= vMax || m < 1e-4f) return 0f;
            var tirar = vc * ((m - vMax) / m);
            for (int i = 0; i < rbs.Length; i++) { var rb = rbs[i]; if (!Move(rb)) continue; rb.linearVelocity -= tirar; }
            return m - vMax;
        }

        /// <summary>Nenhuma parte passa (na horizontal) de vMax. Devolve quantas cortou.</summary>
        public static int LimitarPartes(Rigidbody[] rbs, Vector3 cima, float vMax)
        {
            int n = 0;
            for (int i = 0; i < rbs.Length; i++)
            {
                var rb = rbs[i]; if (!Move(rb)) continue;
                var lv = rb.linearVelocity; var vy = Vector3.Project(lv, cima); var h = lv - vy;
                if (h.sqrMagnitude > vMax * vMax) { rb.linearVelocity = vy + h.normalized * vMax; n++; }
            }
            return n;
        }

        /// <summary>Teto do centro de massa t s depois do atropelamento: o que um corpo largado a v0 e freado a 0,82 g ainda teria,
        /// ou a velocidade do carro agora (se ele continua empurrando, o corpo vai junto — nunca mais rápido que o carro).</summary>
        public static float TetoArremesso(float v0, float t, float vCarroAgora) =>
            Mathf.Min(v0, Mathf.Max(v0 - DesacelArremesso * t, Mathf.Max(0f, vCarroAgora)));

        /// <summary>Quanto dura o teto depois do choque (s).</summary>
        public static float JanelaArremesso(float v0) => v0 / DesacelArremesso + FolgaJanela;

        /// <summary>GOLPE/EMPURRÃO (21/10, 3ª rodada — medido no CorpoAtivo do jogo: quem leva soco/empurrão cambaleia e cai a
        /// 0,7–1,1 m do lugar, e o corpo inteiro com o Δv novo ia até 2,3 m no gancho): o centro de massa não sai mais que
        /// RaioQuedaMax do lugar onde levou o golpe. Freio suave: a velocidade para fora fica ≤ √(2·a·(R − d)) — o corpo para
        /// em R como se o atrito do chão o segurasse (a = DesacelArremesso). O giro/tombo entre as partes continua.
        /// Devolve a distância atual (m).</summary>
        public static float LimitarRaio(Rigidbody[] rbs, Vector3 cima, Vector3 origem, float raio)
        {
            var cm = CentroDeMassa(rbs, out float M); if (M <= 0f) return 0f;
            var d = Vector3.ProjectOnPlane(cm - origem, cima); float dist = d.magnitude;
            if (dist < 1e-4f) return dist;
            var n = d / dist;
            float vFora = Vector3.Dot(VelocidadeCentro(rbs), n);
            float permitido = Mathf.Sqrt(2f * DesacelArremesso * Mathf.Max(0f, raio - dist));
            if (vFora <= permitido) return dist;
            var tirar = n * (vFora - permitido);
            for (int i = 0; i < rbs.Length; i++) { var rb = rbs[i]; if (!Move(rb)) continue; rb.linearVelocity -= tirar; }
            return dist;
        }

        /// <summary>Aplica, num passo, o teto do arremesso: partes ≤ 1,2·v0 e centro de massa ≤ TetoArremesso. Devolve o teto.</summary>
        public static float LimitarArremesso(Rigidbody[] rbs, Vector3 cima, float v0, float t, float vCarroAgora)
        {
            float teto = TetoArremesso(v0, t, vCarroAgora);
            LimitarPartes(rbs, cima, FatorParteAtropelo * Mathf.Max(v0, 1f));
            LimitarCentro(rbs, cima, teto);
            return teto;
        }
    }
}
