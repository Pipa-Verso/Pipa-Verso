// 19/10/2026: acha na cena, fora do Play, tudo que usa o material da chapa xadrez (MAT_Pista_ChapaXadrez) — objeto, submalha,
// tamanho e posição — para apagar a chapa da frente das rampas (Eduardo).
using UnityEngine; using UnityEditor; using System.Text;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: não";
    var sb = new StringBuilder(); int n = 0;
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var ms = r.sharedMaterials; var mf = r.GetComponent<MeshFilter>();
      for (int i = 0; i < ms.Length; i++) {
        if (ms[i] == null || !ms[i].name.Contains("Chapa")) continue; n++;
        var t = r.transform; var s = t.name; var p = t; while (p.parent != null) { p = p.parent; s = p.name + "/" + s; }
        sb.AppendLine($"{s} | mat {ms[i].name} sub {i}/{ms.Length} | malha {(mf && mf.sharedMesh ? mf.sharedMesh.name + " sub " + mf.sharedMesh.subMeshCount : "-")} | estática {t.gameObject.isStatic} | caixa {r.bounds.center:F2} tam {r.bounds.size:F3}");
      }
    }
    return $"{n} usos do material da chapa\n" + sb;
  }
}
