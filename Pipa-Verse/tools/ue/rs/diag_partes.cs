using UnityEngine; using System.Text;
// 19/10/2026: lista os renderers (nome, pai, tamanho) da pipa realista, da bike e do skate do jogador, para a vitrine mostrar só a peça do cartão.
public static class Script {
  static string Caminho(Transform t, Transform raiz) { string s = t.name; while (t.parent != null && t.parent != raiz) { t = t.parent; s = t.name + "/" + s; } return s; }
  static void Listar(StringBuilder sb, string titulo, GameObject g) {
    sb.AppendLine("== " + titulo + (g == null ? " (não achei)" : ""));
    if (g == null) return;
    foreach (var r in g.GetComponentsInChildren<Renderer>(true))
      sb.AppendLine($"  {Caminho(r.transform, g.transform)}  ativo={r.gameObject.activeInHierarchy} tam={r.bounds.size}  mat={(r.sharedMaterial ? r.sharedMaterial.name : "-")}");
  }
  public static string Run() {
    var sb = new StringBuilder();
    var p = PipaVerse.Pipa.ConstruirMalha(Color.white); Listar(sb, "PipaRealista", p); Object.Destroy(p);
    Listar(sb, "Bike", GameObject.Find(PipaVerse.Jogo.NOME_BIKE_JOGADOR) ?? GameObject.Find("BMX_Azul_inicio"));
    Listar(sb, "Skate", GameObject.Find(PipaVerse.Jogo.NOME_SKATE_JOGADOR) ?? GameObject.Find("Skate_BMX_Azul_inicio"));
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_detalhe_lojas/diag_partes.txt", sb.ToString());
    return "ok";
  }
}
