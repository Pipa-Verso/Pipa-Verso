// Só leitura: tamanho real (malha assada no Breathing) e se os clipes andam com a raiz (root motion).
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
    public static string Run() {
        var sb = new StringBuilder(); string pasta = "Assets/Bublisher/3D Stylized Animated Dogs Kit/";
        foreach (var nome in new[]{"chihuahua","corgi","cur","germanshepherd","pug"}) {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(pasta + "Prefabs/" + nome + ".prefab")); go.hideFlags = HideFlags.HideAndDontSave;
            var smr = go.GetComponentInChildren<SkinnedMeshRenderer>(); var clips = AssetDatabase.LoadAllAssetsAtPath(pasta + "Models/" + nome + ".fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray();
            var br = clips.First(c => c.name.Contains("Breath")); br.SampleAnimation(go, 0);
            var m = new Mesh(); smr.BakeMesh(m, true); var vs = m.vertices.Select(v => go.transform.InverseTransformPoint(smr.transform.TransformPoint(v))).ToArray();
            var mn = new Vector3(vs.Min(v => v.x), vs.Min(v => v.y), vs.Min(v => v.z)); var mx = new Vector3(vs.Max(v => v.x), vs.Max(v => v.y), vs.Max(v => v.z));
            var ombro = smr.bones.First(b => b.name == "DEF-shoulder.L"); var lp = go.transform.InverseTransformPoint(ombro.position);
            sb.AppendLine($"{nome}: malha min={mn.ToString("F3")} max={mx.ToString("F3")} ombroY={lp.y:F3} hierarquia raiz={smr.rootBone?.name} pai={smr.rootBone?.parent?.name} anim.applyRootMotion={go.GetComponentInChildren<Animator>().applyRootMotion}");
            var quadril = smr.bones.First(b => b.name == "DEF-spine");
            foreach (var c in clips.Where(c => c.name.Contains("Walk") || c.name.Contains("Run"))) {
                c.SampleAnimation(go, 0); var a = go.transform.InverseTransformPoint(quadril.position); c.SampleAnimation(go, c.length * 0.999f); var b = go.transform.InverseTransformPoint(quadril.position);
                float zmin = 9, zmax = -9; for (int i = 0; i < 40; i++) { c.SampleAnimation(go, c.length * i / 40); var q = go.transform.InverseTransformPoint(quadril.position); zmin = Mathf.Min(zmin, q.z); zmax = Mathf.Max(zmax, q.z); }
                sb.AppendLine($"   {c.name} quadril dz inicio->fim={b.z - a.z:F3} faixa z={zmax - zmin:F3} hasRootCurves={c.hasGenericRootTransform} motionCurves={c.hasMotionCurves}");
            }
            Object.DestroyImmediate(go); Object.DestroyImmediate(m);
        }
        return sb.ToString();
    }
}
