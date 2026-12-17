using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.AvatarProprio
{
    /// <summary>
    /// 03/11/2026 (Eduardo: "com alguns bonés o cabelo atravessa o chapéu, com outros não"): regra do cabelo debaixo do chapéu,
    /// POR CATEGORIA, no catálogo (Catalogo.asset → <see cref="CatalogoAvatar.cabeloChapeu"/>). Medido no disco:
    /// · só 33 dos 86 cabelos ainda têm o blendshape "hair_geo_blendShape" do Genies (a reextração de 14/10 regravou as malhas
    ///   "_9/_10" sem ele; 17 cabelos nunca tiveram) — o modo 1 dos bonés não fazia nada nos outros 53;
    /// · chapéu de aba, bucket, chapéu de espinhos, capacete de aviador e fones vinham com modo 0 (o cabelo nem era mexido).
    /// Agora toda peça das categorias da regra mede a casca do chapéu na malha e empurra para dentro dela todo vértice de
    /// cabelo que passaria (raio a partir do centro do crânio): vale para qualquer cabelo, chapéu e tipo de corpo.
    /// </summary>
    [System.Serializable]
    public class RegraCabeloChapeu
    {
        /// <summary>Liga a regra (desligada = só o modoCabeloChapeu de cada peça, como antes de 03/11/2026).</summary>
        public bool ativo = true;
        /// <summary>Categorias de roupa que cobrem a cabeça (o cabelo é encaixado debaixo delas).</summary>
        public List<string> categorias = new List<string> { "Hat" };
        /// <summary>Distância (m) que o cabelo fica por dentro da superfície interna do chapéu.</summary>
        public float folga = 0.007f;   // 03/11/2026: 4 mm deixava 1–3 fios do aviador e do fone floral fora com o avatar animado
        /// <summary>
        /// Cobertura mínima do alto da cabeça (0–1, fração das direções acima do centro do crânio que batem no chapéu) para o
        /// cabelo também ser achatado pelo blendshape do Genies (bonés e gorros ~0,6+; fone de ouvido ~0,1 só encaixa).
        /// </summary>
        public float coberturaAchatar = 0.35f;
        /// <summary>Faixa (m) do topo do crânio usada para medir a largura da cabeça e achar o centro dela.</summary>
        public float faixaCranio = 0.10f;

        /// <summary>A peça é chapéu pela regra (roupa de uma das <see cref="categorias"/>).</summary>
        public bool EhChapeu(PecaAvatar p) => p != null && p.tipo == TipoPeca.Roupa && categorias != null && categorias.Contains(p.categoria);
        /// <summary>A entrada do catálogo é chapéu pela regra.</summary>
        public bool EhChapeu(EntradaCatalogo e) => e != null && e.tipo == TipoPeca.Roupa && categorias != null && categorias.Contains(e.categoria);
    }

    /// <summary>
    /// Encaixe do cabelo debaixo do chapéu (03/11/2026, Lei do Eduardo: nenhuma malha atravessa outra). A casca do chapéu é
    /// guardada numa grade de direções (ângulo do alto × ângulo em volta) a partir do centro do crânio; para cada vértice do
    /// cabelo o raio centro→vértice procura a PRIMEIRA superfície do chapéu (a interna). Vértice além dela (atravessando o
    /// chapéu) volta para <c>superfície − folga</c> no mesmo raio. Cabelo que não fica debaixo do chapéu (mecha abaixo da aba,
    /// rabo de cavalo nas costas) não é mexido. Tudo no espaço do corpo (malhas do catálogo já estão nele), em cache.
    /// </summary>
    public static class CabeloSobChapeu
    {
        const int NT = 48, NF = 96;   // linhas (0..180° do alto) e colunas (0..360° em volta) da grade de direções

        /// <summary>Casca de um chapéu (ou de vários) vista do centro do crânio.</summary>
        public class Casca
        {
            public Vector3 centro;
            /// <summary>3 vértices por triângulo.</summary>
            public readonly List<Vector3> tv = new List<Vector3>();
            public readonly List<int>[] grade = new List<int>[NT * NF];
            /// <summary>Fração das direções de cima (acima do centro do crânio) cobertas pelo chapéu (0–1).</summary>
            public float cobertura;
            public string chave;
        }

        static readonly Dictionary<string, Casca> cascas = new Dictionary<string, Casca>();
        static readonly Dictionary<string, Mesh> encaixados = new Dictionary<string, Mesh>();

        /// <summary>04/11/2026 (agente F, memória): a cidade saiu — destrói os cabelos encaixados (cópias) e zera as cascas.</summary>
        public static void Soltar()
        {
            // 11/12/2026 (item 2): o cabelo encaixado que o avatar do jogador (vivo no quarto) ainda usa fica
            var vivas = Application.isPlaying ? EmUsoVivo.Malhas() : new HashSet<Mesh>();
            var ficam = new List<KeyValuePair<string, Mesh>>();
            foreach (var kv in encaixados) if (kv.Value != null && vivas.Contains(kv.Value)) ficam.Add(kv);
            if (Application.isPlaying) foreach (var m in encaixados.Values) if (m != null && m.name.EndsWith("_sobChapeu") && !vivas.Contains(m)) Object.Destroy(m);
            encaixados.Clear();
            foreach (var kv in ficam) encaixados[kv.Key] = kv.Value;
            cascas.Clear();
        }

        /// <summary>
        /// Centro do crânio pela malha da pele (topo da cabeça menos meia largura dela, medida na faixa de cima). Null se não der.
        /// <paramref name="matrizes"/> leva cada malha ao espaço comum (null = já estão nele).
        /// </summary>
        public static Vector3? CentroCranio(IList<Mesh> pele, IList<Matrix4x4> matrizes, float faixa)
        {
            float topo = float.MinValue;
            var todos = new List<Vector3>();
            for (int i = 0; i < pele.Count; i++)
            {
                if (pele[i] == null || !pele[i].isReadable) continue;
                var v = pele[i].vertices;
                var m = matrizes != null ? matrizes[i] : Matrix4x4.identity;
                foreach (var x in v) { var w = m.MultiplyPoint3x4(x); todos.Add(w); if (w.y > topo) topo = w.y; }
            }
            if (todos.Count == 0) return null;
            float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
            foreach (var w in todos)
            {
                if (w.y < topo - faixa) continue;
                x0 = Mathf.Min(x0, w.x); x1 = Mathf.Max(x1, w.x); z0 = Mathf.Min(z0, w.z); z1 = Mathf.Max(z1, w.z);
            }
            if (x0 == float.MaxValue || x1 - x0 < 0.02f) return null;
            return new Vector3((x0 + x1) * 0.5f, topo - (x1 - x0) * 0.5f, (z0 + z1) * 0.5f);
        }

        static void Direcao(Vector3 d, out int linha, out int coluna)
        {
            float teta = Mathf.Acos(Mathf.Clamp(d.y, -1f, 1f));
            float fi = Mathf.Atan2(d.z, d.x);
            linha = Mathf.Clamp(Mathf.FloorToInt(teta / Mathf.PI * NT), 0, NT - 1);
            coluna = ((Mathf.FloorToInt((fi + Mathf.PI) / (2f * Mathf.PI) * NF) % NF) + NF) % NF;
        }

        /// <summary>
        /// Mede a casca das malhas do chapéu (cada uma com a matriz que a leva ao espaço comum; null = já estão nele) vista de
        /// <paramref name="centro"/>. Em cache quando <paramref name="chave"/> não é null.
        /// </summary>
        public static Casca Medir(IList<Mesh> malhas, IList<Matrix4x4> matrizes, Vector3 centro, string chave = null)
        {
            if (chave != null && cascas.TryGetValue(chave, out var pronta)) return pronta;
            var c = new Casca { centro = centro, chave = chave };
            var coberta = new bool[NT * NF];
            for (int im = 0; im < malhas.Count; im++)
            {
                var malha = malhas[im];
                if (malha == null || !malha.isReadable) continue;
                var m = matrizes != null ? matrizes[im] : Matrix4x4.identity;
                var v = malha.vertices; var tri = malha.triangles;
                var lin = new int[3]; var col = new int[3];
                for (int t = 0; t + 2 < tri.Length; t += 3)
                {
                    int idx = c.tv.Count;
                    for (int k = 0; k < 3; k++)
                    {
                        var p = m.MultiplyPoint3x4(v[tri[t + k]]);
                        c.tv.Add(p);
                        var d = p - centro;
                        if (d.sqrMagnitude < 1e-10f) d = Vector3.up;
                        Direcao(d.normalized, out lin[k], out col[k]);
                    }
                    int l0 = Mathf.Min(lin[0], Mathf.Min(lin[1], lin[2])), l1 = Mathf.Max(lin[0], Mathf.Max(lin[1], lin[2]));
                    // menor arco em volta que contém as 3 colunas: fica de fora o maior vão entre elas
                    var cs = new[] { col[0], col[1], col[2] }; System.Array.Sort(cs);
                    int vao0 = cs[1] - cs[0], vao1 = cs[2] - cs[1], vao2 = cs[0] + NF - cs[2];
                    int ini, comp;
                    if (vao2 >= vao0 && vao2 >= vao1) { ini = cs[0]; comp = cs[2] - cs[0]; }
                    else if (vao0 >= vao1) { ini = cs[1]; comp = cs[0] + NF - cs[1]; }
                    else { ini = cs[2]; comp = cs[1] + NF - cs[2]; }
                    // cobertura (sem folga de grade)
                    for (int l = l0; l <= l1; l++) for (int k = 0; k <= comp; k++) coberta[l * NF + (ini + k) % NF] = true;
                    // grade com 2 células de folga (a aresta do triângulo curva na esfera); perto do polo: a linha inteira
                    int g0 = Mathf.Max(0, l0 - 2), g1 = Mathf.Min(NT - 1, l1 + 2);
                    bool todaVolta = g0 <= 1 || g1 >= NT - 2 || comp + 4 >= NF;
                    for (int l = g0; l <= g1; l++)
                    {
                        int n = todaVolta ? NF : comp + 5, s = todaVolta ? 0 : ini - 2;
                        for (int k = 0; k < n; k++)
                        {
                            int cel = l * NF + ((s + k) % NF + NF) % NF;
                            (c.grade[cel] ??= new List<int>()).Add(idx);
                        }
                    }
                }
            }
            int cima = 0, total = 0;
            for (int l = 0; l < NT / 2; l++) for (int k = 0; k < NF; k++) { total++; if (coberta[l * NF + k]) cima++; }
            c.cobertura = total > 0 ? (float)cima / total : 0f;
            if (chave != null) cascas[chave] = c;
            return c;
        }

        /// <summary>
        /// Distância do centro do crânio até a PRIMEIRA superfície do chapéu na direção <paramref name="dir"/> (unitária);
        /// infinito se o chapéu não cobre essa direção.
        /// </summary>
        public static float Superficie(Casca c, Vector3 dir)
        {
            Direcao(dir, out var l, out var k);
            var lista = c.grade[l * NF + k];
            if (lista == null) return float.PositiveInfinity;
            float melhor = float.PositiveInfinity;
            var o = c.centro;
            foreach (var i in lista)
            {
                // Möller–Trumbore, dos dois lados
                Vector3 a = c.tv[i], e1 = c.tv[i + 1] - a, e2 = c.tv[i + 2] - a;
                var p = Vector3.Cross(dir, e2); float det = Vector3.Dot(e1, p);
                if (det > -1e-12f && det < 1e-12f) continue;
                float inv = 1f / det; var s = o - a;
                float u = Vector3.Dot(s, p) * inv; if (u < 0f || u > 1f) continue;
                var q = Vector3.Cross(s, e1);
                float w = Vector3.Dot(dir, q) * inv; if (w < 0f || u + w > 1f) continue;
                float t = Vector3.Dot(e2, q) * inv;
                if (t > 1e-5f && t < melhor) melhor = t;
            }
            return melhor;
        }

        /// <summary>
        /// Malha do cabelo encaixada debaixo do chapéu (cópia em cache; a original nunca é mexida). <paramref name="achatar"/>:
        /// antes do encaixe aplica o blendshape "hair_geo_blendShape" do Genies (quando a malha tem) direto nos vértices e tira
        /// os blendshapes da cópia. Devolve a própria malha se nada precisou mudar.
        /// </summary>
        public static Mesh Encaixar(Mesh cabelo, Casca casca, bool achatar, float folga)
        {
            if (cabelo == null || casca == null || !cabelo.isReadable) return cabelo;
            var chave = cabelo.GetInstanceID() + "|" + casca.chave + "|" + achatar + "|" + folga.ToString("0.0000");
            if (casca.chave != null && encaixados.TryGetValue(chave, out var pronta) && pronta != null) return pronta;

            var v = cabelo.vertices;
            Vector3[] n = null;
            bool mudou = false;
            int bs = achatar ? cabelo.GetBlendShapeIndex(AvatarMontado.ChaveCabeloSobChapeu) : -1;
            if (bs >= 0 && cabelo.GetBlendShapeFrameCount(bs) > 0)
            {
                int fr = cabelo.GetBlendShapeFrameCount(bs) - 1;
                var dv = new Vector3[v.Length]; var dn = new Vector3[v.Length]; var dt = new Vector3[v.Length];
                cabelo.GetBlendShapeFrameVertices(bs, fr, dv, dn, dt);
                n = cabelo.normals;
                for (int i = 0; i < v.Length; i++)
                {
                    v[i] += dv[i];
                    if (n != null && n.Length == v.Length) n[i] = (n[i] + dn[i]).normalized;
                }
                mudou = true;
            }
            int movidos = 0;
            for (int i = 0; i < v.Length; i++)
            {
                var d = v[i] - casca.centro; float r = d.magnitude;
                if (r < 1e-5f) continue;
                var dir = d / r;
                float sup = Superficie(casca, dir);
                if (float.IsPositiveInfinity(sup) || r <= sup - folga) continue;
                v[i] = casca.centro + dir * Mathf.Max(0f, sup - folga);
                movidos++;
            }
            if (!mudou && movidos == 0) { if (casca.chave != null) encaixados[chave] = cabelo; return cabelo; }
            var nova = Object.Instantiate(cabelo);
            nova.name = cabelo.name + "_sobChapeu";
            if (bs >= 0) nova.ClearBlendShapes();   // o achatamento já está nos vértices
            nova.vertices = v;
            if (n != null && n.Length == v.Length) nova.normals = n;
            nova.RecalculateBounds();
            if (casca.chave != null) encaixados[chave] = nova;
            return nova;
        }

        /// <summary>
        /// Solta da memória as cópias encaixadas que nenhum SkinnedMeshRenderer usa mais (a conferência de todos os cabelos ×
        /// todos os chapéus cria centenas). Renderer inativo e sem pai = já saiu de uma remontagem (vai ser destruído).
        /// </summary>
        public static int DescartarSemUso()
        {
            var emUso = new HashSet<Mesh>();
            foreach (var r in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r == null || r.sharedMesh == null) continue;
                if (!r.gameObject.activeSelf && r.transform.parent == null) continue;
                emUso.Add(r.sharedMesh);
            }
            int n = 0;
            foreach (var k in new List<string>(encaixados.Keys))
            {
                var m = encaixados[k];
                if (m != null && emUso.Contains(m)) continue;
                encaixados.Remove(k);
                if (m != null && m.name.EndsWith("_sobChapeu")) { Object.Destroy(m); n++; }
            }
            return n;
        }

        /// <summary>
        /// Conferência (Play): quantos vértices de <paramref name="cabelo"/> (já no espaço comum) passam da primeira superfície
        /// do chapéu além de <paramref name="tolerancia"/> metros. Zero = nenhum fio atravessa o chapéu.
        /// </summary>
        public static int ContarAtravessando(Casca casca, IList<Vector3> cabelo, float tolerancia)
        {
            int fora = 0;
            foreach (var p in cabelo)
            {
                var d = p - casca.centro; float r = d.magnitude;
                if (r < 1e-5f) continue;
                float sup = Superficie(casca, d / r);
                if (!float.IsPositiveInfinity(sup) && r > sup + tolerancia) fora++;
            }
            return fora;
        }
    }
}
