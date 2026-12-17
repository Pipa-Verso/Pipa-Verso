using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  var g = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Resources/Chuva/GuardaChuva.glb");
  string s = "play=" + EditorApplication.isPlaying + " glb=" + (g != null);
  if (g != null) { var b = new Bounds(); bool f = false; foreach (var r in g.GetComponentsInChildren<MeshFilter>()) { var m = r.sharedMesh; if (m == null) continue; var bb = m.bounds; if (!f) { b = bb; f = true; } else b.Encapsulate(bb); } s += " malhas=" + g.GetComponentsInChildren<MeshFilter>().Length + " bounds centro=" + b.center.ToString("F3") + " tamanho=" + b.size.ToString("F3") + " mats=" + g.GetComponentsInChildren<Renderer>()[0].sharedMaterials.Length; }
  s += " tipos=" + (System.Type.GetType("PipaVerse.GTA4.ChuvaNoNpc, Assembly-CSharp") != null) + "/" + (System.Type.GetType("PipaVerse.GTA4.ChuvaPedestres, Assembly-CSharp") != null);
  return s; } }
