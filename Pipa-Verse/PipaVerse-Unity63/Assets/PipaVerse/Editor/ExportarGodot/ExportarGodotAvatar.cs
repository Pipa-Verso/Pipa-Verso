// ExportarGodotAvatar — 29/11/2026. Fase 4 da migração (docs/PLANO_MIGRACAO_GODOT.md). SÓ LEITURA: não salva nada no Unity.
//   <saida>/avatar/esqueleto.json   ossos do EsqueletoAvatar (nome, pai, pose local espelhada) + mapa humano (HumanBodyBones → osso)
//   <saida>/avatar/pecas/<arquivo>.json   cada PecaAvatar (partes → malha/material, ossos, ossos extras, esconde...)
//   <saida>/avatar/malhas/<id>.glb  malha com pele (JOINTS/WEIGHTS por NOME de osso da parte) + blendshapes (morph targets)
//   <saida>/avatar/catalogo.json    Catalogo.asset (referências resolvidas para caminho/id)
//   <saida>/animacoes/<nome>.json   clipes humanoides amostrados no EsqueletoAvatar (30 q/s): pose local de cada osso por quadro
// Uso: Unity.exe -batchmode -quit -projectPath ... -executeMethod PipaVerse.Godot.ExportarGodot.ExportarAvatar -godotSaida <pasta>
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.Godot
{
    public static partial class ExportarGodot
    {
        const string ESQUELETO = "Assets/PipaVerse/Resources/AvatarProprio/EsqueletoAvatar.prefab";
        const string PECAS = "Assets/PipaVerse/Resources/AvatarProprio/Pecas";
        const string CATALOGO = "Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset";
        const float FPS_CLIPE = 30f;
        // 29/11: só pastas de personagem/animação (os prédios gigantes do centro estouram o alocador do Unity)
        static readonly string[] PASTAS_MODELOS = { "Assets/PipaVerse/Personagens", "Assets/PipaVerse/Animacoes", "Assets/PipaVerse/Resources" };

        public static void ExportarAvatar()
        {
            var args = Environment.GetCommandLineArgs();
            int ia = Array.IndexOf(args, "-godotSaida");
            saida = ia >= 0 ? args[ia + 1] : throw new Exception("falta -godotSaida");
            Preparar();
            string av = Path.Combine(saida, "avatar");
            foreach (var d in new[] { "", "pecas", "malhas" }) Directory.CreateDirectory(Path.Combine(av, d));
            Directory.CreateDirectory(Path.Combine(saida, "animacoes"));

            // ---------------- esqueleto
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ESQUELETO);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                File.WriteAllText(Path.Combine(av, "esqueleto.json"), Esqueleto(inst));
                // ---------------- peças
                int np = 0;
                foreach (var g in AssetDatabase.FindAssets("t:ScriptableObject", new[] { PECAS }))
                {
                    var p = AssetDatabase.GUIDToAssetPath(g);
                    var so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(p);
                    if (so == null) continue;
                    try { File.WriteAllText(Path.Combine(av, "pecas", Path.GetFileNameWithoutExtension(p) + ".json"), Peca(so)); np++; }
                    catch (Exception e) { Erro($"peça {p}: {e.Message}"); }
                }
                var cat = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CATALOGO);
                if (cat != null) File.WriteAllText(Path.Combine(av, "catalogo.json"), SoJson(cat));
                Debug.Log($"[ExportarGodot] avatar: {np} peças");

                // ---------------- clipes humanoides
                int nc = 0;
                var vistos = new HashSet<string>();
                foreach (var g in AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets/PipaVerse" }))
                {
                    var cp = AssetDatabase.GUIDToAssetPath(g);
                    if (cp.Contains("/Backups/")) continue;
                    foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(cp).OfType<AnimationClip>())
                    {
                        if (clip == null || clip.name.StartsWith("__preview__") || !clip.isHumanMotion) continue;
                        string nome = clip.name;
                        if (!vistos.Add(nome)) nome = Path.GetFileNameWithoutExtension(cp) + "__" + clip.name;
                        if (!vistos.Contains(nome)) vistos.Add(nome);
                        try { File.WriteAllText(Path.Combine(saida, "animacoes", Seguro(nome) + ".json"), Clipe(inst, clip, cp)); nc++; }
                        catch (Exception e) { Erro($"clipe {cp}/{clip.name}: {e.Message}"); }
                    }
                }
                Debug.Log($"[ExportarGodot] {nc} clipes humanoides");
            }
            finally { UnityEngine.Object.DestroyImmediate(inst); }
            Finalizar();
        }

        // ---------------- clipes GENÉRICOS (bichos, objetos animados) amostrados no próprio prefab
        // <saida>/animacoes_genericas/<prefab>__<clipe>.json = {nome, prefab, duracao, fps, loop, nos:[caminho "0/2/1" a partir da raiz
        // do prefab], quadros:[[px,py,pz,qx,qy,qz,qw,sx,sy,sz por nó]...]} (espaço do Godot). Uso: -executeMethod ...ExportarClipesGenericos
        // -godotSaida <pasta> -godotCenas <lista de .prefab>
        public static void ExportarClipesGenericos()
        {
            var args = Environment.GetCommandLineArgs();
            string Arg(string n) { int i = Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            saida = Arg("-godotSaida"); Preparar();
            string pasta = Path.Combine(saida, "animacoes_genericas"); Directory.CreateDirectory(pasta);
            int n = 0;
            foreach (var c in File.ReadAllLines(Arg("-godotCenas")).Select(l => l.Trim()).Where(l => l.EndsWith(".prefab")))
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(c);
                if (pf == null) continue;
                var clipes = new HashSet<AnimationClip>();
                foreach (var an in pf.GetComponentsInChildren<Animator>(true))
                    if (an.runtimeAnimatorController != null) foreach (var cl in an.runtimeAnimatorController.animationClips) if (cl != null && !cl.isHumanMotion) clipes.Add(cl);
                foreach (var a in pf.GetComponentsInChildren<Animation>(true))
                    foreach (AnimationState st in a) if (st.clip != null && !st.clip.isHumanMotion) clipes.Add(st.clip);
                if (clipes.Count == 0) continue;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf);
                try
                {
                    var nos = new List<Transform>(); var caminhos = new List<string>();
                    void Mapear(Transform t, string cam) { nos.Add(t); caminhos.Add(cam); int i = 0; foreach (Transform f in t) Mapear(f, cam + "/" + (i++)); }
                    Mapear(inst.transform, "0");
                    var alvo = inst.GetComponentInChildren<Animator>(true) ? inst.GetComponentInChildren<Animator>(true).gameObject : inst;
                    var p0 = nos.Select(o => o.localPosition).ToArray(); var r0 = nos.Select(o => o.localRotation).ToArray(); var s0 = nos.Select(o => o.localScale).ToArray();
                    foreach (var clip in clipes)
                    {
                        int nq = Mathf.Max(2, Mathf.CeilToInt(clip.length * FPS_CLIPE) + 1);
                        var sb = new StringBuilder();
                        sb.Append("{\"nome\":").Append(Str(clip.name)).Append(",\"prefab\":").Append(Str(c)).Append(",\"duracao\":").Append(F(clip.length))
                          .Append(",\"fps\":").Append(F(FPS_CLIPE)).Append(",\"loop\":").Append(clip.isLooping ? "true" : "false")
                          .Append(",\"nos\":[").Append(string.Join(",", caminhos.Select(Str))).Append("],\"quadros\":[");
                        AnimationMode.StartAnimationMode();
                        try
                        {
                            for (int q = 0; q < nq; q++)
                            {
                                AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(alvo, clip, Mathf.Min(clip.length, q / FPS_CLIPE)); AnimationMode.EndSampling();
                                if (q > 0) sb.Append(','); sb.Append('[');
                                for (int i = 0; i < nos.Count; i++)
                                {
                                    var lp = nos[i].localPosition; var lr = nos[i].localRotation; var ls = nos[i].localScale;
                                    if (i > 0) sb.Append(',');
                                    sb.Append(F(-lp.x)).Append(',').Append(F(lp.y)).Append(',').Append(F(lp.z)).Append(',').Append(F(lr.x)).Append(',').Append(F(-lr.y)).Append(',')
                                      .Append(F(-lr.z)).Append(',').Append(F(lr.w)).Append(',').Append(F(ls.x)).Append(',').Append(F(ls.y)).Append(',').Append(F(ls.z));
                                }
                                sb.Append(']');
                            }
                        }
                        finally
                        {
                            AnimationMode.StopAnimationMode();
                            for (int i = 0; i < nos.Count; i++) { nos[i].localPosition = p0[i]; nos[i].localRotation = r0[i]; nos[i].localScale = s0[i]; }
                        }
                        File.WriteAllText(Path.Combine(pasta, Seguro(Path.GetFileNameWithoutExtension(c) + "__" + clip.name) + ".json"), sb.Append("]}").ToString());
                        n++;
                    }
                }
                catch (Exception e) { Erro($"clipes genéricos {c}: {e.Message}"); }
                finally { UnityEngine.Object.DestroyImmediate(inst); }
            }
            Debug.Log($"[ExportarGodot] {n} clipes genéricos");
            Finalizar();
        }

        // ---------------- tudo de Resources que o código carrega direto (Resources.Load), não só o que as cenas usam
        // <saida>/resources/<caminho relativo a Resources sem extensão>.json  = {"tipo","id"} p/ material/malha/textura
        // ou o ScriptableObject serializado (referências resolvidas). Materiais e malhas também entram em materiais/ e malhas/.
        public static void ExportarResources()
        {
            var args = Environment.GetCommandLineArgs();
            int ia = Array.IndexOf(args, "-godotSaida");
            saida = args[ia + 1]; Preparar();
            string pasta = Path.Combine(saida, "resources");
            int n = 0;
            foreach (var raiz in AssetDatabase.FindAssets("Resources t:Folder", new[] { "Assets/PipaVerse" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith("/Resources")))
            {
                foreach (var g in AssetDatabase.FindAssets("", new[] { raiz }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    string ext = Path.GetExtension(p).ToLowerInvariant();
                    if (ext != ".mat" && ext != ".asset") continue;
                    string rel = p.Substring(raiz.Length + 1);
                    string destino = Path.Combine(pasta, Path.ChangeExtension(rel, null) + ".json");
                    Directory.CreateDirectory(Path.GetDirectoryName(destino));
                    try
                    {
                        var o = AssetDatabase.LoadMainAssetAtPath(p);
                        string json;
                        if (o is Material m) json = "{\"tipo\":\"Material\",\"id\":" + Str(Material(m)) + "}";
                        else if (o is Mesh me) json = "{\"tipo\":\"Mesh\",\"id\":" + Str(Malha(me)) + "}";
                        else if (o is Texture t) json = "{\"tipo\":\"Texture\",\"id\":" + Str(Textura(t)) + "}";
                        else if (o is ScriptableObject so) json = "{\"tipo\":" + Str(so.GetType().FullName) + ",\"dados\":" + SoJson(so) + "}";
                        else continue;
                        File.WriteAllText(destino, json); n++;
                    }
                    catch (Exception e) { Erro($"resources {p}: {e.Message}"); }
                }
            }
            Debug.Log($"[ExportarGodot] resources: {n} assets");
            Finalizar();
        }

        // ---------------- clipes GENÉRICOS dos modelos de personagem (glTF/FBX: motor invisível, modelos jogáveis/NPC antigos)
        // amostrados no próprio modelo; mesmo formato dos humanoides (ossos = NOMES dos nós), arquivo animacoes/<id>.json
        public static void ExportarClipesModelos()
        {
            var args = Environment.GetCommandLineArgs();
            saida = args[Array.IndexOf(args, "-godotSaida") + 1];
            Preparar();   // 29/11: sem isto o Finalizar gravava índices vazios
            Directory.CreateDirectory(Path.Combine(saida, "animacoes"));
            int n = 0;
            // 29/11: varre os ARQUIVOS (o FindAssets por tipo não acha o que o importador do glTFast gera)
            var modelos = new[] { "*.gltf", "*.glb", "*.fbx" }.SelectMany(pa => PASTAS_MODELOS.SelectMany(d => Directory.Exists(d) ? Directory.GetFiles(d, pa, SearchOption.AllDirectories) : new string[0]).Where(f => new FileInfo(f).Length < 60L * 1024 * 1024))
                .Select(f => f.Replace('\\', '/')).Where(f => !f.Contains("/Backups/")).ToList();
            foreach (var mp in modelos)
            {
                string ext = Path.GetExtension(mp).ToLowerInvariant();
                if (ext != ".gltf" && ext != ".glb" && ext != ".fbx") continue;
                var clipes = AssetDatabase.LoadAllAssetsAtPath(mp).OfType<AnimationClip>().Where(c => c != null && !c.isHumanMotion && !c.name.StartsWith("__preview__")).ToList();
                if (clipes.Count == 0) continue;
                var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(mp);
                if (modelo == null) continue;
                var inst = UnityEngine.Object.Instantiate(modelo);
                try
                {
                    foreach (var clip in clipes)
                    {
                        string arq = Path.Combine(saida, "animacoes", Id(clip) + ".json");
                        if (File.Exists(arq)) continue;
                        try { File.WriteAllText(arq, Clipe(inst, clip, mp)); n++; }
                        catch (Exception e) { Erro($"clipe de modelo {mp}/{clip.name}: {e.Message}"); }
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(inst); }
            }
            Debug.Log($"[ExportarGodot] clipes de modelos: {n}");
            Finalizar();
        }

        // ---------------- índice dos AnimationClips: id (guid_fileID) → nome exportado, humano?, origem
        // <saida>/indice_clipes.tsv — o montador do Godot resolve AnimationClip referenciado em componentes (clipes do Personagem).
        public static void ExportarIndiceClipes()
        {
            var args = Environment.GetCommandLineArgs();
            saida = args[Array.IndexOf(args, "-godotSaida") + 1];
            var linhas = new List<string>();
            var vistos = new HashSet<string>();
            var caminhos = AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets/PipaVerse" }).Select(AssetDatabase.GUIDToAssetPath)
                .Concat(new[] { "*.gltf", "*.glb", "*.fbx" }.SelectMany(pa => PASTAS_MODELOS.SelectMany(d => Directory.Exists(d) ? Directory.GetFiles(d, pa, SearchOption.AllDirectories) : new string[0]).Where(f => new FileInfo(f).Length < 60L * 1024 * 1024)).Select(f => f.Replace('\\', '/')))
                .Distinct().ToList();
            foreach (var cp in caminhos)
            {
                if (cp.Contains("/Backups/")) continue;
                foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(cp).OfType<AnimationClip>())
                {
                    if (clip == null || clip.name.StartsWith("__preview__")) continue;
                    // mesmo nome de arquivo que o ExportarAvatar deu (1º com o nome = nome; repetido = arquivo__nome)
                    string nome = clip.name;
                    if (clip.isHumanMotion && !vistos.Add(nome)) nome = Path.GetFileNameWithoutExtension(cp) + "__" + clip.name;
                    linhas.Add(Id(clip) + "\t" + Seguro(nome) + "\t" + (clip.isHumanMotion ? "humano" : "generico") + "\t" + cp);
                }
            }
            File.WriteAllLines(Path.Combine(saida, "indice_clipes.tsv"), linhas);
            Debug.Log($"[ExportarGodot] indice de clipes: {linhas.Count}");
        }

        static string Seguro(string s) { foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s; }

        static string Esqueleto(GameObject raiz)
        {
            var sb = new StringBuilder("{\"ossos\":[");
            bool p = true;
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (!p) sb.Append(','); p = false;
                sb.Append("{\"nome\":").Append(Str(t.name)).Append(",\"pai\":").Append(t == raiz.transform ? "null" : Str(t.parent.name))
                  .Append(",\"pos\":").Append(VX(t.localPosition)).Append(",\"rot\":").Append(Q(new Quaternion(t.localRotation.x, -t.localRotation.y, -t.localRotation.z, t.localRotation.w)))
                  .Append(",\"esc\":").Append(V(t.localScale)).Append('}');
            }
            sb.Append("],\"humano\":{");
            var an = raiz.GetComponentInChildren<Animator>(true);
            p = true;
            if (an != null && an.isHuman)
                foreach (HumanBodyBones h in Enum.GetValues(typeof(HumanBodyBones)))
                {
                    if (h == HumanBodyBones.LastBone) continue;
                    var b = an.GetBoneTransform(h);
                    if (b == null) continue;
                    if (!p) sb.Append(','); p = false;
                    sb.Append(Str(h.ToString())).Append(':').Append(Str(b.name));
                }
            sb.Append("}}");
            return sb.ToString();
        }

        // ---------------- PecaAvatar (por reflexão, para não depender do assembly do jogo)
        static string Peca(ScriptableObject so)
        {
            var sb = new StringBuilder("{");
            var t = so.GetType();
            object F(string n) => t.GetField(n)?.GetValue(so);
            sb.Append("\"id\":").Append(Str(F("id") as string)).Append(",\"nome\":").Append(Str(F("nome") as string))
              .Append(",\"tipo\":").Append(Convert.ToInt32(F("tipo") ?? 0)).Append(",\"categoria\":").Append(Str(F("categoria") as string))
              .Append(",\"publico\":").Append(Convert.ToInt32(F("publico") ?? 0)).Append(",\"modoCabeloChapeu\":").Append(Convert.ToInt32(F("modoCabeloChapeu") ?? 0))
              .Append(",\"icone\":").Append(Str(Textura(F("icone") as Texture)))
              .Append(",\"escondeBase\":[").Append(string.Join(",", (F("escondeBase") as int[]) ?? new int[0])).Append(']')
              .Append(",\"escondeBaseMasculino\":[").Append(string.Join(",", (F("escondeBaseMasculino") as int[]) ?? new int[0])).Append(']')
              .Append(",\"partes\":").Append(Partes(F("partes") as System.Collections.IList))
              .Append(",\"partesMasculino\":").Append(Partes(F("partesMasculino") as System.Collections.IList))
              .Append(",\"ossosExtras\":[");
            bool p = true;
            if (F("ossosExtras") is System.Collections.IList ex)
                foreach (var o in ex)
                {
                    var ot = o.GetType();
                    var pos = (Vector3)ot.GetField("posicao").GetValue(o); var rot = (Quaternion)ot.GetField("rotacao").GetValue(o); var esc = (Vector3)ot.GetField("escala").GetValue(o);
                    if (!p) sb.Append(','); p = false;
                    sb.Append("{\"nome\":").Append(Str(ot.GetField("nome").GetValue(o) as string)).Append(",\"pai\":").Append(Str(ot.GetField("pai").GetValue(o) as string))
                      .Append(",\"pos\":").Append(VX(pos)).Append(",\"rot\":").Append(Q(new Quaternion(rot.x, -rot.y, -rot.z, rot.w))).Append(",\"esc\":").Append(V(esc)).Append('}');
                }
            sb.Append("]}");
            return sb.ToString();
        }

        static string Partes(System.Collections.IList lista)
        {
            var sb = new StringBuilder("[");
            bool p = true;
            if (lista != null)
                foreach (var o in lista)
                {
                    var ot = o.GetType();
                    var malha = ot.GetField("malha").GetValue(o) as Mesh;
                    var mat = ot.GetField("material").GetValue(o) as Material;
                    var ossos = ot.GetField("ossos").GetValue(o) as string[] ?? new string[0];
                    if (!p) sb.Append(','); p = false;
                    sb.Append("{\"malha\":").Append(Str(malha ? MalhaPele(malha, ossos) : null)).Append(",\"material\":").Append(Str(Material(mat)))
                      .Append(",\"ossos\":[").Append(string.Join(",", ossos.Select(Str))).Append("],\"ossoRaiz\":").Append(Str(ot.GetField("ossoRaiz").GetValue(o) as string))
                      .Append(",\"papel\":").Append(Str(ot.GetField("papel").GetValue(o) as string)).Append('}');
                }
            return sb.Append(']').ToString();
        }

        static string SoJson(ScriptableObject so)
        {
            string j = EditorJsonUtility.ToJson(so);
            return System.Text.RegularExpressions.Regex.Replace(j, "\\{\"instanceID\":(-?\\d+)\\}", m =>
            {
                var o = EditorUtility.InstanceIDToObject(int.Parse(m.Groups[1].Value));
                if (o == null) return "null";
                string ap = AssetDatabase.GetAssetPath(o);
                return "{\"asset\":" + Str(ap) + ",\"nome\":" + Str(o.name) + ",\"tipo\":" + Str(o.GetType().Name) + ",\"id\":" + Str(Id(o)) + "}";
            });
        }

        // ---------------- malha com pele → glb (juntas nomeadas pelos ossos da parte)
        static string MalhaPele(Mesh m, string[] ossos)
        {
            string id = Id(m);
            string arq = Path.Combine(saida, "avatar", "malhas", id + ".glb");
            if (File.Exists(arq)) return id;
            try { File.WriteAllBytes(arq, GlbPele(m, ossos)); }
            catch (Exception e) { Erro($"malha com pele {m.name}: {e.Message}"); }
            return id;
        }

        static Matrix4x4 Espelhar(Matrix4x4 a) { var s = Matrix4x4.Scale(new Vector3(-1, 1, 1)); return s * a * s; }

        static byte[] GlbPele(Mesh malha, string[] ossos)
        {
            int nv = malha.vertexCount;
            var pos = malha.vertices; var nor = malha.normals; var tan = malha.tangents; var uv0 = malha.uv; var uv1 = malha.uv2; var cor = malha.colors;
            if (nor.Length != nv) nor = null; if (tan.Length != nv) tan = null; if (uv0.Length != nv) uv0 = null; if (uv1.Length != nv) uv1 = null; if (cor.Length != nv) cor = null;
            for (int i = 0; i < nv; i++) pos[i].x = -pos[i].x;
            if (nor != null) for (int i = 0; i < nv; i++) nor[i].x = -nor[i].x;
            if (tan != null) for (int i = 0; i < nv; i++) { tan[i].x = -tan[i].x; tan[i].w = tan[i].w < 0 ? 1f : -1f; }
            if (uv0 != null) for (int i = 0; i < nv; i++) uv0[i].y = 1f - uv0[i].y;
            if (uv1 != null) for (int i = 0; i < nv; i++) uv1[i].y = 1f - uv1[i].y;
            var sub = new int[malha.subMeshCount][];
            for (int s = 0; s < malha.subMeshCount; s++)
            {
                sub[s] = malha.GetTopology(s) == MeshTopology.Triangles ? malha.GetIndices(s) : new int[0];
                for (int i = 0; i + 2 < sub[s].Length; i += 3) { int x = sub[s][i + 1]; sub[s][i + 1] = sub[s][i + 2]; sub[s][i + 2] = x; }
            }
            // pesos: até 4 por vértice
            var jun = new ushort[nv * 4]; var pes = new float[nv * 4];
            var bw = malha.boneWeights;
            if (bw.Length == nv)
                for (int i = 0; i < nv; i++)
                {
                    var w = bw[i];
                    jun[i * 4] = (ushort)w.boneIndex0; jun[i * 4 + 1] = (ushort)w.boneIndex1; jun[i * 4 + 2] = (ushort)w.boneIndex2; jun[i * 4 + 3] = (ushort)w.boneIndex3;
                    float tot = w.weight0 + w.weight1 + w.weight2 + w.weight3; if (tot <= 0) tot = 1;
                    pes[i * 4] = w.weight0 / tot; pes[i * 4 + 1] = w.weight1 / tot; pes[i * 4 + 2] = w.weight2 / tot; pes[i * 4 + 3] = w.weight3 / tot;
                }
            var binds = malha.bindposes;
            int nj = Math.Max(binds.Length, 1);

            var bin = new MemoryStream(); var bwr = new BinaryWriter(bin);
            var views = new List<string>(); var accs = new List<string>();
            int Vista(Action esc, int alvo)
            {
                while (bin.Length % 4 != 0) bwr.Write((byte)0);
                long ini = bin.Length; esc();
                views.Add($"{{\"buffer\":0,\"byteOffset\":{ini},\"byteLength\":{bin.Length - ini}" + (alvo > 0 ? $",\"target\":{alvo}" : "") + "}");
                return views.Count - 1;
            }
            int Acc(int v, int n, string tipo, int comp, string extra = "") { accs.Add($"{{\"bufferView\":{v},\"componentType\":{comp},\"count\":{n},\"type\":\"{tipo}\"{extra}}}"); return accs.Count - 1; }
            string MinMax(Vector3[] a) { Vector3 mn = Vector3.positiveInfinity, mx = Vector3.negativeInfinity; foreach (var p in a) { mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p); } if (a.Length == 0) mn = mx = Vector3.zero; return $",\"min\":[{F(mn.x)},{F(mn.y)},{F(mn.z)}],\"max\":[{F(mx.x)},{F(mx.y)},{F(mx.z)}]"; }

            var atr = new List<string>();
            atr.Add($"\"POSITION\":{Acc(Vista(() => { foreach (var p in pos) { bwr.Write(p.x); bwr.Write(p.y); bwr.Write(p.z); } }, 34962), nv, "VEC3", 5126, MinMax(pos))}");
            if (nor != null) atr.Add($"\"NORMAL\":{Acc(Vista(() => { foreach (var p in nor) { var q = p.sqrMagnitude > 0 ? p.normalized : Vector3.up; bwr.Write(q.x); bwr.Write(q.y); bwr.Write(q.z); } }, 34962), nv, "VEC3", 5126)}");
            if (tan != null && nor != null) atr.Add($"\"TANGENT\":{Acc(Vista(() => { foreach (var p in tan) { var q = new Vector3(p.x, p.y, p.z); q = q.sqrMagnitude > 0 ? q.normalized : Vector3.right; bwr.Write(q.x); bwr.Write(q.y); bwr.Write(q.z); bwr.Write(p.w); } }, 34962), nv, "VEC4", 5126)}");
            if (uv0 != null) atr.Add($"\"TEXCOORD_0\":{Acc(Vista(() => { foreach (var p in uv0) { bwr.Write(p.x); bwr.Write(p.y); } }, 34962), nv, "VEC2", 5126)}");
            if (uv1 != null) atr.Add($"\"TEXCOORD_1\":{Acc(Vista(() => { foreach (var p in uv1) { bwr.Write(p.x); bwr.Write(p.y); } }, 34962), nv, "VEC2", 5126)}");
            if (cor != null) atr.Add($"\"COLOR_0\":{Acc(Vista(() => { foreach (var c in cor) { bwr.Write(c.r); bwr.Write(c.g); bwr.Write(c.b); bwr.Write(c.a); } }, 34962), nv, "VEC4", 5126)}");
            bool pele = bw.Length == nv && binds.Length > 0;
            if (pele)
            {
                atr.Add($"\"JOINTS_0\":{Acc(Vista(() => { foreach (var j in jun) bwr.Write(j); }, 34962), nv, "VEC4", 5123)}");
                atr.Add($"\"WEIGHTS_0\":{Acc(Vista(() => { foreach (var w in pes) bwr.Write(w); }, 34962), nv, "VEC4", 5126)}");
            }
            // blendshapes (último quadro de cada forma)
            var alvos = new List<string>(); var nomesAlvos = new List<string>();
            for (int b = 0; b < malha.blendShapeCount; b++)
            {
                int q = malha.GetBlendShapeFrameCount(b) - 1;
                var dv = new Vector3[nv]; var dn = new Vector3[nv]; var dt = new Vector3[nv];
                malha.GetBlendShapeFrameVertices(b, q, dv, dn, dt);
                for (int i = 0; i < nv; i++) { dv[i].x = -dv[i].x; dn[i].x = -dn[i].x; }
                var dvv = dv; var dnn = dn;
                int ap = Acc(Vista(() => { foreach (var p in dvv) { bwr.Write(p.x); bwr.Write(p.y); bwr.Write(p.z); } }, 34962), nv, "VEC3", 5126, MinMax(dvv));
                int an = Acc(Vista(() => { foreach (var p in dnn) { bwr.Write(p.x); bwr.Write(p.y); bwr.Write(p.z); } }, 34962), nv, "VEC3", 5126);
                alvos.Add($"{{\"POSITION\":{ap},\"NORMAL\":{an}}}");
                nomesAlvos.Add(Str(malha.GetBlendShapeName(b)));
            }
            string atrJson = "{" + string.Join(",", atr) + "}";
            string alvosJson = alvos.Count > 0 ? ",\"targets\":[" + string.Join(",", alvos) + "]" : "";
            var prims = new List<string>(); var mats = new List<string>();
            for (int s = 0; s < sub.Length; s++)
            {
                mats.Add($"{{\"name\":\"sub{s}\"}}");
                if (sub[s].Length == 0) continue;
                var idx = sub[s];
                int a = Acc(Vista(() => { foreach (var i in idx) bwr.Write((uint)i); }, 34963), idx.Length, "SCALAR", 5125);
                prims.Add($"{{\"attributes\":{atrJson},\"indices\":{a},\"material\":{s}{alvosJson}}}");
            }
            if (prims.Count == 0) throw new Exception("sem triângulos");
            // nós: 0 = malha (com pele), 1..nj = juntas (planas, na pose de ligação: inversa do bindpose)
            var nos = new List<string>();
            string extrasMalha = nomesAlvos.Count > 0 ? ",\"extras\":{\"targetNames\":[" + string.Join(",", nomesAlvos) + "]}" : "";
            nos.Add($"{{\"mesh\":0,\"name\":{Str(malha.name)}" + (pele ? ",\"skin\":0" : "") + "}");
            string skin = "";
            if (pele)
            {
                int ibm = Acc(Vista(() => { foreach (var b in binds) { var e = Espelhar(b); for (int c = 0; c < 4; c++) for (int r = 0; r < 4; r++) bwr.Write(e[r, c]); } }, 0), binds.Length, "MAT4", 5126);
                var juntas = new List<int>();
                for (int j = 0; j < binds.Length; j++)
                {
                    var mundo = Espelhar(binds[j].inverse);
                    Vector3 t = mundo.GetColumn(3);
                    Quaternion r = mundo.ValidTRS() ? mundo.rotation : Quaternion.identity;
                    string nome = j < ossos.Length && !string.IsNullOrEmpty(ossos[j]) ? ossos[j] : "osso_" + j;
                    nos.Add($"{{\"name\":{Str(nome)},\"translation\":[{F(t.x)},{F(t.y)},{F(t.z)}],\"rotation\":[{F(r.x)},{F(r.y)},{F(r.z)},{F(r.w)}]}}");
                    juntas.Add(nos.Count - 1);
                }
                skin = $",\"skins\":[{{\"inverseBindMatrices\":{ibm},\"joints\":[{string.Join(",", juntas)}]}}]";
            }
            while (bin.Length % 4 != 0) bwr.Write((byte)0);
            string raizes = string.Join(",", Enumerable.Range(0, nos.Count));
            string json = "{\"asset\":{\"version\":\"2.0\",\"generator\":\"PipaVerse ExportarGodotAvatar\"},\"scene\":0," +
                $"\"scenes\":[{{\"nodes\":[{raizes}]}}],\"nodes\":[{string.Join(",", nos)}]," +
                $"\"meshes\":[{{\"name\":{Str(malha.name)},\"primitives\":[{string.Join(",", prims)}]{extrasMalha}}}]," +
                $"\"materials\":[{string.Join(",", mats)}],\"accessors\":[{string.Join(",", accs)}],\"bufferViews\":[{string.Join(",", views)}]," +
                $"\"buffers\":[{{\"byteLength\":{bin.Length}}}]{skin}}}";
            var jb = Encoding.UTF8.GetBytes(json);
            int jpad = (4 - jb.Length % 4) % 4;
            var o2 = new MemoryStream(); var ow = new BinaryWriter(o2);
            ow.Write(0x46546C67u); ow.Write(2u); ow.Write((uint)(12 + 8 + jb.Length + jpad + 8 + bin.Length));
            ow.Write((uint)(jb.Length + jpad)); ow.Write(0x4E4F534Au); ow.Write(jb); for (int i = 0; i < jpad; i++) ow.Write((byte)0x20);
            ow.Write((uint)bin.Length); ow.Write(0x004E4942u); ow.Write(bin.ToArray());
            return o2.ToArray();
        }

        // ---------------- clipe humanoide → poses locais por quadro (no EsqueletoAvatar)
        static string Clipe(GameObject rig, AnimationClip clip, string origem)
        {
            var ossos = rig.GetComponentsInChildren<Transform>(true);
            int nq = Mathf.Max(2, Mathf.CeilToInt(clip.length * FPS_CLIPE) + 1);
            var sb = new StringBuilder();
            sb.Append("{\"nome\":").Append(Str(clip.name)).Append(",\"origem\":").Append(Str(origem))
              .Append(",\"duracao\":").Append(F(clip.length)).Append(",\"fps\":").Append(F(FPS_CLIPE))
              .Append(",\"loop\":").Append(clip.isLooping ? "true" : "false")
              .Append(",\"ossos\":[").Append(string.Join(",", ossos.Select(o => Str(o.name)))).Append("],\"quadros\":[");
            var p0 = ossos.Select(o => o.localPosition).ToArray(); var r0 = ossos.Select(o => o.localRotation).ToArray();
            AnimationMode.StartAnimationMode();
            try
            {
                for (int q = 0; q < nq; q++)
                {
                    float t = Mathf.Min(clip.length, q / FPS_CLIPE);
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(rig, clip, t);
                    AnimationMode.EndSampling();
                    if (q > 0) sb.Append(',');
                    sb.Append('[');
                    for (int i = 0; i < ossos.Length; i++)
                    {
                        var lp = ossos[i].localPosition; var lr = ossos[i].localRotation;
                        if (i > 0) sb.Append(',');
                        sb.Append(F(-lp.x)).Append(',').Append(F(lp.y)).Append(',').Append(F(lp.z)).Append(',')
                          .Append(F(lr.x)).Append(',').Append(F(-lr.y)).Append(',').Append(F(-lr.z)).Append(',').Append(F(lr.w));
                    }
                    sb.Append(']');
                }
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                for (int i = 0; i < ossos.Length; i++) { ossos[i].localPosition = p0[i]; ossos[i].localRotation = r0[i]; }
            }
            return sb.Append("]}").ToString();
        }
    }
}
#endif
