using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
// 29/10 T31 (prédios feios) — SÓ DEPOIS DA APROVAÇÃO DO EDUARDO: troca os 12 prédios de malha quebrada do Centro pelos 12 novos
// (PrediosCentro/T31, gerador t31_gerar2.py), no mesmo lote (centro/giro do gerador; base = chão sob a planta), colisor de malha em cada
// peça, estático, APAGA o antigo da cena. Cópia da cena antes. Salva e conta blocos !u!115. @ARG@ = velho>novo>x>z>giro;...
public static class Script {
  static bool EhLod(Renderer r) { for (var t = r.transform; t; t = t.parent) if (t.name == "LOD1" || t.name.Contains("_LOD1")) return true; return false; }
  static Bounds B(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(true).Where(r => !EhLod(r)).ToArray(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
    var I = System.Globalization.CultureInfo.InvariantCulture; var sb = new StringBuilder();
    var pai = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Centro/PrediosNovos"); var cena = pai.gameObject.scene;
    if (cena.isDirty) return "ERRO: cena suja ao entrar — nada feito";
    var bk = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/APROVACAO_29-10/T31_predios_feios/antes/ReeloCity_antes_T31_2910.unity";
    if (!System.IO.File.Exists(bk)) System.IO.File.Copy(System.IO.Path.GetFullPath(cena.path), bk);
    int ok = 0;
    foreach (var it in "@ARG@".Split(';').Where(s => s.Contains(">"))) {
      var p = it.Split('>'); var velho = pai.Find("Predio_" + p[0]); if (!velho) { sb.Append("NAO " + p[0] + " | "); continue; }
      var pre = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/T31/" + p[1] + ".glb"); if (!pre) { sb.Append("SEM " + p[1] + " | "); continue; }
      var bv = B(velho.gameObject); var donos = velho.GetComponentsInChildren<Collider>(true).ToHashSet(); var ys = new List<float>();
      for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) {
        var o = new Vector3(bv.center.x + i * bv.extents.x * 0.8f, bv.max.y + 5, bv.center.z + j * bv.extents.z * 0.8f);
        foreach (var h in Physics.RaycastAll(o, Vector3.down, bv.size.y + 30, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
          if (!donos.Contains(h.collider)) { ys.Add(h.point.y); break; } }
      float chaoMin = ys.Count > 0 ? ys.Min() : bv.min.y; float baseY = bv.min.y < chaoMin - 0.25f ? chaoMin : bv.min.y;
      var n = (GameObject)PrefabUtility.InstantiatePrefab(pre, pai) ?? Object.Instantiate(pre, pai); n.name = "Predio_" + p[1];
      n.transform.SetPositionAndRotation(new Vector3(float.Parse(p[2], I), 0, float.Parse(p[3], I)), Quaternion.Euler(0, float.Parse(p[4], I), 0));
      var bn = B(n); n.transform.position += Vector3.up * (baseY - bn.min.y); bn = B(n);
      foreach (var t in n.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
      foreach (var mf in n.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh && !mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
      n.transform.SetSiblingIndex(velho.GetSiblingIndex());
      sb.Append($"{p[0]}->{p[1]} base {bn.min.y:F2} | ");
      Object.DestroyImmediate(velho.gameObject); ok++;
    }
    // aprovado pelo Eduardo 29/10: o 23_urban estava 3,5 m dentro do Predio_Q11_098 — apagado sem substituto
    var v23 = pai.Find("Predio_23_urban_building"); if (v23) { Object.DestroyImmediate(v23.gameObject); sb.Append("23_urban APAGADO | "); }
    EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
    int u115 = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count;
    return $"trocados {ok}, salvo={salvo}, !u!115={u115} | " + sb;
  }
}
