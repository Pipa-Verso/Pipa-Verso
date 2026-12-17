// Só leitura: velocidade do pé no apoio (m/s, escala 1) por clipe de locomoção = velocidade que o corpo precisa andar para o pé não escorregar.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
    public static string Run() {
        var sb = new StringBuilder(); string pasta = "Assets/Bublisher/3D Stylized Animated Dogs Kit/";
        foreach (var nome in new[]{"chihuahua","corgi","cur","germanshepherd","pug"}) {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(pasta + "Prefabs/" + nome + ".prefab")); go.hideFlags = HideFlags.HideAndDontSave;
            var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
            var pes = smr.bones.Where(o => o.name == "DEF-toe.L" || o.name == "DEF-toe.R" || o.name == "DEF-front_toe.L" || o.name == "DEF-front_toe.R").ToArray();
            var clips0 = AssetDatabase.LoadAllAssetsAtPath(pasta + "Models/" + nome + ".fbx").OfType<AnimationClip>().Where(c => c.name.Contains("Walk") || c.name.Contains("Run") || c.name.Contains("Breath"));
            foreach (var c in clips0.Where(c => !c.name.StartsWith("__"))) {
                int N = 240; var vs = new List<float>(); string ys = "";
                var pos = new Vector3[pes.Length, N];
                for (int i = 0; i < N; i++) { c.SampleAnimation(go, c.length * i / N); for (int k = 0; k < pes.Length; k++) pos[k, i] = go.transform.InverseTransformPoint(pes[k].position); }
                // por pé: quadros de apoio = y abaixo de 15% da amplitude; média de -dz/dt nesses quadros
                for (int k = 0; k < pes.Length; k++) { float y0 = float.MaxValue, y1 = float.MinValue; for (int i = 0; i < N; i++) { y0 = Mathf.Min(y0, pos[k, i].y); y1 = Mathf.Max(y1, pos[k, i].y); }
                    float lim = y0 + 0.15f * (y1 - y0); float s = 0; int n = 0;
                    for (int i = 0; i < N; i++) { int j = (i + 1) % N; if (pos[k, i].y <= lim && pos[k, j].y <= lim) { s += -(pos[k, j].z - pos[k, i].z) / (c.length / N); n++; } }
                    if (n > 0) { vs.Add(s / n); ys += $" {pes[k].name}={s / n:F3}({n * 100 / N}%)"; } }
                vs.Sort(); float med = vs.Count > 0 ? vs[vs.Count / 2] : 0;
                sb.AppendLine($"{c.name} len={c.length:F3} apoioAmostras={vs.Count} vMed={med:F3} vP25={(vs.Count>0?vs[vs.Count/4]:0):F3} vP75={(vs.Count>0?vs[vs.Count*3/4]:0):F3}{ys}");
            }
            Object.DestroyImmediate(go);
        }
        return sb.ToString();
    }
}
