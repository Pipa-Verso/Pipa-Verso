using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var cont = new Dictionary<string, (int n, string mats, string path)>();
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var n = (mf.sharedMesh.name + " " + r.name).ToLower();
    if (!(n.Contains("arvore") || n.Contains("árvore") || n.Contains("palm") || n.Contains("copa") || n.Contains("coqueiro") || n.Contains("tree") || n.Contains("folha") || n.Contains("arbusto") || n.Contains("bush"))) continue;
    var k = mf.sharedMesh.name; var mats = string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "VAZIO"));
    cont[k] = cont.TryGetValue(k, out var v) ? (v.n + 1, v.mats, v.path) : (1, mats, AssetDatabase.GetAssetPath(mf.sharedMesh)); }
  var s = "CENA: " + string.Join("\n", cont.OrderByDescending(kv => kv.Value.n).Take(45).Select(kv => $"{kv.Value.n}x {kv.Key} [{kv.Value.mats}] {kv.Value.path}"));
  var flo = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(m => m.GetType().Name == "FlorestaReelo");
  if (flo) { var so = new SerializedObject(flo); var mod = so.FindProperty("Modelos"); s += "\nFLORESTA modelos: "; for (int i = 0; i < mod.arraySize; i++) { var e = mod.GetArrayElementAtIndex(i); var p = e.FindPropertyRelative("Perto").objectReferenceValue as Mesh; s += (p ? p.name : "-") + "; "; } }
  return s; } }
