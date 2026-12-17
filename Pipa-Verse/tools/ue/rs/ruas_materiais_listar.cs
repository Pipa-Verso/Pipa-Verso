// 19/10/2026 (só leitura): materiais de rua/calçada na cena, quantos renderers e em que bairro (caixas _bairros_novos).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play";
    var cx = new (string n, float x0, float x1, float z0, float z1)[] { ("Vila",-95,90,-110,74), ("Laje",-180,160,208,439), ("Centro",203,539,208,534), ("Arena",199,542,-105,168), ("Praca",582,960,-88,168), ("Parque",582,974,208,500) };
    string Bairro(Vector3 p) { foreach (var b in cx) if (p.x >= b.x0 && p.x <= b.x1 && p.z >= b.z0 && p.z <= b.z1) return b.n; return "fora"; }
    var chave = new[] { "asfalt", "asphalt", "rua", "road", "calcad", "calçad", "passeio", "sidewalk", "concret", "piso", "meio", "guia", "pavim", "chao", "chão", "laje" };
    var d = new Dictionary<string, Dictionary<string, int>>(); var ex = new Dictionary<string, string>();
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
      foreach (var m in r.sharedMaterials) {
        if (!m) continue; var nl = m.name.ToLower(); if (!chave.Any(k => nl.Contains(k))) continue;
        var k2 = m.name + " [" + AssetDatabase.GetAssetPath(m).Replace("Assets/PipaVerse/", "") + "]";
        if (!d.ContainsKey(k2)) { d[k2] = new Dictionary<string, int>(); var t = r.transform; var p = t.name; while (t.parent) { t = t.parent; p = t.name + "/" + p; } ex[k2] = p; }
        var b = Bairro(r.bounds.center); d[k2][b] = d[k2].TryGetValue(b, out var c) ? c + 1 : 1;
      }
    var sb = new StringBuilder();
    foreach (var kv in d.OrderByDescending(k => k.Value.Values.Sum())) sb.AppendLine(kv.Key + " : " + string.Join(", ", kv.Value.Select(x => x.Key + "=" + x.Value)) + "   ex: " + ex[kv.Key]);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/mapeamento/ruas_materiais.txt", sb.ToString());
    return "ok " + d.Count;
  }
}
