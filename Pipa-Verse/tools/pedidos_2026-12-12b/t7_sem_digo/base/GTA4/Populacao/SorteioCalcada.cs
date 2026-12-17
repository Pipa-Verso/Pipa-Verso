using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// POP-13 (parcial): o GTA IV divide o navmesh em blocos de 100 × 100 m (SECTORS_PER_NAVMESH=2 × setor de 50 m), carrega até
    /// 150 m (NAVMESH_LOAD_DISTANCE) e sorteia onde nasce o pedestre pela área de calçada por célula (polydensity.dat).
    /// Aqui: o NavMesh já carregado é indexado em blocos de 100 m com a área de cada triângulo; o sorteio de nascimento usa o
    /// peso = m² andáveis (ninguém nasce no telhado nem num canto minúsculo). O carregamento por bloco (NavMeshSurface por bloco)
    /// fica para quando o PovoarCidade gerar o NavMesh em blocos (ver relatório).
    /// </summary>
    public class SorteioCalcada : MonoBehaviour
    {
        public const float BLOCO = 100f;            // POP-13: 2 setores × 50 m
        public const float CARREGAR_ATE = 150f;     // NAVMESH_LOAD_DISTANCE
        public static SorteioCalcada Instancia { get; private set; }

        class Bloco { public readonly List<int> tris = new List<int>(); public float area; }
        Vector3[] v; int[] idx; float[] areaTri;
        readonly Dictionary<long, Bloco> blocos = new Dictionary<long, Bloco>();
        public bool Pronto { get; private set; }
        public int Blocos => blocos.Count;

        static long Chave(int x, int z) => ((long)x << 32) ^ (uint)z;

        void Awake() { Instancia = this; }

        System.Collections.IEnumerator Start()
        {
            // espera o NavMesh dos bairros (PovoarCidade/LugaresCidade)
            float t = 0f;
            while ((LugaresCidade.Instancia == null || !LugaresCidade.Instancia.Pronto) && t < 60f) { t += Time.deltaTime; yield return null; }
            var tri = NavMesh.CalculateTriangulation();
            v = tri.vertices; idx = tri.indices;
            int n = idx.Length / 3; areaTri = new float[n];
            for (int i = 0; i < n; i++)
            {
                var a = v[idx[i * 3]]; var b = v[idx[i * 3 + 1]]; var c = v[idx[i * 3 + 2]];
                if (Mathf.Abs(Vector3.Cross(b - a, c - a).normalized.y) < 0.6f) continue;      // rampa íngreme / parede: não nasce
                // 11/11/2026 (item 8): nunca na pista nem na faixa (áreas do NavMeshBairros); antes 11,8% do NavMesh era asfalto
                if (tri.areas != null && i < tri.areas.Length && tri.areas[i] != 0) continue;
                areaTri[i] = Vector3.Cross(b - a, c - a).magnitude * 0.5f;
                var m = (a + b + c) / 3f;
                var k = Chave(Mathf.FloorToInt(m.x / BLOCO), Mathf.FloorToInt(m.z / BLOCO));
                if (!blocos.TryGetValue(k, out var bl)) blocos[k] = bl = new Bloco();
                bl.tris.Add(i); bl.area += areaTri[i];
            }
            Pronto = true;
            Debug.Log($"[GTA4/Calçada] {n} triângulos do NavMesh em {blocos.Count} blocos de {BLOCO} m");
        }

        /// <summary>Blocos (índices x,z) a até <see cref="CARREGAR_ATE"/> m de p — o que o GTA mantém carregado.</summary>
        public void BlocosPerto(Vector3 p, List<Vector2Int> saida, float raio = CARREGAR_ATE)
        {
            saida.Clear();
            int r = Mathf.CeilToInt(raio / BLOCO), cx = Mathf.FloorToInt(p.x / BLOCO), cz = Mathf.FloorToInt(p.z / BLOCO);
            for (int x = cx - r; x <= cx + r; x++)
                for (int z = cz - r; z <= cz + r; z++)
                    if (blocos.ContainsKey(Chave(x, z))) saida.Add(new Vector2Int(x, z));
        }

        readonly List<Bloco> cand = new List<Bloco>();

        /// <summary>Ponto andável no anel [rMin, rMax] (horizontal) em volta de p, sorteado pela área.</summary>
        public bool Sortear(Vector3 p, float rMin, float rMax, System.Random rnd, out Vector3 ponto)
        {
            ponto = default;
            if (!Pronto) return false;
            cand.Clear(); float tot = 0f;
            int r = Mathf.CeilToInt(rMax / BLOCO), cx = Mathf.FloorToInt(p.x / BLOCO), cz = Mathf.FloorToInt(p.z / BLOCO);
            for (int x = cx - r; x <= cx + r; x++)
                for (int z = cz - r; z <= cz + r; z++)
                    if (blocos.TryGetValue(Chave(x, z), out var b)) { cand.Add(b); tot += b.area; }
            if (tot <= 0f) return false;
            for (int tent = 0; tent < 16; tent++)
            {
                float x0 = (float)rnd.NextDouble() * tot; Bloco bl = cand[cand.Count - 1];
                foreach (var b in cand) { if (x0 < b.area) { bl = b; break; } x0 -= b.area; }
                float y0 = (float)rnd.NextDouble() * bl.area; int ti = bl.tris[bl.tris.Count - 1];
                foreach (var i in bl.tris) { if (y0 < areaTri[i]) { ti = i; break; } y0 -= areaTri[i]; }
                float u = (float)rnd.NextDouble(), w = (float)rnd.NextDouble(); if (u + w > 1f) { u = 1f - u; w = 1f - w; }
                var a = v[idx[ti * 3]]; var q = a + (v[idx[ti * 3 + 1]] - a) * u + (v[idx[ti * 3 + 2]] - a) * w;
                float d = new Vector2(q.x - p.x, q.z - p.z).magnitude;
                if (d >= rMin && d <= rMax) { ponto = q; return true; }
            }
            return false;
        }
    }
}
