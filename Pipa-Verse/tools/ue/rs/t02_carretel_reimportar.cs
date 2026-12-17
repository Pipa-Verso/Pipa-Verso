// 29/10/2026 (T02, regra de poucos polígonos): reimporta o carretel_v3.glb reduzido e confere o Carretel_v3 da sala do Prólogo
// (malhas e materiais de cada Renderer, triângulos). Não grava a cena. ARG: "ler" só confere; "reimportar" reimporta e confere.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  public static string Run() {
    const string ARG = "reimportar"; const string P = "Assets/PipaVerse/Cenario/Prologo/carretel_v3.glb";
    if (ARG == "reimportar") AssetDatabase.ImportAsset(P, ImportAssetOptions.ForceUpdate);
    var sb = new StringBuilder();
    var subs = AssetDatabase.LoadAllAssetsAtPath(P).OfType<Mesh>().ToArray(); int tot = 0;
    foreach (var m in subs) { int t = 0; for (int s = 0; s < m.subMeshCount; s++) t += (int)m.GetIndexCount(s) / 3; tot += t; sb.Append(m.name + "=" + t + " "); }
    sb.Append("| glb total=" + tot + " | cena: ");
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (r.transform.parent == null || !r.transform.parent.name.StartsWith("Carretel_v3") && !r.name.StartsWith("carretel_v3")) continue;
      var mf = r.GetComponent<MeshFilter>(); var me = mf != null ? mf.sharedMesh : null;
      sb.Append(r.name + "[" + (me != null ? me.name + ":" + (me.triangles.Length / 3) : "SEM MALHA") + "; " + string.Join(",", r.sharedMaterials.Select(x => x != null ? x.name : "NULO")) + "] ");
    }
    return sb.ToString();
  }
}
