// T9 20/10 (3ª): as faces do meio-fio da Calcadas que ficam ATRÁS das rampas da mecânica (x -13..1, z 58,0..58,4) não foram viradas
// na 2ª passada (o teste por raio batia na rampa); aparecem pretas nas abas e no vão entre as rampas. Aqui: toda face vertical de
// meio-fio desse trecho com a frente para -z (calçada) é virada para +z (rua). Atômico: aplica, salva a cena, mede.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run(){
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO: Play/compilando";
    var sb = new StringBuilder(); var cena = EditorSceneManager.GetActiveScene();
    var cal = GameObject.Find("ReeloCityBairros/MalhaViaria/Calcadas"); var cmf = cal.GetComponent<MeshFilter>(); var cmr = cal.GetComponent<MeshRenderer>(); var cm = cmf.sharedMesh; var CM = cal.transform.localToWorldMatrix;
    int sMF = System.Array.FindIndex(cmr.sharedMaterials, m => m && m.name.StartsWith("Meio_fio"));
    // ---- C) faces do meio-fio da Vila viradas para a rua
      { var v = new List<Vector3>(); cm.GetVertices(v); var n = new List<Vector3>(); cm.GetNormals(n); var tg = new List<Vector4>(); cm.GetTangents(tg);
        var uvs = new List<List<Vector2>>(); for (int c = 0; c < 8; c++) { var u = new List<Vector2>(); cm.GetUVs(c, u); uvs.Add(u); }
        var cor = new List<Color>(); cm.GetColors(cor);
        var t = cm.GetTriangles(sMF); int vir = 0, ja = 0;
        for (int i = 0; i < t.Length; i += 3) {
          Vector3 a = CM.MultiplyPoint3x4(v[t[i]]), b = CM.MultiplyPoint3x4(v[t[i+1]]), c = CM.MultiplyPoint3x4(v[t[i+2]]);
          var nn = Vector3.Cross(b - a, c - a); if (nn.sqrMagnitude < 1e-8f) continue; nn.Normalize(); if (Mathf.Abs(nn.y) > 0.3f) continue;
          var ce = (a + b + c) / 3f; if (ce.x < -13f || ce.x > 1f || ce.z < 58.0f || ce.z > 58.4f || nn.z > -0.5f) continue; float yt = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
          var p = ce + nn * 0.15f; p.y = yt + 1f; var q = ce - nn * 0.15f; q.y = yt + 1f;
          
          int[] novo = new int[3];
          for (int k = 0; k < 3; k++) { int o = t[i + k]; novo[k] = v.Count; v.Add(v[o]); n.Add(-n[o]); if (tg.Count > 0) tg.Add(new Vector4(-tg[o].x, -tg[o].y, -tg[o].z, tg[o].w)); for (int u = 0; u < 8; u++) if (uvs[u].Count > 0) uvs[u].Add(uvs[u][o]); if (cor.Count > 0) cor.Add(cor[o]); }
          t[i] = novo[0]; t[i+1] = novo[2]; t[i+2] = novo[1]; vir++;
        }
        if (vir > 0) {
          cm.SetVertices(v); cm.SetNormals(n); if (tg.Count > 0) cm.SetTangents(tg); for (int u = 0; u < 8; u++) if (uvs[u].Count > 0) cm.SetUVs(u, uvs[u]); if (cor.Count > 0) cm.SetColors(cor);
          cm.SetTriangles(t, sMF, false); EditorUtility.SetDirty(cm);
          var cc = cal.GetComponent<MeshCollider>(); if (cc) { cc.sharedMesh = null; cc.sharedMesh = cm; }
        }
        sb.AppendLine($"meio-fio atrás das rampas: {vir} faces viradas para a rua (já certas/indefinidas {ja})");
      }
    AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); sb.AppendLine("cena salva");
    // medição: faces verticais de meio-fio no trecho ainda com frente para a calçada
    { var v = cm.vertices; var t = cm.GetTriangles(sMF); int resta = 0;
      for (int i = 0; i < t.Length; i += 3) { Vector3 a = CM.MultiplyPoint3x4(v[t[i]]), b = CM.MultiplyPoint3x4(v[t[i+1]]), c = CM.MultiplyPoint3x4(v[t[i+2]]); var ce = (a+b+c)/3; var n = Vector3.Cross(b-a, c-a).normalized;
        if (ce.x < -13f || ce.x > 1f || ce.z < 58.0f || ce.z > 58.4f || Mathf.Abs(n.y) > 0.3f) continue; if (n.z < -0.5f) resta++; }
      sb.AppendLine("faces de meio-fio no trecho ainda viradas para a calçada: " + resta); }
    return sb.ToString();
  }
}
