// Monta o gato no Unity (sem mexer na cena): importação Generic com avatar, materiais URP (4 pelagens + olhos), Animator e 4 prefabs em Resources/Animais/Gatos.
using UnityEngine; using UnityEditor; using UnityEditor.Animations; using System.Linq; using System.Text;
public static class Script {
    const string P = "Assets/PipaVerse/Animais/Gato/";
    static readonly string[] LOOP = { "Andar", "Parado", "Sentado", "Deitado" };
    public static string Run() {
        var sb = new StringBuilder(); if (EditorApplication.isPlaying) return "em Play: nada feito"; AssetDatabase.Refresh();
        var tn = (TextureImporter)AssetImporter.GetAtPath(P + "Texturas/Gato_Normal.png"); tn.textureType = TextureImporterType.NormalMap; tn.SaveAndReimport();
        var mi = (ModelImporter)AssetImporter.GetAtPath(P + "Gato.fbx");
        mi.animationType = ModelImporterAnimationType.Generic; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importAnimation = true; mi.resampleCurves = false; mi.animationCompression = ModelImporterAnimationCompression.Off;
        var clips = mi.defaultClipAnimations;
        foreach (var c in clips) { var n = LOOP.Concat(new[]{ "Sentar", "Levantar", "Deitar", "LevantarDeitado" }).OrderByDescending(x => x.Length).First(x => c.name.EndsWith(x) || c.name.Contains("|" + x) || c.name == x); c.name = n; c.loopTime = LOOP.Contains(n); }
        mi.clipAnimations = clips; mi.SaveAndReimport();
        var objs = AssetDatabase.LoadAllAssetsAtPath(P + "Gato.fbx"); var anims = objs.OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray();
        foreach (var c in anims) sb.AppendLine($"clipe {c.name} {c.length * 24:F0} q loop={c.isLooping}");
        Material Mat(string nome, string tex, float suave, bool normal) {
            var cam = P + nome + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(cam);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, cam); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(P + "Texturas/" + tex + ".png")); m.SetColor("_BaseColor", Color.white);
            if (normal) { m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(P + "Texturas/Gato_Normal.png")); m.EnableKeyword("_NORMALMAP"); }
            m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", suave); EditorUtility.SetDirty(m); return m;
        }
        var olhoVerde = Mat("Olho_Verde", "Olho_Original", 0.85f, false); var olhoAzul = Mat("Olho_Azul", "Olho_Azul", 0.85f, false);
        var cc = P + "Gato.controller"; AssetDatabase.DeleteAsset(cc);
        var ctl = AnimatorController.CreateAnimatorControllerAtPath(cc); var sm = ctl.layers[0].stateMachine;
        AnimatorState E(string n) { var s = sm.AddState(n); s.motion = anims.First(a => a.name == n); return s; }
        var parado = E("Parado"); E("Andar"); var sentar = E("Sentar"); var sentado = E("Sentado"); var levantar = E("Levantar");
        var deitar = E("Deitar"); var deitado = E("Deitado"); var levDeit = E("LevantarDeitado"); sm.defaultState = parado;
        foreach (var (a, b) in new[]{ (sentar, sentado), (levantar, parado), (deitar, deitado), (levDeit, sentado) }) { var t = a.AddTransition(b); t.hasExitTime = true; t.exitTime = 0.99f; t.duration = 0.04f; t.hasFixedDuration = true; }
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(P + "Gato.fbx"); var avatar = objs.OfType<Avatar>().FirstOrDefault();
        if (!AssetDatabase.IsValidFolder("Assets/PipaVerse/Resources/Animais/Gatos")) AssetDatabase.CreateFolder("Assets/PipaVerse/Resources/Animais", "Gatos");
        foreach (var (cor, olho) in new[]{ ("Laranjado", olhoVerde), ("Branco", olhoVerde), ("Preto", olhoVerde), ("Siames", olhoAzul) }) {
            var pelo = Mat("Pelo_" + cor, "Gato_" + cor, 0.18f, true);
            var cena = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var raiz = new GameObject("Gato_" + cor); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(raiz, cena);
            var mod = (GameObject)PrefabUtility.InstantiatePrefab(fbx, cena); mod.name = "Modelo"; mod.transform.SetParent(raiz.transform, false);
            foreach (var r in mod.GetComponentsInChildren<SkinnedMeshRenderer>()) r.sharedMaterial = r.name.StartsWith("Olho") ? olho : pelo;
            var an = mod.GetComponent<Animator>(); if (an == null) an = mod.AddComponent<Animator>();
            an.runtimeAnimatorController = ctl; an.avatar = avatar; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            anims.First(a => a.name == "Parado").SampleAnimation(mod, 0);
            var smr = mod.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => !r.name.StartsWith("Olho"));
            var cab = smr.bones.First(b => b.name == "cabeca"); var pel = smr.bones.First(b => b.name == "pelve");
            var fr = cab.position - pel.position; fr.y = 0; float giro = Vector3.SignedAngle(fr, Vector3.forward, Vector3.up); mod.transform.localRotation = Quaternion.Euler(0, giro, 0) * mod.transform.localRotation;
            var m = new Mesh(); smr.BakeMesh(m, true); var ys = m.vertices.Select(v => smr.transform.TransformPoint(v)).ToArray();
            sb.AppendLine($"{cor}: renderers {string.Join(",", mod.GetComponentsInChildren<SkinnedMeshRenderer>().Select(r => r.name + "=" + r.sharedMaterial.name))} | giro {giro:F0}° | altura {ys.Max(v => v.y):F3} chão {ys.Min(v => v.y):F3} | avatar {(avatar ? avatar.isValid.ToString() : "NENHUM")}");
            PrefabUtility.SaveAsPrefabAsset(raiz, $"Assets/PipaVerse/Resources/Animais/Gatos/Gato_{cor}.prefab", out bool ok); UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(cena);
            if (!ok) sb.AppendLine("  FALHOU salvar " + cor);
        }
        AssetDatabase.SaveAssets(); return sb.ToString();
    }
}
