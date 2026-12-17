// Monta a galinha no Unity (sem mexer na cena): importação do FBX, material URP, Animator e prefab em Resources/Animais/Galinha.prefab.
using UnityEngine; using UnityEditor; using UnityEditor.Animations; using System.Linq; using System.Text;
public static class Script {
    const string P = "Assets/PipaVerse/Animais/Galinha/";
    public static string Run() {
        var sb = new StringBuilder(); if (EditorApplication.isPlaying) return "em Play: nada feito"; AssetDatabase.Refresh();
        // 1) texturas
        var tn = (TextureImporter)AssetImporter.GetAtPath(P + "Texturas/Galinha_Normal.png"); tn.textureType = TextureImporterType.NormalMap; tn.SaveAndReimport();
        // 2) FBX: Generic, sem materiais importados, clipes com loop certo
        var mi = (ModelImporter)AssetImporter.GetAtPath(P + "Galinha.fbx");
        mi.animationType = ModelImporterAnimationType.Generic; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; mi.materialImportMode = ModelImporterMaterialImportMode.None;
        mi.importAnimation = true; mi.resampleCurves = false; mi.animationCompression = ModelImporterAnimationCompression.Off;
        var clips = mi.defaultClipAnimations;
        foreach (var c in clips) { c.loopTime = c.name.Contains("Andar") || c.name.Contains("Parada"); c.name = c.name.Contains("Andar") ? "Andar" : c.name.Contains("Bicar") ? "Bicar" : c.name.Contains("Parada") ? "Parada" : c.name; }
        mi.clipAnimations = clips; mi.SaveAndReimport();
        var objs = AssetDatabase.LoadAllAssetsAtPath(P + "Galinha.fbx");
        var anims = objs.OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray();
        foreach (var c in anims) sb.AppendLine($"clipe {c.name} {c.length:F3}s loop={c.isLooping} quadros={c.length * 24:F1}");
        // 3) materiais (metal 0; penas foscas, pés com brilho leve)
        Material Mat(string nome, float suave) {
            var cam = P + nome + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(cam);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, cam); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(P + "Texturas/Galinha_Cor.png")); m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(P + "Texturas/Galinha_Normal.png")); m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", suave); EditorUtility.SetDirty(m); return m;
        }
        var mPenas = Mat("Galinha_Penas", 0.12f); var mPes = Mat("Galinha_Pes", 0.32f);
        // 4) Animator: Parada (padrão), Andar, Bicar (Bicar volta à Parada sozinho)
        var cc = P + "Galinha.controller"; AssetDatabase.DeleteAsset(cc);
        var ctl = AnimatorController.CreateAnimatorControllerAtPath(cc); var sm = ctl.layers[0].stateMachine;
        AnimatorState E(string n) { var s = sm.AddState(n); s.motion = anims.First(a => a.name == n); return s; }
        var parada = E("Parada"); E("Andar"); var bicar = E("Bicar"); sm.defaultState = parada;
        var tb = bicar.AddTransition(parada); tb.hasExitTime = true; tb.exitTime = 0.97f; tb.duration = 0.08f; tb.hasFixedDuration = true;
        // 5) prefab: raiz (frente +Z, pé em y=0) > Modelo
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(P + "Galinha.fbx");
        var cena = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        var raiz = new GameObject("Galinha"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(raiz, cena);
        var mod = (GameObject)PrefabUtility.InstantiatePrefab(fbx, cena); mod.name = "Modelo"; mod.transform.SetParent(raiz.transform, false);
        var smr = mod.GetComponentInChildren<SkinnedMeshRenderer>();
        smr.sharedMaterials = smr.sharedMaterials.Select((m, i) => i == 6 ? mPes : mPenas).ToArray();
        sb.AppendLine("slots: " + smr.sharedMesh.subMeshCount + " ossos " + smr.bones.Length + " materiais " + string.Join(",", smr.sharedMaterials.Select(m => m.name)));
        var an = mod.GetComponent<Animator>(); if (an == null) an = mod.AddComponent<Animator>(); an.runtimeAnimatorController = ctl; an.avatar = objs.OfType<Avatar>().FirstOrDefault(); sb.AppendLine("avatar " + (an.avatar ? an.avatar.name + " valido=" + an.avatar.isValid : "NENHUM")); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        // frente: do quadril para o bico, no repouso
        anims.First(a => a.name == "Parada").SampleAnimation(mod, 0);
        var cab = smr.bones.First(b => b.name == "cabeca"); var corpo = smr.bones.First(b => b.name == "corpo");
        var frente = cab.position - corpo.position; frente.y = 0; float giro = Vector3.SignedAngle(frente, Vector3.forward, Vector3.up);
        mod.transform.localRotation = Quaternion.Euler(0, giro, 0) * mod.transform.localRotation;
        var m2 = new Mesh(); smr.BakeMesh(m2, true); var vs = m2.vertices.Select(v => smr.transform.TransformPoint(v)).ToArray();
        var mn = new Vector3(vs.Min(v => v.x), vs.Min(v => v.y), vs.Min(v => v.z)); var mx = new Vector3(vs.Max(v => v.x), vs.Max(v => v.y), vs.Max(v => v.z));
        sb.AppendLine($"giro aplicado {giro:F1}°; limites {mn.ToString("F3")} {mx.ToString("F3")}; bico z = {(cab.position + cab.up * 0.075f).z:F3}");
        PrefabUtility.SaveAsPrefabAsset(raiz, "Assets/PipaVerse/Resources/Animais/Galinha.prefab", out bool ok);
        UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(cena); AssetDatabase.SaveAssets();
        sb.AppendLine("prefab salvo=" + ok);
        return sb.ToString();
    }
}
