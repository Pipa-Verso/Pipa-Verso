// 21/10/2026 — T02 (girar o carretel): exporta o AVATAR DO JOGO (ficha padrão do jogo novo = a do Prólogo, qualidade alta,
// montado pelo MontadorAvatar como no AvatarJogador.Carregar("")) para o Blender: malha na pose de ligação, pesos, ossos
// (bindposes e pose de repouso). NÃO grava a cena: o avatar é criado, lido e apagado na mesma chamada. Fora do Play.
using UnityEngine; using UnityEditor; using System.Text; using System.Globalization; using System.Collections.Generic; using PipaVerse.AvatarProprio;
public static class Script {
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T02_girar_carretel/v3/avatar_jogo.json";
  static CultureInfo ci = CultureInfo.InvariantCulture;
  static void F(StringBuilder sb, float v) { sb.Append(v.ToString("0.######", ci)); }
  static void M(StringBuilder sb, Matrix4x4 m) { sb.Append('['); for (int i = 0; i < 16; i++) { if (i > 0) sb.Append(','); F(sb, m[i / 4, i % 4]); } sb.Append(']'); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: em Play";
    var go = MontadorAvatar.Montar("", "T02_avatar_export", new List<string>(), false);
    if (go == null) return "falhou montar";
    try {
      go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
      var raiz = go.transform; var sb = new StringBuilder("{\"ossos\":[");
      var ts = go.GetComponentsInChildren<Transform>(true); bool pri = true;
      foreach (var t in ts) {
        if (!pri) sb.Append(','); pri = false;
        sb.Append("{\"n\":\"").Append(t.name).Append("\",\"p\":\"").Append(t.parent ? t.parent.name : "").Append("\",\"m\":"); M(sb, t.localToWorldMatrix); sb.Append('}');
      }
      sb.Append("],\"humano\":{");
      var an = go.GetComponentInChildren<Animator>(true); pri = true;
      if (an != null && an.isHuman) foreach (HumanBodyBones hb in System.Enum.GetValues(typeof(HumanBodyBones))) {
        if (hb == HumanBodyBones.LastBone) continue; var bt = an.GetBoneTransform(hb); if (bt == null) continue;
        if (!pri) sb.Append(','); pri = false; sb.Append('"').Append(hb.ToString()).Append("\":\"").Append(bt.name).Append('"');
      }
      sb.Append("},\"malhas\":[");
      pri = true; int nv = 0;
      foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
        var me = r.sharedMesh; if (me == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
        if (!pri) sb.Append(','); pri = false;
        sb.Append("{\"n\":\"").Append(r.name).Append("\",\"smr\":"); M(sb, r.transform.localToWorldMatrix);
        sb.Append(",\"v\":["); var vs = me.vertices; for (int i = 0; i < vs.Length; i++) { if (i > 0) sb.Append(','); F(sb, vs[i].x); sb.Append(','); F(sb, vs[i].y); sb.Append(','); F(sb, vs[i].z); }
        sb.Append("],\"nr\":["); var ns = me.normals; for (int i = 0; i < ns.Length; i++) { if (i > 0) sb.Append(','); F(sb, ns[i].x); sb.Append(','); F(sb, ns[i].y); sb.Append(','); F(sb, ns[i].z); }
        sb.Append("],\"uv\":["); var uv = me.uv; for (int i = 0; i < uv.Length; i++) { if (i > 0) sb.Append(','); F(sb, uv[i].x); sb.Append(','); F(sb, uv[i].y); }
        sb.Append("],\"sub\":[");
        var mats = r.sharedMaterials;
        for (int s = 0; s < me.subMeshCount; s++) {
          if (s > 0) sb.Append(',');
          var mat = s < mats.Length ? mats[s] : null; string tex = "";
          if (mat != null) { Texture tx = null; foreach (var pn in new[] { "_BaseMap", "_MainTex", "_Albedo", "_AlbedoMap", "_BaseColorMap", "_Diffuse" }) if (mat.HasProperty(pn) && mat.GetTexture(pn) != null) { tx = mat.GetTexture(pn); break; }
            if (tx == null) foreach (var pn in mat.GetTexturePropertyNames()) { var t2 = mat.GetTexture(pn); if (t2 != null && !t2.name.Contains("transparente") && (pn.ToLower().Contains("albedo") || pn.ToLower().Contains("base") || pn.ToLower().Contains("diffuse") || pn.ToLower().Contains("color"))) { tx = t2; break; } }
            if (tx != null) tex = AssetDatabase.GetAssetPath(tx); }
          var cor = mat != null && mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
          sb.Append("{\"mat\":\"").Append(mat ? mat.name.Replace("\"", "") : "").Append("\",\"shader\":\"").Append(mat ? mat.shader.name : "").Append("\",\"tex\":\"").Append(tex).Append("\",\"cor\":[");
          F(sb, cor.r); sb.Append(','); F(sb, cor.g); sb.Append(','); F(sb, cor.b); sb.Append("],\"t\":[");
          var tri = me.GetTriangles(s); for (int i = 0; i < tri.Length; i++) { if (i > 0) sb.Append(','); sb.Append(tri[i]); }
          sb.Append("]}");
        }
        sb.Append("],\"ossos\":["); var bs = r.bones; for (int i = 0; i < bs.Length; i++) { if (i > 0) sb.Append(','); sb.Append('"').Append(bs[i] ? bs[i].name : "").Append('"'); }
        sb.Append("],\"bind\":["); var bp = me.bindposes; for (int i = 0; i < bp.Length; i++) { if (i > 0) sb.Append(','); M(sb, bp[i]); }
        sb.Append("],\"npv\":["); var npv = me.GetBonesPerVertex(); for (int i = 0; i < npv.Length; i++) { if (i > 0) sb.Append(','); sb.Append(npv[i]); }
        sb.Append("],\"w\":["); var bw = me.GetAllBoneWeights(); for (int i = 0; i < bw.Length; i++) { if (i > 0) sb.Append(','); sb.Append(bw[i].boneIndex).Append(','); F(sb, bw[i].weight); }
        sb.Append("]}"); nv += vs.Length;
      }
      sb.Append("]}");
      System.IO.File.WriteAllText(SAIDA, sb.ToString());
      return $"ok: {ts.Length} transforms, {nv} vértices -> {SAIDA}";
    } finally { Object.DestroyImmediate(go); }
  }
}
