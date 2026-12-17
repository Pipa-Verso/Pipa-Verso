using UnityEditor; using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var s = new System.Text.StringBuilder();
  foreach (var g in new[] { "Fusca", "Onibus" }) {
    var a = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/PipaVerse/Veiculos/{g}/{g}.glb");
    s.Append($"{g}: raiz {a.name} rot {a.transform.localEulerAngles} filhos: ");
    foreach (Transform t in a.transform) s.Append(t.name + "(" + t.childCount + ") ");
    s.Append(" | ");
    foreach (var t in a.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains("Roda") || t.name.Contains("Pivo") || t.name.StartsWith("Veiculo")))
      s.Append($"{t.name} pai={t.parent.name} pos={t.position} rot={t.localEulerAngles}; ");
    var b = new Bounds(); bool p = true; foreach (var r in a.GetComponentsInChildren<Renderer>()) { if (p) { b = r.bounds; p = false; } else b.Encapsulate(r.bounds); }
    s.Append($" bounds {b.center} {b.size}\n");
  }
  return s.ToString(); } }
