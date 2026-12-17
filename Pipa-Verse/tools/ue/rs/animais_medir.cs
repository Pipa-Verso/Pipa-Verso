// Só leitura: tamanho dos cães, ossos dos pés, passada por clipe e área do NavMesh da cena aberta.
using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using System.Text;
public static class Script {
    public static string Run() {
        var sb = new StringBuilder();
        sb.AppendLine("cena " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path + " play=" + EditorApplication.isPlaying);
        string pasta = "Assets/Bublisher/3D Stylized Animated Dogs Kit/";
        foreach (var nome in new[]{"chihuahua","corgi","cur","germanshepherd","pug"}) {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(pasta + "Prefabs/" + nome + ".prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf); go.hideFlags = HideFlags.HideAndDontSave;
            var smr = go.GetComponentInChildren<SkinnedMeshRenderer>(); var b = smr.bounds;
            sb.AppendLine($"{nome} escala={go.transform.localScale} bounds size={b.size} min={b.min} anim={go.GetComponentInChildren<Animator>()?.runtimeAnimatorController?.name} ossos={smr.bones.Length}");
            if (nome == "germanshepherd") sb.AppendLine("  ossos: " + string.Join(",", smr.bones.Select(o => o.name)));
            var clips = AssetDatabase.LoadAllAssetsAtPath(pasta + "Models/" + nome + ".fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__"));
            var pes = smr.bones.Where(o => o.name.ToLower().Contains("toe") || o.name.ToLower().Contains("foot") || o.name.ToLower().Contains("paw")).ToArray();
            foreach (var c in clips) {
                string extra = "";
                if (c.name.Contains("Walking") || c.name.Contains("Running")) {
                    // passada: deslocamento em z (local do cão) do pé durante o apoio (quadros em que o pé está mais baixo)
                    foreach (var p in pes.Take(4)) {
                        int N = 60; var zs = new float[N]; var ys = new float[N];
                        for (int i = 0; i < N; i++) { c.SampleAnimation(go, c.length * i / N); var lp = go.transform.InverseTransformPoint(p.position); zs[i] = lp.z; ys[i] = lp.y; }
                        float ymin = ys.Min(); float zr = zs.Max() - zs.Min();
                        // apoio: y < ymin+2cm*escala
                        float lim = ymin + 0.02f; var ap = Enumerable.Range(0, N).Where(i => ys[i] < lim).ToArray();
                        float zap = ap.Length > 1 ? ap.Max(i => zs[i]) - ap.Min(i => zs[i]) : 0;
                        extra += $" [{p.name} zr={zr:F3} apoioQ={ap.Length} zApoio={zap:F3}]";
                    }
                }
                sb.AppendLine($"  {c.name} len={c.length:F2} loop={c.isLooping}{extra}");
            }
            Object.DestroyImmediate(go);
        }
        var tri = NavMesh.CalculateTriangulation(); sb.AppendLine($"navmesh verts={tri.vertices.Length} areas={tri.areas.Distinct().Count()}");
        if (tri.vertices.Length > 0) { var bb = new Bounds(tri.vertices[0], Vector3.zero); foreach (var v in tri.vertices) bb.Encapsulate(v); sb.AppendLine("navmesh bounds " + bb.min + " " + bb.max); }
        foreach (var s in NavMesh.GetSettingsCount() > 0 ? Enumerable.Range(0, NavMesh.GetSettingsCount()).Select(i => NavMesh.GetSettingsByIndex(i)) : new NavMeshBuildSettings[0]) sb.AppendLine($"agente id={s.agentTypeID} r={s.agentRadius} h={s.agentHeight} slope={s.agentSlope} step={s.agentClimb}");
        return sb.ToString();
    }
}
