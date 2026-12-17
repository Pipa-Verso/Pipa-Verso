using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse.UI
{
    /// <summary>
    /// Rota do GPS pelas ruas (08/10/2026, Eduardo: "quero que o mapa exiba a rota dos lugares marcados, sem rota fica difícil
    /// achar os lugares"). O grafo é a rede do trânsito (Resources/Trafego/rede_trafego.json: faixas + conversões dos cruzamentos,
    /// tudo ligado num componente só), usada nos dois sentidos — quem anda a pé ou de bike não precisa respeitar a mão. Menor
    /// caminho por A*. Os trechos fora das ruas (vielas da Vila, Praça do Vento) usam a NavMesh dos moradores quando ela existe ali;
    /// se nem a NavMesh liga, o trecho vai reto até a rua mais próxima.
    /// </summary>
    public class RotaRuas
    {
        const float Q = 0.25f;           // pontos a menos de 25 cm viram o mesmo vértice
        const float CELULA = 16f;        // grade da busca do vértice mais próximo
        const float FOLGA_NAV = 1.15f;   // a pé pela NavMesh só se for até 15 % mais longo que pelas ruas

        readonly List<Vector2> pos = new List<Vector2>();
        readonly List<List<(int v, float w)>> adj = new List<List<(int, float)>>();
        readonly Dictionary<long, int> indice = new Dictionary<long, int>();
        readonly Dictionary<long, List<int>> grade = new Dictionary<long, List<int>>();

        public bool Pronta => pos.Count > 0;

        static long Chave(int x, int z) => ((long)x << 32) ^ (uint)z;

        public RotaRuas()
        {
            var ta = Resources.Load<TextAsset>("Trafego/rede_trafego");
            if (ta == null) { Debug.LogWarning("GPS: Resources/Trafego/rede_trafego.json ausente; rota em linha reta."); return; }
            var j = JObject.Parse(ta.text);
            foreach (JObject f in (JArray)j["faixas"]) Polilinha((JArray)f["pts"]);
            foreach (JObject c in (JArray)j["conexoes"]) Polilinha((JArray)c["pts"]);
            for (int i = 0; i < pos.Count; i++)
            {
                long k = Chave(Mathf.FloorToInt(pos[i].x / CELULA), Mathf.FloorToInt(pos[i].y / CELULA));
                if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<int>();
                l.Add(i);
            }
        }

        int Vertice(float x, float z)
        {
            long k = Chave(Mathf.RoundToInt(x / Q), Mathf.RoundToInt(z / Q));
            if (indice.TryGetValue(k, out int i)) return i;
            i = pos.Count; indice[k] = i; pos.Add(new Vector2(x, z)); adj.Add(new List<(int, float)>());
            return i;
        }

        void Polilinha(JArray pts)
        {
            int ant = -1;
            foreach (JArray p in pts)
            {
                var q = new Vector2((float)p[0], (float)p[1]);
                // reta longa vira pedaços de até 8 m: dá para entrar/sair da rua no meio dela (na frente do portão, não no fim da quadra)
                if (ant >= 0)
                {
                    var o = pos[ant]; int partes = Mathf.CeilToInt(Vector2.Distance(o, q) / 8f);
                    for (int k = 1; k < partes; k++) { var m = Vector2.Lerp(o, q, k / (float)partes); int vm = Vertice(m.x, m.y); Ligar(ant, vm); ant = vm; }
                }
                int v = Vertice(q.x, q.y);
                if (ant >= 0) Ligar(ant, v);
                ant = v;
            }
        }

        void Ligar(int a, int b)
        {
            if (a == b) return;
            float w = Vector2.Distance(pos[a], pos[b]);
            adj[a].Add((b, w)); adj[b].Add((a, w));
        }

        /// <summary>Vértice da rua mais próximo de (x, z), procurando em anéis da grade até 600 m.</summary>
        int MaisProximo(Vector2 p)
        {
            int cx = Mathf.FloorToInt(p.x / CELULA), cz = Mathf.FloorToInt(p.y / CELULA);
            int melhor = -1; float md = float.MaxValue;
            for (int r = 0; r < 40; r++)
            {
                for (int dx = -r; dx <= r; dx++)
                    for (int dz = -r; dz <= r; dz++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != r) continue;
                        if (!grade.TryGetValue(Chave(cx + dx, cz + dz), out var l)) continue;
                        foreach (int i in l) { float d = (pos[i] - p).sqrMagnitude; if (d < md) { md = d; melhor = i; } }
                    }
                // achou e o próximo anel já fica mais longe que o melhor: para
                if (melhor >= 0 && r * CELULA > Mathf.Sqrt(md)) break;
            }
            return melhor;
        }

        const float FORA = 1.3f;   // andar fora da rua (até a primeira/da última rua) custa 1,3× a reta

        /// <summary>Vértices da rua num raio de <paramref name="p"/> (sempre inclui o mais próximo).</summary>
        List<int> Proximos(Vector2 p)
        {
            var l = new List<int>();
            int mp = MaisProximo(p); if (mp < 0) return l;
            float raio = Vector2.Distance(pos[mp], p) + 45f;
            int cx = Mathf.FloorToInt(p.x / CELULA), cz = Mathf.FloorToInt(p.y / CELULA), r = Mathf.CeilToInt(raio / CELULA);
            for (int dx = -r; dx <= r; dx++)
                for (int dz = -r; dz <= r; dz++)
                    if (grade.TryGetValue(Chave(cx + dx, cz + dz), out var c))
                        foreach (int i in c) if (Vector2.Distance(pos[i], p) <= raio) l.Add(i);
            // no máximo 12, espaçados ≥ 12 m (o custo de cada um pode pedir um caminho na NavMesh)
            l.Sort((x, y) => Vector2.Distance(pos[x], p).CompareTo(Vector2.Distance(pos[y], p)));
            var esc = new List<int>();
            foreach (int i in l)
            {
                bool longe = true;
                foreach (int e in esc) if (Vector2.Distance(pos[e], pos[i]) < 12f) { longe = false; break; }
                if (longe) esc.Add(i);
                if (esc.Count >= 12) break;
            }
            return esc;
        }

        /// <summary>
        /// Custo de andar entre um ponto fora da rua e um vértice da rua: pela NavMesh, se ela liga os dois sem volta absurda;
        /// senão 1,3× a reta — ou 3× se o ponto está na NavMesh e mesmo assim não liga (a reta atravessaria casas).
        /// </summary>
        float CustoFora(Vector3 p, int v, bool pNaNav, List<Vector2> tmp)
        {
            var q = new Vector3(pos[v].x, p.y, pos[v].y);
            float reta = Vector2.Distance(new Vector2(p.x, p.z), pos[v]);
            if (pNaNav && PernaAPe(p, q, tmp)) { float c = 0; for (int i = 1; i < tmp.Count; i++) c += Vector2.Distance(tmp[i - 1], tmp[i]); return c; }
            return reta * (pNaNav ? 3f : FORA);
        }

        /// <summary>
        /// Menor caminho de A até B pelas ruas (A*), escolhendo a melhor rua de entrada perto de A e de saída perto de B — não
        /// necessariamente a mais próxima (ela pode levar para trás). Devolve os vértices da rua (sem A e B), ou null.
        /// </summary>
        List<Vector2> AEstrela(Vector3 a3, Vector3 b3)
        {
            var A = new Vector2(a3.x, a3.z); var B = new Vector2(b3.x, b3.z);
            var entradas = Proximos(A); var saidas = Proximos(B);
            bool aNav = NavMesh.SamplePosition(a3, out _, 4f, NavMesh.AllAreas), bNav = NavMesh.SamplePosition(b3, out _, 4f, NavMesh.AllAreas);
            var tmp = new List<Vector2>();
            if (entradas.Count == 0 || saidas.Count == 0) return null;
            int n = pos.Count;
            var g = new float[n]; var de = new int[n]; var fechado = new bool[n];
            for (int i = 0; i < n; i++) { g[i] = float.MaxValue; de[i] = -1; }
            var custoSaida = new Dictionary<int, float>();
            foreach (int v in saidas) custoSaida[v] = CustoFora(b3, v, bNav, tmp);
            var heap = new Heap();
            foreach (int v in entradas) { g[v] = CustoFora(a3, v, aNav, tmp); heap.Push(g[v] + Vector2.Distance(pos[v], B), v); }
            // o fim é um nó virtual: chegar numa saída vale g + custo dela; para quando nada na fila pode melhorar
            int fim = -1; float melhor = float.MaxValue;
            while (heap.Count > 0)
            {
                float f = heap.TopoChave;
                if (f >= melhor) break;
                int u = heap.Pop();
                if (fechado[u]) continue;
                fechado[u] = true;
                if (custoSaida.TryGetValue(u, out float cs) && g[u] + cs < melhor) { melhor = g[u] + cs; fim = u; }
                foreach (var (v, w) in adj[u])
                {
                    float ng = g[u] + w;
                    if (ng >= g[v]) continue;
                    g[v] = ng; de[v] = u;
                    heap.Push(ng + Vector2.Distance(pos[v], B), v);
                }
            }
            if (fim < 0) return null;
            var cam = new List<Vector2>();
            for (int v = fim; v >= 0; v = de[v]) cam.Add(pos[v]);
            cam.Reverse();
            return cam;
        }

        /// <summary>Trecho a pé pela NavMesh; recusa desvio absurdo (portão fechado faz dar a volta no estádio).</summary>
        static bool PernaAPe(Vector3 a, Vector3 b, List<Vector2> saida)
        {
            if (!PelaNavMesh(a, b, saida, out float comp)) return false;
            float reta = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
            return comp <= reta * 2f + 25f;
        }

        static bool PelaNavMesh(Vector3 a, Vector3 b, List<Vector2> saida, out float comp)
        {
            comp = 0f;
            if (!NavMesh.SamplePosition(a, out var ha, 4f, NavMesh.AllAreas) || !NavMesh.SamplePosition(b, out var hb, 4f, NavMesh.AllAreas)) return false;
            var p = new NavMeshPath();
            if (!NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, p) || p.status != NavMeshPathStatus.PathComplete) return false;
            saida.Clear();
            saida.Add(new Vector2(a.x, a.z));
            foreach (var c in p.corners) saida.Add(new Vector2(c.x, c.z));
            saida.Add(new Vector2(b.x, b.z));
            for (int i = 1; i < saida.Count; i++) comp += Vector2.Distance(saida[i - 1], saida[i]);
            return true;
        }

        static float Comprimento(List<Vector2> l) { float c = 0; for (int i = 1; i < l.Count; i++) c += Vector2.Distance(l[i - 1], l[i]); return c; }

        /// <summary>Caminho de a até b (no plano x/z), pelas ruas e pelas vielas. Acrescenta em <paramref name="saida"/>.</summary>
        public void Caminho(Vector3 a, Vector3 b, List<Vector2> saida)
        {
            var A = new Vector2(a.x, a.z); var B = new Vector2(b.x, b.z);
            var nav = new List<Vector2>();
            bool temNav = PelaNavMesh(a, b, nav, out float compNav);
            List<Vector2> rua = null;
            if (Pronta)
            {
                var meio = AEstrela(a, b);
                if (meio != null && meio.Count > 0)
                {
                    rua = new List<Vector2>();
                    var perna = new List<Vector2>();
                    var ra = meio[0]; var rb = meio[meio.Count - 1];
                    // chegar à rua: pela viela (NavMesh) se der sem volta absurda, senão reto
                    if (PernaAPe(a, new Vector3(ra.x, a.y, ra.y), perna)) rua.AddRange(perna); else rua.Add(A);
                    rua.AddRange(meio);
                    if (PernaAPe(new Vector3(rb.x, b.y, rb.y), b, perna)) rua.AddRange(perna); else rua.Add(B);
                }
            }
            List<Vector2> esc = rua;
            if (temNav && (rua == null || compNav <= Comprimento(rua) * FOLGA_NAV)) esc = nav;
            if (esc == null) { esc = new List<Vector2> { A, B }; }
            Simplificar(esc, 0.8f, saida);
        }

        /// <summary>Douglas-Peucker: tira os pontos que quase não mudam a linha (as faixas têm um ponto a cada 1,5 m).</summary>
        static void Simplificar(List<Vector2> l, float eps, List<Vector2> saida)
        {
            if (l.Count < 3) { foreach (var p in l) Add(saida, p); return; }
            var manter = new bool[l.Count]; manter[0] = manter[l.Count - 1] = true;
            var pilha = new Stack<(int, int)>(); pilha.Push((0, l.Count - 1));
            while (pilha.Count > 0)
            {
                var (i, k) = pilha.Pop();
                float md = 0; int mi = -1;
                for (int m = i + 1; m < k; m++)
                {
                    float d = DistSeg(l[m], l[i], l[k]);
                    if (d > md) { md = d; mi = m; }
                }
                if (mi >= 0 && md > eps) { manter[mi] = true; pilha.Push((i, mi)); pilha.Push((mi, k)); }
            }
            for (int i = 0; i < l.Count; i++) if (manter[i]) Add(saida, l[i]);
        }

        static void Add(List<Vector2> s, Vector2 p) { if (s.Count == 0 || (s[s.Count - 1] - p).sqrMagnitude > 0.01f) s.Add(p); }

        public static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>Fila de prioridade mínima (heap binário) para o A*.</summary>
        class Heap
        {
            readonly List<(float k, int v)> h = new List<(float, int)>();
            public int Count => h.Count;
            public float TopoChave => h[0].k;
            public void Push(float k, int v)
            {
                h.Add((k, v)); int i = h.Count - 1;
                while (i > 0) { int p = (i - 1) / 2; if (h[p].k <= h[i].k) break; (h[p], h[i]) = (h[i], h[p]); i = p; }
            }
            public int Pop()
            {
                int r = h[0].v; h[0] = h[h.Count - 1]; h.RemoveAt(h.Count - 1);
                int i = 0;
                while (true)
                {
                    int l = 2 * i + 1, d = l + 1, m = i;
                    if (l < h.Count && h[l].k < h[m].k) m = l;
                    if (d < h.Count && h[d].k < h[m].k) m = d;
                    if (m == i) break;
                    (h[m], h[i]) = (h[i], h[m]); i = m;
                }
                return r;
            }
        }
    }
}
