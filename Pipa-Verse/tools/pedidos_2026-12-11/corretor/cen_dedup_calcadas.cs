// Pedido 11/12 item 9 (CORRETOR, 2ª volta): os "pontinhos escuros" na guia da Calcada_quadra_21 (x 277–281, z 471/487) são z-fighting — a malha
// velha MalhaViaria/Calcadas tem os MESMOS triângulos (mesmos vértices, ±2 mm) das calçadas por quadra do Centro (Calcada_quadra_*), desenhados
// duas vezes. Regra (cidade inteira, não remendo): tira da MalhaViaria/Calcadas todo triângulo cujos 3 vértices coincidem (±2 mm) com vértices de
// alguma Calcada_quadra_* do Bairro_Centro (a mesma superfície, triangulada de outro jeito). O que sobra fica igual. Colisor: as calçadas por quadra já têm o seu. ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string Q(Vector3 p) => $"{Mathf.RoundToInt(p.x * 500)},{Mathf.RoundToInt(p.y * 500)},{Mathf.RoundToInt(p.z * 500)}";
  static string T(Vector3 a, Vector3 b, Vector3 c) { var k = new[]{ Q(a), Q(b), Q(c) }; System.Array.Sort(k, string.CompareOrdinal); return string.Join("|", k); }
  public static string Run() {
    var mv = GameObject.Find("MalhaViaria/Calcadas"); var cen = GameObject.Find("ReeloCityBairros/Bairro_Centro"); if (!mv || !cen) return "sem objetos";
    var chaves = new HashSet<string>(); int nq = 0;
    foreach (Transform t in cen.transform) { if (!t.name.StartsWith("Calcada_quadra_")) continue; var mf = t.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; nq++;
      var W = t.localToWorldMatrix; var w = mf.sharedMesh.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var tr = mf.sharedMesh.triangles; foreach (var p in w) chaves.Add(Q(p)); }
    var m = mv.GetComponent<MeshFilter>().sharedMesh; var Wm = mv.transform.localToWorldMatrix; var wm = m.vertices.Select(p => Wm.MultiplyPoint3x4(p)).ToArray();
    var novas = new List<int[]>(); string onde = ""; int tirados = 0, total = 0; var porSub = new List<int>();
    for (int s = 0; s < m.subMeshCount; s++) { var tr = m.GetTriangles(s); var l = new List<int>(); int ts = 0; for (int i = 0; i < tr.Length; i += 3) { total++; if (chaves.Contains(Q(wm[tr[i]])) && chaves.Contains(Q(wm[tr[i+1]])) && chaves.Contains(Q(wm[tr[i+2]]))) { tirados++; ts++; if (onde.Length < 900) onde += $"({(wm[tr[i]].x+wm[tr[i+1]].x+wm[tr[i+2]].x)/3:F1},{(wm[tr[i]].y+wm[tr[i+1]].y+wm[tr[i+2]].y)/3:F2},{(wm[tr[i]].z+wm[tr[i+1]].z+wm[tr[i+2]].z)/3:F1}) "; continue; } l.Add(tr[i]); l.Add(tr[i+1]); l.Add(tr[i+2]); } novas.Add(l.ToArray()); porSub.Add(ts); }
    string r = $"quadras {nq}, vértices das quadras {chaves.Count}; MalhaViaria/Calcadas {total} triângulos, coincidentes {tirados} (por submalha {string.Join("/", porSub)}) em {onde}";
    if ("@ARG@" != "APLICAR") return r;
    var nm = Object.Instantiate(m); nm.name = m.name; nm.indexFormat = m.indexFormat; for (int s = 0; s < novas.Count; s++) nm.SetTriangles(novas[s], s); nm.RecalculateBounds();
    string A = AssetDatabase.GetAssetPath(m); AssetDatabase.CreateAsset(nm, A); AssetDatabase.SaveAssets(); var nova = AssetDatabase.LoadAssetAtPath<Mesh>(A);
    mv.GetComponent<MeshFilter>().sharedMesh = nova; UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(mv.scene); return r + "; gravado em " + A; } }
