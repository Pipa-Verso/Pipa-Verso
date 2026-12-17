// 29/10 T31 (prédios feios): troca cada prédio de malha quebrada do Centro por um prédio limpo da seleção BR (limpos/), no MESMO lote.
// @ARG@ = "velho>novo>giro;velho>novo>giro;..."  (velho = sufixo depois de "Predio_"; novo = nome do .glb em PrediosCentro sem extensão; giro = graus extras em Y)
// Regras: escala uniforme pela planta do lote antigo (cabe na pegada, 98%); centro XZ igual; base do LOD0 = base do antigo (T30 já assentou na calçada);
// colisor de malha em cada peça; estático; APAGA o antigo; salva a cena; conta blocos !u!115. Modo "simular" (prefixo "sim:") só mede, não grava.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  static bool EhLod(Renderer r) { for (var t = r.transform; t; t = t.parent) if (t.name == "LOD1" || t.name.Contains("_LOD1")) return true; return false; }
  static Bounds B(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(true).Where(r => !EhLod(r)).ToArray(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
    string arg = "@ARG@"; bool sim = arg.StartsWith("sim:"); if (sim) arg = arg.Substring(4);
    var I = System.Globalization.CultureInfo.InvariantCulture;
    var pai = GameObject.Find("ReeloCityBairros")?.transform.Find("Bairro_Centro/PrediosNovos"); if (!pai) return "ERRO: sem PrediosNovos";
    var cena = pai.gameObject.scene; var sb = new StringBuilder();
    foreach (var item in arg.Split(';').Where(s => s.Contains(">"))) {
      var p = item.Split('>'); var velho = pai.Find("Predio_" + p[0]); if (!velho) { sb.Append("NAO ACHEI " + p[0] + " | "); continue; }
      var pre = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/" + p[1] + ".glb"); if (!pre) { sb.Append("SEM GLB " + p[1] + " | "); continue; }
      float giro = p.Length > 2 ? float.Parse(p[2], I) : 0;
      var bv = B(velho.gameObject);
      var go = Object.Instantiate(pre, pai); go.name = "Predio_" + p[1];
      go.transform.SetPositionAndRotation(Vector3.zero, velho.rotation * Quaternion.Euler(0, giro, 0)); go.transform.localScale = Vector3.one;
      var bn = B(go);
      float s = Mathf.Min(bv.size.x / bn.size.x, bv.size.z / bn.size.z) * 0.98f;
      go.transform.localScale = Vector3.one * s; bn = B(go);
      go.transform.position += new Vector3(bv.center.x - bn.center.x, bv.min.y - bn.min.y, bv.center.z - bn.center.z); bn = B(go);
      long tri = go.GetComponentsInChildren<MeshFilter>(true).Where(m => m.sharedMesh).Sum(m => (long)m.sharedMesh.triangles.LongLength / 3);
      sb.Append($"{p[0]} -> {p[1]}: escala {s:F2}, antigo {bv.size.x:F1}x{bv.size.y:F1}x{bv.size.z:F1} base {bv.min.y:F2}, novo {bn.size.x:F1}x{bn.size.y:F1}x{bn.size.z:F1} base {bn.min.y:F2}, tri {tri} | ");
      if (sim) { Object.DestroyImmediate(go); continue; }
      foreach (var t in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
      foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh && !mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
      go.transform.SetSiblingIndex(velho.GetSiblingIndex());
      Object.DestroyImmediate(velho.gameObject);
    }
    if (sim) return "SIMULAÇÃO: " + sb;
    EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
    int u115 = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count;
    return $"salvo={salvo} !u!115={u115} | " + sb;
  }
}
