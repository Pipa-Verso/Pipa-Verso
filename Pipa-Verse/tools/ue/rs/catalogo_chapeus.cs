// Regra cabelo x chapéu do Genies (ResolveHairHatConflicts) recriada no catálogo próprio (13/10/2026):
//  1) modo de cada chapéu: None (não mexe), Blendshape (achata o cabelo: "hair_geo_blendShape") ou Fallback (troca pelo buzz)
//  2) para cada cabelo: a geometria "debaixo do chapéu" medida no próprio Genies vira o blendshape hair_geo_blendShape da NOSSA
//     malha (feminina e masculina, alta e baixa). Saída: tools/ue/catalogo_chapeus.txt
using UnityEngine; using UnityEditor; using System; using System.Linq; using System.Text; using System.Collections.Generic; using Cysharp.Threading.Tasks; using Genies.Sdk; using PipaVerse.AvatarProprio;
public static class Script {
  const string Saida = "D:/Pipa Verse/Pipa-Verse/tools/ue/catalogo_chapeus.txt";
  const string BaseF = "\"AvatarBase/recmDqoKYpEG1TQV\",\"AvatarEyes/recmDYzqDfy87Fwx\"";
  const string BaseM = "\"AvatarBase/recmDqoKYpEG1TQV\",\"AvatarEyes/recmDYzqDfy87Fwx\",\"AvatarBase/recmdZ4c4ENEO817\"";
  public const string Buzz = "WardrobeGear/recAYdVfFO04gdDyR";
  public const string ChaveBs = "hair_geo_blendShape";
  static StringBuilder sb;
  public static string Run() { if (!Application.isPlaying) return "fora"; sb = new StringBuilder(); Rodar().Forget(); return "iniciado"; }
  static void L(string s) { sb.Append(DateTime.Now.ToString("HH:mm:ss ") + s + "\n"); System.IO.File.WriteAllText(Saida, sb.ToString()); }
  static string Ficha(string bas, params string[] ids) => "{\"JsonVersion\":\"2-0-0\",\"equippedAssetIds\":[" + bas + string.Concat(ids.Select(i => ",\"" + i + "\"")) + "],\"colors\":{},\"bodyAttributes\":{},\"equippedTattooIds\":{}}";
  static SkinnedMeshRenderer Smr(ManagedAvatar a) => a.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh).OrderByDescending(r => r.sharedMesh.vertexCount).FirstOrDefault();
  static async UniTask<bool> Estavel(ManagedAvatar a) {
    float t = 0, est = 0; Mesh ult = null;
    while (t < 40) { await UniTask.Yield(); t += Time.unscaledDeltaTime; var r = Smr(a); var m = r ? r.sharedMesh : null;
      if (m == null || m.vertexCount < 50) { est = 0; continue; } if (m != ult) { ult = m; est = 0; continue; } est += Time.unscaledDeltaTime; if (est > 2f) return true; }
    return false;
  }
  // vértices da parte de cabelo (MegaHair) na mesma ordem do recorte do extrator (primeira aparição nos triângulos)
  static (Vector3[] v, string tex)? Cabelo(Mesh m, Material[] mats) {
    (Vector3[] v, string tex)? melhor = null; float alturaMelhor = float.MinValue;
    for (int i = 0; i < m.subMeshCount && i < mats.Length; i++) {
      if (!mats[i] || !mats[i].shader.name.Contains("MegaHair")) continue;
      var tri = m.GetTriangles(i); var vs = m.vertices; var ordem = new List<int>(); var vistos = new HashSet<int>();
      foreach (var k in tri) if (vistos.Add(k)) ordem.Add(k);
      var tex = mats[i].GetTexture("_AlbedoTransparency");
      var arr = ordem.Select(k => vs[k]).ToArray(); if (arr.Length == 0) continue;
      float alt = arr.Average(x => x.y);   // barba também é MegaHair: o cabelo da cabeça é a parte mais alta
      if (alt > alturaMelhor) { alturaMelhor = alt; melhor = (arr, tex ? tex.name : ""); }
    }
    return melhor;
  }
  static async UniTask<(Vector3[] v, string tex)?> Montar(string ficha, AvatarLods lod) {
    ManagedAvatar a = null;
    try {
      a = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = ficha, AvatarName = "Chapeus", TargetLods = new[] { lod } });
      a.Root.transform.position = new Vector3(0, -540, 0);
      if (!await Estavel(a)) return null;
      var r = Smr(a); return Cabelo(r.sharedMesh, r.sharedMaterials);
    } finally { try { a?.Dispose(); } catch { } }
  }

  static async UniTaskVoid Rodar() {
    try {
      if (!AvatarSdk.IsLoggedIn) await PipaVerse.Avatares.AvatarJogador.Entrar();   // o jogo não loga mais na Genies; só a ferramenta
      var alta = AssetDatabase.LoadAssetAtPath<CatalogoAvatar>("Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset");
      var baixa = AssetDatabase.LoadAssetAtPath<CatalogoAvatar>("Assets/PipaVerse/Resources/AvatarProprio/Baixo/Catalogo.asset");
      // ---- 1) modo de cada chapéu (com um cabelo de referência volumoso)
      var refCabelo = alta.entradas.First(e => e.tipo == TipoPeca.Cabelo && e.noCatalogo && e.id != Buzz).id;
      var semChapeu = await Montar(Ficha(BaseF, refCabelo), AvatarLods.High);
      var chapeus = alta.entradas.Where(e => e.categoria == "Hat").Select(e => e.id).Union(baixa.entradas.Select(e => e.id).Where(id => alta.entradas.Any(x => x.id == id && x.categoria == "Hat"))).Distinct().ToList();
      string chapeuBs = null;
      foreach (var h in chapeus) {
        var com = await Montar(Ficha(BaseF, refCabelo, h), AvatarLods.High);
        int modo = 0;
        if (com == null || semChapeu == null) modo = 0;
        else if (com.Value.tex != semChapeu.Value.tex || com.Value.v.Length != semChapeu.Value.v.Length) modo = 2;
        else { float max = 0; for (int i = 0; i < com.Value.v.Length; i++) max = Mathf.Max(max, (com.Value.v[i] - semChapeu.Value.v[i]).magnitude); modo = max > 0.0005f ? 1 : 0; }
        foreach (var c in new[] { alta, baixa }) { var p = c.Peca(h); if (p) { p.modoCabeloChapeu = modo; EditorUtility.SetDirty(p); } }
        if (modo == 1 && chapeuBs == null) chapeuBs = h;
        L($"chapéu {alta.Entrada(h)?.nome} ({h}): modo {(modo == 0 ? "None" : modo == 1 ? "Blendshape" : "Fallback")}");
      }
      AssetDatabase.SaveAssets();
      if (chapeuBs == null) { L("nenhum chapéu Blendshape: nada a gravar nos cabelos"); L("FIM"); return; }
      // ---- 2) cabelo debaixo do chapéu, por cabelo, gênero e qualidade
      foreach (var (cat, lod) in new[] { (alta, AvatarLods.High), (baixa, AvatarLods.Low) }) {
        foreach (var e in cat.entradas.Where(x => x.tipo == TipoPeca.Cabelo).ToList()) {
          var p = cat.Peca(e.id); if (!p) continue;
          foreach (var masc in new[] { false, true }) {
            var partes = masc ? p.partesMasculino : p.partes; if (partes.Count == 0) continue;
            var parte = partes.FirstOrDefault(x => x.papel == "cabelo"); if (parte == null || !parte.malha) continue;
            var sob = await Montar(Ficha(masc ? BaseM : BaseF, e.id, chapeuBs), lod);
            if (sob == null) { L($"  {e.nome} {(masc ? "M" : "F")}: Genies não montou"); continue; }
            var nossa = parte.malha.vertices;
            if (sob.Value.v.Length != nossa.Length) { L($"  {e.nome} {(masc ? "M" : "F")}: vértices {sob.Value.v.Length} x nossos {nossa.Length} — fica sem"); continue; }
            var delta = new Vector3[nossa.Length]; float max = 0;
            for (int i = 0; i < nossa.Length; i++) { delta[i] = sob.Value.v[i] - nossa[i]; max = Mathf.Max(max, delta[i].magnitude); }
            var m = parte.malha;
            int idx = m.GetBlendShapeIndex(ChaveBs);
            if (idx >= 0) { L($"  {e.nome} {(masc ? "M" : "F")}: já tinha"); continue; }
            if (max < 0.0005f) { continue; }   // este cabelo não muda debaixo do chapéu
            m.AddBlendShapeFrame(ChaveBs, 100f, delta, null, null);
            EditorUtility.SetDirty(m);
            L($"  {e.nome} {(masc ? "M" : "F")} ({(lod == AvatarLods.High ? "alta" : "baixa")}): achata até {max * 100:F1} cm");
          }
        }
        AssetDatabase.SaveAssets();
      }
      L("FIM");
    } catch (Exception e) { L("ERRO " + e); }
  }
}
