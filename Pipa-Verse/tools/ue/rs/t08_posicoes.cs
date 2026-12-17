using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Globalization;
// T08 21/10: SÓ LÊ — posição/escala de TODAS as instâncias das 7 malhas low poly de arbusto/flor (para estimar desempenho e trocar depois).
public static class Script { public static string Run() {
  var nomes = new[] { "LIB_Flores_2", "LIB_Flores_3", "Vegetacao", "LIB_Arbusto_A", "LIB_Arbusto_B", "LIB_Arbusto_B.001", "Bosque" }; var CI = CultureInfo.InvariantCulture;
  var sb = new StringBuilder("mesh;ativo;x;y;z;giro_y;escala;caminho\n"); int n = 0;
  foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m.sharedMesh && nomes.Contains(m.sharedMesh.name))) {
    var t = mf.transform; string cam = t.name; var p = t.parent; while (p) { cam = p.name + "/" + cam; p = p.parent; }
    sb.Append($"{mf.sharedMesh.name};{mf.gameObject.activeInHierarchy};{t.position.x.ToString("F3", CI)};{t.position.y.ToString("F3", CI)};{t.position.z.ToString("F3", CI)};{t.eulerAngles.y.ToString("F2", CI)};{t.lossyScale.y.ToString("F3", CI)};{cam}\n"); n++; }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/antes/plantas_lowpoly_posicoes.csv", sb.ToString()); return "ok " + n;
}}
