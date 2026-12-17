// P05 (23/11): último cabo colado depois do passo G — Fios_LN_015_016 passava a 0,24 m do Poste_RE_0403 sem tocar a fixação
// (o poste LN_016 religado desceu 0,86 m e puxou o vão). Prende o vão no isolador do RE_0403: deslocamento em "tenda" no ponto s0,
// pontas paradas. Mexe só no asset Cenario/RedeEletrica/P05/Fios_LN_015_016_P05G.asset, que a fonte e o setor usam.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string CAM = "Assets/PipaVerse/Cenario/RedeEletrica/P05/Fios_LN_015_016_P05G.asset";
    var a = new Vector3(-81.6079f, 14.4814f, 316.7068f); var b = new Vector3(-68.9516f, 12.5436f, 322.8012f);
    float s0 = 0.27174569f; var delta = new Vector3(0.041f, 0.4491f, -0.2591f);
    var m = AssetDatabase.LoadAssetAtPath<Mesh>(CAM); if (m == null) return "ERRO: sem " + CAM;
    var mf = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(x => x.sharedMesh == m);
    if (mf == null) return "ERRO: abra a ReeloCity (nenhum MeshFilter usa a malha)";
    var u = new Vector3(b.x - a.x, 0, b.z - a.z).normalized; float den = Vector3.Dot(b - a, u);
    var v = m.vertices; int n = 0;
    for (int i = 0; i < v.Length; i++) {
      var w = mf.transform.TransformPoint(v[i]); float s = Mathf.Clamp01(Vector3.Dot(w - a, u) / den);
      float f = s < s0 ? s / s0 : (1 - s) / (1 - s0); if (f <= 0) continue;
      v[i] = mf.transform.InverseTransformPoint(w + delta * f); n++;
    }
    m.vertices = v; m.RecalculateBounds(); EditorUtility.SetDirty(m); AssetDatabase.SaveAssets();
    return $"ajustado {n} de {v.Length} vértices em {CAM} (objeto {mf.name})";
  }
}
