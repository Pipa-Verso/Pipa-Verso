// T04 v5: compara o NavMesh da Vila NOVO (bake de 26/10) com o de ANTES (cópia antes_v5, bake de 22/10 03:35), sem gravar nada na cena:
// carrega o antigo de um asset temporário (Assets/_t04_tmp/), troca a instância da surface Navegacao só durante a medição e devolve.
using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using System.Collections.Generic;
public static class Script {
  static (float area, int tris, int verts) Tri(Bounds b) { var t = NavMesh.CalculateTriangulation(); float a = 0; int n = 0;
    for (int i = 0; i < t.indices.Length; i += 3) { var p0 = t.vertices[t.indices[i]]; var p1 = t.vertices[t.indices[i + 1]]; var p2 = t.vertices[t.indices[i + 2]];
      var c = (p0 + p1 + p2) / 3; if (!b.Contains(c)) continue; a += Vector3.Cross(p1 - p0, p2 - p0).magnitude / 2; n++; } return (a, n, t.vertices.Length); }
  static Dictionary<(int, int), float> Grade(Bounds b, float passo) { var d = new Dictionary<(int, int), float>();
    for (float x = b.min.x; x <= b.max.x; x += passo) for (float z = b.min.z; z <= b.max.z; z += passo) {
      if (!Physics.Raycast(new Vector3(x, 80, z), Vector3.down, out var h, 160f, ~0, QueryTriggerInteraction.Ignore)) continue;
      if (NavMesh.SamplePosition(h.point, out var n, 0.4f, NavMesh.AllAreas)) d[(Mathf.RoundToInt(x), Mathf.RoundToInt(z))] = n.position.y; } return d; }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO";
    var sb = new System.Text.StringBuilder(); var s = GameObject.Find("Navegacao").GetComponent<Unity.AI.Navigation.NavMeshSurface>();
    var vol = new Bounds(s.transform.TransformPoint(s.center), s.size); var vila = new Bounds(); vila.SetMinMax(new Vector3(-200, -50, -280), new Vector3(200, 100, 160));
    vila.SetMinMax(Vector3.Max(vila.min, vol.min), Vector3.Min(vila.max, vol.max));
    var pasta = "Assets/_t04_tmp"; if (!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder("Assets", "_t04_tmp");
    var tmp = pasta + "/nav_antes.asset";
    System.IO.File.Copy("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/antes_v5/NavMesh_ReeloCity_Novo.asset", System.IO.Path.GetFullPath(tmp), true);
    AssetDatabase.ImportAsset(tmp, ImportAssetOptions.ForceUpdate); var velho = AssetDatabase.LoadAssetAtPath<NavMeshData>(tmp);
    if (!velho) { AssetDatabase.DeleteAsset(pasta); return "ABORTADO: não carregou o antigo"; }
    Physics.SyncTransforms();
    var tNovo = Tri(vila); var gNovo = Grade(vila, 2f);
    s.RemoveData(); var inst = NavMesh.AddNavMeshData(velho, s.transform.position, s.transform.rotation);
    (float area, int tris, int verts) tVelho; Dictionary<(int, int), float> gVelho;
    try { tVelho = Tri(vila); gVelho = Grade(vila, 2f); }
    finally { NavMesh.RemoveNavMeshData(inst); s.AddData(); AssetDatabase.DeleteAsset(tmp); AssetDatabase.DeleteAsset(pasta); }
    sb.AppendLine($"volume da Vila {vila.min:F0}..{vila.max:F0}");
    sb.AppendLine($"ANTES (22/10 03:35): área {tVelho.area:F0} m², {tVelho.tris} triângulos");
    sb.AppendLine($"DEPOIS (26/10):      área {tNovo.area:F0} m², {tNovo.tris} triângulos");
    var perdeu = gVelho.Keys.Where(k => !gNovo.ContainsKey(k)).ToList(); var ganhou = gNovo.Keys.Where(k => !gVelho.ContainsKey(k)).ToList();
    sb.AppendLine($"grade 2 m: com NavMesh antes {gVelho.Count}, depois {gNovo.Count}; perdeu {perdeu.Count}, ganhou {ganhou.Count}");
    foreach (var (nome, l) in new[] { ("perdeu", perdeu), ("ganhou", ganhou) }) {
      // agrupa por célula de 20 m para ver onde
      var gr = l.GroupBy(k => (Mathf.FloorToInt(k.Item1 / 20f) * 20, Mathf.FloorToInt(k.Item2 / 20f) * 20)).OrderByDescending(g => g.Count()).Take(15);
      sb.AppendLine($"  {nome} por bloco de 20 m: " + string.Join("; ", gr.Select(g => $"({g.Key.Item1};{g.Key.Item2})={g.Count()}"))); }
    sb.AppendLine("  pontos perdidos perto do campinho (x 15..60, z -15..30): " + string.Join(" ", perdeu.Where(k => k.Item1 >= 15 && k.Item1 <= 60 && k.Item2 >= -15 && k.Item2 <= 30).Select(k => $"({k.Item1};{k.Item2})")));
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/v5_nav_compara.txt", sb.ToString());
    return sb.ToString();
  }
}
