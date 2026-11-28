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
    /// Coloca as escadas de agarrar (modelo do Blender, tools/escadas_mao_blender.py) e abre o vão na mureta onde a escada
    /// chega (01/10/2026, Eduardo: "abrir vão na mureta"): a colisão da mureta vira duas peças com 62 cm de vão; a malha
    /// visível e a colisão da câmera são recortadas exatamente no vão (só a mureta, acima do piso da laje) e as pontas
    /// cortadas e o piso do vão ganham acabamento com o material da própria mureta.
    /// </summary>
    public static class EscadasMaoImportar
    {
        const string Pasta = "Assets/PipaVerse/Cenario/EscadasMao";
        const string PastaVao = "Assets/PipaVerse/Cenario/EscadasMao/Vaos";
        const float VAO = 0.62f;

        static Material Mat(string contem)
        {
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                foreach (var m in r.sharedMaterials) if (m != null && m.name.Contains(contem)) return m;
            return null;
        }

        [MenuItem("Pipa Verse/Escadas/Colocar escadas de agarrar")]
        public static void Colocar() => Colocar(false);

        /// <summary>Só as escadas do plano que ainda não estão na cena (as já colocadas e os vãos já abertos ficam como estão).</summary>
        [MenuItem("Pipa Verse/Escadas/Colocar escadas de agarrar novas")]
        public static void ColocarNovas() => Colocar(true);

        static void Colocar(bool soNovas)
        {
            var plano = JObject.Parse(File.ReadAllText("../tools/escadas_mao_plano.json"));
            if (!AssetDatabase.IsValidFolder(PastaVao)) AssetDatabase.CreateFolder(Pasta, "Vaos");
            var velho = GameObject.Find("EscadasMao");
            if (velho != null && !soNovas) { Object.DestroyImmediate(velho); velho = null; }
            var raiz = velho != null ? velho : new GameObject("EscadasMao") { isStatic = true };
            var mFerro = Mat("tri_metal_pintado_2a2d31") ?? Mat("metal_pintado");
            int n = 0, vaos = 0, vasos = 0; var listaVaos = new List<Vao>();
            var log = new System.Text.StringBuilder();
            foreach (JObject e in plano["escadas"])
            {
                int id = (int)e["id"];
                if (soNovas && raiz.transform.Find("EscadaMao_" + id) != null) continue;
                var arq = $"{Pasta}/escada_mao_{id}.bytes";
                if (!File.Exists(arq)) { log.AppendLine($"{id}: sem malha"); continue; }
                var mesh = EscadasLajeImportarLer(arq); mesh.name = $"escada_mao_{id}";
                var cam = $"{Pasta}/{mesh.name}.asset"; AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(mesh, cam);
                var go = new GameObject("EscadaMao_" + id) { isStatic = true }; go.transform.SetParent(raiz.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mFerro; mr.shadowCastingMode = ShadowCastingMode.On;
                // laterais com colisão (não se atravessa a escada andando); degraus sem colisão (a subida é pela animação)
                var nrm = new Vector3((float)e["nx"], 0, (float)e["nz"]); var tg = new Vector3(nrm.z, 0, -nrm.x);
                var pe = new Vector3((float)e["px"], 0, (float)e["pz"]); var pl = pe + nrm * (float)e["afasta"];
                float topo = (float)e["topo"], chao = (float)e["chao"], ml = (float)e["meia_largura"];
                foreach (float s in new[] { -1f, 1f })
                {
                    var c = new GameObject("lateral") { isStatic = true }; c.transform.SetParent(go.transform, false);
                    var p = pl + tg * (ml * s); c.transform.position = new Vector3(p.x, (topo + chao) * 0.5f, p.z);
                    c.transform.rotation = Quaternion.LookRotation(nrm);
                    c.AddComponent<BoxCollider>().size = new Vector3(0.05f, topo - chao, 0.05f);
                }
                // vasos no caminho do corpo e na chegada saem
                Physics.SyncTransforms();
                vasos += EscadasLajeImportar.TirarVasos(pe + nrm * 0.4f + Vector3.up * ((topo + chao) * 0.5f), new Vector3(0.6f, (topo - chao) * 0.5f, 0.6f));
                vasos += EscadasLajeImportar.TirarVasos(pe - nrm * 0.6f + Vector3.up * (topo + 0.6f), new Vector3(0.6f, 0.6f, 0.6f));
                if (!string.IsNullOrEmpty((string)e["mureta"]))
                {
                    var mn = e["mureta_min"]; var mx = e["mureta_max"];
                    var bmin = new Vector3((float)mn[0], (float)mn[1], (float)mn[2]); var bmax = new Vector3((float)mx[0], (float)mx[1], (float)mx[2]);
                    var vz = PrepararVao(id, (string)e["mureta"], bmin, bmax, pl, topo, log);
                    if (vz != null) { listaVaos.Add(vz); vaos++; }
                }
                n++;
            }
            RecortarMalhas(listaVaos, raiz.transform, log);
            foreach (var vz in listaVaos) Acabamento(vz, raiz.transform);
            AssetDatabase.SaveAssets(); Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(raiz.scene); EditorSceneManager.SaveScene(raiz.scene);
            Debug.Log($"ESCADAS_MAO_OK escadas={n} vaos={vaos} vasos_retirados={vasos}\n{log}");
        }

        static Mesh EscadasLajeImportarLer(string arq)
        {
            using var br = new BinaryReader(File.OpenRead(arq));
            int nv = br.ReadInt32(), nt = br.ReadInt32();
            var v = new Vector3[nv]; var nn = new Vector3[nv]; var t = new int[nt];
            for (int i = 0; i < nv; i++) v[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            for (int i = 0; i < nv; i++) nn[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            for (int i = 0; i < nt; i++) t[i] = br.ReadInt32();
            var m = new Mesh { indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.vertices = v; m.normals = nn; m.triangles = t; m.RecalculateBounds();
            return m;
        }

        // ---------------- vão na mureta
        class Vao { public int id, ax, bx; public string nome; public Vector3 bmin, bmax; public float s0, s1, zt; public Bounds reg; public Material mat; public float area; }

        static Vao PrepararVao(int id, string nomeMureta, Vector3 bmin, Vector3 bmax, Vector3 centroEscada, float zt, System.Text.StringBuilder log)
        {
            var mt = GameObject.Find("Colisao/" + nomeMureta);
            bool comprimentoEmX = (bmax.x - bmin.x) >= (bmax.z - bmin.z);
            int ax = comprimentoEmX ? 0 : 2, bx = comprimentoEmX ? 2 : 0;           // ax: ao longo; bx: espessura
            float c = centroEscada[ax], s0 = Mathf.Max(c - VAO * 0.5f, bmin[ax]), s1 = Mathf.Min(c + VAO * 0.5f, bmax[ax]);
            if (s1 - s0 < 0.3f) { log.AppendLine($"{id}: vão fora da mureta"); return null; }
            // colisão: duas peças no lugar da mureta (fica o que está fora do vão)
            if (mt != null)
            {
                var pai = mt.transform.parent; int camada = mt.layer;
                void Peca(string suf, float a0, float a1)
                {
                    if (a1 - a0 < 0.02f) return;
                    var p = new GameObject(nomeMureta + suf) { isStatic = true, layer = camada }; p.transform.SetParent(pai, false);
                    var mn = bmin; var mx = bmax; mn[ax] = a0; mx[ax] = a1;
                    p.transform.position = (mn + mx) * 0.5f; p.transform.rotation = Quaternion.identity;
                    p.AddComponent<BoxCollider>().size = mx - mn;
                }
                Peca("_a", bmin[ax], s0); Peca("_b", s1, bmax[ax]);
                Object.DestroyImmediate(mt);
            }
            // região do vão: só a mureta e a capa de pedra em cima dela, do piso da laje para cima (a borda da laje fica)
            var rmin = bmin; var rmax = bmax; rmin[ax] = s0; rmax[ax] = s1; rmin[bx] -= 0.07f; rmax[bx] += 0.07f;
            rmin.y = zt - 0.004f; rmax.y += 0.30f;
            return new Vao { id = id, ax = ax, bx = bx, nome = nomeMureta, bmin = bmin, bmax = bmax, s0 = s0, s1 = s1, zt = zt, reg = new Bounds((rmin + rmax) * 0.5f, rmax - rmin) };
        }

        /// <summary>Cada malha da cidade é recortada uma vez só, em todos os vãos que passam por ela.</summary>
        static void RecortarMalhas(List<Vao> vaos, Transform raiz, System.Text.StringBuilder log)
        {
            if (vaos.Count == 0) return;
            int k = 0;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (mf.sharedMesh == null || mf.transform.IsChildOf(raiz) || mf.GetComponentInParent<Animator>() != null) continue;
                var r = mf.GetComponent<MeshRenderer>(); if (r == null) continue;
                Mesh atual = mf.sharedMesh; bool mudou = false;
                foreach (var vz in vaos)
                {
                    if (!r.bounds.Intersects(vz.reg)) continue;
                    var nova = Recortar(atual, mf.transform, vz.reg, vz.ax, out var porSub);
                    if (nova == null) continue;
                    atual = nova; mudou = true;
                    foreach (var kv in porSub) if (kv.Value > vz.area && kv.Key < r.sharedMaterials.Length) { vz.area = kv.Value; vz.mat = r.sharedMaterials[kv.Key]; }
                }
                if (!mudou) continue;
                var cam = $"{PastaVao}/vao_{vaos[0].id}_{mf.name}_{k++}.asset"; AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(atual, cam);
                Undo.RecordObject(mf, "vão"); mf.sharedMesh = atual;
                var mc = mf.GetComponent<MeshCollider>(); if (mc != null) mc.sharedMesh = atual;
            }
            foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
            {
                if (mc.sharedMesh == null || mc.GetComponent<MeshFilter>() != null || mc.transform.IsChildOf(raiz)) continue;
                Mesh atual = mc.sharedMesh; bool mudou = false;
                foreach (var vz in vaos)
                {
                    if (!mc.bounds.Intersects(vz.reg)) continue;
                    var nova = Recortar(atual, mc.transform, vz.reg, vz.ax, out _);
                    if (nova == null) continue;
                    atual = nova; mudou = true;
                }
                if (!mudou) continue;
                var cam = $"{PastaVao}/vao_col_{vaos[0].id}_{mc.name}_{k++}.asset"; AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(atual, cam);
                mc.sharedMesh = atual;
            }
            log.AppendLine($"malhas recortadas: {k}");
        }

        /// <summary>Acabamento do vão: as duas pontas cortadas e o piso, com o material da própria mureta.</summary>
        static void Acabamento(Vao vz, Transform raiz)
        {
            int ax = vz.ax, bx = vz.bx; float zt = vz.zt, s0 = vz.s0, s1 = vz.s1, yTopo = vz.bmax.y, t0 = vz.bmin[bx], t1 = vz.bmax[bx];
            var vs = new List<Vector3>(); var ns = new List<Vector3>(); var tr = new List<int>();
            Vector3 P(float a, float y, float b) { var v = Vector3.zero; v[ax] = a; v[bx] = b; v.y = y; return v; }
            Vector3 eixoA = Vector3.zero; eixoA[ax] = 1f;
            void Quad(Vector3 a, Vector3 b, Vector3 c2, Vector3 d, Vector3 nrm)
            {
                int i0 = vs.Count; vs.AddRange(new[] { a, b, c2, d }); for (int q = 0; q < 4; q++) ns.Add(nrm);
                // Unity: a face da frente é a do Cross(b-a, c-a) (é o que o RecalculateNormals usa)
                if (Vector3.Dot(Vector3.Cross(b - a, c2 - a), nrm) > 0) tr.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 });
                else tr.AddRange(new[] { i0, i0 + 2, i0 + 1, i0, i0 + 3, i0 + 2 });
            }
            if (s0 > vz.bmin[ax] + 0.01f) Quad(P(s0, zt, t0), P(s0, zt, t1), P(s0, yTopo, t1), P(s0, yTopo, t0), eixoA);
            if (s1 < vz.bmax[ax] - 0.01f) Quad(P(s1, zt, t0), P(s1, zt, t1), P(s1, yTopo, t1), P(s1, yTopo, t0), -eixoA);
            Quad(P(s0, zt + 0.002f, t0), P(s1, zt + 0.002f, t0), P(s1, zt + 0.002f, t1), P(s0, zt + 0.002f, t1), Vector3.up);
            var acab = new Mesh { name = $"vao_acabamento_{vz.id}" }; acab.SetVertices(vs); acab.SetNormals(ns); acab.SetTriangles(tr, 0); acab.RecalculateBounds();
            var ca = $"{PastaVao}/vao_acabamento_{vz.id}.asset"; AssetDatabase.DeleteAsset(ca); AssetDatabase.CreateAsset(acab, ca);
            var ga = new GameObject("VaoMureta_" + vz.id) { isStatic = true }; ga.transform.SetParent(raiz, false);
            ga.AddComponent<MeshFilter>().sharedMesh = acab; ga.AddComponent<MeshRenderer>().sharedMaterial = vz.mat != null ? vz.mat : Mat("tri_reboco");
        }

        struct Vtx { public Vector3 p, n; public Vector2 uv, uv2; public Color c; public bool temC; }

        /// <summary>Tira da malha a parte dentro da região (recorta triângulos nos planos do vão, interpolando atributos).
        /// Devolve null se nada mudou. porSub: área retirada por submalha (para achar o material da mureta).</summary>
        static Mesh Recortar(Mesh m, Transform tf, Bounds reg, int ax, out Dictionary<int, float> porSub)
        {
            porSub = new Dictionary<int, float>();
            var V = m.vertices; var N = m.normals; var UV = m.uv; var UV2 = m.uv2; var C = m.colors;
            bool tn = N != null && N.Length == V.Length, tu = UV != null && UV.Length == V.Length, tu2 = UV2 != null && UV2.Length == V.Length, tc = C != null && C.Length == V.Length;
            var W = new Vector3[V.Length]; for (int i = 0; i < V.Length; i++) W[i] = tf.TransformPoint(V[i]);
            var inv = tf.worldToLocalMatrix;
            var outV = new List<Vector3>(V); var outN = tn ? new List<Vector3>(N) : null; var outU = tu ? new List<Vector2>(UV) : null;
            var outU2 = tu2 ? new List<Vector2>(UV2) : null; var outC = tc ? new List<Color>(C) : null;
            var subs = new List<List<int>>(); bool mudou = false;
            var bx = reg; bx.Expand(0.002f);
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var t = m.GetTriangles(s); var nt = new List<int>(t.Length);
                for (int k = 0; k < t.Length; k += 3)
                {
                    int a = t[k], b = t[k + 1], c = t[k + 2];
                    var tb = new Bounds(W[a], Vector3.zero); tb.Encapsulate(W[b]); tb.Encapsulate(W[c]);
                    if (!tb.Intersects(bx)) { nt.Add(a); nt.Add(b); nt.Add(c); continue; }
                    // polígono com atributos, cortado pelos 6 planos da região: o que fica fora sobrevive
                    Vtx Mk(int i) => new Vtx { p = W[i], n = tn ? N[i] : Vector3.up, uv = tu ? UV[i] : Vector2.zero, uv2 = tu2 ? UV2[i] : Vector2.zero, c = tc ? C[i] : Color.white };
                    var poli = new List<Vtx> { Mk(a), Mk(b), Mk(c) };
                    var fora = new List<List<Vtx>>(); var resto = poli;
                    var planos = new (int eixo, float val, bool maior)[] { (ax, reg.min[ax], false), (ax, reg.max[ax], true), (1, reg.min.y, false), (1, reg.max.y, true),
                        (ax == 0 ? 2 : 0, reg.min[ax == 0 ? 2 : 0], false), (ax == 0 ? 2 : 0, reg.max[ax == 0 ? 2 : 0], true) };
                    foreach (var (eixo, val, maior) in planos)
                    {
                        if (resto.Count < 3) break;
                        Dividir(resto, eixo, val, out var abaixo, out var acima);
                        var exterior = maior ? acima : abaixo; var interior = maior ? abaixo : acima;
                        if (exterior.Count >= 3) fora.Add(exterior);
                        resto = interior;
                    }
                    float areaDentro = resto.Count >= 3 ? Area(resto) : 0f;
                    if (areaDentro < 1e-7f) { nt.Add(a); nt.Add(b); nt.Add(c); continue; }
                    mudou = true; porSub[s] = (porSub.TryGetValue(s, out var ac) ? ac : 0f) + areaDentro;
                    foreach (var pg in fora)
                    {
                        int i0 = outV.Count;
                        foreach (var v in pg)
                        {
                            outV.Add(inv.MultiplyPoint3x4(v.p)); outN?.Add(v.n.normalized); outU?.Add(v.uv); outU2?.Add(v.uv2); outC?.Add(v.c);
                        }
                        for (int q = 1; q + 1 < pg.Count; q++) { nt.Add(i0); nt.Add(i0 + q); nt.Add(i0 + q + 1); }
                    }
                }
                subs.Add(nt);
            }
            if (!mudou) return null;
            var nova = new Mesh { name = m.name + "_vao", indexFormat = outV.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            nova.SetVertices(outV); if (outN != null) nova.SetNormals(outN); if (outU != null) nova.SetUVs(0, outU); if (outU2 != null) nova.SetUVs(1, outU2); if (outC != null) nova.SetColors(outC);
            nova.subMeshCount = subs.Count; for (int s = 0; s < subs.Count; s++) nova.SetTriangles(subs[s], s);
            nova.RecalculateBounds(); if (outN == null) nova.RecalculateNormals();
            return nova;
        }

        static float Area(List<Vtx> p)
        {
            float a = 0f; for (int i = 1; i + 1 < p.Count; i++) a += Vector3.Cross(p[i].p - p[0].p, p[i + 1].p - p[0].p).magnitude * 0.5f; return a;
        }

        static Vtx Lerp(Vtx a, Vtx b, float t) => new Vtx { p = Vector3.Lerp(a.p, b.p, t), n = Vector3.Lerp(a.n, b.n, t), uv = Vector2.Lerp(a.uv, b.uv, t), uv2 = Vector2.Lerp(a.uv2, b.uv2, t), c = Color.Lerp(a.c, b.c, t) };

        /// <summary>Divide um polígono convexo pelo plano eixo = val.</summary>
        static void Dividir(List<Vtx> pg, int eixo, float val, out List<Vtx> abaixo, out List<Vtx> acima)
        {
            abaixo = new List<Vtx>(); acima = new List<Vtx>();
            for (int i = 0; i < pg.Count; i++)
            {
                var a = pg[i]; var b = pg[(i + 1) % pg.Count];
                float da = a.p[eixo] - val, db = b.p[eixo] - val;
                if (da <= 0) abaixo.Add(a); if (da >= 0) acima.Add(a);
                if ((da < 0 && db > 0) || (da > 0 && db < 0))
                {
                    var x = Lerp(a, b, da / (da - db)); abaixo.Add(x); acima.Add(x);
                }
            }
        }
    }
}
