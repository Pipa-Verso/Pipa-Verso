using UnityEngine; using System.Text;
// 19/10/2026: só leitura — lista os renderers do Interior_casa perto do baú (nome, malha, material, tamanho) para a vitrine da loja usar a mesma malha.
public static class Script {
  public static string Run() {
    var sb = new StringBuilder();
    foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>()) {
      if (r.gameObject.scene.name == null) continue;
      string cam = r.name; var t = r.transform; while (t.parent != null) { t = t.parent; cam = t.name + "/" + cam; }
      if (!cam.Contains("Interior_casa")) continue;
      var mf = r.GetComponent<MeshFilter>();
      string n = r.name.ToLower();
      if (n.Contains("bau") || n.Contains("baú") || n.Contains("chest") || n.Contains("arca") || n.Contains("caixa"))
        sb.AppendLine($"{cam} | malha {(mf && mf.sharedMesh ? mf.sharedMesh.name : "-")} | mat {(r.sharedMaterial ? r.sharedMaterial.name : "-")} | tam {r.bounds.size}");
    }
    return sb.Length == 0 ? "nada com bau/chest no nome" : sb.ToString().Replace("\"", "'");
  }
}
