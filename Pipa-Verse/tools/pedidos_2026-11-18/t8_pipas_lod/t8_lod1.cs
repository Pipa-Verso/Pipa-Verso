// T8 18/11 (2ª parte): troca SÓ o LOD1 das 16 quadradas pelo glb novo (vela 12 %, rabiola 20 %, varetas/linha 20 %), já copiado em
// PipasModelos/FonteGlb/<nome>_LOD1.glb (mesmo .meta). LOD0, LOD2, materiais, LODGroup (limiares e tamanho) e o resto do prefab ficam.
// Montagem igual à do importar_pipas_modelos.cs: glb desempacotado, "Vela" -> "VelaRef", materiais do projeto pelo nome, sem sombra.
// ARG: "medir" (só conta) ou "fazer".
using UnityEngine; using UnityEditor; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  const string B = "Assets/PipaVerse/PipasModelos", R = "Assets/PipaVerse/Resources/PipasModelos";
  static readonly string[] Q = { "Raia_estrela_laranja", "Raia_raios_rosa", "Raia_faixas_azul", "Raia_chevron", "Raia_cruz_azul", "Raia_estrela_roxa", "Plastico_rosa_preto", "Plastico_azul", "Plastico_amarelo_preto", "Plastico_verde_preto", "Plastico_rosa", "Plastico_amarelo", "Plastico_laranja", "Plastico_preto_laranja", "Plastico_azul_escuro", "Plastico_azul_laranja" };
  static long Tris(Renderer r) { var m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh; if (m == null) return 0; long t = 0; for (int i = 0; i < m.subMeshCount; i++) t += m.GetIndexCount(i) / 3; return t; }
  static string Tipos(Transform t) => string.Join(",", t.GetComponentsInChildren<Component>(true).Select(c => c.GetType().Name).Distinct().OrderBy(x => x));
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var sb = new StringBuilder(); bool fazer = ARG == "fazer"; int ok = 0;
    if (fazer) foreach (var n in Q) AssetDatabase.ImportAsset($"{B}/FonteGlb/{n}_LOD1.glb", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
    foreach (var n in Q) {
      var path = $"{R}/{n}.prefab"; var raiz = PrefabUtility.LoadPrefabContents(path);
      try {
        var lg = raiz.GetComponent<LODGroup>(); var lods = lg.GetLODs(); var velho = raiz.transform.Find("LOD1");
        if (velho == null || lods.Length != 3) { sb.Append($" {n}: SEM LOD1"); continue; }
        long tv = lods[1].renderers.Sum(r => r ? Tris(r) : 0); int ossosV = velho.GetComponentsInChildren<SkinnedMeshRenderer>(true).Sum(s => s.bones.Length);
        string tiposV = Tipos(velho);
        if (!fazer) { sb.Append($" {n}: LOD1 {tv} tri, {ossosV} ossos, LOD0 {lods[0].renderers.Sum(r => r ? Tris(r) : 0)} |"); continue; }
        var mats = new Dictionary<string, Material>();
        foreach (var l in lods) foreach (var r in l.renderers) if (r) foreach (var m in r.sharedMaterials) if (m) mats[m.name] = m;
        // como no importador: bambu e linha são os materiais da pipa aprovada (PipaRealista/mat), não cópias com o nome do Blender
        if (mats.TryGetValue("Pipa_linha", out var ml)) mats["Ref_linha"] = ml;
        if (mats.TryGetValue("Pipa_vareta", out var mv)) mats["Ref_vareta_bambu"] = mv;
        var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{B}/FonteGlb/{n}_LOD1.glb");
        var g = Object.Instantiate(src, raiz.transform, false);   // cópia solta (como o glb desempacotado do importador)
        int idx = velho.GetSiblingIndex(); Object.DestroyImmediate(velho.gameObject);
        g.name = "LOD1"; g.transform.SetParent(raiz.transform, false); g.transform.SetSiblingIndex(idx);
        var rs = new List<Renderer>(); var faltas = new List<string>();
        foreach (var mr in g.GetComponentsInChildren<Renderer>(true)) {
          if (mr.name == "Vela") mr.name = "VelaRef";
          var ms = mr.sharedMaterials.Select(x => x != null && mats.TryGetValue(x.name, out var mm) ? mm : null).ToArray();
          for (int i = 0; i < ms.Length; i++) if (ms[i] == null) faltas.Add(mr.name + ":" + (mr.sharedMaterials[i] ? mr.sharedMaterials[i].name : "-"));
          mr.sharedMaterials = ms; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
          if (mr is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
          rs.Add(mr);
        }
        if (faltas.Count > 0) { sb.Append($" {n}: MATERIAL FALTANDO {string.Join(";", faltas)} (não gravado)"); continue; }
        lods[1].renderers = rs.ToArray(); lg.SetLODs(lods);   // limiares e tamanho do LODGroup ficam iguais
        long tn = rs.Sum(r => Tris(r)); int ossosN = g.GetComponentsInChildren<SkinnedMeshRenderer>(true).Sum(s => s.bones.Length);
        string tiposN = Tipos(g.transform);
        PrefabUtility.SaveAsPrefabAsset(raiz, path); ok++;
        sb.Append($" {n}: LOD1 {tv}->{tn} tri, ossos {ossosV}->{ossosN}{(tiposV == tiposN ? "" : " COMPONENTES " + tiposV + " / " + tiposN)} |");
      } finally { PrefabUtility.UnloadPrefabContents(raiz); }
    }
    if (fazer) AssetDatabase.SaveAssets();
    return $"{(fazer ? "gravados" : "medidos")} {(fazer ? ok : Q.Length)}:" + sb;
  }
}
