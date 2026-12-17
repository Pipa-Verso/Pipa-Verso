// o12k (15/11/2026): FORA do Play, só lê a cena ReeloCity aberta. Para cada casa da Vila posta pelo O12I
// (ReeloCityBairros/CasasNovas/Vila_O12I/CasaNova_VilaPraca_*), acha a porta pela MALHA do modelo:
//   Vila_Casa1 -> filho "*Materiais.005" (porta de 1,1 x 2,4 m na fachada)
//   Vila_Casa2 -> filho "*Materiais.009" (porta de 2,9 x 2,1 m na fachada)
//   Vila_Casa3 -> o portão dentro da malha "*portao_casa" (quadro vertical de 4 x 2,5 m; vértices com o mesmo x local do topo do portão)
// e grava o pé da porta + a direção de fora em Assets/PipaVerse/Resources/portas_casas_vila.json (LugaresCidade lê na carga).
// Não grava a cena.
using UnityEngine; using System.Collections.Generic; using System.Text; using System.Globalization;
public static class Script {
  static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
  static string V(Vector3 v) => "{\"x\":" + F(v.x) + ",\"y\":" + F(v.y) + ",\"z\":" + F(v.z) + "}";
  public static string Run() {
    if (Application.isPlaying) return "ERRO: em Play";
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if (cena.name != "ReeloCity") return "ERRO: cena ativa " + cena.name;
    GameObject vila = null;
    foreach (var r in cena.GetRootGameObjects()) { var t = r.transform.Find("CasasNovas/Vila_O12I"); if (t != null) { vila = t.gameObject; break; } }
    if (vila == null) return "ERRO: sem CasasNovas/Vila_O12I";
    var sb = new StringBuilder("{\"portas\":[\n"); int n = 0, casas = 0; var falta = new List<string>(); var por = new Dictionary<string, int>();
    foreach (Transform casa in vila.transform) {
      casas++;
      // centro da casa = caixa das malhas
      var rs = casa.GetComponentsInChildren<MeshRenderer>(true); if (rs.Length == 0) { falta.Add(casa.name + ":sem malha"); continue; }
      var bc = rs[0].bounds; foreach (var r in rs) bc.Encapsulate(r.bounds);
      bool achou = false;
      foreach (var mf in casa.GetComponentsInChildren<MeshFilter>(true)) {
        var m = mf.sharedMesh; if (m == null) continue; string nm = mf.name;
        Bounds lb; string mod;
        if (nm.EndsWith("Materiais.005") && nm.StartsWith("Vila_Casa1")) { lb = m.bounds; mod = "Vila_Casa1"; }
        else if (nm.EndsWith("Materiais.009") && nm.StartsWith("Vila_Casa2")) { lb = m.bounds; mod = "Vila_Casa2"; }
        else if (nm.EndsWith("portao_casa") && nm.StartsWith("Vila_Casa3")) {
          var vs = m.vertices; float topo = float.MinValue;
          // topo do portão: o vértice mais alto abaixo de 3 m que não está no contorno do lote (o lote vai de 0 a 0,22 m e o muro a 6,2 m)
          foreach (var v in vs) if (v.y > 1.5f && v.y < 3.2f && v.y > topo) topo = v.y;
          if (topo == float.MinValue) { falta.Add(casa.name + ":portao sem topo"); continue; }
          float gx = 0; int k = 0; foreach (var v in vs) if (Mathf.Abs(v.y - topo) < 0.02f) { gx += v.x; k++; } gx /= k;
          bool primeiro = true; lb = default;
          foreach (var v in vs) if (Mathf.Abs(v.x - gx) < 0.03f) { if (primeiro) { lb = new Bounds(v, Vector3.zero); primeiro = false; } else lb.Encapsulate(v); }
          mod = "Vila_Casa3";
        } else continue;
        // eixo fino (normal da porta) no espaço local da malha
        Vector3 s = lb.size; Vector3 eixo = s.x <= s.z ? Vector3.right : Vector3.forward;
        var pe = mf.transform.TransformPoint(new Vector3(lb.center.x, lb.min.y, lb.center.z));
        var nw = mf.transform.TransformDirection(eixo); nw.y = 0; nw.Normalize();
        var dc = pe - bc.center; dc.y = 0; if (Vector3.Dot(dc, nw) < 0) nw = -nw;
        float larg = (s.x <= s.z ? s.z : s.x) * mf.transform.lossyScale.x, alt = s.y * mf.transform.lossyScale.y;
        sb.Append(n == 0 ? "" : ",\n").Append("{\"nome\":\"").Append(casa.name).Append("_porta\",\"p\":").Append(V(pe)).Append(",\"f\":").Append(V(nw))
          .Append(",\"largura\":").Append(F(larg)).Append(",\"altura\":").Append(F(alt)).Append("}");
        n++; achou = true; por[mod] = (por.TryGetValue(mod, out var c) ? c : 0) + 1; break;
      }
      if (!achou) falta.Add(casa.name);
    }
    sb.Append("\n]}\n");
    var arq = System.IO.Path.GetFullPath("Assets/PipaVerse/Resources/portas_casas_vila.json");
    System.IO.File.WriteAllText(arq, sb.ToString(), new UTF8Encoding(false));
    UnityEditor.AssetDatabase.ImportAsset("Assets/PipaVerse/Resources/portas_casas_vila.json");
    var pm = new StringBuilder(); foreach (var kv in por) pm.Append(kv.Key).Append('=').Append(kv.Value).Append(' ');
    return $"casas {casas}, portas {n} ({pm}), sem porta {falta.Count}: {string.Join(", ", falta.GetRange(0, Mathf.Min(10, falta.Count)))} | cena suja={cena.isDirty} | {arq}";
  }
}
