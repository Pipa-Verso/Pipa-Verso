using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 30/10/2026 (Eduardo: "As pipas também devem colidir com os postes e não atravessar eles e se pegar a pipa ou a linha no poste
    /// elas devem ficar grudadas no poste e nos fios"): os postes e os cabos da cidade para a pipa e a linha. Os cabos não têm colisor
    /// na cena e os postes têm só uma cápsula fina, então tudo vem de Resources/obstaculos_pipa.bytes (gerado da cena, fora do Play, por
    /// tools/ue/rs/pipa_obstaculos_gerar.cs): poste = trecho vertical com raio; cabo = linha pelo meio do cabo em trechos de ~1 m.
    /// Numa grade de 8 m, com a altura do mais alto de cada célula (linha acima dele nem testa a célula).
    /// </summary>
    public static class ObstaculosPipa
    {
        const float CEL = 8f;
        /// <summary>Raio de um cabo (m), já com a grossura da linha da pipa.</summary>
        public const float RAIO_FIO = 0.04f;

        struct Trecho { public Vector3 a, b; public float r; public bool poste; }
        static Trecho[] trechos;
        static Dictionary<long, int[]> grade;
        static Dictionary<long, float> topo;
        static bool lido;

        /// <summary>
        /// 05/11/2026 (agente P, sobras depois de sair da cidade): os ~80 mil trechos de poste/cabo (<c>ObstaculosPipa.trechos</c>,
        /// ~2,5 MB) e as grades ficavam vivos no menu. Ao sair são soltos; o próximo <see cref="Toca"/> lê o Resources de novo.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegistrarSoltar() => CargaCidade.AoSair("ObstaculosPipa", () => { trechos = null; grade = null; topo = null; lido = false; });

        /// <summary>Quantos postes e trechos de cabo foram lidos (para a medição).</summary>
        public static int Postes { get; private set; }
        public static int TrechosFio { get; private set; }

        static long Chave(int x, int z) => ((long)x << 32) ^ (uint)z;

        static void Ler()
        {
            lido = true;
            var lista = new List<Trecho>();
            var ta = Resources.Load<TextAsset>("obstaculos_pipa");
            if (ta != null && ta.bytes.Length > 9)
            {
                using (var r = new System.IO.BinaryReader(new System.IO.MemoryStream(ta.bytes)))
                {
                    if (System.Text.Encoding.ASCII.GetString(r.ReadBytes(5)) == "PVOB1")
                    {
                        int np = r.ReadInt32();
                        for (int i = 0; i < np; i++)
                        {
                            float x = r.ReadSingle(), z = r.ReadSingle(), y0 = r.ReadSingle(), y1 = r.ReadSingle(), raio = r.ReadSingle();
                            lista.Add(new Trecho { a = new Vector3(x, y0, z), b = new Vector3(x, y1, z), r = raio, poste = true });
                        }
                        Postes = np;
                        int nf = r.ReadInt32();
                        for (int i = 0; i < nf; i++)
                        {
                            int n = r.ReadInt32();
                            var ant = Vector3.zero;
                            for (int k = 0; k < n; k++)
                            {
                                var p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                                if (k > 0) lista.Add(new Trecho { a = ant, b = p, r = RAIO_FIO });
                                ant = p;
                            }
                        }
                        TrechosFio = lista.Count - np;
                    }
                }
                Resources.UnloadAsset(ta);
            }
            else Debug.LogWarning("[ObstaculosPipa] sem Resources/obstaculos_pipa.bytes: pipa e linha não batem em poste nem fio");
            trechos = lista.ToArray();
            var porCel = new Dictionary<long, List<int>>();
            topo = new Dictionary<long, float>();
            for (int i = 0; i < trechos.Length; i++)
            {
                var t = trechos[i];
                int x0 = Mathf.FloorToInt((Mathf.Min(t.a.x, t.b.x) - t.r) / CEL), x1 = Mathf.FloorToInt((Mathf.Max(t.a.x, t.b.x) + t.r) / CEL);
                int z0 = Mathf.FloorToInt((Mathf.Min(t.a.z, t.b.z) - t.r) / CEL), z1 = Mathf.FloorToInt((Mathf.Max(t.a.z, t.b.z) + t.r) / CEL);
                float alto = Mathf.Max(t.a.y, t.b.y) + t.r;
                for (int x = x0; x <= x1; x++)
                    for (int z = z0; z <= z1; z++)
                    {
                        long k = Chave(x, z);
                        if (!porCel.TryGetValue(k, out var l)) porCel[k] = l = new List<int>();
                        l.Add(i);
                        topo[k] = topo.TryGetValue(k, out var tp) ? Mathf.Max(tp, alto) : alto;
                    }
            }
            grade = new Dictionary<long, int[]>(porCel.Count);
            foreach (var kv in porCel) grade[kv.Key] = kv.Value.ToArray();
        }

        /// <summary>
        /// 11/12/2026 (item 4): o ponto de poste/cabo mais perto de <paramref name="p"/> (até <paramref name="raio"/> m) e a direção dele ali.
        /// Usado para pendurar de novo, depois de carregar o save, a pipa do jogador que ficou no fio.
        /// </summary>
        public static bool MaisPerto(Vector3 p, float raio, out Vector3 ponto, out Vector3 eixo)
        {
            ponto = default; eixo = Vector3.right;
            if (!lido) Ler();
            if (trechos.Length == 0) return false;
            int x0 = Mathf.FloorToInt((p.x - raio) / CEL), x1 = Mathf.FloorToInt((p.x + raio) / CEL);
            int z0 = Mathf.FloorToInt((p.z - raio) / CEL), z1 = Mathf.FloorToInt((p.z + raio) / CEL);
            float melhor = raio * raio; bool achou = false;
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    if (!grade.TryGetValue(Chave(x, z), out var l)) continue;
                    foreach (int i in l)
                    {
                        var t = trechos[i]; var ab = t.b - t.a; float L2 = ab.sqrMagnitude;
                        var q = L2 > 1e-8f ? t.a + ab * Mathf.Clamp01(Vector3.Dot(p - t.a, ab) / L2) : t.a;
                        float d2 = (q - p).sqrMagnitude;
                        if (d2 >= melhor) continue;
                        melhor = d2; ponto = q; eixo = L2 > 1e-8f ? ab.normalized : Vector3.up; achou = true;
                    }
                }
            return achou;
        }

        /// <summary>
        /// A pipa (ou um ponto da linha) andando de <paramref name="a"/> a <paramref name="b"/> com <paramref name="raio"/> encosta em
        /// poste ou cabo? <paramref name="ponto"/> = onde, no poste/cabo (o mais perto de <paramref name="a"/>); <paramref name="eixo"/> = direção do poste/cabo ali.
        /// </summary>
        public static bool Toca(Vector3 a, Vector3 b, float raio, out Vector3 ponto, out Vector3 eixo)
        {
            ponto = default; eixo = Vector3.up;
            if (!lido) Ler();
            if (trechos.Length == 0) return false;
            float yMin = Mathf.Min(a.y, b.y) - raio;
            int x0 = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - raio) / CEL), x1 = Mathf.FloorToInt((Mathf.Max(a.x, b.x) + raio) / CEL);
            int z0 = Mathf.FloorToInt((Mathf.Min(a.z, b.z) - raio) / CEL), z1 = Mathf.FloorToInt((Mathf.Max(a.z, b.z) + raio) / CEL);
            bool achou = false; float melhor = float.MaxValue;
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    long k = Chave(x, z);
                    if (!grade.TryGetValue(k, out var l) || yMin > topo[k]) continue;
                    foreach (int i in l)
                    {
                        var t = trechos[i];
                        PontosMaisPerto(a, b, t.a, t.b, out var pa, out var pb, out float s);
                        if ((pa - pb).sqrMagnitude > (raio + t.r) * (raio + t.r) || s >= melhor) continue;
                        melhor = s; ponto = pb; eixo = (t.b - t.a).normalized; achou = true;
                    }
                }
            return achou;
        }

        /// <summary>
        /// A linha passou por um poste ou cabo entre o passo anterior (<paramref name="antes"/>) e este (<paramref name="agora"/>)?
        /// Testa cada trecho encostando (distância) e a faixa que ele varreu no passo (um cabo fino atravessado no meio do passo
        /// também prende). <paramref name="trecho"/> = o primeiro a partir da mão; <paramref name="ponto"/> = onde, no poste/cabo.
        /// </summary>
        public static bool VarreLinha(Vector3[] antes, Vector3[] agora, int n, float raio, out Vector3 ponto, out Vector3 eixo, out int trecho)
        {
            ponto = default; eixo = Vector3.up; trecho = -1;
            if (!lido) Ler();
            if (trechos.Length == 0 || n < 2) return false;
            for (int i = 0; i + 1 < n; i++)
            {
                Vector3 p0 = antes[i], p1 = antes[i + 1], q0 = agora[i], q1 = agora[i + 1];
                float yMin = Mathf.Min(Mathf.Min(p0.y, p1.y), Mathf.Min(q0.y, q1.y)) - raio;
                float xa = Mathf.Min(Mathf.Min(p0.x, p1.x), Mathf.Min(q0.x, q1.x)) - raio, xb = Mathf.Max(Mathf.Max(p0.x, p1.x), Mathf.Max(q0.x, q1.x)) + raio;
                float za = Mathf.Min(Mathf.Min(p0.z, p1.z), Mathf.Min(q0.z, q1.z)) - raio, zb = Mathf.Max(Mathf.Max(p0.z, p1.z), Mathf.Max(q0.z, q1.z)) + raio;
                int x0 = Mathf.FloorToInt(xa / CEL), x1 = Mathf.FloorToInt(xb / CEL), z0 = Mathf.FloorToInt(za / CEL), z1 = Mathf.FloorToInt(zb / CEL);
                if ((x1 - x0 + 1) * (z1 - z0 + 1) > 400) continue;   // salto absurdo (teleporte): não conta
                bool varreu = (p0 - q0).sqrMagnitude + (p1 - q1).sqrMagnitude > 1e-6f;
                for (int x = x0; x <= x1; x++)
                    for (int z = z0; z <= z1; z++)
                    {
                        long k = Chave(x, z);
                        if (!grade.TryGetValue(k, out var l) || yMin > topo[k]) continue;
                        foreach (int j in l)
                        {
                            var t = trechos[j];
                            PontosMaisPerto(q0, q1, t.a, t.b, out var pa, out var pb, out _);
                            bool toca = (pa - pb).sqrMagnitude <= (raio + t.r) * (raio + t.r);
                            if (!toca && varreu)
                            {
                                if (SegTri(t.a, t.b, p0, p1, q1, out float u) || SegTri(t.a, t.b, p0, q1, q0, out u)) { toca = true; pb = Vector3.Lerp(t.a, t.b, u); }
                            }
                            if (!toca) continue;
                            ponto = pb; eixo = (t.b - t.a).normalized; trecho = i;
                            return true;
                        }
                    }
            }
            return false;
        }

        /// <summary>O segmento a–b atravessa o triângulo (Möller–Trumbore)? <paramref name="u"/> = onde, de a (0) a b (1).</summary>
        static bool SegTri(Vector3 a, Vector3 b, Vector3 v0, Vector3 v1, Vector3 v2, out float u)
        {
            u = 0f;
            var d = b - a; var e1 = v1 - v0; var e2 = v2 - v0;
            var p = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-9f) return false;
            float inv = 1f / det; var s = a - v0;
            float bu = Vector3.Dot(s, p) * inv; if (bu < 0f || bu > 1f) return false;
            var q = Vector3.Cross(s, e1);
            float bv = Vector3.Dot(d, q) * inv; if (bv < 0f || bu + bv > 1f) return false;
            u = Vector3.Dot(e2, q) * inv;
            return u >= 0f && u <= 1f;
        }

        /// <summary>Pontos mais perto entre os segmentos p1–q1 e p2–q2 (<paramref name="s"/>: 0 em p1, 1 em q1).</summary>
        public static void PontosMaisPerto(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2, out Vector3 a, out Vector3 b, out float s)
        {
            var d1 = q1 - p1; var d2 = q2 - p2; var r = p1 - p2;
            float aa = Vector3.Dot(d1, d1), e = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r), t;
            if (aa <= 1e-8f) { s = 0f; t = e > 1e-8f ? Mathf.Clamp01(f / e) : 0f; }
            else
            {
                float c = Vector3.Dot(d1, r);
                if (e <= 1e-8f) { t = 0f; s = Mathf.Clamp01(-c / aa); }
                else
                {
                    float bb = Vector3.Dot(d1, d2), den = aa * e - bb * bb;
                    s = den > 1e-8f ? Mathf.Clamp01((bb * f - c * e) / den) : 0f;
                    t = (bb * s + f) / e;
                    if (t < 0f) { t = 0f; s = Mathf.Clamp01(-c / aa); }
                    else if (t > 1f) { t = 1f; s = Mathf.Clamp01((bb - c) / aa); }
                }
            }
            a = p1 + d1 * s; b = p2 + d2 * t;
        }
    }
}
