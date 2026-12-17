// Pedido 06/12/2026 (Eduardo: "tirar mais da metade dos postes", os dois tipos). CENSO, só leitura, fora do Play.
// Abre a ReeloCity (se não estiver aberta e sem mudança por gravar) e grava em tools/pedidos_2026-12-06/postes/:
//   censo_luz.tsv      todo objeto cujo nome começa por Poste/poste (fora dos filhos de Poste_RE_), Praca_redonda_poste_, OF_poste_
//   censo_energia.tsv  Poste_RE_####, PosteEnergia_* (posição, base, giro, filhos)
//   censo_fios.tsv     todo objeto Fios_* (caminho, ativo, prefab?, malhas, cabos = pedaços ligados com as 2 pontas e o raio)
//   censo_ramais.tsv   Ramal_*, Descida_*, Rabiola_*, Tenis_* (caminho, ativo, pontas)
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using System.Globalization;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/postes/";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  static string V(Vector3 v) => string.Format(CI, "{0:F3}\t{1:F3}\t{2:F3}", v.x, v.y, v.z);
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  static bool DentroDePosteRE(Transform t) { for (var p = t.parent; p != null; p = p.parent) if (p.name.StartsWith("Poste_RE_") || p.name.StartsWith("PosteEnergia_")) return true; return false; }

  /// <summary>Pedaços ligados da malha (cabos): pontas (anéis extremos ao longo do eixo maior), raio médio, nº de vértices.</summary>
  static List<string> Cabos(MeshFilter mf) {
    var outl = new List<string>(); var m = mf.sharedMesh; if (m == null) return outl;
    var Vv = m.vertices; var W = Vv.Select(v => mf.transform.TransformPoint(v)).ToArray(); int n = Vv.Length;
    var pai = Enumerable.Range(0, n).ToArray();
    int R(int i) { while (pai[i] != i) { pai[i] = pai[pai[i]]; i = pai[i]; } return i; }
    void U(int a, int b) { a = R(a); b = R(b); if (a != b) pai[a] = b; }
    var solda = new Dictionary<Vector3Int, int>();
    for (int i = 0; i < n; i++) { var k = Vector3Int.RoundToInt(Vv[i] * 1000f); if (solda.TryGetValue(k, out var j)) U(i, j); else solda[k] = i; }
    for (int s = 0; s < m.subMeshCount; s++) { var T = m.GetTriangles(s); for (int i = 0; i < T.Length; i += 3) { U(T[i], T[i + 1]); U(T[i], T[i + 2]); } }
    var grupos = new Dictionary<int, List<int>>();
    for (int i = 0; i < n; i++) { int r = R(i); if (!grupos.TryGetValue(r, out var l)) grupos[r] = l = new List<int>(); l.Add(i); }
    foreach (var g in grupos.Values) {
      var c = Vector3.zero; foreach (var i in g) c += W[i]; c /= g.Count;
      int a = g.OrderByDescending(i => (W[i] - c).sqrMagnitude).First(); int b = g.OrderByDescending(i => (W[i] - W[a]).sqrMagnitude).First();
      var dir = (W[b] - W[a]); float L = dir.magnitude; if (L < 1e-4f) continue; dir /= L;
      // anéis das pontas: vértices a < 1% do comprimento (mín 3 cm) de cada extremo ao longo do eixo
      float tol = Mathf.Max(0.03f, 0.01f * L); var pa = Vector3.zero; var pb = Vector3.zero; int na = 0, nb = 0; float lowMid = float.MaxValue;
      foreach (var i in g) {
        float t = Vector3.Dot(W[i] - W[a], dir);
        if (t < tol) { pa += W[i]; na++; } else if (t > L - tol) { pb += W[i]; nb++; }
      }
      pa /= Mathf.Max(1, na); pb /= Mathf.Max(1, nb);
      float raio = 0f; int nr = 0; foreach (var i in g) { float t = Vector3.Dot(W[i] - W[a], dir); if (t < tol) { raio += (W[i] - pa).magnitude; nr++; } } raio /= Mathf.Max(1, nr);
      // flecha: maior distância vertical abaixo da corda
      float fl = 0f; var ab = pb - pa; float ab2 = Mathf.Max(ab.sqrMagnitude, 1e-6f);
      foreach (var i in g) { float t = Mathf.Clamp01(Vector3.Dot(W[i] - pa, ab) / ab2); var q = pa + ab * t; fl = Mathf.Max(fl, q.y - W[i].y - raio); }
      outl.Add($"{g.Count}|{V(pa).Replace('\t', ';')}|{V(pb).Replace('\t', ';')}|{raio.ToString("F4", CI)}|{fl.ToString("F3", CI)}");
    }
    return outl;
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    if (File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA")) return "RECUSADO: .PARAR_MEMORIA";
    var cena = SceneManager.GetActiveScene();
    if (cena.path != FONTE) {
      for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: cena aberta com mudança por gravar";
      cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
    }
    var raizes = cena.GetRootGameObjects();
    var todos = new List<Transform>(); foreach (var r in raizes) todos.AddRange(r.GetComponentsInChildren<Transform>(true));
    var luz = new StringBuilder("caminho\tnome\tativo\tx\ty\tz\tfilhos\tprefab\tmalhas\tbx0\tbz0\tbx1\tbz1\tby1\n");
    var en = new StringBuilder("caminho\tnome\tativo\tx\ty\tz\tfx\tfz\tfilhos\tprefab\tmalhas\n");
    var fi = new StringBuilder("caminho\tnome\tativo\tprefab\tmalha\tasset\tmaterial\tcabos\n");
    var ra = new StringBuilder("caminho\tnome\tativo\tprefab\tx\ty\tz\tbx0\tby0\tbz0\tbx1\tby1\tbz1\n");
    int nl = 0, ne = 0, nf = 0, nr = 0;
    foreach (var t in todos) {
      string n = t.name; bool pref = PrefabUtility.IsPartOfPrefabInstance(t.gameObject);
      bool ehEn = n.StartsWith("Poste_RE_") || n.StartsWith("PosteEnergia_");
      if (ehEn && !DentroDePosteRE(t)) {
        var ms = string.Join(",", t.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh).Select(f => f.sharedMesh.name).Distinct());
        en.Append($"{Caminho(t)}\t{n}\t{t.gameObject.activeInHierarchy}\t{V(t.position)}\t{t.forward.x.ToString("F3", CI)}\t{t.forward.z.ToString("F3", CI)}\t{t.childCount}\t{pref}\t{ms}\n"); ne++;
        continue;
      }
      bool ehLuz = (n.StartsWith("Poste") || n.StartsWith("poste") || n.StartsWith("Praca_redonda_poste") || n.StartsWith("OF_poste")) && !ehEn && !DentroDePosteRE(t);
      if (ehLuz) {
        var mfs = t.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh).ToList();
        var ms = string.Join(",", mfs.Select(f => f.sharedMesh.name).Distinct().Take(6));
        var rs = t.GetComponentsInChildren<Renderer>(true); Bounds b = new Bounds(t.position, Vector3.zero); foreach (var r in rs) b.Encapsulate(r.bounds);
        luz.Append($"{Caminho(t)}\t{n}\t{t.gameObject.activeInHierarchy}\t{V(t.position)}\t{t.childCount}\t{pref}\t{ms}\t{b.min.x.ToString("F2", CI)}\t{b.min.z.ToString("F2", CI)}\t{b.max.x.ToString("F2", CI)}\t{b.max.z.ToString("F2", CI)}\t{b.max.y.ToString("F2", CI)}\n"); nl++;
        continue;
      }
      if (n.StartsWith("Fios_") || n.StartsWith("Fio_")) {
        foreach (var mf in t.GetComponents<MeshFilter>()) {
          var mr = t.GetComponent<MeshRenderer>(); var mat = mr && mr.sharedMaterial ? mr.sharedMaterial.name : "";
          var cab = Cabos(mf);
          fi.Append($"{Caminho(t)}\t{n}\t{t.gameObject.activeInHierarchy}\t{pref}\t{(mf.sharedMesh ? mf.sharedMesh.name : "")}\t{(mf.sharedMesh ? AssetDatabase.GetAssetPath(mf.sharedMesh) : "")}\t{mat}\t{string.Join(" ", cab)}\n"); nf++;
        }
        if (t.GetComponent<MeshFilter>() == null) { fi.Append($"{Caminho(t)}\t{n}\t{t.gameObject.activeInHierarchy}\t{pref}\t\t\t\t\n"); nf++; }
        continue;
      }
      if (n.StartsWith("Ramal_") || n.StartsWith("Descida_") || n.StartsWith("Rabiola_") || n.StartsWith("Tenis_")) {
        var rs = t.GetComponentsInChildren<Renderer>(true); Bounds b = new Bounds(t.position, Vector3.zero); bool primeiro = true;
        foreach (var r in rs) { if (primeiro) { b = r.bounds; primeiro = false; } else b.Encapsulate(r.bounds); }
        ra.Append($"{Caminho(t)}\t{n}\t{t.gameObject.activeInHierarchy}\t{pref}\t{V(t.position)}\t{V(b.min)}\t{V(b.max)}\n"); nr++;
      }
    }
    File.WriteAllText(DIR + "censo_luz.tsv", luz.ToString()); File.WriteAllText(DIR + "censo_energia.tsv", en.ToString());
    File.WriteAllText(DIR + "censo_fios.tsv", fi.ToString()); File.WriteAllText(DIR + "censo_ramais.tsv", ra.ToString());
    return $"CENSO ok: luz {nl}, energia {ne}, fios {nf}, ramais/descidas/enfeites {nr}; transforms {todos.Count}";
  }
}
