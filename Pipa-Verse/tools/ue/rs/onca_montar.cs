// Monta a onça (jaguar, exportada em 11/10 por tools/fauna_br/exportar_onca.py) igual aos bichos da mata (bichos_montar.cs):
// importação Generic com avatar, clipes com Loop Time nos ciclos, materiais URP (pele, língua, olhos assados da cor de vértice,
// dentes em cor fixa), Animator (gestos → Parado; Deitar/Desrolar → Deitado; Rolar → DeLado) e Resources/Animais/Mata/Onca.prefab.
using UnityEngine; using UnityEditor; using UnityEditor.Animations; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
    static readonly string[] LOOP = { "Parado", "Andar", "Deitado", "DeLado" };
    static readonly string[] UMA = { "Espreguicar", "Lamber", "Deitar", "Levantar", "Rolar", "Desrolar", "Encarar" };
    public static string Run() {
        if (EditorApplication.isPlaying) return "em Play: nada feito";
        var sb = new StringBuilder(); AssetDatabase.Refresh();
        const string P = "Assets/PipaVerse/Animais/Onca/", F = P + "Onca.fbx";
        // materiais URP: (material do FBX, textura de cor ou null, cor, lisura)
        var defs = new (string fonte, string tex, Color cor, float lisura)[] {
            ("aiStandardSurface.007", "Onca_aiStandardSurface_Cor", Color.white, 0.16f),
            ("Lengua.007", "Onca_Lengua_Cor", Color.white, 0.45f),
            ("Ojos.007", "Onca_Ojos_Cor", Color.white, 0.85f),
            ("dientes.007", null, new Color(0.8f, 0.73f, 0.356f).gamma, 0.5f),   // cor linear do Blender → sRGB
        };
        var mats = new Dictionary<string, Material>();
        foreach (var d in defs) {
            var cam = P + "Onca_" + d.fonte.Replace(".007", "") + ".mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(cam);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, cam); }
            mat.SetTexture("_BaseMap", d.tex != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(P + "Texturas/" + d.tex + ".png") : null);
            mat.SetColor("_BaseColor", d.cor); mat.SetFloat("_Metallic", 0f); mat.SetFloat("_Smoothness", d.lisura); EditorUtility.SetDirty(mat);
            mats[d.fonte] = mat;
            if (d.tex != null && mat.GetTexture("_BaseMap") == null) sb.AppendLine("FALTA textura " + d.tex);
        }
        var mi = (ModelImporter)AssetImporter.GetAtPath(F);
        if (mi == null) return "Onca.fbx não encontrado";
        mi.animationType = ModelImporterAnimationType.Generic; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.importAnimation = true; mi.resampleCurves = false;
        mi.animationCompression = ModelImporterAnimationCompression.Off;
        foreach (var kv in mats) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
        var todos = LOOP.Concat(UMA).OrderByDescending(x => x.Length).ToArray();
        var clips = mi.defaultClipAnimations;
        foreach (var c in clips) { var n = todos.FirstOrDefault(x => c.name == x || c.name.EndsWith("|" + x)); if (n == null) continue; c.name = n; c.loopTime = LOOP.Contains(n); }
        mi.clipAnimations = clips; mi.SaveAndReimport();
        var objs = AssetDatabase.LoadAllAssetsAtPath(F); var anims = objs.OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray();
        sb.AppendLine("clipes " + string.Join(", ", anims.Select(c => $"{c.name} {c.length * 24:F0}q{(c.isLooping ? " laço" : "")}")));
        var cc = P + "Onca.controller"; AssetDatabase.DeleteAsset(cc);
        var ctl = AnimatorController.CreateAnimatorControllerAtPath(cc); var sm = ctl.layers[0].stateMachine;
        var est = new Dictionary<string, AnimatorState>();
        foreach (var n in LOOP.Concat(UMA)) { var a = anims.FirstOrDefault(x => x.name == n); if (a == null) { sb.Append($"FALTA {n}; "); continue; } var s = sm.AddState(n); s.motion = a; est[n] = s; }
        if (est.TryGetValue("Parado", out var parado)) sm.defaultState = parado;
        void Trans(string de, string para) { if (!est.ContainsKey(de) || !est.ContainsKey(para)) return; var t = est[de].AddTransition(est[para]); t.hasExitTime = true; t.exitTime = 0.98f; t.duration = 0.06f; t.hasFixedDuration = true; }
        foreach (var n in UMA) Trans(n, n == "Deitar" || n == "Desrolar" ? "Deitado" : n == "Rolar" ? "DeLado" : "Parado");
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(F); var avatar = objs.OfType<Avatar>().FirstOrDefault();
        var cena = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        var raiz = new GameObject("Onca"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(raiz, cena);
        var mod = (GameObject)PrefabUtility.InstantiatePrefab(fbx, cena); mod.name = "Modelo"; mod.transform.SetParent(raiz.transform, false);
        var an = mod.GetComponent<Animator>(); if (an == null) an = mod.AddComponent<Animator>();
        an.runtimeAnimatorController = ctl; an.avatar = avatar; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        anims.First(a => a.name == "Parado").SampleAnimation(mod, 0);
        var smrs = mod.GetComponentsInChildren<SkinnedMeshRenderer>(); var smr = smrs.OrderByDescending(r => r.sharedMesh.vertexCount).First();
        // frente: cabeça − raiz do rig
        var cab = smr.bones.FirstOrDefault(x => x.name.StartsWith("Head_M")); var pel = smr.bones.FirstOrDefault(x => x.name.StartsWith("Root_M"));
        float giro = 0f;
        if (cab != null && pel != null) { var fr = cab.position - pel.position; fr.y = 0; giro = Vector3.SignedAngle(fr, Vector3.forward, Vector3.up); mod.transform.localRotation = Quaternion.Euler(0, giro, 0) * mod.transform.localRotation; }
        var ps = new List<Vector3>();
        foreach (var r in smrs) { var mesh = new Mesh(); r.BakeMesh(mesh, true); ps.AddRange(mesh.vertices.Select(v => r.transform.TransformPoint(v))); }
        float chao = ps.Min(v => v.y); mod.transform.position -= new Vector3(0, chao, 0);
        var b = new Bounds(ps[0], Vector3.zero); foreach (var p in ps) b.Encapsulate(p);
        sb.AppendLine($"renderers {string.Join(",", smrs.Select(r => r.name + "=" + string.Join("/", r.sharedMaterials.Select(m => m ? m.name : "nada"))))}");
        sb.AppendLine($"giro {giro:F0}° | tamanho {b.size.x:F2} × {b.size.y:F2} × {b.size.z:F2} m | avatar {(avatar ? avatar.isValid.ToString() : "NENHUM")} | cabeça {(cab ? cab.name : "-")} raiz {(pel ? pel.name : "-")}");
        PrefabUtility.SaveAsPrefabAsset(raiz, "Assets/PipaVerse/Resources/Animais/Mata/Onca.prefab", out bool ok); UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(cena);
        if (!ok) sb.AppendLine("FALHOU salvar o prefab");
        AssetDatabase.SaveAssets(); return sb.ToString();
    }
}
