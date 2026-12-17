// ExportarGodot — 29/11/2026. Ferramenta SÓ DE LEITURA para a migração ao Godot (docs/PLANO_MIGRACAO_GODOT.md).
// Abre cenas e prefabs, NUNCA salva nada no projeto Unity. Grava tudo fora do projeto:
//   <saida>/cenas/<caminho>.json   hierarquia, transformações, malhas, materiais, LOD, colisores, luzes, componentes
//   <saida>/malhas/<id>.glb        cada malha única uma vez (estática, coordenadas já convertidas p/ glTF/Godot)
//   <saida>/materiais/<id>.json    propriedades de cada material único
//   <saida>/texturas/<id>.<ext>    cópia do arquivo original da textura (ou PNG se o formato não abre no Godot)
//   <saida>/indice_*.tsv          mapas id → caminho de origem
// Conversão de eixos (igual ao glTFast): x → −x; rotação (x, −y, −z, w); UV v → 1 − v; ordem dos triângulos invertida.
// Uso (batchmode, sem -nographics por causa das texturas convertidas):
//   Unity.exe -batchmode -quit -projectPath ... -executeMethod PipaVerse.Godot.ExportarGodot.Executar
//            -godotSaida "D:/.../PipaVerse-Godot-Export" -godotCenas "lista.txt"   (um caminho Assets/... por linha;
//            .unity = cena, .prefab = prefab). Retomável: o que já existe na saída é pulado.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.Godot
{
    public static partial class ExportarGodot
    {
        static string saida;
        static readonly HashSet<string> malhasFeitas = new HashSet<string>();
        static readonly HashSet<string> materiaisFeitos = new HashSet<string>();
        static readonly HashSet<string> texturasFeitas = new HashSet<string>();
        static readonly Dictionary<string, string> indiceMalhas = new Dictionary<string, string>();
        static readonly Dictionary<string, string> indiceMateriais = new Dictionary<string, string>();
        static readonly Dictionary<string, string> indiceTexturas = new Dictionary<string, string>();
        static readonly List<string> erros = new List<string>();
        static readonly CultureInfo CI = CultureInfo.InvariantCulture;
        static readonly string[] FORMATOS_GODOT = { ".png", ".jpg", ".jpeg", ".tga", ".webp", ".bmp", ".exr", ".hdr" };

        [MenuItem("PipaVerse/Godot/Exportar cena aberta (teste)")]
        public static void ExportarCenaAberta()
        {
            saida = Path.GetFullPath(Path.Combine(Application.dataPath, "../../PipaVerse-Godot-Export"));
            Preparar();
            var cena = EditorSceneManager.GetActiveScene();
            ExportarRaizes(cena.path, cena.GetRootGameObjects());
            Finalizar();
        }

        public static void Executar()
        {
            var args = Environment.GetCommandLineArgs();
            string Arg(string n) { int i = Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            saida = Arg("-godotSaida") ?? throw new Exception("falta -godotSaida");
            string lista = Arg("-godotCenas") ?? throw new Exception("falta -godotCenas");
            Preparar();
            var caminhos = File.ReadAllLines(lista).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#")).ToList();
            int n = 0;
            foreach (var c in caminhos)
            {
                n++;
                string destino = Path.Combine(saida, "cenas", c + ".json");
                if (File.Exists(destino)) continue;
                var t0 = DateTime.Now;
                try
                {
                    if (c.EndsWith(".unity"))
                    {
                        var cena = EditorSceneManager.OpenScene(c, OpenSceneMode.Single);
                        ExportarRaizes(c, cena.GetRootGameObjects());
                    }
                    else if (c.EndsWith(".prefab"))
                    {
                        var raiz = PrefabUtility.LoadPrefabContents(c);
                        try { ExportarRaizes(c, new[] { raiz }); } finally { PrefabUtility.UnloadPrefabContents(raiz); }
                    }
                    Debug.Log($"[ExportarGodot] {n}/{caminhos.Count} {c} em {(DateTime.Now - t0).TotalSeconds:F1} s");
                }
                catch (Exception e) { Erro($"{c}: {e.GetType().Name} {e.Message}"); }
                if (n % 25 == 0) { SalvarIndices(); EditorUtility.UnloadUnusedAssetsImmediate(); GC.Collect(); }
            }
            Finalizar();
        }

        // ---------------- passo 2: componentes com referências estáveis ----------------
        // <saida>/componentes/<caminho>.json = [{"caminho":"0/3/1","tipo":"PipaVerse.Jogo","ligado":true,"dados":{...}}]
        // "caminho" = índices de irmãos desde a raiz (o montador do Godot calcula igual pela ordem do JSON da cena).
        // Referências {"instanceID":N} viram {"no":"0/2"} (objeto da cena), {"no":"0/2","comp":"Tipo"} (componente)
        // ou {"asset":"Assets/...","nome":"x","id":"guid_local"}; null quando vazias.
        public static void ExportarComponentes()
        {
            var args = Environment.GetCommandLineArgs();
            string Arg(string n) { int i = Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            saida = Arg("-godotSaida") ?? throw new Exception("falta -godotSaida");
            var caminhos = File.ReadAllLines(Arg("-godotCenas")).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#")).ToList();
            int n = 0;
            foreach (var c in caminhos)
            {
                n++;
                string destino = Path.Combine(saida, "componentes", c + ".json");
                if (File.Exists(destino)) continue;
                try
                {
                    GameObject[] raizes; GameObject prefabRaiz = null;
                    if (c.EndsWith(".unity")) raizes = EditorSceneManager.OpenScene(c, OpenSceneMode.Single).GetRootGameObjects();
                    else { prefabRaiz = PrefabUtility.LoadPrefabContents(c); raizes = new[] { prefabRaiz }; }
                    try
                    {
                        var caminhoDe = new Dictionary<int, string>();
                        void Mapear(Transform t, string cam) { caminhoDe[t.gameObject.GetInstanceID()] = cam; int i = 0; foreach (Transform f in t) Mapear(f, cam + "/" + (i++)); }
                        for (int i = 0; i < raizes.Length; i++) Mapear(raizes[i].transform, i.ToString(CI));
                        var sb = new StringBuilder("[");
                        bool p = true;
                        void Visitar(Transform t)
                        {
                            foreach (var comp in t.GetComponents<MonoBehaviour>())
                            {
                                if (comp == null) continue;
                                string dados;
                                try { dados = EditorJsonUtility.ToJson(comp); } catch { dados = "{}"; }
                                dados = System.Text.RegularExpressions.Regex.Replace(dados, "\\{\"instanceID\":(-?\\d+)\\}", m => Ref(int.Parse(m.Groups[1].Value, CI), caminhoDe));
                                if (!p) sb.Append(','); p = false;
                                sb.Append("{\"caminho\":").Append(Str(caminhoDe[t.gameObject.GetInstanceID()]))
                                  .Append(",\"tipo\":").Append(Str(comp.GetType().FullName))
                                  .Append(",\"ligado\":").Append(comp.enabled ? "true" : "false")
                                  .Append(",\"dados\":").Append(string.IsNullOrEmpty(dados) ? "{}" : dados).Append('}');
                            }
                            foreach (Transform f in t) Visitar(f);
                        }
                        foreach (var r in raizes) Visitar(r.transform);
                        sb.Append(']');
                        Directory.CreateDirectory(Path.GetDirectoryName(destino));
                        File.WriteAllText(destino, sb.ToString());
                    }
                    finally { if (prefabRaiz != null) PrefabUtility.UnloadPrefabContents(prefabRaiz); }
                    Debug.Log($"[ExportarGodot] componentes {n}/{caminhos.Count} {c}");
                }
                catch (Exception e) { Erro($"componentes {c}: {e.GetType().Name} {e.Message}"); }
                if (n % 50 == 0) { EditorUtility.UnloadUnusedAssetsImmediate(); GC.Collect(); }
            }
            File.AppendAllLines(Path.Combine(saida, "erros.txt"), erros);
            Debug.Log($"[ExportarGodot] FIM componentes: {n} itens, {erros.Count} erros");
        }

        static string Ref(int iid, Dictionary<int, string> caminhoDe)
        {
            if (iid == 0) return "null";
            var o = EditorUtility.InstanceIDToObject(iid);
            if (o == null) return "null";
            if (o is GameObject go && caminhoDe.TryGetValue(go.GetInstanceID(), out var cg)) return "{\"no\":" + Str(cg) + "}";
            if (o is Component co && caminhoDe.TryGetValue(co.gameObject.GetInstanceID(), out var cc)) return "{\"no\":" + Str(cc) + ",\"comp\":" + Str(co.GetType().FullName) + "}";
            string ap = AssetDatabase.GetAssetPath(o);
            if (!string.IsNullOrEmpty(ap)) return "{\"asset\":" + Str(ap) + ",\"nome\":" + Str(o.name) + ",\"tipo\":" + Str(o.GetType().Name) + ",\"id\":" + Str(Id(o)) + "}";
            return "{\"externo\":" + Str(o.name) + ",\"tipo\":" + Str(o.GetType().Name) + "}";
        }

        static void Preparar()
        {
            foreach (var d in new[] { "cenas", "malhas", "materiais", "texturas" }) Directory.CreateDirectory(Path.Combine(saida, d));
            foreach (var f in Directory.GetFiles(Path.Combine(saida, "malhas"))) malhasFeitas.Add(Path.GetFileNameWithoutExtension(f));
            foreach (var f in Directory.GetFiles(Path.Combine(saida, "materiais"))) materiaisFeitos.Add(Path.GetFileNameWithoutExtension(f));
            foreach (var f in Directory.GetFiles(Path.Combine(saida, "texturas"))) texturasFeitas.Add(Path.GetFileNameWithoutExtension(f));
            CarregarIndice("indice_malhas.tsv", indiceMalhas);
            CarregarIndice("indice_materiais.tsv", indiceMateriais);
            CarregarIndice("indice_texturas.tsv", indiceTexturas);
        }

        static void Finalizar()
        {
            SalvarIndices();
            File.AppendAllLines(Path.Combine(saida, "erros.txt"), erros);
            Debug.Log($"[ExportarGodot] FIM: {malhasFeitas.Count} malhas, {materiaisFeitos.Count} materiais, {texturasFeitas.Count} texturas, {erros.Count} erros");
        }

        static void Erro(string s) { erros.Add(s); Debug.LogWarning("[ExportarGodot] " + s); }

        // ---------------- ids ----------------
        static string Id(UnityEngine.Object o)
        {
            if (o == null) return null;
            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out string guid, out long local) && !string.IsNullOrEmpty(guid))
                return guid + "_" + local.ToString(CI).Replace("-", "n");
            return "inst_" + o.GetInstanceID().ToString(CI).Replace("-", "n"); // malha criada em tempo de edição, sem arquivo
        }

        // ---------------- cena ----------------
        static void ExportarRaizes(string caminho, GameObject[] raizes)
        {
            var sb = new StringBuilder(1 << 20);
            sb.Append("{\"origem\":").Append(Str(caminho)).Append(",\"objetos\":[");
            bool primeiro = true;
            foreach (var r in raizes) Objeto(r.transform, -1, sb, ref primeiro);
            sb.Append("]}");
            string destino = Path.Combine(saida, "cenas", caminho + ".json");
            Directory.CreateDirectory(Path.GetDirectoryName(destino));
            File.WriteAllText(destino, sb.ToString());
        }

        static void Objeto(Transform t, int pai, StringBuilder sb, ref bool primeiro)
        {
            var go = t.gameObject;
            int id = go.GetInstanceID();
            if (!primeiro) sb.Append(','); primeiro = false;
            sb.Append("{\"id\":").Append(id).Append(",\"pai\":").Append(pai)
              .Append(",\"nome\":").Append(Str(go.name))
              .Append(",\"ativo\":").Append(go.activeSelf ? "true" : "false")
              .Append(",\"camada\":").Append(go.layer)
              .Append(",\"tag\":").Append(Str(go.tag))
              .Append(",\"estatico\":").Append((int)GameObjectUtility.GetStaticEditorFlags(go))
              .Append(",\"pos\":").Append(V(new Vector3(-t.localPosition.x, t.localPosition.y, t.localPosition.z)))
              .Append(",\"rot\":").Append(Q(new Quaternion(t.localRotation.x, -t.localRotation.y, -t.localRotation.z, t.localRotation.w)))
              .Append(",\"esc\":").Append(V(t.localScale));
            string prefab = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
            if (!string.IsNullOrEmpty(prefab) && PrefabUtility.IsAnyPrefabInstanceRoot(go)) sb.Append(",\"prefab\":").Append(Str(prefab));

            // malha + materiais
            var mf = go.GetComponent<MeshFilter>();
            var mr = go.GetComponent<MeshRenderer>();
            var smr = go.GetComponent<SkinnedMeshRenderer>();
            Mesh malha = mf ? mf.sharedMesh : smr ? smr.sharedMesh : null;
            Renderer rend = mr ? (Renderer)mr : smr;
            if (malha != null)
            {
                if (smr != null && malha.bindposes.Length > 0 && smr.bones.Length > 0)
                {
                    // 29/11: malha com pele → glb com pesos/juntas (nomes dos ossos) + lista dos GameObjects-osso (ids desta cena)
                    var nomes = smr.bones.Select(b => b ? b.name : "").ToArray();
                    string idp = Id(malha) + "_pele";
                    string arq = Path.Combine(saida, "malhas", idp + ".glb");
                    if (!File.Exists(arq)) { try { File.WriteAllBytes(arq, GlbPele(malha, nomes)); } catch (Exception e) { Erro($"malha com pele {malha.name}: {e.Message}"); } }
                    sb.Append(",\"malha\":").Append(Str(idp));
                    sb.Append(",\"ossos\":[").Append(string.Join(",", smr.bones.Select(b => b ? b.gameObject.GetInstanceID().ToString(CI) : "0"))).Append(']');
                }
                else sb.Append(",\"malha\":").Append(Str(Malha(malha)));
            }
            if (rend != null)
            {
                sb.Append(",\"render\":{\"ligado\":").Append(rend.enabled ? "true" : "false")
                  .Append(",\"sombra\":").Append((int)rend.shadowCastingMode)
                  .Append(",\"skin\":").Append(smr ? "true" : "false")
                  .Append(",\"materiais\":[");
                var mats = rend.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) { if (i > 0) sb.Append(','); sb.Append(Str(Material(mats[i]))); }
                sb.Append("]}");
            }

            var lod = go.GetComponent<LODGroup>();
            if (lod)
            {
                sb.Append(",\"lod\":{\"tamanho\":").Append(F(lod.size)).Append(",\"centro\":").Append(V(new Vector3(-lod.localReferencePoint.x, lod.localReferencePoint.y, lod.localReferencePoint.z))).Append(",\"niveis\":[");
                var ls = lod.GetLODs();
                for (int i = 0; i < ls.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append("{\"altura\":").Append(F(ls[i].screenRelativeTransitionHeight)).Append(",\"objetos\":[");
                    var rs = ls[i].renderers.Where(x => x != null).Select(x => x.gameObject.GetInstanceID().ToString(CI));
                    sb.Append(string.Join(",", rs)).Append("]}");
                }
                sb.Append("]}");
            }

            // colisores
            var cols = go.GetComponents<Collider>();
            if (cols.Length > 0)
            {
                sb.Append(",\"colisores\":[");
                for (int i = 0; i < cols.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    var c = cols[i];
                    sb.Append("{\"ligado\":").Append(c.enabled ? "true" : "false").Append(",\"gatilho\":").Append(c.isTrigger ? "true" : "false");
                    switch (c)
                    {
                        case BoxCollider b: sb.Append(",\"tipo\":\"caixa\",\"centro\":").Append(VX(b.center)).Append(",\"tam\":").Append(V(b.size)); break;
                        case SphereCollider s: sb.Append(",\"tipo\":\"esfera\",\"centro\":").Append(VX(s.center)).Append(",\"raio\":").Append(F(s.radius)); break;
                        case CapsuleCollider k: sb.Append(",\"tipo\":\"capsula\",\"centro\":").Append(VX(k.center)).Append(",\"raio\":").Append(F(k.radius)).Append(",\"altura\":").Append(F(k.height)).Append(",\"eixo\":").Append(k.direction); break;
                        case MeshCollider m: sb.Append(",\"tipo\":\"malha\",\"convexa\":").Append(m.convex ? "true" : "false"); if (m.sharedMesh) sb.Append(",\"malha\":").Append(Str(Malha(m.sharedMesh))); break;
                        case TerrainCollider _: sb.Append(",\"tipo\":\"terreno\""); break;
                        default: sb.Append(",\"tipo\":").Append(Str(c.GetType().Name)); break;
                    }
                    sb.Append('}');
                }
                sb.Append(']');
            }

            var luz = go.GetComponent<Light>();
            if (luz)
                sb.Append(",\"luz\":{\"tipo\":").Append(Str(luz.type.ToString())).Append(",\"cor\":").Append(C(luz.color))
                  .Append(",\"intensidade\":").Append(F(luz.intensity)).Append(",\"alcance\":").Append(F(luz.range))
                  .Append(",\"angulo\":").Append(F(luz.spotAngle)).Append(",\"sombra\":").Append((int)luz.shadows)
                  .Append(",\"ligada\":").Append(luz.enabled ? "true" : "false").Append('}');

            // demais componentes (scripts do jogo, áudio, corpo rígido...) com os campos serializados — base das fases 2–7
            sb.Append(",\"componentes\":[");
            bool pc = true;
            foreach (var comp in go.GetComponents<Component>())
            {
                if (comp == null) { if (!pc) sb.Append(','); pc = false; sb.Append("{\"tipo\":\"(script ausente)\"}"); continue; }
                if (comp is Transform || comp is MeshFilter || comp is MeshRenderer || comp is SkinnedMeshRenderer || comp is LODGroup || comp is Collider || comp is Light) continue;
                if (!pc) sb.Append(','); pc = false;
                string dados;
                try { dados = EditorJsonUtility.ToJson(comp); } catch { dados = "{}"; }
                if (dados.Length > 200000) dados = "{\"_cortado\":true}";
                sb.Append("{\"tipo\":").Append(Str(comp.GetType().FullName));
                if (comp is Behaviour bh) sb.Append(",\"ligado\":").Append(bh.enabled ? "true" : "false");
                sb.Append(",\"dados\":").Append(string.IsNullOrEmpty(dados) ? "{}" : dados).Append('}');
            }
            sb.Append("]}");

            foreach (Transform f in t) Objeto(f, id, sb, ref primeiro);
        }

        // ---------------- malha → glb ----------------
        static string Malha(Mesh m)
        {
            string id = Id(m);
            if (malhasFeitas.Contains(id)) return id;
            malhasFeitas.Add(id);
            indiceMalhas[id] = AssetDatabase.GetAssetPath(m) + "|" + m.name;
            try { File.WriteAllBytes(Path.Combine(saida, "malhas", id + ".glb"), Glb(m)); }
            catch (Exception e) { Erro($"malha {m.name} ({AssetDatabase.GetAssetPath(m)}): {e.Message}"); }
            return id;
        }

        static byte[] Glb(Mesh malha)
        {
            Vector3[] pos, nor; Vector4[] tan; Vector2[] uv0, uv1; Color[] cor; int[][] sub;
            using (var arr = Mesh.AcquireReadOnlyMeshData(malha))
            {
                var d = arr[0];
                int n = d.vertexCount;
                pos = new Vector3[n];
                using (var na = new Unity.Collections.NativeArray<Vector3>(n, Unity.Collections.Allocator.Temp)) { d.GetVertices(na); na.CopyTo(pos); }
                nor = null; tan = null; uv0 = null; uv1 = null; cor = null;
                if (d.HasVertexAttribute(VertexAttribute.Normal)) using (var na = new Unity.Collections.NativeArray<Vector3>(n, Unity.Collections.Allocator.Temp)) { d.GetNormals(na); nor = na.ToArray(); }
                if (d.HasVertexAttribute(VertexAttribute.Tangent)) using (var na = new Unity.Collections.NativeArray<Vector4>(n, Unity.Collections.Allocator.Temp)) { d.GetTangents(na); tan = na.ToArray(); }
                if (d.HasVertexAttribute(VertexAttribute.TexCoord0)) using (var na = new Unity.Collections.NativeArray<Vector2>(n, Unity.Collections.Allocator.Temp)) { d.GetUVs(0, na); uv0 = na.ToArray(); }
                if (d.HasVertexAttribute(VertexAttribute.TexCoord1)) using (var na = new Unity.Collections.NativeArray<Vector2>(n, Unity.Collections.Allocator.Temp)) { d.GetUVs(1, na); uv1 = na.ToArray(); }
                if (d.HasVertexAttribute(VertexAttribute.Color)) using (var na = new Unity.Collections.NativeArray<Color>(n, Unity.Collections.Allocator.Temp)) { d.GetColors(na); cor = na.ToArray(); }
                sub = new int[d.subMeshCount][];
                for (int s = 0; s < d.subMeshCount; s++)
                {
                    var sm = d.GetSubMesh(s);
                    if (sm.topology != MeshTopology.Triangles) { sub[s] = new int[0]; continue; }
                    using (var na = new Unity.Collections.NativeArray<int>(sm.indexCount, Unity.Collections.Allocator.Temp)) { d.GetIndices(na, s); sub[s] = na.ToArray(); }
                }
            }
            int nv = pos.Length;
            for (int i = 0; i < nv; i++) pos[i].x = -pos[i].x;
            if (nor != null) for (int i = 0; i < nv; i++) nor[i].x = -nor[i].x;
            if (tan != null) for (int i = 0; i < nv; i++) { tan[i].x = -tan[i].x; tan[i].w = tan[i].w < 0 ? 1f : -1f; }
            if (uv0 != null) for (int i = 0; i < nv; i++) uv0[i].y = 1f - uv0[i].y;
            if (uv1 != null) for (int i = 0; i < nv; i++) uv1[i].y = 1f - uv1[i].y;
            foreach (var s in sub) for (int i = 0; i + 2 < s.Length; i += 3) { int x = s[i + 1]; s[i + 1] = s[i + 2]; s[i + 2] = x; }

            var bin = new MemoryStream(); var bw = new BinaryWriter(bin);
            var views = new List<string>(); var accs = new List<string>();
            int Vista(Action escrever, int alvo)
            {
                while (bin.Length % 4 != 0) bw.Write((byte)0);
                long ini = bin.Length; escrever(); long tam = bin.Length - ini;
                views.Add($"{{\"buffer\":0,\"byteOffset\":{ini},\"byteLength\":{tam}" + (alvo > 0 ? $",\"target\":{alvo}" : "") + "}");
                return views.Count - 1;
            }
            int Acc(int vista, int qtd, string tipo, int comp, string extra = "")
            { accs.Add($"{{\"bufferView\":{vista},\"componentType\":{comp},\"count\":{qtd},\"type\":\"{tipo}\"{extra}}}"); return accs.Count - 1; }

            Vector3 mn = Vector3.positiveInfinity, mx = Vector3.negativeInfinity;
            foreach (var p in pos) { mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p); }
            if (nv == 0) { mn = mx = Vector3.zero; }
            var atr = new List<string>();
            atr.Add($"\"POSITION\":{Acc(Vista(() => { foreach (var p in pos) { bw.Write(p.x); bw.Write(p.y); bw.Write(p.z); } }, 34962), nv, "VEC3", 5126, $",\"min\":[{F(mn.x)},{F(mn.y)},{F(mn.z)}],\"max\":[{F(mx.x)},{F(mx.y)},{F(mx.z)}]")}");
            if (nor != null) atr.Add($"\"NORMAL\":{Acc(Vista(() => { foreach (var p in nor) { var q = p.sqrMagnitude > 0 ? p.normalized : Vector3.up; bw.Write(q.x); bw.Write(q.y); bw.Write(q.z); } }, 34962), nv, "VEC3", 5126)}");
            if (tan != null && nor != null) atr.Add($"\"TANGENT\":{Acc(Vista(() => { foreach (var p in tan) { var q = new Vector3(p.x, p.y, p.z); q = q.sqrMagnitude > 0 ? q.normalized : Vector3.right; bw.Write(q.x); bw.Write(q.y); bw.Write(q.z); bw.Write(p.w); } }, 34962), nv, "VEC4", 5126)}");
            if (uv0 != null) atr.Add($"\"TEXCOORD_0\":{Acc(Vista(() => { foreach (var p in uv0) { bw.Write(p.x); bw.Write(p.y); } }, 34962), nv, "VEC2", 5126)}");
            if (uv1 != null) atr.Add($"\"TEXCOORD_1\":{Acc(Vista(() => { foreach (var p in uv1) { bw.Write(p.x); bw.Write(p.y); } }, 34962), nv, "VEC2", 5126)}");
            if (cor != null) atr.Add($"\"COLOR_0\":{Acc(Vista(() => { foreach (var c in cor) { bw.Write(c.r); bw.Write(c.g); bw.Write(c.b); bw.Write(c.a); } }, 34962), nv, "VEC4", 5126)}");
            string atrJson = "{" + string.Join(",", atr) + "}";

            var prims = new List<string>(); var mats = new List<string>();
            for (int s = 0; s < sub.Length; s++)
            {
                mats.Add($"{{\"name\":\"sub{s}\"}}");
                if (sub[s].Length == 0) continue;
                var idx = sub[s];
                int a = Acc(Vista(() => { foreach (var i in idx) bw.Write((uint)i); }, 34963), idx.Length, "SCALAR", 5125);
                prims.Add($"{{\"attributes\":{atrJson},\"indices\":{a},\"material\":{s}}}");
            }
            if (prims.Count == 0) throw new Exception("sem triângulos");
            while (bin.Length % 4 != 0) bw.Write((byte)0);
            string json = "{\"asset\":{\"version\":\"2.0\",\"generator\":\"PipaVerse ExportarGodot\"},\"scene\":0,\"scenes\":[{\"nodes\":[0]}]," +
                $"\"nodes\":[{{\"mesh\":0,\"name\":{Str(malha.name)}}}],\"meshes\":[{{\"name\":{Str(malha.name)},\"primitives\":[{string.Join(",", prims)}]}}]," +
                $"\"materials\":[{string.Join(",", mats)}],\"accessors\":[{string.Join(",", accs)}],\"bufferViews\":[{string.Join(",", views)}]," +
                $"\"buffers\":[{{\"byteLength\":{bin.Length}}}]}}";
            var jb = Encoding.UTF8.GetBytes(json);
            int jpad = (4 - jb.Length % 4) % 4;
            var outS = new MemoryStream(); var ow = new BinaryWriter(outS);
            ow.Write(0x46546C67u); ow.Write(2u); ow.Write((uint)(12 + 8 + jb.Length + jpad + 8 + bin.Length));
            ow.Write((uint)(jb.Length + jpad)); ow.Write(0x4E4F534Au); ow.Write(jb); for (int i = 0; i < jpad; i++) ow.Write((byte)0x20);
            ow.Write((uint)bin.Length); ow.Write(0x004E4942u); ow.Write(bin.ToArray());
            return outS.ToArray();
        }

        // ---------------- material ----------------
        static string Material(Material m)
        {
            if (m == null) return null;
            string id = Id(m);
            if (materiaisFeitos.Contains(id)) return id;
            materiaisFeitos.Add(id);
            indiceMateriais[id] = AssetDatabase.GetAssetPath(m) + "|" + m.name;
            try
            {
                var sb = new StringBuilder();
                var sh = m.shader;
                sb.Append("{\"nome\":").Append(Str(m.name)).Append(",\"shader\":").Append(Str(sh ? sh.name : ""))
                  .Append(",\"fila\":").Append(m.renderQueue)
                  .Append(",\"palavras\":[").Append(string.Join(",", m.shaderKeywords.Select(Str))).Append("],\"props\":{");
                bool p = true;
                if (sh)
                    for (int i = 0; i < sh.GetPropertyCount(); i++)
                    {
                        string nome = sh.GetPropertyName(i);
                        if (!p) sb.Append(','); p = false;
                        sb.Append(Str(nome)).Append(':');
                        switch (sh.GetPropertyType(i))
                        {
                            case ShaderPropertyType.Color: sb.Append(C(m.GetColor(nome))); break;
                            case ShaderPropertyType.Vector: var v = m.GetVector(nome); sb.Append($"[{F(v.x)},{F(v.y)},{F(v.z)},{F(v.w)}]"); break;
                            case ShaderPropertyType.Float: case ShaderPropertyType.Range: sb.Append(F(m.GetFloat(nome))); break;
                            case ShaderPropertyType.Int: sb.Append(m.GetInteger(nome)); break;
                            case ShaderPropertyType.Texture:
                                var tx = m.GetTexture(nome); var es = m.GetTextureScale(nome); var de = m.GetTextureOffset(nome);
                                sb.Append("{\"tex\":").Append(Str(Textura(tx))).Append($",\"escala\":[{F(es.x)},{F(es.y)}],\"desloc\":[{F(de.x)},{F(de.y)}]}}");
                                break;
                            default: sb.Append("null"); break;
                        }
                    }
                sb.Append("}}");
                File.WriteAllText(Path.Combine(saida, "materiais", id + ".json"), sb.ToString());
            }
            catch (Exception e) { Erro($"material {m.name}: {e.Message}"); }
            return id;
        }

        // ---------------- textura ----------------
        static string Textura(Texture t)
        {
            if (t == null) return null;
            string id = Id(t);
            string caminho = AssetDatabase.GetAssetPath(t);
            if (texturasFeitas.Contains(id)) return id;
            texturasFeitas.Add(id);
            try
            {
                var imp = AssetImporter.GetAtPath(caminho) as TextureImporter;
                string tipo = imp ? imp.textureType.ToString() : "";
                bool linear = imp ? !imp.sRGBTexture : false;
                string ext = Path.GetExtension(caminho).ToLowerInvariant();
                string arquivo;
                if (t is Texture2D && FORMATOS_GODOT.Contains(ext) && File.Exists(caminho))
                { arquivo = id + ext; File.Copy(caminho, Path.Combine(saida, "texturas", arquivo), true); }
                else if (t is Texture2D t2)
                { arquivo = id + ".png"; File.WriteAllBytes(Path.Combine(saida, "texturas", arquivo), PngDe(t2)); }
                else { Erro($"textura não 2D {t.name} ({caminho}, {t.GetType().Name})"); arquivo = null; }
                indiceTexturas[id] = $"{caminho}|{t.name}|{arquivo}|{tipo}|{(linear ? "linear" : "srgb")}";
            }
            catch (Exception e) { Erro($"textura {t.name} ({caminho}): {e.Message}"); }
            return id;
        }

        static byte[] PngDe(Texture2D t)
        {
            var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(t, rt);
            var ant = RenderTexture.active; RenderTexture.active = rt;
            var c = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
            c.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); c.Apply();
            RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
            var png = c.EncodeToPNG(); UnityEngine.Object.DestroyImmediate(c);
            return png;
        }

        // ---------------- índices / json util ----------------
        static void CarregarIndice(string nome, Dictionary<string, string> d)
        {
            string f = Path.Combine(saida, nome);
            if (!File.Exists(f)) return;
            foreach (var l in File.ReadAllLines(f)) { int i = l.IndexOf('\t'); if (i > 0) d[l.Substring(0, i)] = l.Substring(i + 1); }
        }

        static void SalvarIndices()
        {
            // 29/11: nunca grava índice vazio por cima de um cheio (um passo que não chamou Preparar apagou os 3 índices)
            void S(string nome, Dictionary<string, string> d) { if (d.Count > 0) File.WriteAllLines(Path.Combine(saida, nome), d.Select(kv => kv.Key + "\t" + kv.Value)); }
            S("indice_malhas.tsv", indiceMalhas); S("indice_materiais.tsv", indiceMateriais); S("indice_texturas.tsv", indiceTexturas);
        }

        static string F(float f) => float.IsNaN(f) || float.IsInfinity(f) ? "0" : f.ToString("R", CI);
        static string V(Vector3 v) => $"[{F(v.x)},{F(v.y)},{F(v.z)}]";
        static string VX(Vector3 v) => V(new Vector3(-v.x, v.y, v.z));
        static string Q(Quaternion q) => $"[{F(q.x)},{F(q.y)},{F(q.z)},{F(q.w)}]";
        static string C(Color c) => $"[{F(c.r)},{F(c.g)},{F(c.b)},{F(c.a)}]";
        static string Str(string s)
        {
            if (s == null) return "null";
            var sb = new StringBuilder("\"");
            foreach (char ch in s)
                switch (ch) { case '"': sb.Append("\\\""); break; case '\\': sb.Append("\\\\"); break; case '\n': sb.Append("\\n"); break; case '\r': sb.Append("\\r"); break; case '\t': sb.Append("\\t"); break; default: if (ch < 32) sb.Append($"\\u{(int)ch:x4}"); else sb.Append(ch); break; }
            return sb.Append('"').ToString();
        }
    }
}
#endif
