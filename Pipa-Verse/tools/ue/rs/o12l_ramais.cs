// O12L (15/11): só lê. Cada Ramal_RE_* (vão filho .007_1 / _1): ponta alta (y máx) e o poste mais perto dela; também a malha
// ORIGINAL do .glb (RE_Ramais.glb) para os que o O12G trocou (LowPoly_Predios/Fios). Ramal "solto" = ponta alta a > 2 m de poste.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var rede = GameObject.Find("ReeloCityBairros/RedeEletrica");
    var postes = rede.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Poste_RE_")).ToList();
    var glb = AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Cenario/RedeEletrica/RE_Ramais.glb").OfType<Mesh>().GroupBy(m => m.name).ToDictionary(g => g.Key, g => g.First());
    var sb = new StringBuilder(); int soltos = 0, total = 0;
    (string, float) Perto(Vector3 w) { var p = postes.OrderBy(t => (new Vector2(t.position.x - w.x, t.position.z - w.z)).sqrMagnitude).First(); return (p.name, new Vector2(p.position.x - w.x, p.position.z - w.z).magnitude); }
    foreach (var mf in rede.GetComponentsInChildren<MeshFilter>(true).Where(m => m.name.StartsWith("Ramal_RE_") && m.sharedMesh != null && m.sharedMesh.vertexCount > 40)) {
      total++;
      var w = mf.sharedMesh.vertices.Select(v => mf.transform.TransformPoint(v)).ToArray(); var top = w.OrderByDescending(v => v.y).First();
      var (pn, d) = Perto(top); var cam = AssetDatabase.GetAssetPath(mf.sharedMesh);
      bool trocado = cam.Contains("LowPoly_Predios");
      string orig = "";
      if (trocado) { var nomeOrig = mf.name.Replace("_1", "").Replace("Ramal_RE_", "Ramal_RE_"); var cand = glb.Keys.Where(k => mf.name.StartsWith(k.Split('.')[0])).ToList();
        foreach (var k in cand) { var wo = glb[k].vertices.Select(v => mf.transform.TransformPoint(v)).ToArray(); var to = wo.OrderByDescending(v => v.y).First(); var (po, dd) = Perto(to); orig += $" | original {k}: ponta {to:F1} poste {po} a {dd:F2} m"; } }
      if (d > 2f || trocado) { sb.Append($"{mf.name} ({cam}) ponta {top:F1} poste {pn} a {d:F2} m{orig}\n"); if (d > 2f) soltos++; }
    }
    return $"ramais (vão) {total}; soltos (>2 m de poste) {soltos}\n" + sb;
  }
}
