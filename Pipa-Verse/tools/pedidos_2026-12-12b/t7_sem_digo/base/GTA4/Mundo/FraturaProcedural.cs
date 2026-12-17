using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// MUN-09 sem Blender — fratura procedural em tempo de jogo. A malha é fatiada em N células de Voronoi (sementes tiradas dos
    /// próprios vértices): cada célula = a malha recortada pelos planos bissetores entre a sua semente e as outras, com tampa no corte
    /// (laços fechados triangulados por orelhas). Cada pedaço vira um objeto com MeshCollider convexo e Rigidbody com massa
    /// proporcional ao volume. Preguiçosa: calcula na 1ª quebra (ou em segundo plano quando o objeto é arrancado — <see cref="Preaquecer"/>)
    /// e guarda por malha (a mesma lixeira repetida 16 vezes fatia uma vez só).
    /// </summary>
    public static class FraturaProcedural
    {
        public class Pedaco
        {
            public Mesh malha;          // vértices em volta do próprio centro (pivô no centro do pedaço)
            public Vector3 centro;      // centro no espaço da malha original
            public Vector3 tamanho;     // caixa (m, espaço da malha)
            public float fracaoVolume;  // fração do volume total (massa proporcional)
            public bool chato;          // muito fino para colisor convexo (usa caixa)
        }

        // ------------------------------------------------------------------ dados crus (sem API do Unity: roda fora da thread principal)
        struct V { public Vector3 p, n; public Vector2 uv; public Color c; }
        struct Tri { public V a, b, c; public int sub; }
        class Fonte { public Vector3[] p, n; public Vector2[] uv; public Color[] c; public List<int[]> subs = new List<int[]>(); public bool temN, temUV, temC, temTang; public string nome; }
        class Cru { public List<V> vs = new List<V>(); public List<List<int>> subs = new List<List<int>>(); public Vector3 centro, min, max; public float volume; }

        class Entrada { public Task<List<Cru>> tarefa; public Pedaco[] prontos; public Fonte fonte; }
        static readonly Dictionary<long, Entrada> cache = new Dictionary<long, Entrada>();

        static long Chave(Mesh m, int n) => ((long)m.GetInstanceID() << 8) ^ (uint)n;
        public static bool EmCache(Mesh m, int n) => m != null && cache.TryGetValue(Chave(m, n), out var e) && e.prontos != null;
        public static void LimparCache() { cache.Clear(); }

        /// <summary>A malha original do renderer (a do MeshFilter; se o objeto entrou no static batching, a do MeshCollider).</summary>
        public static Mesh MalhaOriginal(Renderer r)
        {
            if (r == null) return null;
            var mf = r.GetComponent<MeshFilter>();
            var m = mf != null ? mf.sharedMesh : null;
            if (m != null && !r.isPartOfStaticBatch && !m.name.StartsWith("Combined Mesh")) return m;
            var mc = r.GetComponent<MeshCollider>();
            if (mc != null && mc.sharedMesh != null && !mc.sharedMesh.name.StartsWith("Combined Mesh")) return mc.sharedMesh;
            return null;
        }

        /// <summary>Começa a fatiar em segundo plano (chamado quando o objeto é arrancado; a quebra costuma vir logo depois).</summary>
        public static void Preaquecer(Mesh m, int n)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return;   // 26/10/2026: a Web não tem threads; Obter() fatia na hora
#endif
            if (m == null || n < 2 || !m.isReadable) return;
            var k = Chave(m, n);
            if (cache.ContainsKey(k)) return;
            var f = Ler(m);
            if (f == null) return;
            int semente = m.name.GetHashCode() ^ (n * 7919);
            cache[k] = new Entrada { fonte = f, tarefa = Task.Run(() => Fatiar(f, n, semente)) };
        }

        /// <summary>Pedaços prontos da malha (calcula agora se ainda não estiver no cache). null = malha não legível.</summary>
        public static Pedaco[] Obter(Mesh m, int n)
        {
            if (m == null || n < 2) return null;
            var k = Chave(m, n);
            if (!cache.TryGetValue(k, out var e))
            {
                if (!m.isReadable) return null;
                var f = Ler(m); if (f == null) return null;
                int semente = m.name.GetHashCode() ^ (n * 7919);
                e = new Entrada { fonte = f };
                var crus = Fatiar(f, n, semente);
                e.prontos = Montar(crus, f);
                cache[k] = e;
                return e.prontos;
            }
            if (e.prontos == null)
            {
                List<Cru> crus = null;
                try { crus = e.tarefa.Result; } catch (System.Exception ex) { Debug.LogWarning($"[MUN-09] fratura de {m.name} falhou: {ex.Message}"); }
                e.prontos = crus != null ? Montar(crus, e.fonte) : new Pedaco[0];
                e.fonte = null; e.tarefa = null;
            }
            return e.prontos;
        }

        // ------------------------------------------------------------------ leitura (thread principal)
        static Fonte Ler(Mesh m)
        {
            if (!m.isReadable) return null;
            var f = new Fonte { nome = m.name };
            f.p = m.vertices; if (f.p == null || f.p.Length == 0) return null;
            f.n = m.normals; f.temN = f.n != null && f.n.Length == f.p.Length;
            f.uv = m.uv; f.temUV = f.uv != null && f.uv.Length == f.p.Length;
            f.c = m.colors; f.temC = f.c != null && f.c.Length == f.p.Length;
            var t = m.tangents; f.temTang = t != null && t.Length == f.p.Length;
            for (int s = 0; s < m.subMeshCount; s++)
                f.subs.Add(m.GetTopology(s) == MeshTopology.Triangles ? m.GetTriangles(s) : new int[0]);
            return f;
        }

        // ------------------------------------------------------------------ fatiar (qualquer thread)
        static List<Cru> Fatiar(Fonte f, int n, int semente)
        {
            var rnd = new System.Random(semente);
            var tris = new List<Tri>();
            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), max = -min;
            for (int s = 0; s < f.subs.Count; s++)
            {
                var ix = f.subs[s];
                for (int i = 0; i + 2 < ix.Length; i += 3)
                    tris.Add(new Tri { a = Vx(f, ix[i]), b = Vx(f, ix[i + 1]), c = Vx(f, ix[i + 2]), sub = s });
            }
            foreach (var p in f.p) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
            var tam = max - min; float diag = tam.magnitude;
            var centro = (min + max) * 0.5f;

            // sementes: vértices sorteados, puxados 35 % para o centro (ficam dentro do objeto), afastadas entre si
            var sem = new List<Vector3>();
            float afast = diag / (2.2f * Mathf.Pow(n, 1f / 3f));
            for (int tent = 0; tent < n * 60 && sem.Count < n; tent++)
            {
                var v = f.p[rnd.Next(f.p.Length)];
                var s = Vector3.Lerp(v, centro, 0.35f) + new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f) * (diag * 0.04f);
                bool ok = true;
                foreach (var o in sem) if ((o - s).sqrMagnitude < afast * afast) { ok = false; break; }
                if (ok) sem.Add(s);
            }
            while (sem.Count < n) sem.Add(min + Vector3.Scale(tam, new Vector3((float)rnd.NextDouble(), (float)rnd.NextDouble(), (float)rnd.NextDouble())));

            int subTampa = f.subs.Count;
            var saida = new List<Cru>();
            var bufA = new List<Tri>(tris.Count); var bufB = new List<Tri>(tris.Count);
            var segs = new List<Vector3>();
            for (int i = 0; i < sem.Count; i++)
            {
                bufA.Clear(); bufA.AddRange(tris);
                for (int j = 0; j < sem.Count && bufA.Count > 0; j++)
                {
                    if (j == i) continue;
                    var nrm = sem[j] - sem[i]; if (nrm.sqrMagnitude < 1e-10f) continue; nrm.Normalize();
                    float d = Vector3.Dot(nrm, (sem[i] + sem[j]) * 0.5f);
                    bufB.Clear(); segs.Clear();
                    Recortar(bufA, nrm, d, bufB, segs);
                    Tampar(segs, nrm, subTampa, bufB, diag);
                    var t = bufA; bufA = bufB; bufB = t;
                }
                if (bufA.Count == 0) continue;
                saida.Add(Cozinhar(bufA, subTampa + 1));
            }
            float vt = 0f; foreach (var c in saida) vt += c.volume;
            if (vt > 0f) foreach (var c in saida) c.volume /= vt;
            return saida;
        }

        static V Vx(Fonte f, int i) => new V
        {
            p = f.p[i],
            n = f.temN ? f.n[i] : Vector3.zero,
            uv = f.temUV ? f.uv[i] : Vector2.zero,
            c = f.temC ? f.c[i] : Color.white
        };

        static V Lerp(V a, V b, float t) => new V
        {
            p = Vector3.LerpUnclamped(a.p, b.p, t),
            n = Vector3.LerpUnclamped(a.n, b.n, t),
            uv = Vector2.LerpUnclamped(a.uv, b.uv, t),
            c = Color.LerpUnclamped(a.c, b.c, t)
        };

        // Sutherland–Hodgman no triângulo: guarda o lado dot(n,p) ≤ d; cada travessia vira um segmento do corte
        static void Recortar(List<Tri> ent, Vector3 n, float d, List<Tri> sai, List<Vector3> segs)
        {
            const float eps = 1e-6f;
            var tv = new V[3]; var dist = new float[3]; var corte = new Vector3[2];
            foreach (var t in ent)
            {
                tv[0] = t.a; tv[1] = t.b; tv[2] = t.c;
                int dentro = 0;
                for (int k = 0; k < 3; k++) { dist[k] = Vector3.Dot(n, tv[k].p) - d; if (dist[k] <= eps) dentro++; }
                if (dentro == 3) { sai.Add(t); continue; }
                if (dentro == 0) continue;
                int np = 0, nc = 0;
                var pol = new V[4];
                for (int k = 0; k < 3; k++)
                {
                    int k2 = (k + 1) % 3;
                    bool inA = dist[k] <= eps, inB = dist[k2] <= eps;
                    if (inA) pol[np++] = tv[k];
                    if (inA != inB)
                    {
                        float u = dist[k] / (dist[k] - dist[k2]);
                        var q = Lerp(tv[k], tv[k2], u);
                        pol[np++] = q;
                        if (nc < 2) corte[nc++] = q.p;
                    }
                }
                for (int k = 1; k + 1 < np; k++) sai.Add(new Tri { a = pol[0], b = pol[k], c = pol[k + 1], sub = t.sub });
                if (nc == 2 && (corte[0] - corte[1]).sqrMagnitude > 1e-12f) { segs.Add(corte[0]); segs.Add(corte[1]); }
            }
        }

        // Tampa: encadeia os segmentos em laços (por posição, as malhas da cidade são quads soltos) e triangula cada laço fechado
        static void Tampar(List<Vector3> segs, Vector3 n, int sub, List<Tri> sai, float diag)
        {
            if (segs.Count < 6) return;
            float q = Mathf.Max(1e-4f, diag * 1e-5f);
            long K(Vector3 p) { long x = (long)Mathf.Round(p.x / q), y = (long)Mathf.Round(p.y / q), z = (long)Mathf.Round(p.z / q); return (x * 73856093L) ^ (y * 19349663L) ^ (z * 83492791L); }
            int ns = segs.Count / 2;
            var adj = new Dictionary<long, List<int>>();
            for (int s = 0; s < ns; s++)
                for (int e = 0; e < 2; e++)
                {
                    var k = K(segs[s * 2 + e]);
                    if (!adj.TryGetValue(k, out var l)) adj[k] = l = new List<int>(2);
                    l.Add(s);
                }
            var usado = new bool[ns];
            var u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var w = Vector3.Cross(n, u);
            var laco = new List<Vector3>();
            for (int s0 = 0; s0 < ns; s0++)
            {
                if (usado[s0]) continue;
                usado[s0] = true;
                laco.Clear(); laco.Add(segs[s0 * 2]);
                var atual = segs[s0 * 2 + 1]; long kIni = K(segs[s0 * 2]);
                bool fechado = false;
                for (int passo = 0; passo < ns + 2; passo++)
                {
                    long ka = K(atual);
                    if (ka == kIni) { fechado = true; break; }
                    laco.Add(atual);
                    int prox = -1;
                    if (adj.TryGetValue(ka, out var l)) foreach (var s in l) if (!usado[s]) { prox = s; break; }
                    if (prox < 0) break;
                    usado[prox] = true;
                    atual = K(segs[prox * 2]) == ka ? segs[prox * 2 + 1] : segs[prox * 2];
                }
                if (!fechado || laco.Count < 3 || laco.Count > 2000) continue;   // laço aberto (malha oca): fica sem tampa, como é de verdade
                Triangular(laco, n, u, w, sub, sai);
            }
        }

        static void Triangular(List<Vector3> laco, Vector3 n, Vector3 u, Vector3 w, int sub, List<Tri> sai)
        {
            int m = laco.Count;
            var p2 = new Vector2[m];
            float area = 0f;
            for (int i = 0; i < m; i++) p2[i] = new Vector2(Vector3.Dot(laco[i], u), Vector3.Dot(laco[i], w));
            for (int i = 0; i < m; i++) { var a = p2[i]; var b = p2[(i + 1) % m]; area += a.x * b.y - b.x * a.y; }
            if (Mathf.Abs(area) < 1e-8f) return;
            var idx = new List<int>(m);
            if (area > 0f) for (int i = 0; i < m; i++) idx.Add(i); else for (int i = m - 1; i >= 0; i--) idx.Add(i);   // anti-horário em (u,w)
            V Cap(int i) => new V { p = laco[i], n = n, uv = p2[i], c = Color.white };
            void Add(int a, int b, int c)
            {
                var ta = Cap(a); var tb = Cap(b); var tc = Cap(c);
                if (Vector3.Dot(Vector3.Cross(tb.p - ta.p, tc.p - ta.p), n) < 0f) { var x = tb; tb = tc; tc = x; }   // frente para fora do pedaço
                sai.Add(new Tri { a = ta, b = tb, c = tc, sub = sub });
            }
            int guarda = 0;
            while (idx.Count > 3 && guarda++ < m * m)
            {
                bool cortou = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int ia = idx[(i + idx.Count - 1) % idx.Count], ib = idx[i], ic = idx[(i + 1) % idx.Count];
                    var a = p2[ia]; var b = p2[ib]; var c = p2[ic];
                    float cr = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (cr <= 1e-12f) continue;   // reflexo ou degenerado
                    bool dentro = false;
                    for (int k = 0; k < idx.Count && !dentro; k++)
                    {
                        int ik = idx[k]; if (ik == ia || ik == ib || ik == ic) continue;
                        dentro = NoTri(p2[ik], a, b, c);
                    }
                    if (dentro) continue;
                    Add(ia, ib, ic); idx.RemoveAt(i); cortou = true; break;
                }
                if (!cortou) break;
            }
            for (int i = 1; i + 1 < idx.Count; i++) Add(idx[0], idx[i], idx[i + 1]);   // sobra (ou laço que não deu para cortar): leque
        }

        static bool NoTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        static Cru Cozinhar(List<Tri> tris, int nSubs)
        {
            var c = new Cru();
            for (int s = 0; s < nSubs; s++) c.subs.Add(new List<int>());
            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), max = -min, soma = Vector3.zero;
            foreach (var t in tris)
            {
                int i0 = c.vs.Count;
                c.vs.Add(t.a); c.vs.Add(t.b); c.vs.Add(t.c);
                c.subs[t.sub].Add(i0); c.subs[t.sub].Add(i0 + 1); c.subs[t.sub].Add(i0 + 2);
                min = Vector3.Min(min, Vector3.Min(t.a.p, Vector3.Min(t.b.p, t.c.p)));
                max = Vector3.Max(max, Vector3.Max(t.a.p, Vector3.Max(t.b.p, t.c.p)));
            }
            c.min = min; c.max = max; c.centro = (min + max) * 0.5f;
            var tam = max - min;
            c.volume = Mathf.Max(1e-6f, tam.x) * Mathf.Max(1e-6f, tam.y) * Mathf.Max(1e-6f, tam.z);
            return c;
        }

        // ------------------------------------------------------------------ malhas (thread principal)
        static Pedaco[] Montar(List<Cru> crus, Fonte f)
        {
            var lista = new List<Pedaco>(crus.Count);
            int k = 0;
            foreach (var c in crus)
            {
                var m = new Mesh { name = $"{f.nome}_pedaco{k++}" };
                if (c.vs.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                var pos = new Vector3[c.vs.Count]; var nor = new Vector3[c.vs.Count]; var uv = new Vector2[c.vs.Count]; Color[] cor = f.temC ? new Color[c.vs.Count] : null;
                for (int i = 0; i < c.vs.Count; i++) { var v = c.vs[i]; pos[i] = v.p - c.centro; nor[i] = v.n; uv[i] = v.uv; if (cor != null) cor[i] = v.c; }
                m.vertices = pos; m.uv = uv; if (cor != null) m.colors = cor;
                m.subMeshCount = c.subs.Count;
                for (int s = 0; s < c.subs.Count; s++) m.SetTriangles(c.subs[s], s, false);
                if (f.temN) { m.normals = nor; RenormalizarTampa(m, c, f.subs.Count); } else m.RecalculateNormals();
                if (f.temTang && f.temUV) m.RecalculateTangents();
                m.RecalculateBounds();
                var tam = c.max - c.min;
                lista.Add(new Pedaco { malha = m, centro = c.centro, tamanho = tam, fracaoVolume = c.volume, chato = Mathf.Min(tam.x, Mathf.Min(tam.y, tam.z)) < 0.008f });
            }
            return lista.ToArray();
        }

        // normais interpoladas podem sair com comprimento < 1 no corte
        static void RenormalizarTampa(Mesh m, Cru c, int subTampa)
        {
            var n = m.normals; bool mudou = false;
            for (int i = 0; i < n.Length; i++) { float q = n[i].sqrMagnitude; if (q > 1e-8f && Mathf.Abs(q - 1f) > 1e-3f) { n[i] /= Mathf.Sqrt(q); mudou = true; } }
            if (mudou) m.normals = n;
        }

        // ------------------------------------------------------------------ soltar os pedaços no mundo
        static Mesh cubo;
        static Mesh Cubo()
        {
            if (cubo != null) return cubo;
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cubo = g.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(g);
            return cubo;
        }

        /// <summary>
        /// Quebra um renderer em pedaços no mundo e devolve quantos nasceram. Malha ilegível: pedaços em caixa (grade) com o
        /// material do objeto. Não esconde o original — quem chama decide.
        /// </summary>
        public static int Soltar(Renderer r, int n, float massaTotal, Vector3 velocidade, Vector3 ponto, float espalhar,
                                 float amortLinear, float amortAngular, float sumirApos)
        {
            var tab = TabelaObjetosRua.Atual;
            var malha = MalhaOriginal(r);
            var mats = r.sharedMaterials;
            var tr = r.transform;
            var pai = GerentePedacos.Pasta(tr);
            int nasc = 0;
            Pedaco[] ps = malha != null ? Obter(malha, n) : null;
            if (ps != null && ps.Length > 0)
            {
                // material da tampa = o da submalha com mais triângulos (o "miolo" do objeto)
                int maior = 0; long tMaior = -1;
                for (int s = 0; s < malha.subMeshCount && s < mats.Length; s++) { long ic = (long)malha.GetIndexCount(s); if (ic > tMaior) { tMaior = ic; maior = s; } }
                var matsP = new Material[malha.subMeshCount + 1];
                for (int s = 0; s < malha.subMeshCount; s++) matsP[s] = mats.Length > 0 ? mats[Mathf.Min(s, mats.Length - 1)] : null;
                matsP[malha.subMeshCount] = mats.Length > 0 ? mats[Mathf.Min(maior, mats.Length - 1)] : null;
                var esc = tr.lossyScale;
                foreach (var p in ps)
                {
                    var tamMundo = Vector3.Scale(p.tamanho, esc);
                    if (Mathf.Max(tamMundo.x, Mathf.Max(tamMundo.y, tamMundo.z)) < tab.pedacoMinimo) continue;
                    var g = new GameObject(p.malha.name);
                    g.layer = r.gameObject.layer;
                    g.transform.SetPositionAndRotation(tr.TransformPoint(p.centro), tr.rotation);
                    g.transform.localScale = esc;
                    g.transform.SetParent(pai, true);
                    g.AddComponent<MeshFilter>().sharedMesh = p.malha;
                    var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterials = matsP; mr.shadowCastingMode = r.shadowCastingMode; mr.receiveShadows = r.receiveShadows;
                    if (p.chato) { var bc = g.AddComponent<BoxCollider>(); bc.size = Vector3.Max(p.malha.bounds.size, Vector3.one * 0.01f); bc.center = p.malha.bounds.center; }
                    else { var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = p.malha; mc.convex = true; }
                    Corpo(g, Mathf.Max(0.2f, massaTotal * p.fracaoVolume), velocidade, ponto, espalhar, amortLinear, amortAngular);
                    GerentePedacos.Registrar(g, sumirApos);
                    nasc++;
                }
                return nasc;
            }
            // sem malha legível: grade de caixas do tamanho do objeto
            var b = r.bounds;
            int lado = Mathf.Clamp(Mathf.RoundToInt(Mathf.Pow(n, 1f / 3f)), 1, 3);
            var tam = b.size / lado;
            for (int x = 0; x < lado; x++) for (int y = 0; y < lado; y++) for (int z = 0; z < lado; z++)
            {
                var g = new GameObject(r.name + "_caixa");
                g.layer = r.gameObject.layer;
                g.transform.position = b.min + Vector3.Scale(tam, new Vector3(x + 0.5f, y + 0.5f, z + 0.5f));
                g.transform.localScale = tam * 0.95f;
                g.transform.SetParent(pai, true);
                g.AddComponent<MeshFilter>().sharedMesh = Cubo();
                var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = mats.Length > 0 ? mats[0] : null;
                g.AddComponent<BoxCollider>();
                Corpo(g, Mathf.Max(0.2f, massaTotal / (lado * lado * lado)), velocidade, ponto, espalhar, amortLinear, amortAngular);
                GerentePedacos.Registrar(g, sumirApos);
                nasc++;
            }
            return nasc;
        }

        /// <summary>Solta um renderer inteiro (planta do vaso, tampa) como corpo rígido, sem fatiar.</summary>
        public static void SoltarInteiro(Renderer r, float massa, Vector3 velocidade, Vector3 ponto, float espalhar, float amortLinear, float amortAngular, float sumirApos)
        {
            var malha = MalhaOriginal(r); if (malha == null) return;
            var tr = r.transform;
            var g = new GameObject(r.name + "_solto");
            g.layer = r.gameObject.layer;
            g.transform.SetPositionAndRotation(tr.position, tr.rotation);
            g.transform.localScale = tr.lossyScale;
            g.transform.SetParent(GerentePedacos.Pasta(tr), true);
            g.AddComponent<MeshFilter>().sharedMesh = malha;
            var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterials = r.sharedMaterials; mr.shadowCastingMode = r.shadowCastingMode;
            if (malha.isReadable) { var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = malha; mc.convex = true; }
            else { var bc = g.AddComponent<BoxCollider>(); bc.center = malha.bounds.center; bc.size = malha.bounds.size; }
            Corpo(g, massa, velocidade, ponto, espalhar, amortLinear, amortAngular);
            GerentePedacos.Registrar(g, sumirApos);
        }

        static void Corpo(GameObject g, float massa, Vector3 vel, Vector3 ponto, float espalhar, float amortL, float amortA)
        {
            var rb = g.AddComponent<Rigidbody>();
            rb.mass = massa; rb.linearDamping = amortL; rb.angularDamping = amortA;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            float perto = 1f - Mathf.Clamp01(Vector3.Distance(g.transform.position, ponto) / 2f);
            rb.linearVelocity = vel * (0.5f + perto) + Random.insideUnitSphere * espalhar + Vector3.up * espalhar * 0.5f;
            rb.angularVelocity = Random.insideUnitSphere * 5f;
        }
    }

    /// <summary>
    /// Pedaços vivos: somem encolhendo depois do tempo de cada um, e com teto global (os mais velhos saem primeiro).
    /// Pai dos pedaços = "GTA4_Pedacos" dentro da RAIZ do objeto quebrado (ReeloCityBairros), para o trânsito tratar como coisa do mapa
    /// (TrafegoCidade.DoMapa: o carro passa por cima de entulho em vez de parar para sempre).
    /// </summary>
    public class GerentePedacos : MonoBehaviour
    {
        class Vivo { public GameObject g; public float nasc, sumir, inicioSumir = -1f; public Vector3 escala; public bool desativar; }
        static GerentePedacos inst;
        readonly LinkedList<Vivo> vivos = new LinkedList<Vivo>();
        static readonly Dictionary<int, Transform> pastas = new Dictionary<int, Transform>();
        public static int Vivos => inst != null ? inst.vivos.Count : 0;

        static GerentePedacos Inst
        {
            get
            {
                if (inst == null) { var g = new GameObject("GTA4_GerentePedacos"); inst = g.AddComponent<GerentePedacos>(); }
                return inst;
            }
        }

        public static Transform Pasta(Transform origem)
        {
            var raiz = origem.root;
            int id = raiz.GetInstanceID();
            if (pastas.TryGetValue(id, out var p) && p != null) return p;
            var g = new GameObject("GTA4_Pedacos");
            g.transform.SetParent(raiz, false);
            pastas[id] = g.transform;
            return g.transform;
        }

        /// <param name="sumirApos">s até começar a sumir (0 = só pelo teto).</param>
        /// <param name="desativar">objeto da cena (não destrói: só desativa no fim).</param>
        public static void Registrar(GameObject g, float sumirApos, bool desativar = false)
        {
            if (g == null) return;
            var i = Inst;
            i.vivos.AddLast(new Vivo { g = g, nasc = Time.time, sumir = sumirApos, escala = g.transform.localScale, desativar = desativar });
        }

        void Update()
        {
            var tab = TabelaObjetosRua.Atual;
            float agora = Time.time, dur = Mathf.Max(0.05f, tab.duracaoSumir);
            int excesso = vivos.Count - tab.tetoPedacos;
            var no = vivos.First;
            while (no != null)
            {
                var prox = no.Next; var v = no.Value;
                if (v.g == null) { vivos.Remove(no); no = prox; continue; }
                if (v.inicioSumir < 0f && (excesso > 0 || (v.sumir > 0f && agora - v.nasc >= v.sumir))) { v.inicioSumir = agora; if (excesso > 0) excesso--; }
                if (v.inicioSumir >= 0f)
                {
                    float k = (agora - v.inicioSumir) / dur;
                    if (k >= 1f)
                    {
                        if (v.desativar) { v.g.SetActive(false); v.g.transform.localScale = v.escala; } else Destroy(v.g);
                        vivos.Remove(no);
                    }
                    else v.g.transform.localScale = v.escala * (1f - k * k);
                }
                no = prox;
            }
        }
    }
}
