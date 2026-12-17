// 20/10/2026 (capa da barbearia refeita para o avatar ATUAL): SÓ LEITURA. Exporta o avatar do jogador como está no jogo
// (corpo do catálogo próprio + roupas vestidas, com recortes e escalas do corpo): malhas em pose de ligação, pesos, ossos
// (hierarquia e locais de repouso) e o repouso que a PoseCalculadaGenies usa. Nada é criado, movido ou alterado na cena.
// O Blender refaz a pose sentada (pose_cadeira_sentado.json) com estes dados, sem depender do esqueleto do Blender.
// Saída: tools/barbearia/dados/avatar_jogador.json + avatar_jogador.bin
using UnityEngine; using System.Linq; using System.Text; using System.IO; using System.Collections.Generic; using System.Globalization;
public static class Script {
  static readonly string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/barbearia/dados/";
  public static string Run() {
    var ci = CultureInfo.InvariantCulture;
    var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).FirstOrDefault(a => a.Raiz != null && a.Raiz.root.name == "Jogador");
    if (av == null) return "sem avatar do jogador";
    var raiz = av.Raiz; var mont = av.Montado;
    var ts = raiz.GetComponentsInChildren<Transform>(true).ToList();
    var idx = new Dictionary<Transform, int>(); for (int i = 0; i < ts.Count; i++) idx[ts[i]] = i;
    var an = av.AnimatorVisivel;
    var repLocal = new Dictionary<string, Quaternion>();
    if (an != null && an.avatar != null) foreach (var b in an.avatar.humanDescription.skeleton) repLocal[b.name] = b.rotation;
    var bin = new MemoryStream(); var w = new BinaryWriter(bin);
    var sb = new StringBuilder("{\"ossos\":[");
    var w2r = raiz.worldToLocalMatrix;
    for (int i = 0; i < ts.Count; i++) {
      var t = ts[i]; int pai = t == raiz ? -1 : (idx.TryGetValue(t.parent, out var p) ? p : -1);
      // local de REPOUSO: humanDescription quando houver; senão o local atual (ossos *Bind/torção/extras não são animados)
      var lr = repLocal.TryGetValue(t.name, out var q) ? q : t.localRotation;
      var lp = t.localPosition; var ls = t.localScale; var lra = t.localRotation;
      if (i > 0) sb.Append(',');
      sb.Append($"{{\"n\":\"{t.name}\",\"p\":{pai},\"lp\":[{lp.x.ToString("R",ci)},{lp.y.ToString("R",ci)},{lp.z.ToString("R",ci)}],\"lr\":[{lr.x.ToString("R",ci)},{lr.y.ToString("R",ci)},{lr.z.ToString("R",ci)},{lr.w.ToString("R",ci)}],\"la\":[{lra.x.ToString("R",ci)},{lra.y.ToString("R",ci)},{lra.z.ToString("R",ci)},{lra.w.ToString("R",ci)}],\"ls\":[{ls.x.ToString("R",ci)},{ls.y.ToString("R",ci)},{ls.z.ToString("R",ci)}],\"h\":{(repLocal.ContainsKey(t.name) ? 1 : 0)}}}");
    }
    sb.Append("],\"malhas\":[");
    // repouso da PoseCalculadaGenies (MedirRepouso): rotação de ligação de cada osso no espaço da raiz
    var repouso = new Dictionary<Transform, Quaternion>(); var inv = Quaternion.Inverse(raiz.rotation);
    int nm = 0; string relat = "";
    foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
      var m = smr.sharedMesh; if (m == null) continue;
      var bp = m.bindposes; var ossos = smr.bones; var smrRaiz = inv * smr.transform.rotation;
      for (int i = 0; i < ossos.Length && i < bp.Length; i++) if (ossos[i] != null && !repouso.ContainsKey(ossos[i])) repouso[ossos[i]] = smrRaiz * bp[i].inverse.rotation;
      if (!smr.enabled || !smr.gameObject.activeInHierarchy) continue;
      if (!m.isReadable) { relat += " [não legível " + m.name + "]"; continue; }
      var vs = m.vertices; var tri = m.triangles; var bw = m.boneWeights;
      string papel = mont != null && mont.papeis.TryGetValue(smr, out var pp) ? pp : "?";
      var mat = smr.sharedMaterial; Color cor = Color.gray;
      if (mat != null) { if (mat.HasProperty("_BaseColor")) cor = mat.GetColor("_BaseColor"); else if (mat.HasProperty("_Color")) cor = mat.color; }
      var tex = mat != null && mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : (mat != null ? mat.mainTexture : null);
      var s2r = w2r * smr.transform.localToWorldMatrix;
      if (nm++ > 0) sb.Append(',');
      sb.Append($"{{\"n\":\"{smr.name}\",\"papel\":\"{papel}\",\"mat\":\"{(mat != null ? mat.name : "")}\",\"tex\":\"{(tex != null ? tex.name : "")}\",\"cor\":[{cor.r.ToString("R",ci)},{cor.g.ToString("R",ci)},{cor.b.ToString("R",ci)}],\"nv\":{vs.Length},\"nt\":{tri.Length},\"ossos\":[{string.Join(",", ossos.Select(o => o != null && idx.ContainsKey(o) ? idx[o] : -1))}],\"off\":{bin.Position},\"s2r\":[{string.Join(",", Enumerable.Range(0, 16).Select(k => s2r[k % 4, k / 4].ToString("R",ci)))}],\"bind\":[{string.Join(",", bp.SelectMany(b => Enumerable.Range(0, 16).Select(k => b[k % 4, k / 4].ToString("R",ci))))}]}}");
      foreach (var v in vs) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
      foreach (var i in tri) w.Write(i);
      foreach (var b in bw) { w.Write(b.boneIndex0); w.Write(b.boneIndex1); w.Write(b.boneIndex2); w.Write(b.boneIndex3); w.Write(b.weight0); w.Write(b.weight1); w.Write(b.weight2); w.Write(b.weight3); }
      // UV (para as texturas no Blender)
      var uv = m.uv; bool temUv = uv != null && uv.Length == vs.Length; w.Write(temUv ? 1 : 0);
      if (temUv) foreach (var u in uv) { w.Write(u.x); w.Write(u.y); }
    }
    sb.Append("],\"repouso\":{");
    sb.Append(string.Join(",", repouso.Where(kv => idx.ContainsKey(kv.Key)).Select(kv => $"\"{idx[kv.Key]}\":[{kv.Value.x.ToString("R",ci)},{kv.Value.y.ToString("R",ci)},{kv.Value.z.ToString("R",ci)},{kv.Value.w.ToString("R",ci)}]")));
    var pecas = mont != null ? string.Join(",", mont.pecas.Select(x => "\"" + x + "\"")) : "";
    var nomes = mont != null ? string.Join(",", mont.pecas.Select(x => { var e = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia.Entrada(x); return "\"" + (e != null ? e.categoria + ":" + e.nome : x).Replace("\"", "'") + "\""; })) : "";
    sb.Append($"}},\"pecas\":[{pecas}],\"nomes\":[{nomes}],\"tamanho\":\"{(mont != null ? mont.tamanho : "")}\",\"masculino\":{(mont != null && mont.Masculino ? 1 : 0)}}}");
    Directory.CreateDirectory(PASTA);
    File.WriteAllText(PASTA + "avatar_jogador.json", sb.ToString());
    File.WriteAllBytes(PASTA + "avatar_jogador.bin", bin.ToArray());
    return $"ossos {ts.Count} | malhas {nm} | bin {bin.Length / 1e6:0.0} MB | repouso {repouso.Count}{relat} | peças: {nomes}";
  }
}
