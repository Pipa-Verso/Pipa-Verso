using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
// 21/10/2026 (Eduardo, print 08:28 e 10:11: "tirar essa textura escura"): pisos da Vila com Rua_Calcada_Vila (Concrete044C, escuro)
// passam para Rua_Calcada (a calçada da cidade), com UV planar de mundo na mesma densidade da calçada das ruas. Cena antes em tools/agentes_20-10/piso_escuro/antes_vila.
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  var cal = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Ruas/Rua_Calcada.mat"); if (!cal) return "sem Rua_Calcada";
  // densidade da calçada das ruas (MalhaViaria/Calcadas, slot Rua_Calcada)
  var rc = GameObject.Find("ReeloCityBairros/MalhaViaria/Calcadas").GetComponent<MeshRenderer>(); var mc = rc.GetComponent<MeshFilter>().sharedMesh;
  int sc = System.Array.FindIndex(rc.sharedMaterials, m => m == cal); var cv = mc.vertices; var cu = mc.uv; var ct = mc.GetTriangles(sc); var CM = rc.transform.localToWorldMatrix; double aw = 0, au = 0;
  for (int i = 0; i < ct.Length; i += 3) { var p0 = CM.MultiplyPoint(cv[ct[i]]); aw += Vector3.Cross(CM.MultiplyPoint(cv[ct[i+1]]) - p0, CM.MultiplyPoint(cv[ct[i+2]]) - p0).magnitude / 2;
    var a = cu[ct[i+1]] - cu[ct[i]]; var b = cu[ct[i+2]] - cu[ct[i]]; au += Mathf.Abs(a.x * b.y - a.y * b.x) / 2; }
  float mpu = (float)System.Math.Sqrt(aw / au); o.AppendLine("calçada das ruas: " + mpu.ToString("F2") + " m por UV (tiling material " + cal.GetTextureScale("_BaseMap") + ")");
  var pasta = "Assets/PipaVerse/Cenario/ReeloCity/Malhas_piso_calcada";
  int n = 0, outros = 0;
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    var ms = r.sharedMaterials; int sl = System.Array.FindIndex(ms, m => m && m.name == "Rua_Calcada_Vila"); if (sl < 0) continue;
    if (!P(r.transform).StartsWith("ReeloCityBairros/Rampas_LajeNova/")) { outros++; o.AppendLine("fora (não mexi): " + P(r.transform)); continue; }
    var mf = r.GetComponent<MeshFilter>(); var m = Object.Instantiate(mf.sharedMesh); m.name = mf.sharedMesh.name + "_calcada";
    var v = m.vertices; var uv = new Vector2[v.Length]; var M = r.transform.localToWorldMatrix;
    for (int i = 0; i < v.Length; i++) { var w = M.MultiplyPoint(v[i]); uv[i] = new Vector2(w.x, w.z) / mpu; }
    m.uv = uv; m.RecalculateTangents(); var cam = pasta + "/Vila_" + r.name + "_calcada.asset"; AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(m, cam);
    mf.sharedMesh = m; var mcol = r.GetComponent<MeshCollider>(); if (mcol && mcol.sharedMesh == null) { }
    ms[sl] = cal; r.sharedMaterials = ms; EditorUtility.SetDirty(r); EditorUtility.SetDirty(mf); n++;
  }
  AssetDatabase.SaveAssets(); var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena);
  o.AppendLine("trocados " + n + ", fora da Vila " + outros + ", cena salva=" + EditorSceneManager.SaveScene(cena));
  o.AppendLine("restam com Rua_Calcada_Vila: " + Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Count(r => r.sharedMaterials.Any(x => x && x.name == "Rua_Calcada_Vila")));
  return o.ToString(); }}
