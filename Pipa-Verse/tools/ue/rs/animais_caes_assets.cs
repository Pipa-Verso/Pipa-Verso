// Cria, sem tocar no kit: Assets/PipaVerse/Animacoes/Animais/Cao_<raca>.controller (estados em pt, transições só Ini->Ciclo)
// e variantes Assets/PipaVerse/Resources/Animais/Caes/<raca>.prefab com esse controller. Não mexe na cena.
using UnityEngine; using UnityEditor; using UnityEditor.Animations; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
    public static string Run() {
        var sb = new StringBuilder(); string kit = "Assets/Bublisher/3D Stylized Animated Dogs Kit/";
        string pc = "Assets/PipaVerse/Animacoes/Animais", pp = "Assets/PipaVerse/Resources/Animais/Caes";
        foreach (var p in new[]{"Assets/PipaVerse/Animacoes", pc, "Assets/PipaVerse/Resources/Animais", pp}) if (!AssetDatabase.IsValidFolder(p)) { var i = p.LastIndexOf('/'); AssetDatabase.CreateFolder(p.Substring(0, i), p.Substring(i + 1)); }
        var mapaOv = new Dictionary<string, string>{{"chihuahua","Chihuahua"},{"corgi","Corgi"},{"cur","Cur"},{"germanshepherd","GermanShepherd"},{"pug","Pug"}};
        var baseCtl = AssetDatabase.LoadAssetAtPath<AnimatorController>(kit + "Animator Controllers/Dog_Animator_Controler.controller");
        var motivoBase = baseCtl.layers[0].stateMachine.states.ToDictionary(s => s.state.name, s => s.state.motion as AnimationClip);
        foreach (var kv in mapaOv) {
            var ov = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(kit + "Animator Controllers/" + kv.Value + "OverrideController.overrideController");
            var pares = new List<KeyValuePair<AnimationClip, AnimationClip>>(); ov.GetOverrides(pares);
            AnimationClip C(string estadoBase) { var o = motivoBase[estadoBase]; var par = pares.FirstOrDefault(x => x.Key == o); return par.Value != null ? par.Value : o; }
            string cam = pc + "/Cao_" + kv.Key + ".controller"; AssetDatabase.DeleteAsset(cam);
            var ctl = AnimatorController.CreateAnimatorControllerAtPath(cam); var sm = ctl.layers[0].stateMachine;
            AnimatorState E(string n, AnimationClip c, float vel = 1f) { var s = sm.AddState(n); s.motion = c; s.speed = vel; s.writeDefaultValues = true; return s; }
            var parado = E("Parado", C("Breathing")); sm.defaultState = parado;
            E("Rabo", C("WigglingTail")); E("Andar", C("Walking01")); E("Trote", C("Walking02")); E("Correr", C("Running"));
            var si = E("SentarIni", C("SittingStart")); var sc = E("Sentado", C("SittingCycle")); E("Levantar", C("SittingStart"), -1f);
            var ci = E("CheirarIni", C("EatingStart")); var cc = E("Cheirando", C("EatingCycle")); E("CheirarFim", C("EatingStart"), -1f);
            foreach (var (a, b) in new[]{(si, sc), (ci, cc)}) { var t = a.AddTransition(b); t.hasExitTime = true; t.exitTime = 0.92f; t.duration = 0.12f; t.hasFixedDuration = true; }
            sb.AppendLine($"{kv.Key}: " + string.Join(", ", sm.states.Select(s => s.state.name + "=" + (s.state.motion ? s.state.motion.name : "NULO"))));
            // variante do prefab
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(kit + "Prefabs/" + kv.Key + ".prefab");
            var cenaPrev = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene(); var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, cenaPrev);
            var an = inst.GetComponentInChildren<Animator>(); an.runtimeAnimatorController = ctl; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var nomeAn = an.gameObject.name; var pv = pp + "/" + kv.Key + ".prefab"; var salvo = PrefabUtility.SaveAsPrefabAsset(inst, pv, out bool ok) ; Object.DestroyImmediate(inst); UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(cenaPrev); if (!ok) sb.AppendLine("   FALHOU " + pv);
            sb.AppendLine("   variante " + pv + " animator em " + nomeAn);
        }
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }
}
