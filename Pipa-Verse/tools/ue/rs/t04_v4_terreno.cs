using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    var sb = new System.Text.StringBuilder(); var c = new Vector3(10f, 9.6f, 40.2f);
    foreach (var t in Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None)) { var d = t.terrainData; sb.AppendLine($"Terrain {P(t.transform)} pos={t.transform.position} tam={d.size} arvores={d.treeInstanceCount} protos={d.treePrototypes.Length}");
      foreach (var ti in d.treeInstances) { var w = Vector3.Scale(ti.position, d.size) + t.transform.position; if ((new Vector2(w.x - c.x, w.z - c.z)).magnitude < 8f) sb.AppendLine($"  árvore proto {ti.prototypeIndex} ({d.treePrototypes[ti.prototypeIndex].prefab?.name}) em {w:F2} esc {ti.heightScale:F2}"); } }
    foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) { var r = ps.GetComponent<Renderer>(); if (r && r.bounds.SqrDistance(c) < 25f) sb.AppendLine("partículas " + P(ps.transform)); }
    // todo Behaviour [ExecuteAlways] que desenha por instância
    foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) { var tp = mb.GetType(); if (tp.GetCustomAttributes(typeof(ExecuteAlways), true).Length > 0 || tp.GetCustomAttributes(typeof(ExecuteInEditMode), true).Length > 0) sb.AppendLine($"ExecuteAlways: {tp.FullName} em {P(mb.transform)} ativo={mb.isActiveAndEnabled}"); }
    return sb.ToString(); } }
