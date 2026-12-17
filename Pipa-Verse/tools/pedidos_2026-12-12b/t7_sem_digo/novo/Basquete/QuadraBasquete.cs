using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Quadras
{
    /// <summary>Uma cesta: centro do aro no referencial da quadra (x lateral, z comprimento), raio e se é a baixa (enterrada).</summary>
    public class Cesta
    {
        public Vector3 aroLocal; public float raio; public bool baixa; public int lado;
        public Vector3 Mundo(Transform q) => q.TransformPoint(aroLocal);
    }

    /// <summary>Bola de basquete: na mão de um atleta (segue a trilha do Blender) ou solta (física da quadra).</summary>
    public class Bola
    {
        public Transform t; public Vector3 v; public Atleta dono; public Vector3 ant;
        /// <summary>Último arremesso (para contar 1 ou 2 pontos e quem fez) e passe em voo (para quem vai receber).</summary>
        public Atleta arremessou, passeDe, passePara; public float distArremesso, lancouEm = -9f, chegaEm; public Vector3 chegaPos;
        public bool emArremesso, desviada;
        public bool Solta => dono == null;
        public Vector3 Pos => t.position;
    }

    /// <summary>
    /// A quadra de basquete da Praça do Vento (Quadra_basquete/Quadra_piso_tabelas, ReeloCity, 16/10/2026): tabelas baixadas para a
    /// altura do Blender (aro a 2,336 m = 3,05 m na escala do personagem), cesta baixa da enterrada ao lado (aro a 1,64 m), as bolas e
    /// a física delas (g 9,81; chão 0,8; aro 0,6; tabela 0,75; alambrado 0,5) e a conferência de cesta (bola descendo por dentro do aro).
    /// </summary>
    public class QuadraBasquete : MonoBehaviour
    {
        public const float G = 9.81f, E_CHAO = 0.8f, E_ARO = 0.6f, E_TABELA = 0.75f, E_ALAMBRADO = 0.5f, TUBO_ARO = 0.01f;
        public const float TRES = 6.75f, LANCE = 4.22f, MEIA_X = 7.5f, MEIA_Z = 14f, CERCA_X = 9.45f, CERCA_Z = 15.95f;
        const float BX_ARO = -8.37f, BX_TABELA = -8.59f, BX_COLUNA = -9.2f;

        public static QuadraBasquete Instancia { get; private set; }
        public Transform quadra; public float chaoLocal = 0.03f;
        public readonly List<Cesta> cestas = new List<Cesta>();
        public readonly List<Bola> bolas = new List<Bola>();
        float tabelaY0, tabelaY1;
        /// <summary>Cesta feita: (cesta, bola, quem arremessou ou null, distância do arremesso).</summary>
        public System.Action<Cesta, Bola> AoCesta;
        static float procurarEm;

        /// <summary>A quadra da cena (cria na 1ª chamada; null se a cena não tem a quadra).</summary>
        public static QuadraBasquete Obter()
        {
            if (Instancia != null) return Instancia;
            if (Time.time < procurarEm) return null;
            procurarEm = Time.time + 2f;
            var go = GameObject.Find("Quadra_piso_tabelas");
            if (go == null || !Dados.Carregar()) return null;
            var mf = go.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) return null;
            var q = new GameObject("QuadraBasquete").AddComponent<QuadraBasquete>();
            q.Montar(go.transform, mf);
            return Instancia = q;
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Montar(Transform t, MeshFilter mf)
        {
            quadra = t;
            // tabelas na altura do Blender: a estrutura das tabelas (acima de 1 m, |x| < 2,5, além de |z| = 12) desce o mesmo tanto
            var m = Instantiate(mf.sharedMesh); m.name = mf.sharedMesh.name + "_basquete";
            var v = m.vertices; float yAro = 0f; int nAro = 0;
            var mn = new[] { Vector3.one * 99f, Vector3.one * 99f }; var mx = new[] { -Vector3.one * 99f, -Vector3.one * 99f }; var cont = new int[2];
            for (int i = 0; i < v.Length; i++)                                   // só o anel do aro (o suporte fica em |x| = 0,3)
                if (v[i].y > 3.02f && v[i].y < 3.10f && Mathf.Abs(v[i].x) < 0.27f && Mathf.Abs(v[i].z) > 12f)
                { yAro += v[i].y; nAro++; int s = v[i].z > 0 ? 1 : 0; mn[s] = Vector3.Min(mn[s], v[i]); mx[s] = Vector3.Max(mx[s], v[i]); cont[s]++; }
            for (int i = 0; i < v.Length; i++) if (v[i].y < 0.1f) chaoLocal = Mathf.Max(chaoLocal, v[i].y);
            if (nAro == 0) { Debug.LogWarning("[Basquete] aro não achado na malha da quadra"); yAro = 3.06f; } else yAro /= nAro;
            float novoY = chaoLocal + Dados.AltAro, desce = yAro - novoY;
            for (int i = 0; i < v.Length; i++) if (v[i].y > 1f && Mathf.Abs(v[i].x) < 2.5f && Mathf.Abs(v[i].z) > 12f) v[i].y -= desce;
            m.vertices = v; m.RecalculateBounds(); mf.sharedMesh = m;
            var mc = mf.GetComponent<MeshCollider>(); if (mc != null) mc.sharedMesh = m;
            tabelaY0 = 2.92f - desce; tabelaY1 = 3.97f - desce;
            for (int s = 0; s < 2; s++)
            {
                if (cont[s] == 0) continue;
                var c = (mn[s] + mx[s]) / 2f; float r = Mathf.Max(0.15f, (mx[s].x - mn[s].x) / 2f - TUBO_ARO);
                cestas.Add(new Cesta { aroLocal = new Vector3(c.x, novoY, c.z), raio = r, lado = s == 1 ? 1 : -1 });
            }
            CriarCestaBaixa();
            Debug.Log($"[Basquete] quadra pronta: tabelas desceram {desce:F2} m (aro a {Dados.AltAro:F2} m), {cestas.Count} cestas, {Dados.A.Count} animações");
        }

        public Cesta CestaDoLado(int lado) { foreach (var c in cestas) if (!c.baixa && c.lado == lado) return c; return null; }
        public Cesta CestaBaixa { get { foreach (var c in cestas) if (c.baixa) return c; return null; } }
        public Vector3 Mundo(Vector3 local) => quadra.TransformPoint(local);
        public Vector3 Local(Vector3 mundo) => quadra.InverseTransformPoint(mundo);
        /// <summary>Ponto no chão da quadra (x lateral, z ao longo), no mundo.</summary>
        public Vector3 Chao(float x, float z) => quadra.TransformPoint(new Vector3(x, chaoLocal, z));
        public bool Dentro(Vector3 p, float margem) { var l = Local(p); return Mathf.Abs(l.x) < CERCA_X + margem && Mathf.Abs(l.z) < CERCA_Z + margem && Mathf.Abs(l.y) < 3f; }
        /// <summary>Ponto do chão relativo a uma cesta: x lateral, d = metros a partir do aro para o meio da quadra.</summary>
        public Vector3 DaCesta(Cesta c, float x, float d) => Chao(c.aroLocal.x + x, c.aroLocal.z - Mathf.Sign(c.aroLocal.z) * d);
        public float DistCesta(Cesta c, Vector3 p) { var w = c.Mundo(quadra); w.y = p.y; return Vector3.Distance(w, p); }

        // ------------------------------------------------------------------ cesta baixa (enterradas)
        void CriarCestaBaixa()
        {
            var raiz = new GameObject("CestaBaixa_enterrada").transform; raiz.SetParent(quadra, false);
            float yA = chaoLocal + Dados.AltAroBaixo; var cinza = new Color(0.2f, 0.21f, 0.23f);
            Peca(PrimitiveType.Cylinder, raiz, new Vector3(BX_COLUNA, (chaoLocal + yA + 0.5f) / 2f, 0f), new Vector3(0.09f, (yA + 0.5f - chaoLocal) / 2f, 0.09f), cinza, true);
            Peca(PrimitiveType.Cube, raiz, new Vector3((BX_COLUNA + BX_TABELA) / 2f, yA + 0.42f, 0f), new Vector3(BX_TABELA - BX_COLUNA, 0.06f, 0.06f), cinza, false);
            Peca(PrimitiveType.Cube, raiz, new Vector3(BX_TABELA - 0.025f, yA + 0.2f, 0f), new Vector3(0.05f, 0.62f, 0.92f), new Color(0.93f, 0.93f, 0.9f), true);
            var aro = new GameObject("Aro_baixo"); aro.transform.SetParent(raiz, false); aro.transform.localPosition = new Vector3(BX_ARO, yA, 0f);
            aro.AddComponent<MeshFilter>().sharedMesh = Toro(0.172f, 0.01f);
            aro.AddComponent<MeshRenderer>().sharedMaterial = Material(new Color(0.95f, 0.35f, 0.05f));
            cestas.Add(new Cesta { aroLocal = new Vector3(BX_ARO, yA, 0f), raio = 0.172f, baixa = true, lado = 0 });
        }

        public static Material Material(Color c)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh); m.color = c; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); return m;
        }
        static void Peca(PrimitiveType t, Transform pai, Vector3 pos, Vector3 esc, Color c, bool colisor)
        {
            var g = GameObject.CreatePrimitive(t); g.transform.SetParent(pai, false); g.transform.localPosition = pos; g.transform.localScale = esc;
            g.GetComponent<Renderer>().sharedMaterial = Material(c);
            if (!colisor) Destroy(g.GetComponent<Collider>());
        }
        static Mesh Toro(float R, float r)
        {
            int n = 40, k = 8; var vs = new Vector3[n * k]; var tri = new int[n * k * 6];
            for (int i = 0; i < n; i++) for (int j = 0; j < k; j++)
                {
                    float a = 2 * Mathf.PI * i / n, b = 2 * Mathf.PI * j / k;
                    vs[i * k + j] = new Vector3((R + r * Mathf.Cos(b)) * Mathf.Cos(a), r * Mathf.Sin(b), (R + r * Mathf.Cos(b)) * Mathf.Sin(a));
                }
            int t = 0;
            for (int i = 0; i < n; i++) for (int j = 0; j < k; j++)
                {
                    int a0 = i * k + j, a1 = ((i + 1) % n) * k + j, b0 = i * k + (j + 1) % k, b1 = ((i + 1) % n) * k + (j + 1) % k;
                    tri[t++] = a0; tri[t++] = b0; tri[t++] = a1; tri[t++] = a1; tri[t++] = b0; tri[t++] = b1;
                }
            var m = new Mesh { vertices = vs, triangles = tri }; m.RecalculateNormals(); return m;
        }

        // ------------------------------------------------------------------ bolas
        static Material matBola;
        public Bola NovaBola(Vector3 pos)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name = "BolaBasquete";
            Destroy(g.GetComponent<Collider>());
            g.transform.localScale = Vector3.one * Dados.RaioBola * 2f;
            if (matBola == null)
            {
                var tex = new Texture2D(256, 128); var px = new Color[256 * 128]; var laranja = new Color(0.86f, 0.38f, 0.1f); var gomo = new Color(0.12f, 0.06f, 0.03f);
                for (int y = 0; y < 128; y++) for (int x = 0; x < 256; x++)
                    {
                        float u = x / 256f, w = y / 128f; bool linha = Mathf.Abs(w - 0.5f) < 0.012f;
                        for (int q = 0; q < 4; q++) linha |= Mathf.Abs(u - q * 0.25f) < 0.006f;
                        linha |= Mathf.Abs(w - (0.5f + 0.32f * Mathf.Sin(2 * Mathf.PI * u * 2f))) < 0.012f;   // as duas costuras curvas
                        px[y * 256 + x] = linha ? gomo : laranja * (0.92f + 0.08f * Mathf.PerlinNoise(x * 0.4f, y * 0.4f));
                    }
                tex.SetPixels(px); tex.Apply();
                matBola = Material(Color.white); matBola.mainTexture = tex; if (matBola.HasProperty("_BaseMap")) matBola.SetTexture("_BaseMap", tex);
                if (matBola.HasProperty("_Smoothness")) matBola.SetFloat("_Smoothness", 0.25f);
            }
            g.GetComponent<Renderer>().sharedMaterial = matBola;
            var b = new Bola { t = g.transform }; b.t.position = pos; b.ant = pos; bolas.Add(b); return b;
        }

        public void RemoverBola(Bola b)
        {
            if (b == null) return;
            if (b.dono != null) b.dono.PerdeuBola();
            bolas.Remove(b); if (b.t != null) Destroy(b.t.gameObject);
        }

        /// <summary>Solta a bola com velocidade para chegar em 'alvo' em T segundos (arremesso ou passe).</summary>
        public void Lancar(Bola b, Vector3 alvo, float T)
        {
            if (b.dono != null) b.dono.PerdeuBola();
            b.dono = null; b.v = (alvo - b.Pos - 0.5f * new Vector3(0f, -G, 0f) * T * T) / T; b.lancouEm = Time.time; b.chegaEm = Time.time + T; b.chegaPos = alvo;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0f) return;
            foreach (var b in bolas.ToArray())
            {
                if (b.t == null) { bolas.Remove(b); continue; }
                if (b.Solta) Fisica(b, dt);
                Conferir(b);
                b.ant = b.Pos;
                if (!Dentro(b.Pos, 1f)) { b.t.position = Chao(0f, 0f) + Vector3.up * Dados.RaioBola; b.v = Vector3.zero; if (b.dono != null) b.dono.PerdeuBola(); b.dono = null; }
            }
        }

        public bool NoChao(Bola b) => Local(b.Pos).y < chaoLocal + Dados.RaioBola + 0.03f && Mathf.Abs(b.v.y) < 0.6f;

        void Fisica(Bola b, float dt)
        {
            int sub = 4; float h = dt / sub; float r = Dados.RaioBola;
            for (int s = 0; s < sub; s++)
            {
                b.v.y -= G * h;
                var pl = Local(b.Pos + b.v * h); var vl = quadra.InverseTransformDirection(b.v);
                if (pl.y < chaoLocal + r)
                {
                    pl.y = chaoLocal + r;
                    if (vl.y < -0.6f) { vl.y = -vl.y * E_CHAO; vl.x *= 0.9f; vl.z *= 0.9f; }
                    else { vl.y = 0f; float f = Mathf.Exp(-0.7f * h); vl.x *= f; vl.z *= f; if (new Vector2(vl.x, vl.z).magnitude < 0.03f) vl.x = vl.z = 0f; }
                }
                if (Mathf.Abs(pl.x) > CERCA_X - r) { pl.x = Mathf.Sign(pl.x) * (CERCA_X - r); if (vl.x * pl.x > 0) vl.x = -vl.x * E_ALAMBRADO; }
                if (Mathf.Abs(pl.z) > CERCA_Z - r) { pl.z = Mathf.Sign(pl.z) * (CERCA_Z - r); if (vl.z * pl.z > 0) vl.z = -vl.z * E_ALAMBRADO; }
                if (Mathf.Abs(pl.x) < 0.9f + r && pl.y > tabelaY0 - r && pl.y < tabelaY1 + r)            // tabelas da quadra (face em |z| = 12,77)
                {
                    float fz = 12.77f - r;
                    if (Mathf.Abs(pl.z) > fz && Mathf.Abs(pl.z) < 12.83f + r && vl.z * pl.z > 0) { pl.z = Mathf.Sign(pl.z) * fz; vl.z = -vl.z * E_TABELA; }
                }
                float yb = chaoLocal + Dados.AltAroBaixo;                                                    // tabela da cesta baixa
                if (Mathf.Abs(pl.z) < 0.46f + r && pl.y > yb - 0.11f - r && pl.y < yb + 0.51f + r && pl.x < BX_TABELA + r && pl.x > BX_TABELA - 0.05f - r && vl.x < 0)
                { pl.x = BX_TABELA + r; vl.x = -vl.x * E_TABELA; }
                foreach (var c in cestas)                                                                    // aros (toro)
                {
                    var d = pl - c.aroLocal; var hz = new Vector3(d.x, 0f, d.z);
                    var q = c.aroLocal + (hz.sqrMagnitude > 1e-6f ? hz.normalized : Vector3.right) * c.raio;
                    var n = pl - q; float dist = n.magnitude;
                    if (dist < r + TUBO_ARO && dist > 1e-5f)
                    {
                        n /= dist; pl = q + n * (r + TUBO_ARO);
                        float vn = Vector3.Dot(vl, n);
                        if (vn < 0f) { var vt = vl - n * vn; vl = vt * 0.85f - n * vn * E_ARO; }
                    }
                }
                b.t.position = Mundo(pl); b.v = quadra.TransformDirection(vl);
            }
            var hv = new Vector3(b.v.x, 0f, b.v.z);
            if (hv.sqrMagnitude > 1e-4f) b.t.Rotate(Vector3.Cross(Vector3.up, hv.normalized), hv.magnitude / r * Mathf.Rad2Deg * dt, Space.World);
        }

        void Conferir(Bola b)
        {
            var a = b.ant; var p = b.Pos;
            foreach (var c in cestas)
            {
                var w = c.Mundo(quadra);
                if (!(a.y >= w.y && p.y < w.y)) continue;
                float u = (a.y - w.y) / Mathf.Max(1e-5f, a.y - p.y); var x = Vector3.Lerp(a, p, u);
                if (new Vector2(x.x - w.x, x.z - w.z).magnitude > c.raio - Dados.RaioBola * 0.25f) continue;
                AoCesta?.Invoke(c, b);
                b.emArremesso = false;
            }
        }
    }
}
