// 17/10/2026 (lojas_casas): SÓ LÊ. Grava em tools/lojas_rodas/casas/: vila_casas.txt, casasnovas.txt, centro_predios.txt,
// comps.txt (MonoBehaviours do projeto) e ruas_tri.bin (triângulos de rua/calçada vistos de cima)
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic; using System.IO;
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/tools/lojas_rodas/casas/";
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static string Cx(GameObject g) {
    Bounds b = default; bool ok = false;
    foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { if (r is ParticleSystemRenderer) continue; if (!ok) { b = r.bounds; ok = true; } else b.Encapsulate(r.bounds); }
    return ok ? $"{b.min.x:F2} {b.max.x:F2} {b.min.y:F2} {b.max.y:F2} {b.min.z:F2} {b.max.z:F2}" : "- - - - - -";
  }
  static int nTri = 0;
  static void Tri(BinaryWriter w, Renderer r, byte cat) {
    var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) return; var m = mf.sharedMesh;
    var V = m.vertices; bool batch = r.isPartOfStaticBatch; var M = r.transform.localToWorldMatrix;
    int ini = batch ? ((MeshRenderer)r).subMeshStartIndex : 0; int n = batch ? r.sharedMaterials.Length : m.subMeshCount;
    for (int s = ini; s < ini + n && s < m.subMeshCount; s++) {
      var T = m.GetTriangles(s);
      for (int i = 0; i + 2 < T.Length; i += 3) {
        Vector3 a = V[T[i]], b = V[T[i + 1]], c = V[T[i + 2]];
        if (!batch) { a = M.MultiplyPoint3x4(a); b = M.MultiplyPoint3x4(b); c = M.MultiplyPoint3x4(c); }
        var nn = Vector3.Cross(b - a, c - a); if (nn.sqrMagnitude < 1e-8f || Mathf.Abs(nn.normalized.y) < 0.7f) continue;
        w.Write(cat); w.Write(a.x); w.Write(a.z); w.Write(b.x); w.Write(b.z); w.Write(c.x); w.Write(c.z); w.Write((a.y + b.y + c.y) / 3f); nTri++;
      }
    }
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var raiz = GameObject.Find("ReeloCityBairros").transform;
    var vila = raiz.Find("Bairro_Vila"); var ln = raiz.Find("Bairro_LajeNova"); var ce = raiz.Find("Bairro_Centro"); var cn = raiz.Find("CasasNovas"); var mv = raiz.Find("MalhaViaria");
    // 1) Vila_Casas: cada filho
    var sb = new StringBuilder();
    foreach (Transform c in vila.Find("Vila_Casas")) sb.AppendLine($"{c.name}|{c.childCount}|{(c.gameObject.activeInHierarchy?1:0)}|{Cx(c.gameObject)}|{c.eulerAngles.y:F1}");
    File.WriteAllText(P + "vila_casas.txt", sb.ToString());
    // 2) CasasNovas: Quadras / LajeNova / Praca -> filhos com rotação e nomes dos netos
    sb.Clear();
    foreach (Transform g in cn) foreach (Transform c in g) {
      var netos = string.Join(",", c.Cast<Transform>().Take(40).Select(x => x.name));
      sb.AppendLine($"{g.name}|{c.name}|{c.childCount}|{(c.gameObject.activeInHierarchy?1:0)}|{Cx(c.gameObject)}|{c.position.x:F2} {c.position.y:F2} {c.position.z:F2}|{c.eulerAngles.y:F1}|{netos}");
    }
    File.WriteAllText(P + "casasnovas.txt", sb.ToString());
    // 3) Centro: prédios/torres/terraços -> netos com caixa
    sb.Clear();
    foreach (Transform c in ce) {
      if (!(c.name.StartsWith("Predio") || c.name.StartsWith("Torre") || c.name.StartsWith("Terraco") || c.name.StartsWith("Elevadores"))) continue;
      sb.AppendLine($"## {c.name}|{(c.gameObject.activeInHierarchy?1:0)}|{Cx(c.gameObject)}|{c.eulerAngles.y:F1}");
      foreach (Transform n in c) sb.AppendLine($"   {n.name}|{n.childCount}|{(n.gameObject.activeInHierarchy?1:0)}|{Cx(n.gameObject)}");
    }
    // prédios da Laje Nova (Bairro_LajeNova/Predio_*) também
    foreach (Transform c in ln) {
      if (!c.name.StartsWith("Predio")) continue;
      sb.AppendLine($"## LN/{c.name}|{(c.gameObject.activeInHierarchy?1:0)}|{Cx(c.gameObject)}|{c.eulerAngles.y:F1}");
      foreach (Transform n in c) sb.AppendLine($"   {n.name}|{n.childCount}|{(n.gameObject.activeInHierarchy?1:0)}|{Cx(n.gameObject)}");
    }
    File.WriteAllText(P + "centro_predios.txt", sb.ToString());
    // 4) MonoBehaviours do projeto (fora de Unity*/TMPro) com posição
    sb.Clear(); var cont = new Dictionary<string, int>();
    var mbs = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    foreach (var m in mbs) { if (!m) continue; var tn = m.GetType(); var ns = tn.Namespace ?? ""; if (ns.StartsWith("Unity") || ns.StartsWith("TMPro") || ns.StartsWith("Genies") || ns.StartsWith("UnityEngine")) continue;
      cont[tn.Name] = cont.TryGetValue(tn.Name, out var k) ? k + 1 : 1;
      if (cont[tn.Name] > 60) continue; var p = m.transform.position;
      sb.AppendLine($"{tn.Name}|{p.x:F1} {p.y:F1} {p.z:F1}|{Caminho(m.transform)}"); }
    sb.AppendLine("== contagem"); foreach (var kv in cont.OrderByDescending(x => x.Value)) sb.AppendLine($"{kv.Key} {kv.Value}");
    File.WriteAllText(P + "comps.txt", sb.ToString());
    // 5) Triângulos de ruas/calçadas/patamares (cat: 1 asfalto, 2 calçada, 3 canteiro/grama, 4 chão de bairro/patamar, 5 vila_rua)
    using (var w = new BinaryWriter(File.Create(P + "ruas_tri.bin"))) {
      foreach (Transform c in mv) { var r = c.GetComponent<Renderer>(); if (!r || c.name.StartsWith("Sinaliza") || c.name.StartsWith("Preench")) continue;
        byte cat = c.name.Contains("Asfalto") ? (byte)1 : (c.name.Contains("Canteiro") || c.name.Contains("Ilhas")) ? (byte)3 : (c.name.StartsWith("Quadras") || c.name.StartsWith("Lotes") || c.name.StartsWith("Pracas")) ? (byte)4 : (byte)2; Tri(w, r, cat); }
      foreach (var r in vila.Find("Vila_Rua").GetComponentsInChildren<Renderer>(true)) Tri(w, r, 5);
      foreach (var nome in new[] { "Asfalto", "Calcadas", "Chao_Nivel_Baixo", "Patamar_Medio", "Patamar_Alto", "Praca_Piso", "Patio_Festival_Piso" }) {
        var t = ln.Find(nome); if (!t) continue; var r = t.GetComponent<Renderer>(); if (!r) continue;
        Tri(w, r, nome == "Asfalto" ? (byte)1 : nome == "Calcadas" ? (byte)2 : (byte)4); }
    }
    return $"ok tri={nTri} mbs={mbs.Length}";
  }
}
