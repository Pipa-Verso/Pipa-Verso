using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Blocos maciços na frente dos prédios (30/09/2026, item 5 do Eduardo): volumes de casa baixos colados na
    /// fachada de um prédio mais alto, tapando as portas e janelas dele. Acha cada par (bloco, prédio) pelos
    /// BoxColliders de "Colisao" e confirma pelas aberturas (vidro/madeira da malha visível) que ficam dentro do bloco.
    /// </summary>
    public static class FachadasBlocos
    {
        public class Bloco
        {
            public BoxCollider bloco, predio;
            public Vector3 normal;          // da fachada do prédio para fora (para dentro do bloco)
            public float plano;             // posição da fachada ao longo da normal
            public Bounds caixa;            // caixa do bloco (mundo, alinhada aos eixos do bloco já que a cidade é ortogonal)
            public int aberturas, proprias;
        }

        static Vector3 Tam(BoxCollider b) => Vector3.Scale(b.size, b.transform.lossyScale);
        static Vector3 Centro(BoxCollider b) => b.transform.TransformPoint(b.center);

        /// <summary>Malhas visíveis da cidade (as que têm material).</summary>
        static IEnumerable<MeshFilter> Visuais()
        {
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || !r.enabled || mf.sharedMesh == null) continue;
                var n = mf.name;
                if (n.StartsWith("inst") || n.StartsWith("obj") || n.Contains("tri_")) yield return mf;
            }
        }

        static bool Abertura(string n) => n.Contains("vidro") || n.Contains("madeira");

        public static List<Bloco> Achar(StringBuilder sb)
        {
            var cols = GameObject.Find("Colisao").GetComponentsInChildren<BoxCollider>().Where(b => b.name.StartsWith("Cuboid") && b.name != "Cuboid_0").ToList();
            var achados = new List<Bloco>();
            foreach (var P in cols)
            {
                var sP = Tam(P); var cP = Centro(P);
                if (sP.y < 4f) continue;                                          // prédio de 2+ andares
                float baseP = cP.y - sP.y / 2, topoP = cP.y + sP.y / 2;
                foreach (var nrm in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                {
                    float meiaN = Mathf.Abs(nrm.x) > 0 ? sP.x / 2 : sP.z / 2;
                    float plano = Vector3.Dot(cP, nrm) + meiaN;
                    var tg = Vector3.Cross(Vector3.up, nrm);
                    float meiaT = Mathf.Abs(tg.x) > 0.5f ? sP.x / 2 : sP.z / 2;
                    float cT = Vector3.Dot(cP, tg);
                    foreach (var B in cols)
                    {
                        if (B == P) continue;
                        var sB = Tam(B); var cB = Centro(B);
                        float baseB = cB.y - sB.y / 2, topoB = cB.y + sB.y / 2;
                        if (topoB > topoP - 1.0f || baseB > baseP + 0.6f || baseB < baseP - 0.6f) continue;   // mais baixo, mesmo chão
                        float mN = Mathf.Abs(nrm.x) > 0 ? sB.x / 2 : sB.z / 2;
                        float dentro = Vector3.Dot(cB, nrm) - mN;            // face de trás do bloco
                        if (dentro < plano - 0.35f || dentro > plano + 0.35f) continue;   // colado na fachada
                        float mT = Mathf.Abs(tg.x) > 0.5f ? sB.x / 2 : sB.z / 2;
                        float bT = Vector3.Dot(cB, tg);
                        float sobre = Mathf.Min(cT + meiaT, bT + mT) - Mathf.Max(cT - meiaT, bT - mT);
                        if (sobre < 1.0f) continue;
                        var bl = new Bloco { bloco = B, predio = P, normal = nrm, plano = plano, caixa = new Bounds(cB, sB) };
                        achados.Add(bl);
                    }
                }
            }
            // aberturas do prédio escondidas pelo bloco: vértices de vidro/madeira a até 25 cm da fachada, dentro do bloco
            var vis = Visuais().Where(m => Abertura(m.name)).ToList();
            foreach (var mf in vis)
            {
                var M = mf.transform.localToWorldMatrix; var vs = mf.sharedMesh.vertices;
                foreach (var bl in achados)
                {
                    var c = bl.caixa; c.Expand(new Vector3(0.02f, 0f, 0.02f));
                    if (!c.Intersects(mf.GetComponent<Renderer>().bounds)) continue;
                    for (int i = 0; i < vs.Length; i++)
                    {
                        var w = M.MultiplyPoint3x4(vs[i]);
                        float d = Vector3.Dot(w, bl.normal) - bl.plano;
                        if (d < -0.05f || d > 0.25f) continue;
                        if (c.Contains(w - bl.normal * d + bl.normal * 0.3f)) bl.aberturas++;
                    }
                }
            }
            // aberturas do próprio bloco (nas faces que não encostam no prédio): bloco cego = sem nenhuma
            foreach (var mf in vis)
            {
                var M = mf.transform.localToWorldMatrix; var vs = mf.sharedMesh.vertices; var rb = mf.GetComponent<Renderer>().bounds;
                foreach (var bl in achados)
                {
                    var c = bl.caixa; c.Expand(0.5f);
                    if (!c.Intersects(rb)) continue;
                    for (int i = 0; i < vs.Length; i += 2)
                    {
                        var w = M.MultiplyPoint3x4(vs[i]);
                        if (!c.Contains(w)) continue;
                        if (Vector3.Dot(w, bl.normal) - bl.plano < 0.3f) continue;   // perto da fachada do prédio: é do prédio
                        bl.proprias++;
                    }
                }
            }
            var com = achados.Where(b => (b.aberturas > 0 || b.proprias == 0) && b.caixa.size.y > 1.5f && Mathf.Max(b.caixa.size.x, b.caixa.size.z) < 20f).ToList();
            foreach (var b in achados)
                sb.AppendLine($"{b.bloco.name} {Tam(b.bloco):F1} em {Centro(b.bloco):F1} colado em {b.predio.name} ({Tam(b.predio).y:F1} m) face {b.normal} — tapados: {b.aberturas} próprios: {b.proprias}");
            sb.Insert(0, $"FACHADAS_BLOCOS candidatos={achados.Count} tapando_aberturas={com.Count}\n");
            return com;
        }

        /// <summary>
        /// Aberturas tapadas: de cada triângulo de vidro/madeira (porta, janela) sai um raio para fora da fachada;
        /// se a malha visível da cidade (camada 12) tem parede a menos de 1,2 m, a abertura está emparedada.
        /// Agrupa por lugar (células de 3 m) e fotografa cada grupo.
        /// </summary>
        [MenuItem("Pipa Verse/Fachadas/Achar aberturas tapadas (só medir)")]
        public static void AberturasTapadas()
        {
            bool costas = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = false;
            var grupos = new Dictionary<Vector3Int, (int n, Vector3 soma, Vector3 normal, string parede)>();
            porBloco = new Dictionary<string, Bloco>();
            diag = 0; diagSb = new StringBuilder();
            int total = 0;
            foreach (var mf in Visuais().Where(m => Abertura(m.name)))
            {
                var M = mf.transform.localToWorldMatrix; var vs = mf.sharedMesh.vertices; var tr = mf.sharedMesh.triangles;
                for (int i = 0; i < tr.Length; i += 3)
                {
                    var a = M.MultiplyPoint3x4(vs[tr[i]]); var b = M.MultiplyPoint3x4(vs[tr[i + 1]]); var c = M.MultiplyPoint3x4(vs[tr[i + 2]]);
                    var n = Vector3.Cross(b - a, c - a); float area = n.magnitude * 0.5f; if (area < 0.02f) continue;
                    n /= (area * 2f); if (Mathf.Abs(n.y) > 0.3f) continue;          // só faces verticais (vidro, folha da porta)
                    var o = (a + b + c) / 3f + n * 0.03f; total++;
                    if (!Physics.Raycast(o, n, out var h, 1.2f, 1 << 12, QueryTriggerInteraction.Ignore)) continue;
                    var nm = h.collider.name;
                    if (!(nm.Contains("reboco") || nm.Contains("tijolo") || nm.Contains("concreto") || nm.Contains("textura"))) continue;
                    if (Vector3.Dot(h.normal, n) > -0.7f) continue;                  // parede virada para a abertura
                    // quem tapa (volume à frente) e de quem é a abertura (volume atrás), pelas caixas de "Colisao"
                    var tapa = CaixaEm(h.point + n * 0.3f); var dono = CaixaEm(o - n * 0.35f);
                    if (diag < 12 && (tapa == null || dono == null))
                    {
                        diag++;
                        string L(Vector3 p) => string.Join(", ", Physics.OverlapSphere(p, 0.3f, ~0, QueryTriggerInteraction.Collide)
                            .Select(c => $"{c.name}[{c.GetType().Name},L{c.gameObject.layer},{(c.transform.parent != null ? c.transform.parent.name : "-")}]"));
                        diagSb.AppendLine($"DIAG o={o:F2} n={n:F1} parede={nm} dist={h.distance:F2} | frente: {L(h.point + n * 0.3f)} | atrás: {L(o - n * 0.35f)}");
                    }
                    if (tapa != null && dono != null && tapa != dono)
                    {
                        float topoT = Centro(tapa).y + Tam(tapa).y / 2, topoD = Centro(dono).y + Tam(dono).y / 2;
                        if (topoT < topoD - 1f && Mathf.Max(Tam(tapa).x, Tam(tapa).z) < 20f)
                        {
                            var chave = tapa.name;
                            if (!porBloco.TryGetValue(chave, out var bl))
                                porBloco[chave] = bl = new Bloco { bloco = tapa, predio = dono, normal = n, plano = Vector3.Dot(o, n), caixa = new Bounds(Centro(tapa), Tam(tapa)) };
                            bl.aberturas++;
                        }
                    }
                    var k = new Vector3Int(Mathf.FloorToInt(h.point.x / 3f), Mathf.FloorToInt(h.point.y / 3f), Mathf.FloorToInt(h.point.z / 3f));
                    grupos.TryGetValue(k, out var g);
                    grupos[k] = (g.n + 1, g.soma + h.point, n, nm);
                }
            }
            Physics.queriesHitBackfaces = costas;
            var sb = new StringBuilder($"ABERTURAS_TAPADAS triangulos={total} grupos={grupos.Count}\n");
            sb.AppendLine($"BLOCOS_MAIS_BAIXOS_TAPANDO {porBloco.Count}");
            foreach (var b in porBloco.Values.OrderByDescending(x => x.aberturas))
                sb.AppendLine($"  {b.bloco.name} {Tam(b.bloco):F1} em {Centro(b.bloco):F1} tapa {b.aberturas} triângulos de {b.predio.name} ({Tam(b.predio).y:F1} m)");
            ultimos = porBloco.Values.ToList();
            Fotos(ultimos, "antes");
            var lista = new List<Bloco>();
            foreach (var kv in grupos.OrderByDescending(x => x.Value.n))
            {
                var p = kv.Value.soma / kv.Value.n;
                sb.AppendLine($"{p:F1} normal {kv.Value.normal:F1} triângulos {kv.Value.n} parede {kv.Value.parede}");
                lista.Add(new Bloco { bloco = null, normal = kv.Value.normal, caixa = new Bounds(p, Vector3.one * 2f) });
            }
            // FotosPontos(lista);
            sb.Append(diagSb);
            Debug.Log(sb.ToString());
        }

        static Dictionary<string, Bloco> porBloco;
        static int diag; static StringBuilder diagSb;
        public static List<Bloco> ultimos;

        static BoxCollider CaixaEm(Vector3 p)
        {
            foreach (var c in Physics.OverlapSphere(p, 0.05f, ~((1 << 12) | (1 << 8) | (1 << 9)), QueryTriggerInteraction.Ignore))
                if (c is BoxCollider b && b.name.StartsWith("Cuboid") && b.name != "Cuboid_0" && b.transform.parent != null && b.transform.parent.name == "Colisao") return b;
            return null;
        }

        static void FotosPontos(List<Bloco> lista)
        {
            var dir = Path.GetFullPath("../production/qa/evidence/fachadas/tapadas");
            Directory.CreateDirectory(dir);
            var go = new GameObject("camera_foto"); var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 60; cam.nearClipPlane = 0.1f; cam.farClipPlane = 300;
            var rt = new RenderTexture(640, 420, 24); cam.targetTexture = rt;
            var tex = new Texture2D(640, 420, TextureFormat.RGB24, false);
            int k = 0;
            foreach (var b in lista)
            {
                var c = b.caixa.center; var lado = Vector3.Cross(Vector3.up, b.normal);
                go.transform.position = c + b.normal * 9f + lado * 4f + Vector3.up * 2f; go.transform.LookAt(c);
                cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 640, 420), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dir, $"{k:00}_{c.x:F0}_{c.y:F0}_{c.z:F0}.png"), tex.EncodeToPNG());
                if (++k >= 60) break;
            }
            Object.DestroyImmediate(go); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }

        /// <summary>Blocos conferidos nas fotos (production/qa/evidence/fachadas/*_antes.png): volume cego na frente de fachada.</summary>
        static readonly string[] Confirmados = { "Cuboid_585", "Cuboid_774", "Cuboid_651" };
        const string PastaSem = "Assets/PipaVerse/Cenario/FachadasSemBlocos";

        class Alvo
        {
            public BoxCollider A;
            public Bounds caixa;                                        // o bloco
            public List<(Vector3 n, float plano)> fachadas = new List<(Vector3, float)>();   // prédios encostados
            public float topo => caixa.max.y;
            public List<Bounds> lajes = new List<Bounds>();
        }

        [MenuItem("Pipa Verse/Fachadas/Tirar blocos da frente das fachadas")]
        public static void Tirar()
        {
            var sb = new StringBuilder("FACHADAS_TIRAR\n");
            Directory.CreateDirectory(PastaSem);
            Restaurar(sb);
            var cols = GameObject.Find("Colisao").GetComponentsInChildren<BoxCollider>(true);
            var alvos = new List<Alvo>();
            foreach (var nome in Confirmados)
            {
                var A = cols.FirstOrDefault(c => c.name == nome);
                if (A == null) { sb.AppendLine("não achei " + nome); continue; }
                var al = new Alvo { A = A, caixa = new Bounds(Centro(A), Tam(A)) };
                foreach (var P in cols)
                {
                    if (P == A || !P.name.StartsWith("Cuboid") || P.name == "Cuboid_0") continue;
                    var sP = Tam(P); if (Mathf.Max(sP.x, sP.z) > 20f || sP.y < 2f) continue;
                    var bP = new Bounds(Centro(P), sP);
                    var bA = al.caixa; bA.Expand(0.8f);
                    if (!bP.Intersects(bA) || bP.max.y < al.caixa.min.y + 0.5f) continue;
                    foreach (var nrm in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                    {
                        float plano = Vector3.Dot(bP.center, nrm) + Vector3.Dot(bP.extents, new Vector3(Mathf.Abs(nrm.x), 0, Mathf.Abs(nrm.z)));
                        float tras = Vector3.Dot(al.caixa.center, nrm) - Vector3.Dot(al.caixa.extents, new Vector3(Mathf.Abs(nrm.x), 0, Mathf.Abs(nrm.z)));
                        if (Mathf.Abs(tras - plano) < 0.35f) al.fachadas.Add((nrm, plano));
                    }
                }
                alvos.Add(al);
                sb.AppendLine($"{nome}: {al.fachadas.Count} fachada(s) encostada(s) protegida(s)");
            }
            ColetarLajes(alvos);
            foreach (var a in alvos) sb.AppendLine($"{a.A.name}: sacadas do prédio de trás acima dele: {a.lajes.Count}");
            var fotos = alvos.Select(a => new Bloco { bloco = a.A, normal = a.fachadas.Count > 0 ? a.fachadas[0].n : Vector3.forward, caixa = a.caixa }).ToList();

            int pecas = 0;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                var m = mf.sharedMesh; if (m == null || !m.isReadable) continue;
                var r = mf.GetComponent<Renderer>(); if (r == null) continue;
                if (!alvos.Any(a => Grande(a).Intersects(r.bounds))) continue;
                int t = Recortar(mf.transform, m, alvos, out var nova);
                if (t == 0) continue;
                pecas += t;
                Gravar(nova, m, mf.GetInstanceID());
                mf.sharedMesh = nova;
                var mc = mf.GetComponent<MeshCollider>(); if (mc != null) mc.sharedMesh = nova;
                sb.AppendLine($"  {mf.name}: -{t} peças");
            }
            foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
            {
                if (mc.GetComponent<MeshFilter>() != null || mc.sharedMesh == null || !mc.sharedMesh.isReadable) continue;
                if (!alvos.Any(a => Grande(a).Intersects(mc.bounds))) continue;
                var orig = mc.sharedMesh;
                int t = Recortar(mc.transform, orig, alvos, out var nova);
                if (t == 0) continue;
                Gravar(nova, orig, mc.GetInstanceID());
                mc.sharedMesh = nova;
                sb.AppendLine($"  colisão {mc.name}: -{t} peças");
            }
            int caixas = 0, vasos = 0;
            foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (c is MeshCollider || !c.enabled) continue;
                foreach (var a in alvos)
                {
                    if (!Sai(a, c.bounds)) continue;
                    if (c.transform.root.name == "Vasos") { c.gameObject.SetActive(false); vasos++; }
                    else if (c.transform.parent != null && c.transform.parent.name == "Colisao") { c.enabled = false; caixas++; }
                }
            }
            foreach (var a in alvos)
            {
                var p = a.caixa.center; p.y = a.caixa.min.y + 0.5f;
                bool chao = Physics.Raycast(p, Vector3.down, out var h, 2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                sb.AppendLine($"{a.A.name}: chão por baixo {(chao ? h.point.y.ToString("F2") + " (" + h.collider.name + ")" : "NÃO")}");
            }
            sb.AppendLine($"peças tiradas={pecas} caixas desligadas={caixas} vasos tirados={vasos}");
            AssetDatabase.SaveAssets();
            var cena = GameObject.Find("Colisao").scene;
            EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
            Fotos(fotos, "depois");
            Debug.Log(sb.ToString());
        }

        static void Gravar(Mesh nova, Mesh orig, int id)
        {
            string baseNome = (orig.name.Contains("_sem_blocos") ? orig.name.Substring(0, orig.name.IndexOf("_sem_blocos")) : orig.name) + "_sem_blocos";
            nova.name = baseNome;
            var cam = $"{PastaSem}/{baseNome}_{id & 0xffff}.asset";
            AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(nova, cam);
        }

        /// <summary>Volta as malhas originais (da cidade importada e dos vasos) e religa o que a passada anterior desligou.</summary>
        static void Restaurar(StringBuilder sb)
        {
            ConsertarMalhas.Rodar(true);   // cada malha volta à do modelo de origem (prefab do glTF)
            // caixas e vasos desligados pela passada anterior (perto dos blocos)
            var cols = GameObject.Find("Colisao").GetComponentsInChildren<BoxCollider>(true);
            foreach (var nome in Confirmados)
            {
                var A = cols.FirstOrDefault(c => c.name == nome); if (A == null) continue;
                var r = new Bounds(Centro(A), Tam(A)); r.Expand(new Vector3(1.2f, 4f, 1.2f));
                foreach (var c in cols) if (!c.enabled && r.Contains(c.bounds.center)) c.enabled = true;
                var vasosRaiz = GameObject.Find("Vasos");
                if (vasosRaiz != null) foreach (Transform v in vasosRaiz.transform) if (!v.gameObject.activeSelf && r.Contains(v.position)) v.gameObject.SetActive(true);
            }
            Physics.SyncTransforms();
        }

        /// <summary>Área de busca: o bloco com folga, e 3 m acima (o que está apoiado no telhado dele).</summary>
        static Bounds Grande(Alvo a) { var r = a.caixa; r.Expand(new Vector3(1f, 0f, 1f)); r.max += Vector3.up * 3f; return r; }

        /// <summary>
        /// Uma peça (conjunto de faces ligadas) sai se: (1) está inteira dentro do bloco (+30 cm de beiral, +25 cm de
        /// mureta/laje acima), ou (2) está apoiada no telhado dele (base na altura do telhado, centro sobre o bloco).
        /// Fica se é do prédio encostado: a menos de 15 cm da fachada dele (janela, porta, moldura, peitoril), salvo a
        /// parede de trás do próprio bloco (plana na fachada e do tamanho da face do bloco).
        /// </summary>
        static bool SaiPeca(Alvo a, Bounds b, float area, bool plana)
        {
            var corpo = a.caixa; corpo.Expand(new Vector3(0.6f, 0f, 0.6f)); corpo.max += Vector3.up * 0.25f; corpo.min -= Vector3.up * 0.03f;
            bool dentro = corpo.Contains(b.min) && corpo.Contains(b.max);
            var sobre = a.caixa; sobre.Expand(new Vector3(0.6f, 0f, 0.6f));
            bool apoiada = b.min.y > a.topo - 0.05f && b.min.y < a.topo + 1.7f
                           && sobre.Contains(new Vector3(b.center.x, a.caixa.center.y, b.center.z));
            if (!dentro && !apoiada) return false;
            if (!dentro)
            {
                // sacada do prédio de trás (laje presa na fachada) e o que está em cima dela (gradil, vasos): fica
                foreach (var L in a.lajes)
                {
                    if (Mathf.Abs(L.min.y - b.min.y) < 0.02f && (L.center - b.center).sqrMagnitude < 0.0004f) return false;
                    var Lx = L; Lx.Expand(new Vector3(0.1f, 0f, 0.1f));
                    if (b.min.y >= L.max.y - 0.04f && b.min.x < Lx.max.x && b.max.x > Lx.min.x && b.min.z < Lx.max.z && b.max.z > Lx.min.z) return false;
                }
            }
            // mureta e rufo do próprio bloco colados na fachada: finos, na altura da laje dele e do comprimento dele
            foreach (var (n1, p1) in a.fachadas)
            {
                var tg = Vector3.Cross(Vector3.up, n1);
                float comp = Mathf.Abs(Vector3.Dot(b.size, new Vector3(Mathf.Abs(tg.x), 0, Mathf.Abs(tg.z))));
                float largA = Mathf.Abs(Vector3.Dot(a.caixa.size, new Vector3(Mathf.Abs(tg.x), 0, Mathf.Abs(tg.z))));
                if (b.size.y < 0.35f && b.min.y > a.topo - 0.1f && b.max.y < a.topo + 1.0f && comp >= largA - 0.3f && comp <= largA + 0.8f) return true;
            }
            foreach (var (n, plano) in a.fachadas)
            {
                float dMax = Vector3.Dot(b.center, n) - plano + Vector3.Dot(b.extents, new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z)));
                if (dMax >= 0.15f) continue;
                float dMin = Vector3.Dot(b.center, n) - plano - Vector3.Dot(b.extents, new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z)));
                if (dMin < -0.2f) return false;                               // atravessa para dentro do prédio: é dele
                var s = a.caixa.size; float face = (Mathf.Abs(n.x) > 0 ? s.z : s.x) * s.y;
                if (!(plana && area > face * 0.3f)) return false;            // peça da fachada do prédio: fica
            }
            return true;
        }

        /// <summary>Sacadas do prédio de trás acima do bloco: laje fina, presa na fachada e funda (≥ 50 cm).</summary>
        static void ColetarLajes(List<Alvo> alvos)
        {
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                var m = mf.sharedMesh; var r = mf.GetComponent<Renderer>();
                if (m == null || !m.isReadable || r == null || !alvos.Any(a => Grande(a).Intersects(r.bounds))) continue;
                foreach (var b in Ilhas(mf.transform, m))
                    foreach (var a in alvos)
                    {
                        if (b.min.y < a.topo - 0.05f || b.min.y > a.topo + 0.95f || b.size.y > 0.4f) continue;
                        var sobre = a.caixa; sobre.Expand(new Vector3(0.6f, 0f, 0.6f));
                        if (!sobre.Contains(new Vector3(b.center.x, a.caixa.center.y, b.center.z))) continue;
                        foreach (var (n, plano) in a.fachadas)
                        {
                            var e = Vector3.Dot(b.extents, new Vector3(Mathf.Abs(n.x), 0, Mathf.Abs(n.z)));
                            float dMin = Vector3.Dot(b.center, n) - plano - e, dMax = Vector3.Dot(b.center, n) - plano + e;
                            float fundoBloco = Vector3.Dot(a.caixa.size, new Vector3(Mathf.Abs(n.x), 0, Mathf.Abs(n.z)));
                            if (dMin < 0.1f && dMin > -0.3f && dMax >= 0.5f && dMax <= 1.5f && dMax < fundoBloco - 0.5f) { a.lajes.Add(b); break; }
                        }
                    }
            }
        }

        static List<Bounds> Ilhas(Transform tr, Mesh m)
        {
            var M = tr.localToWorldMatrix; var vs = m.vertices;
            var w = new Vector3[vs.Length]; for (int i = 0; i < vs.Length; i++) w[i] = M.MultiplyPoint3x4(vs[i]);
            var id = new int[vs.Length]; var mapa = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < vs.Length; i++)
            {
                var k = new Vector3Int(Mathf.RoundToInt(w[i].x * 1000), Mathf.RoundToInt(w[i].y * 1000), Mathf.RoundToInt(w[i].z * 1000));
                if (!mapa.TryGetValue(k, out var j)) mapa[k] = j = mapa.Count;
                id[i] = j;
            }
            var pai = new int[mapa.Count]; for (int i = 0; i < pai.Length; i++) pai[i] = i;
            int Raiz(int x) { while (pai[x] != x) { pai[x] = pai[pai[x]]; x = pai[x]; } return x; }
            var tris = new List<int[]>();
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var t = m.GetTriangles(s); tris.Add(t);
                for (int i = 0; i < t.Length; i += 3) { int a = Raiz(id[t[i]]), b = Raiz(id[t[i + 1]]); pai[b] = a; pai[Raiz(id[t[i + 2]])] = Raiz(a); }
            }
            var caixa = new Dictionary<int, Bounds>();
            foreach (var t in tris)
                for (int i = 0; i < t.Length; i += 3)
                {
                    int p = Raiz(id[t[i]]);
                    if (!caixa.TryGetValue(p, out var bb)) bb = new Bounds(w[t[i]], Vector3.zero);
                    bb.Encapsulate(w[t[i]]); bb.Encapsulate(w[t[i + 1]]); bb.Encapsulate(w[t[i + 2]]); caixa[p] = bb;
                }
            return caixa.Values.ToList();
        }

        static bool Sai(Alvo a, Bounds b) => SaiPeca(a, b, 0f, false);
        static bool Sai(IEnumerable<Alvo> alvos, Bounds b) => alvos.Any(a => Sai(a, b));

        /// <summary>Tira as peças que saem. Peça = triângulos ligados por vértices na mesma posição (1 mm).</summary>
        static int Recortar(Transform tr, Mesh m, List<Alvo> alvos, out Mesh nova)
        {
            nova = null;
            var M = tr.localToWorldMatrix; var vs = m.vertices;
            var w = new Vector3[vs.Length]; for (int i = 0; i < vs.Length; i++) w[i] = M.MultiplyPoint3x4(vs[i]);
            // soldar posições
            var id = new int[vs.Length]; var mapa = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < vs.Length; i++)
            {
                var k = new Vector3Int(Mathf.RoundToInt(w[i].x * 1000), Mathf.RoundToInt(w[i].y * 1000), Mathf.RoundToInt(w[i].z * 1000));
                if (!mapa.TryGetValue(k, out var j)) mapa[k] = j = mapa.Count;
                id[i] = j;
            }
            var pai = new int[mapa.Count]; for (int i = 0; i < pai.Length; i++) pai[i] = i;
            int Raiz(int x) { while (pai[x] != x) { pai[x] = pai[pai[x]]; x = pai[x]; } return x; }
            var subs = new List<int[]>();
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var t = m.GetTriangles(s); subs.Add(t);
                for (int i = 0; i < t.Length; i += 3)
                {
                    int a = Raiz(id[t[i]]), b = Raiz(id[t[i + 1]]), c = Raiz(id[t[i + 2]]);
                    pai[b] = a; pai[Raiz(c)] = Raiz(a);
                }
            }
            // caixa, área e planaridade de cada peça
            var caixa = new Dictionary<int, Bounds>(); var area = new Dictionary<int, float>(); var normal = new Dictionary<int, Vector3>(); var plana = new Dictionary<int, bool>();
            foreach (var t in subs)
                for (int i = 0; i < t.Length; i += 3)
                {
                    int p = Raiz(id[t[i]]);
                    Vector3 a = w[t[i]], b = w[t[i + 1]], c = w[t[i + 2]];
                    if (!caixa.TryGetValue(p, out var bb)) { bb = new Bounds(a, Vector3.zero); plana[p] = true; }
                    bb.Encapsulate(a); bb.Encapsulate(b); bb.Encapsulate(c); caixa[p] = bb;
                    var n = Vector3.Cross(b - a, c - a); float ar = n.magnitude * 0.5f;
                    area[p] = (area.TryGetValue(p, out var x) ? x : 0f) + ar;
                    if (ar > 1e-6f) { n.Normalize(); if (normal.TryGetValue(p, out var n0)) { if (Mathf.Abs(Vector3.Dot(n0, n)) < 0.99f) plana[p] = false; } else normal[p] = n; }
                }
            var sai = new HashSet<int>();
            foreach (var kv in caixa)
            {
                if (!alvos.Any(a => Grande(a).Intersects(kv.Value))) continue;
                if (alvos.Any(a => SaiPeca(a, kv.Value, area[kv.Key], plana[kv.Key]))) sai.Add(kv.Key);
            }
            if (sai.Count == 0) return 0;
            nova = Object.Instantiate(m);
            for (int s = 0; s < subs.Count; s++)
            {
                var t = subs[s]; var fica = new List<int>(t.Length);
                for (int i = 0; i < t.Length; i += 3)
                    if (!sai.Contains(Raiz(id[t[i]]))) { fica.Add(t[i]); fica.Add(t[i + 1]); fica.Add(t[i + 2]); }
                nova.SetTriangles(fica.ToArray(), s);
            }
            nova.RecalculateBounds();
            return sai.Count;
        }

        [MenuItem("Pipa Verse/Fachadas/Achar blocos (só medir)")]
        public static void Medir()
        {
            var sb = new StringBuilder();
            var lista = Achar(sb);
            Fotos(lista, "antes");
            Debug.Log(sb.ToString());
        }

        /// <summary>Foto de cada bloco (câmera de frente para a fachada, recuada) em production/qa/evidence/fachadas/.</summary>
        public static void Fotos(List<Bloco> lista, string sufixo)
        {
            var dir = Path.GetFullPath("../production/qa/evidence/fachadas");
            Directory.CreateDirectory(dir);
            var go = new GameObject("camera_foto"); var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 55; cam.nearClipPlane = 0.1f; cam.farClipPlane = 300;
            var rt = new RenderTexture(900, 600, 24); cam.targetTexture = rt;
            var tex = new Texture2D(900, 600, TextureFormat.RGB24, false);
            int k = 0;
            foreach (var b in lista)
            {
                var c = b.caixa.center; c.y = b.caixa.min.y + 2.2f;
                float dist = Mathf.Max(b.caixa.size.x, b.caixa.size.z) + 6f;
                var pos = c + b.normal * dist + Vector3.Cross(Vector3.up, b.normal) * 3f + Vector3.up * 1.5f;
                foreach (var d in new[] { b.normal, -b.normal, Vector3.Cross(Vector3.up, b.normal), -Vector3.Cross(Vector3.up, b.normal) })
                {
                    var p2 = c + d * dist + Vector3.Cross(Vector3.up, d) * 3f + Vector3.up * 1.5f;
                    if (Physics.CheckSphere(p2, 0.3f)) continue;
                    if (Physics.Linecast(p2, c + Vector3.up, out var hh) && hh.distance < Vector3.Distance(p2, c) - dist * 0.5f) continue;
                    pos = p2; break;
                }
                go.transform.position = pos; go.transform.LookAt(c + Vector3.up * 1f);
                cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 900, 600), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dir, $"{b.bloco.name}_{sufixo}.png"), tex.EncodeToPNG());
                if (++k >= 40) break;
            }
            Object.DestroyImmediate(go); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }
    }
}
