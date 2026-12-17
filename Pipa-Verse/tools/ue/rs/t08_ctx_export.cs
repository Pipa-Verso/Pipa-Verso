using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text; using System.IO; using System.Globalization;
// T08 21/10 (2a tentativa): SÓ LÊ a cena. Exporta para tools/agentes_21-10/T08_flores_lowpoly/ctx/ (fora do Assets):
//  - o pedaço da Praça em volta da foto "antes" (chão, mureta, caminho, árvores da FlorestaReelo) em coordenadas do Blender
//    (x, z, y do Unity; ordem das faces invertida), um .obj por material + materiais.json (textura, cor, recorte, tiling);
//  - as malhas antigas (LIB_Flores_2/3, Vegetacao, LIB_Arbusto_A/B/B.001, Bosque) em espaço local e as instâncias delas na região
//    (instancias.json), para comparar ANTES x DEPOIS no MESMO ângulo no Blender. Nada é gravado na cena.
public static class Script {
  const string OUT = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/ctx/";
  static readonly string[] ANTIGAS = { "LIB_Flores_2", "LIB_Flores_3", "Vegetacao", "LIB_Arbusto_A", "LIB_Arbusto_B", "LIB_Arbusto_B.001", "Bosque" };
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
    Directory.CreateDirectory(OUT); Directory.CreateDirectory(OUT + "tex");
    var centro = new Vector3(803, 0, 108); float raio = 38f;
    var porMat = new Dictionary<Material, StringBuilder>(); var vbase = new Dictionary<Material, int>();
    var inst = new StringBuilder("["); bool prim = true; var antigasMesh = new Dictionary<string, MeshRenderer>();
    int nr = 0;
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
      var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var m = mf.sharedMesh;
      var b = r.bounds; var c2 = new Vector2(b.center.x - centro.x, b.center.z - centro.z);
      if (c2.magnitude - new Vector2(b.extents.x, b.extents.z).magnitude > raio) continue;
      if (b.size.magnitude > 600) continue;
      if (System.Array.IndexOf(ANTIGAS, m.name) >= 0) {
        if (!antigasMesh.ContainsKey(m.name)) antigasMesh[m.name] = r;
        var t = r.transform; var e = t.eulerAngles; var s = t.lossyScale;
        inst.Append((prim ? "" : ",") + "\n{\"mesh\":\"" + m.name + "\",\"pos\":[" + F(t.position.x) + "," + F(t.position.z) + "," + F(t.position.y) + "],\"giro_y\":" + F(e.y) + ",\"giro_x\":" + F(e.x) + ",\"giro_z\":" + F(e.z) + ",\"escala\":[" + F(s.x) + "," + F(s.y) + "," + F(s.z) + "],\"caminho\":\"" + Caminho(t) + "\"}"); prim = false; continue;
      }
      if (!m.isReadable && !TemLeitura(m)) continue;
      Escrever(m, r.localToWorldMatrix, r.sharedMaterials, porMat, vbase); nr++;
    }
    inst.Append("\n]"); File.WriteAllText(OUT + "instancias.json", inst.ToString());
    // FlorestaReelo na região
    int nf = 0;
    foreach (var fl in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(x => x && x.GetType().Name == "FlorestaReelo" && x.isActiveAndEnabled)) {
      var so = new SerializedObject(fl); var mod = so.FindProperty("Modelos"); var ta = so.FindProperty("Matrizes").objectReferenceValue as TextAsset; if (!ta) continue;
      var bytes = ta.bytes; int p = 0;
      for (int q = 0; q < mod.arraySize && p + 4 <= bytes.Length; q++) {
        int n = System.BitConverter.ToInt32(bytes, p); p += 4; var e = mod.GetArrayElementAtIndex(q); var perto = e.FindPropertyRelative("Perto").objectReferenceValue as Mesh;
        var mats = new List<Material>(); var mp = e.FindPropertyRelative("Materiais"); for (int k = 0; k < mp.arraySize; k++) mats.Add(mp.GetArrayElementAtIndex(k).objectReferenceValue as Material);
        for (int i = 0; i < n; i++) { var mm = new Matrix4x4(); for (int k = 0; k < 16; k++) mm[k / 4, k % 4] = System.BitConverter.ToSingle(bytes, p + k * 4); p += 64;
          var pos = (Vector3)mm.GetColumn(3); if (perto && new Vector2(pos.x - centro.x, pos.z - centro.z).magnitude < raio + 8) { Escrever(perto, mm, mats.ToArray(), porMat, vbase); nf++; } }
      }
    }
    // materiais
    var js = new StringBuilder("{"); var js2 = new StringBuilder("{");
    foreach (var kv in porMat) { File.WriteAllText(OUT + Nome(kv.Key) + ".obj", kv.Value.ToString()); MatJson(kv.Key, js); }
    js.Append("\n}"); File.WriteAllText(OUT + "materiais.json", js.ToString());
    // malhas antigas em espaço local (Blender: x, z, y)
    foreach (var kv in antigasMesh) { var d = new Dictionary<Material, StringBuilder>(); var vb = new Dictionary<Material, int>(); Escrever(kv.Value.GetComponent<MeshFilter>().sharedMesh, Matrix4x4.identity, kv.Value.sharedMaterials, d, vb);
      foreach (var x in d) { File.WriteAllText(OUT + "antiga_" + kv.Key + "__" + Nome(x.Key) + ".obj", "o " + kv.Key + "\n" + x.Value); MatJson(x.Key, js2); } }
    js2.Append("\n}"); File.WriteAllText(OUT + "materiais_antigas.json", js2.ToString());
    return $"ok renderers={nr} floresta={nf} materiais={porMat.Count} antigas={antigasMesh.Count}";
  }
  static void MatJson(Material mat, StringBuilder j) {
    string nome = Nome(mat); string tex = ""; var t = mat && mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
    if (t) { var ap = AssetDatabase.GetAssetPath(t); if (!string.IsNullOrEmpty(ap) && File.Exists(ap)) { tex = "tex/" + Path.GetFileName(ap); if (!File.Exists(OUT + tex)) File.Copy(ap, OUT + tex); } }
    var cor = mat && mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.gray; var st = mat && mat.HasProperty("_BaseMap") ? mat.GetTextureScale("_BaseMap") : Vector2.one;
    bool clip = mat && (mat.IsKeywordEnabled("_ALPHATEST_ON") || (mat.HasProperty("_AlphaClip") && mat.GetFloat("_AlphaClip") > 0.5f));
    j.Append((j.Length > 1 ? "," : "") + "\n\"" + nome + "\":{\"tex\":\"" + tex + "\",\"cor\":[" + F(cor.r) + "," + F(cor.g) + "," + F(cor.b) + "," + F(cor.a) + "],\"tiling\":[" + F(st.x) + "," + F(st.y) + "],\"recorte\":" + (clip ? "true" : "false") + ",\"suave\":" + F(mat && mat.HasProperty("_Smoothness") ? mat.GetFloat("_Smoothness") : 0.3f) + "}");
  }
  static bool TemLeitura(Mesh m) { try { var v = m.vertices; return v != null && v.Length > 0; } catch { return false; } }
  static void Escrever(Mesh m, Matrix4x4 M, Material[] mats, Dictionary<Material, StringBuilder> porMat, Dictionary<Material, int> vbase) {
    Vector3[] v; Vector3[] nn; Vector2[] uv;
    try { v = m.vertices; nn = m.normals; uv = m.uv; } catch { return; }
    if (v == null || v.Length == 0) return;
    var N = M.inverse.transpose;
    for (int s = 0; s < m.subMeshCount; s++) {
      var mat = s < mats.Length ? mats[s] : null; if (!mat) continue;
      if (!porMat.TryGetValue(mat, out var sb)) { porMat[mat] = sb = new StringBuilder(); vbase[mat] = 0; sb.Append("usemtl " + Nome(mat) + "\n"); }
      var tri = m.GetTriangles(s); var usados = tri.Distinct().ToArray(); var mapa = new Dictionary<int, int>(); int b0 = vbase[mat];
      foreach (var i in usados) { var w = M.MultiplyPoint3x4(v[i]); var n = nn != null && nn.Length == v.Length ? N.MultiplyVector(nn[i]).normalized : Vector3.up; var t = uv != null && uv.Length == v.Length ? uv[i] : Vector2.zero;
        sb.Append("v " + F(w.x) + " " + F(w.z) + " " + F(w.y) + "\nvt " + F(t.x) + " " + F(t.y) + "\nvn " + F(n.x) + " " + F(n.z) + " " + F(n.y) + "\n"); mapa[i] = ++b0; }
      for (int k = 0; k < tri.Length; k += 3) { int a = mapa[tri[k]], b = mapa[tri[k + 2]], c = mapa[tri[k + 1]]; sb.Append($"f {a}/{a}/{a} {b}/{b}/{b} {c}/{c}/{c}\n"); }
      vbase[mat] = b0;
    }
  }
  static string F(float x) => x.ToString("0.#####", CI);
  static string Nome(Material m) => m ? System.Text.RegularExpressions.Regex.Replace(m.name, @"[^A-Za-z0-9_.-]", "_") : "null";
  static string Caminho(Transform t) { var l = new List<string>(); while (t) { l.Insert(0, t.name); t = t.parent; } return string.Join("/", l); }
}
