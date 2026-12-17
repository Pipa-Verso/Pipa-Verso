// Monta capivara, quati, tatu e gambá no Unity (exportados pela pipa-verse-ef em 09/10): importação Generic com avatar, clipes com
// Loop Time nos ciclos, materiais URP (cor + normal; rugosidade fixa de pelo), Animator (extra/levantar → Parado; Deitar → Deitado)
// e prefabs em Resources/Animais/Mata/<Bicho>.prefab (modelo virado para +Z, pés no chão).
using UnityEngine; using UnityEditor; using UnityEditor.Animations; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
    class B { public string nome; public string[] loop, umaVez; public (string fonte, string cor, string normal)[] mats; }
    static readonly B[] BICHOS = {
        new B { nome = "Capivara", loop = new[]{ "Andar", "Parado", "Deitado" }, umaVez = new[]{ "Comer", "Deitar", "Levantar" },
                mats = new[]{ ("Material_0", "Capivara_Material_0_Cor", "Capivara_Material_0_Normal") } },
        new B { nome = "Quati", loop = new[]{ "Andar", "Parado" }, umaVez = new[]{ "Fucar" },
                mats = new[]{ ("tripo_mat_8b29b902", "Quati_tripo_mat_8b29b902_Cor", "Quati_tripo_mat_8b29b902_Normal") } },
        new B { nome = "Tatu", loop = new[]{ "Andar", "Parado" }, umaVez = new[]{ "Cavar" },
                mats = new[]{ ("Armadillo_Mat", "Tatu_Armadillo_Mat_Cor", "Tatu_Armadillo_Mat_Normal") } },
        new B { nome = "Gamba", loop = new[]{ "Andar", "Parado" }, umaVez = new[]{ "Cheirar" },
                mats = new[]{ ("Material.001", "Gamba_Material_001_Cor", (string)null), ("Material.002", "Gamba_Material_002_Cor", (string)null) } },
    };
    public static string Run() {
        if (EditorApplication.isPlaying) return "em Play: nada feito";
        var sb = new StringBuilder(); AssetDatabase.Refresh();
        if (!AssetDatabase.IsValidFolder("Assets/PipaVerse/Resources/Animais/Mata")) AssetDatabase.CreateFolder("Assets/PipaVerse/Resources/Animais", "Mata");
        foreach (var b in BICHOS) {
            string P = $"Assets/PipaVerse/Animais/{b.nome}/", F = P + b.nome + ".fbx";
            // texturas: normal como NormalMap
            foreach (var m in b.mats) if (m.normal != null) { var ti = (TextureImporter)AssetImporter.GetAtPath(P + "Texturas/" + m.normal + ".png"); if (ti != null && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); } }
            // materiais URP
            var mats = new Dictionary<string, Material>();
            foreach (var m in b.mats) {
                var cam = P + b.nome + "_" + m.fonte.Replace(".", "_") + ".mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(cam);
                if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, cam); }
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(P + "Texturas/" + m.cor + ".png")); mat.SetColor("_BaseColor", Color.white);
                if (m.normal != null) { mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(P + "Texturas/" + m.normal + ".png")); mat.EnableKeyword("_NORMALMAP"); }
                bool olho = b.nome == "Gamba" && m.fonte == "Material.002";
                mat.SetFloat("_Metallic", 0f); mat.SetFloat("_Smoothness", olho ? 0.85f : (b.nome == "Tatu" ? 0.32f : 0.16f)); EditorUtility.SetDirty(mat);
                mats[m.fonte] = mat;
            }
            // importação
            var mi = (ModelImporter)AssetImporter.GetAtPath(F);
            if (mi == null) { sb.AppendLine(b.nome + ": FBX não encontrado"); continue; }
            mi.animationType = ModelImporterAnimationType.Generic; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.importAnimation = true; mi.resampleCurves = false;
            mi.animationCompression = ModelImporterAnimationCompression.Off;
            foreach (var kv in mats) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            var todos = b.loop.Concat(b.umaVez).OrderByDescending(x => x.Length).ToArray();
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips) { var n = todos.FirstOrDefault(x => c.name == x || c.name.EndsWith("|" + x) || c.name.EndsWith(x)); if (n == null) continue; c.name = n; c.loopTime = b.loop.Contains(n); }
            mi.clipAnimations = clips; mi.SaveAndReimport();
            var objs = AssetDatabase.LoadAllAssetsAtPath(F); var anims = objs.OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray();
            sb.Append($"{b.nome}: clipes {string.Join(", ", anims.Select(c => $"{c.name} {c.length * 24:F0}q{(c.isLooping ? " laço" : "")}"))}; ");
            // Animator
            var cc = P + b.nome + ".controller"; AssetDatabase.DeleteAsset(cc);
            var ctl = AnimatorController.CreateAnimatorControllerAtPath(cc); var sm = ctl.layers[0].stateMachine;
            var est = new Dictionary<string, AnimatorState>();
            foreach (var n in todos) { var a = anims.FirstOrDefault(x => x.name == n); if (a == null) { sb.Append($"FALTA {n}; "); continue; } var s = sm.AddState(n); s.motion = a; est[n] = s; }
            if (est.TryGetValue("Parado", out var parado)) sm.defaultState = parado;
            void Trans(string de, string para) { if (!est.ContainsKey(de) || !est.ContainsKey(para)) return; var t = est[de].AddTransition(est[para]); t.hasExitTime = true; t.exitTime = 0.98f; t.duration = 0.06f; t.hasFixedDuration = true; }
            foreach (var n in b.umaVez) Trans(n, n == "Deitar" ? "Deitado" : "Parado");
            // prefab
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(F); var avatar = objs.OfType<Avatar>().FirstOrDefault();
            var cena = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var raiz = new GameObject(b.nome); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(raiz, cena);
            var mod = (GameObject)PrefabUtility.InstantiatePrefab(fbx, cena); mod.name = "Modelo"; mod.transform.SetParent(raiz.transform, false);
            var an = mod.GetComponent<Animator>(); if (an == null) an = mod.AddComponent<Animator>();
            an.runtimeAnimatorController = ctl; an.avatar = avatar; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            anims.First(a => a.name == "Parado").SampleAnimation(mod, 0);
            var smrs = mod.GetComponentsInChildren<SkinnedMeshRenderer>(); var smr = smrs.OrderByDescending(r => r.sharedMesh.vertexCount).First();
            // frente: cabeça − pelve (nomes do rig do gato); senão a maior extensão do corpo
            var cab = smr.bones.FirstOrDefault(x => x.name.ToLower().Contains("cabeca")); var pel = smr.bones.FirstOrDefault(x => x.name.ToLower().Contains("pelve"));
            float giro = 0f;
            if (cab != null && pel != null) { var fr = cab.position - pel.position; fr.y = 0; giro = Vector3.SignedAngle(fr, Vector3.forward, Vector3.up); mod.transform.localRotation = Quaternion.Euler(0, giro, 0) * mod.transform.localRotation; }
            var mesh = new Mesh(); smr.BakeMesh(mesh, true); var ps = mesh.vertices.Select(v => smr.transform.TransformPoint(v)).ToArray();
            float chao = ps.Min(v => v.y); mod.transform.position -= new Vector3(0, chao, 0);
            sb.AppendLine($"renderers {string.Join(",", smrs.Select(r => r.name + "=" + string.Join("/", r.sharedMaterials.Select(m => m ? m.name : "nada"))))} | giro {giro:F0}° | altura {ps.Max(v => v.y) - chao:F3} m | avatar {(avatar ? avatar.isValid.ToString() : "NENHUM")} | ossos cabeça {(cab ? cab.name : "-")} pelve {(pel ? pel.name : "-")}");
            PrefabUtility.SaveAsPrefabAsset(raiz, $"Assets/PipaVerse/Resources/Animais/Mata/{b.nome}.prefab", out bool ok); UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(cena);
            if (!ok) sb.AppendLine("  FALHOU salvar " + b.nome);
        }
        AssetDatabase.SaveAssets(); return sb.ToString();
    }
}
