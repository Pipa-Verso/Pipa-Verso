using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Troca os pisos planos (asfalto, calçada, grama, terra) por malhas com relevo gerado por
    /// tools/chao_irregular.py (grades de altura em Cenario/ChaoIrregular). Cada piso ganha MeshCollider exato
    /// (antes a rua e as calçadas não tinham colisão própria: o pé pisava numa caixa em y=0).
    /// Coordenadas das grades = manifesto (three); o glTFast espelha x, então x_unity = -x.
    /// </summary>
    public static class ChaoIrregular
    {
        const string Pasta = "Assets/PipaVerse/Cenario/ChaoIrregular";
        const string Raiz = "ChaoIrregular";
        const int BLOCO = 200;   // células por lado de cada pedaço (culling e colisão por região)

        [MenuItem("Pipa Verse/Chão/Aplicar relevo irregular")]
        public static string Aplicar()
        {
            var indice = JObject.Parse(File.ReadAllText(Pasta + "/indice.json"));
            var antigo = GameObject.Find(Raiz);
            if (antigo != null) Object.DestroyImmediate(antigo);
            var raiz = new GameObject(Raiz) { isStatic = true };
            int pedacos = 0, vertices = 0;
            var log = new System.Text.StringBuilder();
            foreach (JObject p in indice["pisos"])
            {
                string no = (string)p["no"], nome = (string)p["nome"];
                var original = GameObject.Find("ReeloCity/" + no);
                if (original == null) { log.AppendLine("sem nó " + no); continue; }
                var rend = original.GetComponent<MeshRenderer>();
                var mat = rend.sharedMaterial;
                int nx = (int)p["nx"], nz = (int)p["nz"];
                float x0 = (float)p["x0"], z0 = (float)p["z0"], cel = (float)p["cel"], y = (float)p["y"];
                var bytes = File.ReadAllBytes(Pasta + "/" + nome + ".bytes");
                var H = new float[nx * nz];
                System.Buffer.BlockCopy(bytes, 0, H, 0, bytes.Length);
                var grupo = new GameObject(nome) { isStatic = true, layer = original.layer };
                grupo.transform.SetParent(raiz.transform, false);
                for (int bz = 0; bz < nz - 1; bz += BLOCO)
                    for (int bx = 0; bx < nx - 1; bx += BLOCO)
                    {
                        var mesh = Pedaco(H, nx, nz, bx, bz, Mathf.Min(bx + BLOCO, nx - 1), Mathf.Min(bz + BLOCO, nz - 1), x0, z0, cel, y);
                        if (mesh == null) continue;
                        mesh.name = $"{nome}_{bx}_{bz}";
                        var caminho = $"{Pasta}/{mesh.name}.asset";
                        // sempre recria: sobrescrever com CopySerialized deixava o buffer de índices antigo na GPU
                        AssetDatabase.DeleteAsset(caminho);
                        AssetDatabase.CreateAsset(mesh, caminho); var salvo = mesh;
                        var go = new GameObject(salvo.name) { isStatic = true, layer = original.layer };
                        go.transform.SetParent(grupo.transform, false);
                        go.AddComponent<MeshFilter>().sharedMesh = salvo;
                        var r = go.AddComponent<MeshRenderer>();
                        r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true;
                        go.AddComponent<MeshCollider>().sharedMesh = salvo;
                        pedacos++; vertices += salvo.vertexCount;
                    }
                // o piso plano some; na grama do mundo fica só a moldura fora da área detalhada
                rend.enabled = false;
                if (nome.StartsWith("grama") || nome.StartsWith("terra"))
                {
                    Undo.RecordObject(mat, "sem brilho");
                    mat.SetFloat("_SuavidadeMax", nome.StartsWith("grama") ? 0.03f : 0.12f);
                    EditorUtility.SetDirty(mat);
                }
                if (nome.StartsWith("grama") && (float)p["x1orig"] - (float)p["x0orig"] > 300f && indice["anel"] != null)
                    Anel(grupo, mat, original.layer, y);
                log.AppendLine($"{nome}: {nx}x{nz}");
            }
            // colisão geral do chão (caixa em y=0) rebaixada 6 cm: a grama afunda até 3 cm e a malha é quem apoia
            var chao = GameObject.Find("Colisao/Cuboid_0");
            if (chao != null)
            {
                var b = chao.GetComponent<BoxCollider>();
                var topo = chao.transform.TransformPoint(b.center + Vector3.up * b.size.y * 0.5f).y;
                const float TOPO = -0.60f;   // o terreno de morro afunda até 45 cm; quem apoia é a malha
                if (Mathf.Abs(topo - TOPO) > 0.001f)
                {
                    Undo.RecordObject(chao.transform, "chão");
                    chao.transform.position += Vector3.up * (TOPO - topo);
                    log.AppendLine($"Cuboid_0: topo {topo:F3} -> {TOPO:F3}");
                }
            }
            AssetDatabase.SaveAssets();
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(raiz.scene);
            log.AppendLine($"CHAO_OK pedacos={pedacos} vertices={vertices}");
            Debug.Log(log.ToString());
            return log.ToString();
        }

        static Mesh Pedaco(float[] H, int nx, int nz, int ix0, int iz0, int ix1, int iz1, float x0, float z0, float cel, float y)
        {
            var mapa = new Dictionary<int, int>();
            var vs = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
            int Idx(int ix, int iz)
            {
                int k = iz * nx + ix;
                if (mapa.TryGetValue(k, out var v)) return v;
                float x = x0 + ix * cel, z = z0 + iz * cel;
                var pos = new Vector3(-x, y + H[k], z);            // espelho do glTFast
                mapa[k] = vs.Count; vs.Add(pos); uv.Add(new Vector2(pos.x, pos.z));
                return vs.Count - 1;
            }
            for (int iz = iz0; iz < iz1; iz++)
                for (int ix = ix0; ix < ix1; ix++)
                {
                    float a = H[iz * nx + ix], b = H[iz * nx + ix + 1], c = H[(iz + 1) * nx + ix], d = H[(iz + 1) * nx + ix + 1];
                    if (float.IsNaN(a) || float.IsNaN(b) || float.IsNaN(c) || float.IsNaN(d)) continue;
                    int ia = Idx(ix, iz), ib = Idx(ix + 1, iz), ic = Idx(ix, iz + 1), id = Idx(ix + 1, iz + 1);
                    // x espelhado: a ordem (a, b, c) vira anti-horária vista de cima -> normal para cima
                    tris.Add(ia); tris.Add(ib); tris.Add(ic);
                    tris.Add(ib); tris.Add(id); tris.Add(ic);
                }
            if (tris.Count == 0) return null;
            var m = new Mesh { indexFormat = IndexFormat.UInt32 };
            m.SetVertices(vs); m.SetUVs(0, uv); m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            // garante normal para cima
            var ns = m.normals; float soma = 0f; foreach (var n in ns) soma += n.y;
            if (soma < 0f) { tris.Reverse(); m.SetTriangles(tris, 0); m.RecalculateNormals(); }
            m.RecalculateTangents(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Anel do terreno até o horizonte, costurado vértice a vértice na borda da grade (tools/chao_morro.py).</summary>
        static void Anel(GameObject pai, Material mat, int layer, float y)
        {
            var vb = File.ReadAllBytes(Pasta + "/anel_vertices.bytes"); var tb = File.ReadAllBytes(Pasta + "/anel_triangulos.bytes");
            var f = new float[vb.Length / 4]; System.Buffer.BlockCopy(vb, 0, f, 0, vb.Length);
            var t = new int[tb.Length / 4]; System.Buffer.BlockCopy(tb, 0, t, 0, tb.Length);
            var vs = new Vector3[f.Length / 3];
            for (int i = 0; i < vs.Length; i++) vs[i] = new Vector3(-f[3 * i], y + f[3 * i + 1], f[3 * i + 2]);
            var m = new Mesh { name = "terreno_anel", indexFormat = IndexFormat.UInt32 };
            m.vertices = vs; m.uv = System.Array.ConvertAll(vs, p => new Vector2(p.x, p.z)); m.triangles = t; m.RecalculateNormals();
            float soma = 0f; foreach (var nn in m.normals) soma += nn.y;
            if (soma < 0f) { System.Array.Reverse(t); m.triangles = t; m.RecalculateNormals(); }
            m.RecalculateBounds();
            var caminho = $"{Pasta}/terreno_anel.asset";
            AssetDatabase.DeleteAsset(caminho); AssetDatabase.DeleteAsset($"{Pasta}/grama_moldura.asset"); AssetDatabase.CreateAsset(m, caminho);
            var go = new GameObject("terreno_anel") { isStatic = true, layer = layer };
            go.transform.SetParent(pai.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<MeshCollider>().sharedMesh = m;
        }

        /// <summary>
        /// Regera as malhas de um piso a partir da grade original (.bytes), desfazendo o achatamento de 29/09.
        /// <paramref name="faixa"/> opcional: (mín, máx) de altura acima de y para o piso — no campinho a grama fica entre
        /// 0,5 e 2,5 cm acima do piso de pedra do terraço (3,00 m), abaixo do plano das linhas (3,03 m); sem isso a pedra
        /// aparecia numa faixa e as listras sumiam em manchas.
        /// </summary>
        public static string Regerar(string prefixo, Vector2? faixa = null, bool limitarCidade = false)
        {
            var indice = JObject.Parse(File.ReadAllText(Pasta + "/indice.json"));
            var raiz = GameObject.Find(Raiz);
            if (raiz == null) return "sem " + Raiz;
            int n = 0; var log = new System.Text.StringBuilder();
            // Área construída (caixas de colisão dos prédios/lojas), em coordenadas da grade (x sem espelho): dentro dela o
            // relevo fica em ondulações de até 12 cm; a menos de 1,5 m de qualquer construção vai a ±2 cm (nada entra na
            // fachada nem deixa fresta sob a parede). O morro só existe fora da cidade. (30/09: a grade original tinha
            // "morrinhos" de 1,1 m dentro da cidade e o morro invadia a fachada da Oficina do Tião.)
            var rects = new List<Vector4>(); var cidade = new Vector4(float.MaxValue, float.MinValue, float.MaxValue, float.MinValue);
            if (limitarCidade)
            {
                var colisao = GameObject.Find("Colisao");
                if (colisao != null)
                    foreach (var b in colisao.GetComponentsInChildren<BoxCollider>())
                    {
                        if (b.name == "Cuboid_0" || b.bounds.size.y < 1.0f || b.bounds.size.y > 30f) continue;
                        var bb = b.bounds;
                        rects.Add(new Vector4(-bb.max.x - 1.5f, -bb.min.x + 1.5f, bb.min.z - 1.5f, bb.max.z + 1.5f));
                        cidade = new Vector4(Mathf.Min(cidade.x, -bb.max.x - 4f), Mathf.Max(cidade.y, -bb.min.x + 4f), Mathf.Min(cidade.z, bb.min.z - 4f), Mathf.Max(cidade.w, bb.max.z + 4f));
                    }
                log.AppendLine($"limite da cidade: {rects.Count} construções, x {cidade.x:F0}..{cidade.y:F0} z {cidade.z:F0}..{cidade.w:F0}");
            }
            foreach (JObject p in indice["pisos"])
            {
                string nome = (string)p["nome"];
                if (nome == null || !nome.StartsWith(prefixo)) continue;
                var grupo = raiz.transform.Find(nome);
                if (grupo == null) { log.AppendLine("sem grupo " + nome); continue; }
                int nx = (int)p["nx"], nz = (int)p["nz"];
                float x0 = (float)p["x0"], z0 = (float)p["z0"], cel = (float)p["cel"], y = (float)p["y"];
                var bytes = File.ReadAllBytes(Pasta + "/" + nome + ".bytes");
                var H = new float[nx * nz];
                System.Buffer.BlockCopy(bytes, 0, H, 0, H.Length * 4);
                if (faixa.HasValue)
                {
                    float hmin = float.MaxValue, hmax = float.MinValue;
                    foreach (var h in H) { if (h < hmin) hmin = h; if (h > hmax) hmax = h; }
                    float esc = hmax > hmin ? (faixa.Value.y - faixa.Value.x) / (hmax - hmin) : 0f;
                    for (int i = 0; i < H.Length; i++) H[i] = faixa.Value.x + (H[i] - hmin) * esc;
                    log.AppendLine($"{nome}: alturas {hmin:F3}..{hmax:F3} -> {faixa.Value.x:F3}..{faixa.Value.y:F3}");
                }
                if (limitarCidade && rects.Count > 0)
                {
                    int limitados = 0, colados = 0;
                    for (int iz = 0; iz < nz; iz++)
                        for (int ix = 0; ix < nx; ix++)
                        {
                            float x = x0 + ix * cel, z = z0 + iz * cel; int k = iz * nx + ix;
                            if (float.IsNaN(H[k]) || x < cidade.x || x > cidade.y || z < cidade.z || z > cidade.w) continue;
                            float lim = 0.12f;
                            foreach (var r in rects) if (x >= r.x && x <= r.y && z >= r.z && z <= r.w) { lim = 0.02f; break; }
                            if (H[k] > lim) { H[k] = lim; if (lim < 0.1f) colados++; else limitados++; }
                            else if (H[k] < -lim) { H[k] = -lim; if (lim < 0.1f) colados++; else limitados++; }
                        }
                    log.AppendLine($"{nome}: {limitados} células limitadas a 12 cm na cidade, {colados} a 2 cm junto de construções");
                }
                for (int bz = 0; bz < nz - 1; bz += BLOCO)
                    for (int bx = 0; bx < nx - 1; bx += BLOCO)
                    {
                        var mesh = Pedaco(H, nx, nz, bx, bz, Mathf.Min(bx + BLOCO, nx - 1), Mathf.Min(bz + BLOCO, nz - 1), x0, z0, cel, y);
                        if (mesh == null) continue;
                        mesh.name = $"{nome}_{bx}_{bz}";
                        var caminho = $"{Pasta}/{mesh.name}.asset";
                        AssetDatabase.DeleteAsset(caminho);
                        AssetDatabase.CreateAsset(mesh, caminho);
                        var go = grupo.Find(mesh.name);
                        if (go == null) { log.AppendLine("sem objeto " + mesh.name); continue; }
                        go.GetComponent<MeshFilter>().sharedMesh = mesh;
                        var mc = go.GetComponent<MeshCollider>();
                        if (mc != null) { mc.sharedMesh = null; mc.sharedMesh = mesh; }
                        n++;
                    }
            }
            AssetDatabase.SaveAssets();
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(raiz.scene);
            log.AppendLine($"REGERADO {prefixo}: pedacos={n}");
            return log.ToString();
        }
    }
}
