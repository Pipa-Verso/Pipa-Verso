using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Cruzamento de linhas ("corte", LineCombat.ts). Quando duas linhas se
    /// tocam, a que corre mais rápido desgasta a outra. Sem cerol: o atributo
    /// fictício "resistência" (lineStrength) é o que segura.
    /// </summary>
    public class CombateLinha
    {
        const int AMOSTRAS = 14;
        const float DIST_CONTATO = 0.9f;

        public struct Evento
        {
            public bool corte;
            public Pipa loser, winner;
            /// <summary>29/10/2026 (item 9): onde as linhas se cruzaram, na linha de quem ganhou (0 = mão, 1 = pipa): ali a cortada embola.</summary>
            public float fracaoVencedor;
        }

        /// <summary>Pipas em contato neste passo (para a HUD).</summary>
        public Pipa contatoA, contatoB;
        readonly HashSet<Pipa> contatos = new HashSet<Pipa>();
        public bool EmContato(Pipa k) => k != null && contatos.Contains(k);

        readonly Vector3[] a = new Vector3[AMOSTRAS];
        readonly Vector3[] b = new Vector3[AMOSTRAS];
        readonly List<Evento> eventos = new List<Evento>();

        public List<Evento> Update(float dt, Pipa[] kites)
        {
            eventos.Clear();
            contatos.Clear();
            contatoA = contatoB = null;
            for (int i = 0; i < kites.Length; i++)
            {
                for (int j = i + 1; j < kites.Length; j++)
                {
                    var ka = kites[i];
                    var kb = kites[j];
                    if (ka == null || kb == null || !ka.Active || !kb.Active) continue;
                    // 30/10/2026 (Eduardo): linha que passou por baixo da outra fica enroscada nela e não corta (ColisaoLinhas);
                    // a que passou por cima corta como sempre (este combate não mudou)
                    if (ColisaoLinhas.Enroscadas(ka, kb)) continue;
                    if (Vector3.Distance(ka.position, kb.position) > 90f) continue;
                    // 17/10/2026: com ~130 pipas no céu, par em que nenhuma corta a outra (molecada entre si) nem é medido
                    if (!(ka.canCutLines && kb.canBeCut) && !(kb.canCutLines && ka.canBeCut)) continue;
                    int na = ka.PontosLinha(a);
                    int nb = kb.PontosLinha(b);
                    float d = MinDistancia(a, na, b, nb, out float fa, out float fb);
                    if (d > DIST_CONTATO)
                    {
                        continue;
                    }
                    contatos.Add(ka); contatos.Add(kb);
                    ka.emCorteT = kb.emCorteT = 0.15f;
                    contatoA = ka;
                    contatoB = kb;
                    bool aCortaB = ka.canCutLines && kb.canBeCut;
                    bool bCortaA = kb.canCutLines && ka.canBeCut;
                    if (!aCortaB && !bCortaA)
                    {
                        eventos.Add(new Evento { corte = false });
                        continue;
                    }
                    if (aCortaB && !bCortaA)
                    {
                        if (PodeSerrar(ka)) kb.lineWear += Desgaste(ka, kb, dt);
                        if (kb.lineWear >= 1f) { kb.Cortar(); eventos.Add(new Evento { corte = true, loser = kb, winner = ka, fracaoVencedor = fa }); }
                        else eventos.Add(new Evento { corte = false });
                        continue;
                    }
                    if (bCortaA && !aCortaB)
                    {
                        if (PodeSerrar(kb)) ka.lineWear += Desgaste(kb, ka, dt);
                        if (ka.lineWear >= 1f) { ka.Cortar(); eventos.Add(new Evento { corte = true, loser = ka, winner = kb, fracaoVencedor = fb }); }
                        else eventos.Add(new Evento { corte = false });
                        continue;
                    }
                    float sa = PodeSerrar(ka) ? Mathf.Abs(ka.lineRate) + (ka.slack ? 0f : 1.5f) : 0f;
                    float sb = PodeSerrar(kb) ? Mathf.Abs(kb.lineRate) + (kb.slack ? 0f : 1.5f) : 0f;
                    if (sa == 0f && sb == 0f) continue;
                    float rel = Mathf.Abs(sa - sb);
                    if (rel < 0.5f)
                    {
                        ka.lineWear += (dt * 0.3f) / ka.lineStrength;
                        kb.lineWear += (dt * 0.3f) / kb.lineStrength;
                    }
                    else if (sa > sb) kb.lineWear += (dt * rel * 0.3f) / kb.lineStrength;
                    else ka.lineWear += (dt * rel * 0.3f) / ka.lineStrength;

                    if (ka.lineWear >= 1f) { ka.Cortar(); eventos.Add(new Evento { corte = true, loser = ka, winner = kb, fracaoVencedor = fb }); }
                    else if (kb.lineWear >= 1f) { kb.Cortar(); eventos.Add(new Evento { corte = true, loser = kb, winner = ka, fracaoVencedor = fa }); }
                    else eventos.Add(new Evento { corte = false });
                }
            }
            foreach (var kite in kites)
                if (kite != null && kite.Active && !contatos.Contains(kite)) kite.lineWear = Mathf.Max(0f, kite.lineWear - dt * 0.15f);
            return eventos;
        }

        static bool PodeSerrar(Pipa p) =>
            !p.requiresActivePull || (!p.slack && p.lineRate < -0.5f);

        static float Desgaste(Pipa atacante, Pipa alvo, float dt)
        {
            float velocidade = Mathf.Max(0f, -atacante.lineRate - 0.5f);
            return dt * velocidade * 0.32f / Mathf.Max(0.1f, alvo.lineStrength);
        }

        /// <summary>Menor distância entre as duas linhas; <paramref name="fa"/>/<paramref name="fb"/> = onde (0 = mão, 1 = pipa) em cada uma.</summary>
        static float MinDistancia(Vector3[] a, int na, Vector3[] b, int nb, out float fa, out float fb)
        {
            float best = float.PositiveInfinity;
            fa = fb = 0.5f;
            for (int i = 0; i + 1 < na; i++)
                for (int j = 0; j + 1 < nb; j++)
                {
                    float d = DistanciaSegmentos(a[i], a[i + 1], b[j], b[j + 1], out float s, out float t);
                    if (d < best) { best = d; fa = (i + s) / Mathf.Max(1, na - 1); fb = (j + t) / Mathf.Max(1, nb - 1); }
                }
            return best;
        }

        static float DistanciaSegmentos(Vector3 p0, Vector3 pe, Vector3 q0, Vector3 qe) => DistanciaSegmentos(p0, pe, q0, qe, out _, out _);

        static float DistanciaSegmentos(Vector3 p0, Vector3 pe, Vector3 q0, Vector3 qe, out float sOut, out float tOut)
        {
            var u = pe - p0;
            var v = qe - q0;
            var w = p0 - q0;
            float a = Vector3.Dot(u, u), b = Vector3.Dot(u, v), c = Vector3.Dot(v, v), d = Vector3.Dot(u, w), e = Vector3.Dot(v, w);
            float D = a * c - b * b;
            float s = D < 1e-8f ? 0f : Mathf.Clamp01((b * e - c * d) / D);
            float t = c > 1e-8f ? Mathf.Clamp01((b * s + e) / c) : 0f;
            s = a > 1e-8f ? Mathf.Clamp01((b * t - d) / a) : 0f;
            sOut = s; tOut = t;
            return Vector3.Distance(p0 + u * s, q0 + v * t);
        }
    }
}
