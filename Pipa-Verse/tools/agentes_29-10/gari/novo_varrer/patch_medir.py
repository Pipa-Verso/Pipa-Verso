p = r"D:\Pipa Verse\Pipa-Verse\tools\ue\rs\gari_medir_tpl.cs"
s = open(p, encoding="utf-8").read()
a = s.index("  static Transform malhaCabo;"); b = s.index("  // retorna (mais perto")
s = s[:a] + '''  static Transform malhaCabo;
  static void PrepararCabo(Transform vas) {
    // vassoura do gari_varrer_2026-10-29.blend (vassoura_gari): cabo no eixo Y local, centro (0,0), de y=0,24 a 1,49, raio 0,014693 (local)
    malhaCabo = vas.Find("vassoura_gari"); if (malhaCabo == null) malhaCabo = vas;
    centroCaboLocal = Vector3.zero; yMinCabo = 0.24f; yMaxCabo = 1.49f;
    raioCabo = (malhaCabo.TransformPoint(new Vector3(0.014693f, 1f, 0f)) - malhaCabo.TransformPoint(new Vector3(0f, 1f, 0f))).magnitude;
  }
  static Vector3 C(float y) => malhaCabo.TransformPoint(new Vector3(0f, y, 0f));
''' + s[b:]
s = s.replace("var a0 = malhaCabo.TransformPoint(new Vector3(centroCaboLocal.x, centroCaboLocal.y, yMinCabo)); var a1 = malhaCabo.TransformPoint(new Vector3(centroCaboLocal.x, centroCaboLocal.y, yMaxCabo));",
              "var a0 = C(yMinCabo); var a1 = C(yMaxCabo);")
assert "centroCaboLocal.y, yMinCabo" not in s
# pés: vértices dos pés/dedos
s = s.replace("class Parte { public SkinnedMeshRenderer smr; public List<int> vE = new List<int>(), vD = new List<int>(); public Mesh m = new Mesh(); }",
              "class Parte { public SkinnedMeshRenderer smr; public List<int> vE = new List<int>(), vD = new List<int>(), vP = new List<int>(); public Mesh m = new Mesh(); }")
s = s.replace("        if (e > 0.3f) pa.vE.Add(i); if (d > 0.3f) pa.vD.Add(i);",
              "        if (e > 0.3f) pa.vE.Add(i); if (d > 0.3f) pa.vD.Add(i);\n        float pp = 0; void SomaP(int bi, float ww) { var bb = bi >= 0 && bi < ossos.Length ? ossos[bi] : null; if (bb != null && (bb.name.Contains(\"Foot\") || bb.name.Contains(\"Toe\"))) pp += ww; }\n        SomaP(w.boneIndex0, w.weight0); SomaP(w.boneIndex1, w.weight1); SomaP(w.boneIndex2, w.weight2); SomaP(w.boneIndex3, w.weight3); if (pp > 0.5f) pa.vP.Add(i);")
s = s.replace("      if (pa.vE.Count + pa.vD.Count > 0) partes.Add(pa);", "      if (pa.vE.Count + pa.vD.Count + pa.vP.Count > 0) partes.Add(pa);")
# medida dos pés e das cerdas
s = s.replace("    return $\"{nome} q{t * 30f:F1} | E {e} | D {d} | raioCabo={raioCabo * 1000:F1}mm cabo×Ypivô={ang:F1}° comprCabo={(a1-a0).magnitude:F3}\";",
'''    float chao = gari.transform.position.y; if (Physics.Raycast(gari.transform.position + Vector3.up * 1.5f, Vector3.down, out var hc, 4f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) chao = hc.point.y;
    float peMin = 9f; foreach (var pa in partes) { var tr = pa.smr.transform.localToWorldMatrix; var vv = pa.m.vertices; foreach (var i in pa.vP) peMin = Mathf.Min(peMin, tr.MultiplyPoint3x4(vv[i]).y - chao); }
    float cerdas = vas.position.y - chao;
    return $"{nome} q{t * 30f:F1} | E {e} | D {d} | raioCabo={raioCabo * 1000:F1}mm | pé×chão={peMin * 1000:F1}mm | cerdas×chão={cerdas * 1000:F1}mm";''')
s = s.replace("    float ang = Vector3.Angle(a1 - a0, vas.up);\n", "")
# filtro de clipe nas fotos
s = s.replace("static string prefixo, vista;", "static string prefixo, vista, filtro;")
s = s.replace("var a = ARG.Split(' '); prefixo = a[1]; var clipe = a[2]; vista = a[3]; quadros = a[4].Split(',').Select(int.Parse).ToList();",
              "var a = ARG.Split(' '); prefixo = a[1]; var clipe = a[2]; vista = a[3]; quadros = a[4].Split(',').Select(int.Parse).ToList(); filtro = a.Length > 5 ? a[5] : null;")
s = s.replace("      if (Mathf.Abs(q - quadros[iq]) <= 1 && q != ultimoQ) {",
              "      var rec = atual != null ? (string)G(atual, \"recurso\") : \"\"; bool clipeOk = filtro == null || rec.EndsWith(filtro);\n      if (clipeOk && Mathf.Abs(q - quadros[iq]) <= 1 && q != ultimoQ) {")
s = s.replace("var atual = G(vp, \"atual\"); bool varrendo = atual == G(vp, \"varrer\");", "var atual = G(vp, \"atual\"); bool varrendo = atual == G(vp, \"varrer\") || ((string)G(atual, \"recurso\")).Contains(\"para\");")
s = s.replace("EditorApplication.timeSinceStartup - t0 > 90", "EditorApplication.timeSinceStartup - t0 > 150")
open(p, "w", encoding="utf-8").write(s)
print("ok")
