// 02/12/2026 (lote 01/12, item 05): SÓ LÊ a cena Quarto.unity (aberta aditiva, fechada sem salvar se não era a ativa).
// Lista posição/rotação/limites (bounds) das peças das duas salas do Prólogo para calcular onde a caixa entra no quarto da criança.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.SceneManagement; using System.Text;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: não lê";
    const string P = "Assets/PipaVerse/Cenas/Quarto.unity";
    var cena = SceneManager.GetSceneByPath(P); bool abriu = false;
    if (!cena.isLoaded) { cena = EditorSceneManager.OpenScene(P, OpenSceneMode.Additive); abriu = true; }
    var sb = new StringBuilder();
    foreach (var raiz in cena.GetRootGameObjects()) {
      if (raiz.name != "Interiores") continue;
      foreach (Transform sala in raiz.transform) {
        sb.AppendLine($"SALA {sala.name} ativo={sala.gameObject.activeSelf} pos={V(sala.position)} rot={sala.eulerAngles}");
        foreach (Transform f in sala) {
          sb.AppendLine($"  {f.name} pos={V(f.position)} fwd={V(f.forward)} filhos={f.childCount}");
          if (f.name != "cena" && f.name != "Carretel_v3") continue;
          foreach (Transform g in f) {
            var rs = g.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) { sb.AppendLine($"    {g.name} pos={V(g.position)} (sem renderer)"); continue; }
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var cols = g.GetComponentsInChildren<Collider>(true).Length;
            sb.AppendLine($"    {g.name} pos={V(g.position)} rot={g.eulerAngles} min={V(b.min)} max={V(b.max)} cols={cols}");
            if (sala.name.EndsWith("adulto") && System.Text.RegularExpressions.Regex.IsMatch(g.name, "^(Caixa|Papel_Seda|Foto|Pipinha|carretel)"))
              foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) {
                var mr = mf.GetComponent<MeshRenderer>(); var mc = mf.GetComponent<MeshCollider>();
                string mats = ""; if (mr != null) foreach (var m in mr.sharedMaterials) mats += AssetDatabase.GetAssetPath(m) + "|";
                sb.AppendLine($"      MF {mf.name} malha={AssetDatabase.GetAssetPath(mf.sharedMesh)}:{(mf.sharedMesh ? mf.sharedMesh.name : "-")} mats={mats} mc={(mc ? AssetDatabase.GetAssetPath(mc.sharedMesh) : "-")} comps={mf.GetComponents<Component>().Length}");
              }
          }
        }
      }
    }
    if (abriu) EditorSceneManager.CloseScene(cena, true);
    var s = sb.ToString(); System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/05_quarto_unico/ler_quarto.txt", s);
    return "ok " + s.Length;
  }
  static string V(Vector3 v) => $"({v.x:F3};{v.y:F3};{v.z:F3})";
}
