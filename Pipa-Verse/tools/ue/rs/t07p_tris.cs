// 29/10 T07 desempenho (Play): triângulos VISÍVEIS agora (renderer.isVisible, já com LOD e frustum) — casas novas e o resto da cidade. Grava t07/tris_@ARG@.txt
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  long casas = 0, cidade = 0; int rc = 0, rt = 0;
  foreach (var g in new[] { "ReeloCityBairros" }) foreach (var r in GameObject.Find(g).GetComponentsInChildren<MeshRenderer>(false)) { if (!r.isVisible) continue; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
    long t = 0; var m = mf.sharedMesh; for (int s = 0; s < m.subMeshCount; s++) t += m.GetIndexCount(s) / 3; cidade += t; rt++; if (r.transform.IsChildOf(GameObject.Find("ReeloCityBairros/CasasNovas").transform)) { casas += t; rc++; } }
  var cam = Camera.main; var s2 = $"@ARG@: tris_visiveis_cidade={cidade:N0} ({rt} renderers) | casas_novas={casas:N0} ({rc} renderers) | cam={cam.transform.position}";
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/t07/tris_@ARG@.txt", s2); return s2; } }
