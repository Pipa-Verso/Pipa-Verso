using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.IO;
public static class Script { const string ARG = "@ARG@";
  static bool Asfalto(RaycastHit h) { var r = h.collider.GetComponent<Renderer>(); string mats = "";
    if (r) { var mf = h.collider.GetComponent<MeshFilter>(); var mc = h.collider as MeshCollider;
      // material do submesh atingido
      if (mc && mc.sharedMesh && h.triangleIndex >= 0) { var m = mc.sharedMesh; int t = h.triangleIndex * 3, acc = 0;
        for (int s = 0; s < m.subMeshCount; s++) { var d = m.GetSubMesh(s); if (t >= d.indexStart && t < d.indexStart + d.indexCount) { if (s < r.sharedMaterials.Length && r.sharedMaterials[s]) mats = r.sharedMaterials[s].name; break; } acc++; } }
      if (mats == "") mats = string.Join(",", r.sharedMaterials.Where(x => x).Select(x => x.name)); }
    var t2 = (h.collider.name + " | " + mats).ToLower();
    return (mats.ToLower().Contains("asfalt") || mats.ToLower().Contains("sarjeta")) && !mats.ToLower().Contains("calcad"); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms(); var s = ""; var hist = new Dictionary<string,int>(); int totRua = 0;
    foreach (var f in Object.FindObjectsByType<PipaVerse.FlorestaReelo>(FindObjectsSortMode.None)) {
      var b = f.Matrizes.bytes; int p = 0; var saida = new MemoryStream(); var w = new BinaryWriter(saida); var ex = new List<string>(); int rua = 0, total = 0;
      for (int q = 0; q < f.Modelos.Length; q++) { int n = System.BitConverter.ToInt32(b, p); p += 4; var fica = new List<byte[]>();
        for (int i = 0; i < n; i++) { var bl = new byte[64]; System.Array.Copy(b, p, bl, 0, 64);
          var pos = new Vector3(System.BitConverter.ToSingle(b, p + 12), System.BitConverter.ToSingle(b, p + 28), System.BitConverter.ToSingle(b, p + 44)); p += 64; total++;
          var hs = Physics.RaycastAll(pos + Vector3.up * 1.5f, Vector3.down, 3.5f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(f.transform)).OrderBy(h => h.distance).ToArray();
          bool sai = hs.Length > 0 && Asfalto(hs[0]); { var k = hs.Length>0 ? hs[0].collider.name : "NADA"; hist[k] = hist.TryGetValue(k, out var hv) ? hv+1 : 1; }
          if (sai) { rua++; if (ex.Count < 40) ex.Add(f.Modelos[q].Perto.name + " " + pos.ToString("F1") + " em " + hs[0].collider.name); } else fica.Add(bl); }
        w.Write(fica.Count); foreach (var x in fica) w.Write(x); }
      if (p < b.Length) w.Write(b, p, b.Length - p);
      totRua += rua; s += $"{f.name}: {total} árvores, {rua} no asfalto\n" + string.Join("\n", ex) + "\n";
      if (ARG == "apagar" && rua > 0) { var cam = AssetDatabase.GetAssetPath(f.Matrizes); var full = Path.GetFullPath(cam);
        File.Copy(full, full + ".bak_arv_rua_2110", true); File.WriteAllBytes(full, saida.ToArray()); AssetDatabase.ImportAsset(cam);
        var m = f.GetType().GetMethod("OnEnable", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public); f.enabled = false; f.enabled = true;
        EditorUtility.SetDirty(f); }
    }
    s += "HIST: " + string.Join("; ", hist.OrderByDescending(x=>x.Value).Take(40).Select(x=>x.Value+"x "+x.Key)) + " // ";
    // árvores soltas (GameObjects)
    string[] ch = {"arvore","palm","bosque","ruas_ligacao","arvglb","ln_vegetacao","arbusto"};
    var soltas = new List<GameObject>();
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !ch.Any(c => mf.sharedMesh.name.ToLower().Contains(c))) continue;
      var bb = r.bounds; var hs = Physics.RaycastAll(new Vector3(bb.center.x, bb.min.y + 1.5f, bb.center.z), Vector3.down, 3.5f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(r.transform)).OrderBy(h => h.distance).ToArray();
      if (hs.Length > 0 && Asfalto(hs[0])) soltas.Add(r.gameObject); }
    s += $"soltas no asfalto: {soltas.Count}: " + string.Join("; ", soltas.Take(40).Select(g => g.name + g.transform.position.ToString("F0")));
    if (ARG == "apagar") { foreach (var g in soltas) Object.DestroyImmediate(g); EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()); s += " | APAGADO e cena salva"; }
    return s; } }
