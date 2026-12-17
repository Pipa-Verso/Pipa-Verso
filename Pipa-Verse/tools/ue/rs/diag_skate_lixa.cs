using UnityEngine; using System.Reflection; using System.Collections; using System.Text;
// 19/10/2026: diagnóstico da vitrine do skate (lixa/estampa viradas errado): monta o item como a vitrine e mede o shape dividido
// (triângulos por submalha), a normal média de cada submalha na pose real (BakeMesh) e a direção tábua→trucks. Só leitura.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var inv = (PipaVerse.Demo.Inventario)G(jogo, "inventario");
    var vit = (PipaVerse.Demo.VitrinePrevia)G(inv, "vitrine");
    var sb = new StringBuilder();
    foreach (var oferta in new[] { "sk_lixa", "sk_estampa" }) {
      var it = new PipaVerse.Demo.Catalogo.Item { id = "diag_" + oferta, tipo = "skate", oferta = oferta, eqTipo = "0|||preto|0000" + (oferta == "sk_lixa" ? "3" : "0"), uid = "x" };
      var g = (GameObject)M(vit, "Criar", it);
      if (g == null) { sb.AppendLine(oferta + ": Criar null"); continue; }
      sb.AppendLine($"{oferta}: rot {g.transform.rotation.eulerAngles}");
      foreach (var r in g.GetComponentsInChildren<Renderer>(true)) {
        if (!r.name.StartsWith("Skating_Board")) { sb.AppendLine($"  {r.name} centro {r.bounds.center}"); continue; }
        var smr = r as SkinnedMeshRenderer; var m = smr ? smr.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh;
        var bake = new Mesh(); if (smr) smr.BakeMesh(bake); var vs = smr ? bake.vertices : m.vertices;
        sb.AppendLine($"  {r.name} tipo {(smr ? "skinned" : "mesh")} submalhas {m.subMeshCount} mats {r.sharedMaterials.Length} centro {r.bounds.center} tam {r.bounds.size}");
        for (int s = 0; s < m.subMeshCount; s++) {
          var t = m.GetTriangles(s); Vector3 n = Vector3.zero, c = Vector3.zero;
          for (int i = 0; i + 2 < t.Length; i += 3) { n += Vector3.Cross(vs[t[i + 1]] - vs[t[i]], vs[t[i + 2]] - vs[t[i]]); c += vs[t[i]]; }
          if (t.Length > 0) c /= (t.Length / 3);
          sb.AppendLine($"    sub {s}: {t.Length / 3} tri, normal mundo {r.transform.TransformDirection(n).normalized}, centro mundo {r.transform.TransformPoint(c)}");
        }
      }
      Object.Destroy(g);
    }
    return sb.ToString().Replace("\"", "'");
  }
}
