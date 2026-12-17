// O12G (13/11) — SÓ LÊ: raiz de cada prédio pelo NOME do objeto ("Predio_<nome>" nos prédios do Centro; "CasaNova_*" nas casas)
// e o que mais existe dentro dela (malhas que não vêm do .glb antigo: interiores, escadas, placas etc.).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var j = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/exportar/integracao_lp.json"));
    var alvos = new Dictionary<string, string>();
    foreach (var p in j.Properties()) { if (p.Name.StartsWith("_")) continue; alvos[((string)p.Value["original"]).Split(' ')[0]] = p.Name; }
    var porBase = alvos.Keys.ToDictionary(k => System.IO.Path.GetFileNameWithoutExtension(k), k => k);
    string Origem(Mesh m) { if (m == null) return null; var ap = AssetDatabase.GetAssetPath(m); if (string.IsNullOrEmpty(ap)) return null;
      if (alvos.ContainsKey(ap)) return ap; var n = System.IO.Path.GetFileNameWithoutExtension(ap);
      if (n.EndsWith("_LOD1") && porBase.TryGetValue(n.Substring(0, n.Length - 5), out var k)) return k; return null; }
    var raizes = new Dictionary<Transform, string>(); var soltos = new List<string>();
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var o = Origem(mf.sharedMesh); if (o == null) continue; var nome = System.IO.Path.GetFileNameWithoutExtension(o);
      Transform r = mf.transform, achou = null;
      while (r != null) { if (r.name == "Predio_" + nome || r.name == nome || r.name.StartsWith("CasaNova_")) { achou = r; break; } r = r.parent; }
      if (achou == null) { soltos.Add(nome + "@" + Caminho(mf.transform)); continue; }
      raizes[achou] = o; }
    var sb = new System.Text.StringBuilder(); var porGlb = raizes.GroupBy(kv => kv.Value).ToDictionary(g => g.Key, g => g.Select(x => x.Key).ToList());
    foreach (var kv in porGlb.OrderBy(k => k.Key)) {
      sb.Append($"\n{System.IO.Path.GetFileName(kv.Key)}: {kv.Value.Count} raiz(es)");
      foreach (var r in kv.Value) {
        var alheias = r.GetComponentsInChildren<MeshFilter>(true).Where(m => m.sharedMesh != null && Origem(m.sharedMesh) == null)
          .Select(m => m.name + "<" + System.IO.Path.GetFileName(AssetDatabase.GetAssetPath(m.sharedMesh)) + ">").Distinct().Take(8).ToList();
        var outrosComp = r.GetComponentsInChildren<Component>(true).Select(c => c.GetType().Name).Where(n => n != "Transform" && n != "MeshFilter" && n != "MeshRenderer" && n != "MeshCollider" && n != "LODGroup" && n != "BoxCollider").Distinct().ToList();
        sb.Append($"\n   {Caminho(r)} pos={r.position} rotY={r.eulerAngles.y:F1} esc={r.lossyScale} filhos={r.childCount} alheias={alheias.Count}:{string.Join(",", alheias)} comps={string.Join(",", outrosComp)}");
      } }
    sb.Append("\nSOLTOS (malha do glb fora de raiz com nome): " + soltos.Count + "\n" + string.Join("\n", soltos.Take(40)));
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/listar_cena2.txt", sb.ToString());
    return $"glb {porGlb.Count}; raízes {raizes.Count}; soltos {soltos.Count}";
  }
}
