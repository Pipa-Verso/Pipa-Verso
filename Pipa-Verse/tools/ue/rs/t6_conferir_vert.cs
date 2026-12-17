// [20/10/2026] T6 — só leitura: para cada casa a subir (+6,25), conta vértices de OUTRAS malhas (não chão) que cairiam dentro da
// caixa local da casa já subida (recuada 0,1 m). Mostra quem atravessaria a casa (fio, árvore, lona...).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var ids = "0614,0615,0616,0617,0621,0623,0625,0626,0627,0628,0632,0636,0638,0639,0640,0641,0642,0643".Split(',');
  var raiz = GameObject.Find("ReeloCityBairros").transform; var ln = raiz.Find("CasasNovas/LajeNova"); var s = new System.Text.StringBuilder();
  var todos = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(m => m.sharedMesh && m.GetComponent<MeshRenderer>() && m.GetComponent<MeshRenderer>().enabled && m.gameObject.activeInHierarchy).ToList();
  foreach (var id in ids) { Transform casa = null; foreach (Transform t in ln) if (t.name.StartsWith("CasaNova_LajeNova_" + id + "_")) casa = t; if (!casa) continue;
    // caixa local da casa
    var lb = new Bounds(); bool ini = false;
    foreach (var mf in casa.GetComponentsInChildren<MeshFilter>()) { if (!mf.sharedMesh || mf.transform.parent.name == "Longe") continue; var M = casa.worldToLocalMatrix * mf.transform.localToWorldMatrix; var mb = mf.sharedMesh.bounds;
      for (int i = 0; i < 8; i++) { var p = M.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))); if (!ini) { lb = new Bounds(p, Vector3.zero); ini = true; } else lb.Encapsulate(p); } }
    lb.Expand(-0.2f);
    var W = Matrix4x4.TRS(casa.position + Vector3.up * 6.25f, casa.rotation, casa.lossyScale).inverse;
    var wb = new Bounds(casa.TransformPoint(lb.center) + Vector3.up * 6.25f, Vector3.one * (lb.size.magnitude + 1));
    var achou = new List<string>();
    foreach (var mf in todos) { if (mf.transform.IsChildOf(casa)) continue; var r = mf.GetComponent<MeshRenderer>(); if (!r.bounds.Intersects(wb)) continue;
      var n = mf.name; if (n.Contains("Patamar") || n.Contains("Chao") || n.Contains("Asfalto") || n.Contains("Calcada")) continue;
      if (!mf.sharedMesh.isReadable) { achou.Add(n + "(ilegivel)"); continue; }
      var M = W * mf.transform.localToWorldMatrix; int k = 0; foreach (var v in mf.sharedMesh.vertices) if (lb.Contains(M.MultiplyPoint3x4(v))) k++;
      if (k > 0) achou.Add($"{n}:{k}"); }
    s.Append($"{id}: {string.Join(",", achou)}\n"); }
  return s.ToString();
} }
