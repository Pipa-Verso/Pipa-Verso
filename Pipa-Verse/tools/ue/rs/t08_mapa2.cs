using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text; using System.Text.RegularExpressions;
// T08 21/10 (2a tentativa): SÓ LÊ a cena + fotos em modo de edição (câmera temporária apagada no fim). Nada é gravado na cena.
// Mapeia TODA a vegetação: MeshRenderers, FlorestaReelo (instanciado), VegetacaoChao (instanciado), Terrain.
public static class Script {
  const string OUT = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/";
  static readonly Regex VEG = new Regex(@"arv|tree|folh|leaf|leaves|copa|arbust|bush|shrub|flor(?!esta)|flower|plant|veget|bosque|mata_|palm|capim|grass|grama|samambaia|fern|ivy|hera|sebe|hedge|bambu|banan|coqueir|foliage|moita|trepadeira|vinca", RegexOptions.IgnoreCase);
  static readonly Regex NAO = new Regex(@"porta_folha|caderno|reboco|janela|linha_verde|seda|lona|PosteRE|cruzeta|porcelana|Grama_canteiro|piso|calcad|meio.?fio|muret|guia_|borda|placa|letreiro|plantao|planta_baixa", RegexOptions.IgnoreCase);
  class G { public string chave; public List<Renderer> rs = new List<Renderer>(); }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
    var sb = new StringBuilder(); var grupos = new Dictionary<string, G>();
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var m = mf.sharedMesh;
      string mats = string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "null"));
      string tex = string.Join(",", r.sharedMaterials.Where(x => x && x.HasProperty("_BaseMap") && x.GetTexture("_BaseMap")).Select(x => x.GetTexture("_BaseMap").name));
      string caminho = Caminho(r.transform);
      string alvo = m.name + " " + mats + " " + tex + " " + r.name;
      if (!VEG.IsMatch(alvo) || NAO.IsMatch(m.name + " " + mats + " " + r.name)) continue;
      string chave = Regex.IsMatch(m.name, @"^Object_\d+$|^Mesh\.?\d*$|^Cube|^Plane") ? "[" + Modelo(caminho) + "] " + mats : m.name;
      if (!grupos.TryGetValue(chave, out var g)) grupos[chave] = g = new G { chave = chave }; g.rs.Add(r);
    }
    var lista = grupos.Values.OrderByDescending(g => (long)g.rs.Count * Tris(g.rs[0])).ToList();
    sb.AppendLine("# T08 mapa completo da vegetação (MeshRenderer) — chave\tqtd\tativos\ttris\ttam_m(escala do 1o)\talpha_clip\tmateriais/shader/textura\tgrupos(pais)\tfoto");
    foreach (var velha in Resources.FindObjectsOfTypeAll<Camera>().Where(x => x && x.name.StartsWith("t08_cam_tmp")).ToList()) { RenderTexture.active = null; Object.DestroyImmediate(velha.gameObject); }
    var go = new GameObject("t08_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>(); c.fieldOfView = 35; c.nearClipPlane = 0.03f; c.farClipPlane = 400; c.enabled = false;
    try {
    int idx = 0;
    foreach (var g in lista) {
      var r0 = g.rs.FirstOrDefault(x => x.gameObject.activeInHierarchy) ?? g.rs[0]; var m = r0.GetComponent<MeshFilter>().sharedMesh;
      string clip = string.Join("/", r0.sharedMaterials.Where(x => x).Select(x => Clip(x) ? "sim" : "nao"));
      string matinfo = string.Join(" | ", r0.sharedMaterials.Where(x => x).Select(x => x.name + "(" + x.shader.name + ", tex=" + (x.HasProperty("_BaseMap") && x.GetTexture("_BaseMap") ? x.GetTexture("_BaseMap").name + " " + x.GetTexture("_BaseMap").width : "-") + ")"));
      string pais = string.Join("; ", g.rs.GroupBy(x => Pais(x.transform, 3)).OrderByDescending(k => k.Count()).Take(6).Select(k => k.Count() + "x " + k.Key));
      string foto = "";
      if (idx < 140 && r0.gameObject.activeInHierarchy) { foto = $"fotos/mapa/{idx:000}_{Limpo(g.chave)}.png"; Foto(c, r0.bounds, OUT + foto); }
      var tam = Vector3.Scale(m.bounds.size, r0.transform.lossyScale);
      sb.AppendLine($"{g.chave}\t{g.rs.Count}\t{g.rs.Count(x => x.gameObject.activeInHierarchy)}\t{Tris(r0)}\t{tam.x:F2}x{tam.y:F2}x{tam.z:F2}\t{clip}\t{matinfo}\t{pais}\t{foto}\tex={Caminho(r0.transform)} @{r0.bounds.center:F1}");
      idx++;
    }
    sb.AppendLine("\n# FlorestaReelo (instanciado por RenderMeshInstanced) — modelo\tqtd\ttris_perto\ttris_longe\ttris_impostor\tmateriais\talpha_clip\tfoto");
    foreach (var fl in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x && x.GetType().Name == "FlorestaReelo")) {
      var so = new SerializedObject(fl); var mod = so.FindProperty("Modelos"); var ta = so.FindProperty("Matrizes").objectReferenceValue as TextAsset;
      var b = ta ? ta.bytes : new byte[0]; int p = 0;
      sb.AppendLine($"## {Caminho(fl.transform)} ativo={fl.isActiveAndEnabled} matrizes={(ta ? ta.name : "null")}");
      for (int q = 0; q < mod.arraySize; q++) {
        var e = mod.GetArrayElementAtIndex(q); var perto = e.FindPropertyRelative("Perto").objectReferenceValue as Mesh; var longe = e.FindPropertyRelative("Longe").objectReferenceValue as Mesh; var imp = e.FindPropertyRelative("Impostor").objectReferenceValue as Mesh;
        var mats = new List<Material>(); var mp = e.FindPropertyRelative("Materiais"); for (int k = 0; k < mp.arraySize; k++) mats.Add(mp.GetArrayElementAtIndex(k).objectReferenceValue as Material);
        int n = 0; Vector3 pos0 = Vector3.zero; Matrix4x4 m0 = Matrix4x4.identity;
        if (p + 4 <= b.Length) { n = System.BitConverter.ToInt32(b, p); p += 4; if (n > 0) { for (int k = 0; k < 16; k++) m0[k / 4, k % 4] = System.BitConverter.ToSingle(b, p + k * 4); pos0 = m0.GetColumn(3); } p += n * 64; }
        string clip = string.Join("/", mats.Where(x => x).Select(x => Clip(x) ? "sim" : "nao"));
        string foto = "";
        if (perto && n > 0) { var bb = new Bounds(m0.MultiplyPoint3x4(perto.bounds.center), Vector3.zero); foreach (var cc in Cantos(perto.bounds)) bb.Encapsulate(m0.MultiplyPoint3x4(cc)); foto = $"fotos/mapa/F{q:00}_{Limpo(perto.name)}.png"; Foto(c, bb, OUT + foto); }
        sb.AppendLine($"{(perto ? perto.name : "null")}\t{n}\t{TrisM(perto)}\t{TrisM(longe)}\t{TrisM(imp)}\t{string.Join(",", mats.Select(x => x ? x.name : "null"))}\t{clip}\t{foto}\tex@{pos0:F1}");
      }
    }
    sb.AppendLine("\n# VegetacaoChao (instanciado) — tipo\ttris_perto\ttris_longe\tmaterial");
    foreach (var vc in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x && x.GetType().Name == "VegetacaoChao")) {
      var so = new SerializedObject(vc); var t = so.FindProperty("Tipos"); var ta = so.FindProperty("Instancias").objectReferenceValue as TextAsset;
      sb.AppendLine($"## {Caminho(vc.transform)} instancias={(ta ? System.BitConverter.ToInt32(ta.bytes, 0) : 0)}");
      for (int q = 0; q < t.arraySize; q++) { var e = t.GetArrayElementAtIndex(q); var mm = e.FindPropertyRelative("Material").objectReferenceValue; sb.AppendLine($"{e.FindPropertyRelative("Nome").stringValue}\t{TrisM(e.FindPropertyRelative("Perto").objectReferenceValue as Mesh)}\t{TrisM(e.FindPropertyRelative("Longe").objectReferenceValue as Mesh)}\t{(mm ? mm.name : "null")}"); }
    }
    foreach (var te in Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None)) sb.AppendLine($"\n# Terrain {te.name}: arvores={te.terrainData.treeInstanceCount} protos={te.terrainData.treePrototypes.Length} detalhes={te.terrainData.detailPrototypes.Length}");
    } finally { RenderTexture.active = null; if (c) c.targetTexture = null; Object.DestroyImmediate(go); }
    System.IO.File.WriteAllText(OUT + "mapa_completo.txt", sb.ToString()); return "ok grupos=" + lista.Count;
  }
  static bool Clip(Material x) => x.IsKeywordEnabled("_ALPHATEST_ON") || (x.HasProperty("_AlphaClip") && x.GetFloat("_AlphaClip") > 0.5f);
  static IEnumerable<Vector3> Cantos(Bounds b) { for (int i = 0; i < 8; i++) yield return new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z); }
  static void Foto(Camera c, Bounds b, string f) {
    float d = Mathf.Max(b.extents.magnitude / Mathf.Tan(17f * Mathf.Deg2Rad) * 0.9f, 1.2f);
    c.transform.position = b.center + new Vector3(0.62f, 0.42f, -0.66f).normalized * d; c.transform.LookAt(b.center);
    var rt = RenderTexture.GetTemporary(900, 600, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
    var t = new Texture2D(900, 600, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 900, 600), 0, 0); t.Apply();
    System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  static int Tris(Renderer r) => TrisM(r.GetComponent<MeshFilter>().sharedMesh);
  static int TrisM(Mesh m) { if (!m) return 0; int t = 0; for (int s = 0; s < m.subMeshCount; s++) t += (int)m.GetIndexCount(s) / 3; return t; }
  static string Limpo(string s) { s = Regex.Replace(s, @"[^A-Za-z0-9_.-]+", "_"); return s.Length > 50 ? s.Substring(0, 50) : s; }
  static string Modelo(string cam) { var p = cam.Split('/'); var m = p.FirstOrDefault(x => x.StartsWith("Predio") || x.StartsWith("Casa") || x.StartsWith("Interior")); return m ?? string.Join("/", p.Take(Mathf.Min(3, p.Length))); }
  static string Caminho(Transform t) { var l = new List<string>(); while (t) { l.Insert(0, t.name); t = t.parent; } return string.Join("/", l); }
  static string Pais(Transform t, int n) { var l = new List<string>(); var p = t.parent; while (p) { l.Insert(0, p.name); p = p.parent; } return string.Join("/", l.Take(n)); }
}
