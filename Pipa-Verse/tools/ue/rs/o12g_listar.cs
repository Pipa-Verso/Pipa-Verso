// O12G (13/11/2026) — SÓ LÊ: acha na cena aberta cada instância dos .glb antigos de integracao_lp.json (pelas malhas que vêm
// do .glb ou do seu _LOD1) e descreve a raiz, o pai e o que mais existe embaixo (para tirar o prédio INTEIRO sem sobrar nada).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var j = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/exportar/integracao_lp.json"));
    // mapa malha -> glb de origem
    var porGlb = new Dictionary<string, List<Transform>>();
    var alvos = new Dictionary<string, string>();   // caminho do glb (sem " (+ ...)") -> chave
    foreach (var p in j.Properties()) { if (p.Name.StartsWith("_")) continue; var o = (string)p.Value["original"]; o = o.Split(' ')[0]; alvos[o] = p.Name; }
    var mfs = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    var origem = new Dictionary<MeshFilter, string>();
    foreach (var mf in mfs) {
      if (mf.sharedMesh == null) continue; var ap = AssetDatabase.GetAssetPath(mf.sharedMesh); if (string.IsNullOrEmpty(ap)) continue;
      string chave = null;
      if (alvos.ContainsKey(ap)) chave = ap;
      else { // LOD1 em PrediosCentro/LOD/<glb>_LOD1.asset ou <glb>_LOD1.glb (CasasNovas)
        var nome = System.IO.Path.GetFileNameWithoutExtension(ap);
        if (nome.EndsWith("_LOD1")) { var b = nome.Substring(0, nome.Length - 5); chave = alvos.Keys.FirstOrDefault(k => System.IO.Path.GetFileNameWithoutExtension(k) == b); } }
      if (chave == null) continue; origem[mf] = chave;
      if (!porGlb.ContainsKey(chave)) porGlb[chave] = new List<Transform>(); porGlb[chave].Add(mf.transform); }
    var sb = new System.Text.StringBuilder(); int raizesTot = 0;
    var todos = new HashSet<Transform>(origem.Keys.Select(m => m.transform));
    foreach (var kv in porGlb.OrderBy(k => k.Key)) {
      // sobe enquanto o pai só tem malhas deste mesmo glb (ou nenhuma)
      var raizes = new HashSet<Transform>();
      foreach (var t in kv.Value) {
        var r = t;
        while (r.parent != null) {
          var fil = r.parent.GetComponentsInChildren<MeshFilter>(true);
          if (fil.All(m => m.sharedMesh == null || (origem.TryGetValue(m, out var c) && c == kv.Key))) r = r.parent; else break; }
        raizes.Add(r); }
      raizesTot += raizes.Count;
      sb.Append($"\n{System.IO.Path.GetFileName(kv.Key)}: rend {kv.Value.Count} raizes {raizes.Count}");
      foreach (var r in raizes.Take(6)) {
        var pai = r.parent; var outros = pai == null ? 0 : pai.GetComponentsInChildren<MeshFilter>(true).Count(m => !origem.ContainsKey(m));
        sb.Append($"\n   [{r.name}] pai={(pai ? pai.name : "-")} filhos={r.childCount} col={r.GetComponentsInChildren<Collider>(true).Length} lod={(r.GetComponent<LODGroup>() != null)} ativo={r.gameObject.activeInHierarchy} pos={r.position} rot={r.eulerAngles.y:F0} esc={r.lossyScale.x:F2}; irmaos_pai={(pai ? pai.childCount : 0)} malhas_alheias_no_pai={outros}");
      }
    }
    var falta = alvos.Keys.Where(k => !porGlb.ContainsKey(k)).Select(System.IO.Path.GetFileName).ToList();
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/listar_cena.txt", sb.ToString());
    return $"glb achados {porGlb.Count}/{alvos.Count}; raizes {raizesTot}; sem instância: {string.Join(",", falta)}";
  }
}
