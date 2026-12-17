// 28/10/2026: o gato ganhou "Correr" (galope aprovado). Só reimporta o FBX com os 9 clipes e acrescenta o estado no Gato.controller
// que já existe (prefabs e o ajuste de altura do Modelo ficam como estão). Mede a pata no apoio dentro do Unity.
using UnityEngine; using UnityEditor; using UnityEditor.Animations; using System.Linq; using System.Text;
public static class Script {
    const string P = "Assets/PipaVerse/Animais/Gato/";
    static readonly string[] LOOP = { "Andar", "Parado", "Sentado", "Deitado", "Correr" };
    static readonly string[] TODOS = { "Andar", "Parado", "Sentar", "Sentado", "Levantar", "Deitar", "Deitado", "LevantarDeitado", "Correr" };
    public static string Run() {
        var sb = new StringBuilder(); if (EditorApplication.isPlaying) return "em Play: nada feito"; AssetDatabase.Refresh();
        var mi = (ModelImporter)AssetImporter.GetAtPath(P + "Gato.fbx");
        var clips = mi.defaultClipAnimations;
        foreach (var c in clips) { var n = TODOS.OrderByDescending(x => x.Length).First(x => c.name.EndsWith(x) || c.name.Contains("|" + x) || c.name == x); c.name = n; c.loopTime = LOOP.Contains(n); }
        mi.clipAnimations = clips; mi.SaveAndReimport();
        var objs = AssetDatabase.LoadAllAssetsAtPath(P + "Gato.fbx"); var anims = objs.OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray();
        foreach (var c in anims) sb.AppendLine($"clipe {c.name} {c.length * 24:F0} q loop={c.isLooping}");
        var ctl = AssetDatabase.LoadAssetAtPath<AnimatorController>(P + "Gato.controller"); var sm = ctl.layers[0].stateMachine;
        foreach (var st in sm.states) { var a = anims.FirstOrDefault(x => x.name == st.state.name); if (a != null) st.state.motion = a; }   // clipes reimportados
        var cor = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "Correr") ?? sm.AddState("Correr");
        cor.motion = anims.First(a => a.name == "Correr");
        EditorUtility.SetDirty(ctl); AssetDatabase.SaveAssets();
        sb.AppendLine("estados: " + string.Join(",", sm.states.Select(s => s.state.name + "=" + (s.state.motion ? s.state.motion.name : "SEM"))) + " | padrão " + sm.defaultState.name);
        // medida: almofada da traseira esquerda no clipe Correr (no lugar): no apoio deve andar para trás a 0,66/12 m por quadro
        var pf = Resources.Load<GameObject>("Animais/Gatos/Gato_Laranjado"); var g = (GameObject)Object.Instantiate(pf); g.hideFlags = HideFlags.HideAndDontSave;
        var mod = g.transform.Find("Modelo").gameObject; var smr = mod.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => !r.name.StartsWith("Olho"));
        var pata = smr.bones.First(b => b.name == "dedost.E"); var clip = anims.First(a => a.name == "Correr"); var lin = new StringBuilder(); Vector3? ant = null;
        var m = new Mesh(); float chao = 9f;
        for (int f = 0; f <= 12; f++) {
            clip.SampleAnimation(mod, f / 24f); var p = pata.position;
            if (ant != null) lin.Append($"{f}:{(p - ant.Value).magnitude * 1000:F0}mm/{p.y * 1000:F0} ");
            ant = p; smr.BakeMesh(m, true); chao = Mathf.Min(chao, m.vertices.Min(v => smr.transform.TransformPoint(v).y));
        }
        Object.DestroyImmediate(g);
        sb.AppendLine("dedost.E por quadro (deslocamento/altura): " + lin); sb.AppendLine($"malha mais baixa no Correr: {chao * 1000:F1} mm"); return sb.ToString();
    }
}
