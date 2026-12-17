// T22 integração 22/10 — CORREÇÃO (achada nas fotos de depois, antes de entregar):
//  a) LODGroup: o tamanho do grupo (lg.size) é LOCAL; peças com escala 0,01 (cadeiras, yucca) ficaram com corte 1,0 = nunca aparecem
//     (base da cadeira sumida). Refaz as faixas com o tamanho no MUNDO: LOD0 até 6 m, LOD1 até 15 m, LOD2 até 40 m.
//  b) yucca rosa: o .glb tem 2 materiais com o MESMO nome (SimplygonCastMaterial.005); o otimiza_glb gravou o 2º por cima do 1º
//     e o renderer ficou sem material. Recria um material comprimido por material do .glb (nome único) com as MESMAS texturas PNG
//     comprimidas que o otimiza_glb gerou (mesmo hash de conteúdo) e religa. SALVA a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const string GLB = "Assets/PipaVerse/Environment/Shops/BarbeariaDaQuebrada/Models/T22/T22_Barbearia_LOD";
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
    var s = new StringBuilder(); var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    var raiz = GameObject.Find("/ReeloCityBairros/Bairro_Vila/Lojas_Reelo/Barbearia_Interior_T22"); var t22 = raiz.transform.Find("T22_Novos");
    var cad = Resources.FindObjectsOfTypeAll<Transform>().First(t => t.name == "T22_Cadeira_Modelo" && t.gameObject.scene == cena);
    var grupos = raiz.GetComponentsInChildren<LODGroup>(true).Concat(cad.GetComponentsInChildren<LODGroup>(true)).ToList();
    var dist = new[] { 6f, 15f, 40f }; int nCorr = 0;
    foreach (var lg in grupos) {
      var lods = lg.GetLODs(); var esc = lg.transform.lossyScale; float tam = lg.size * Mathf.Max(Mathf.Abs(esc.x), Mathf.Abs(esc.y), Mathf.Abs(esc.z));
      int Idx(LOD l) { var n = l.renderers[0].name; return n.EndsWith("_LOD2") ? 2 : n.EndsWith("_LOD1") ? 1 : 0; }
      for (int k = 0; k < lods.Length; k++) { float d = k < lods.Length - 1 ? dist[Idx(lods[k + 1]) - 1] : dist[2];
        lods[k].screenRelativeTransitionHeight = Mathf.Clamp(tam / (2f * d * Mathf.Tan(30f * Mathf.Deg2Rad)), 0.0001f, 0.95f) * (1f - k * 0.0001f); }
      for (int k = 1; k < lods.Length; k++) if (lods[k].screenRelativeTransitionHeight >= lods[k - 1].screenRelativeTransitionHeight) lods[k].screenRelativeTransitionHeight = lods[k - 1].screenRelativeTransitionHeight * 0.9f;
      lg.SetLODs(lods); nCorr++; }
    s.Append("LODGroups refeitos: " + nCorr + "\n");
    // b) materiais perdidos
    var inst = new GameObject[3]; var mapas = new Dictionary<string, MeshRenderer>[3];
    for (int n = 0; n < 3; n++) { inst[n] = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(GLB + n + ".glb")); inst[n].hideFlags = HideFlags.HideAndDontSave;
      mapas[n] = inst[n].GetComponentsInChildren<MeshRenderer>(true).GroupBy(r => Rel(r.transform, inst[n].transform)).ToDictionary(g => g.Key, g => g.First()); }
    var criados = new Dictionary<Material, Material>(); int religados = 0; var falhas = new List<string>();
    try {
      foreach (var r in t22.GetComponentsInChildren<MeshRenderer>(true)) {
        var ms = r.sharedMaterials; if (!ms.Any(m => m == null)) continue;
        int n = r.name.EndsWith("_LOD2") ? 2 : r.name.EndsWith("_LOD1") ? 1 : 0; var r0 = n == 0 ? r.transform : r.transform.parent;
        var p = Rel(r0, t22); if (!mapas[n].TryGetValue(p, out var rg)) { falhas.Add("sem par " + p); continue; }
        var origs = rg.sharedMaterials; if (origs.Length != ms.Length) { falhas.Add("nº mats " + p); continue; }
        for (int k = 0; k < ms.Length; k++) { if (ms[k] != null) continue; var o = origs[k];
          if (!criados.TryGetValue(o, out var c)) {
            c = new Material(o) { name = o.name + "_" + Mathf.Abs(o.GetInstanceID()) + "_compr" }; bool ok = true;
            foreach (var pn in c.GetTexturePropertyNames()) { var tx = c.GetTexture(pn) as Texture2D; if (!tx) continue; var arq = HashPng(tx);
              var nt = AssetDatabase.LoadAssetAtPath<Texture2D>(arq); if (nt) c.SetTexture(pn, nt); else { ok = false; falhas.Add("png não achado " + arq + " (" + tx.name + ")"); } }
            if (!ok) continue; c.enableInstancing = true;
            var pasta = "Assets/PipaVerse/Environment/Shops/BarbeariaDaQuebrada/Models/T22/Comprimido/T22_Barbearia_LOD" + n;
            var nomeArq = new string(c.name.Select(ch => char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_').ToArray());
            AssetDatabase.CreateAsset(c, pasta + "/" + nomeArq + ".mat"); criados[o] = c; }
          ms[k] = c; }
        r.sharedMaterials = ms; religados++; }
    } finally { foreach (var g in inst) Object.DestroyImmediate(g); }
    // conferência: nenhum renderer sem material
    int semMat = raiz.GetComponentsInChildren<MeshRenderer>(true).Concat(cad.GetComponentsInChildren<MeshRenderer>(true)).Count(r => r.sharedMaterials.Any(m => m == null));
    AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
    return s + "materiais recriados: " + criados.Count + " renderers religados: " + religados + " ainda sem material: " + semMat + " salvo=" + salvo + "\n" + string.Join("\n", falhas.Take(20));
  }
  // mesmo cálculo do otimiza_glb.cs (lado <= 1024, hash do conteúdo + sRGB + wrap)
  static string HashPng(Texture2D t) {
    bool srgb = t.isDataSRGB; int w = Mathf.Min(1024, t.width), h = Mathf.Max(4, Mathf.RoundToInt(t.height * (w / (float)t.width)));
    var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
    Graphics.Blit(t, rt); var ant = RenderTexture.active; RenderTexture.active = rt;
    var cp = new Texture2D(w, h, TextureFormat.RGBA32, false, !srgb); cp.ReadPixels(new Rect(0, 0, w, h), 0, 0); cp.Apply(); RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
    var hash = Hash128.Compute(cp.GetRawTextureData()); hash.Append(srgb ? 1 : 0); hash.Append((int)t.wrapMode); Object.DestroyImmediate(cp);
    return "Assets/PipaVerse/TexturasGlb/" + hash + ".png"; }
  static string Rel(Transform t, Transform raiz) { var l = new List<string>(); for (; t && t != raiz; t = t.parent) l.Insert(0, t.name); return string.Join("/", l); }
}
