// 25/11/2026 (P04 TORNOZELO_JOGADOR): tornozelo do JOGADOR nos clipes de empinar, mesma medida do censo (canela × pé − neutro do repouso do Avatar).
// medir x Digo|Vendedora = "medir <tag>" | "foto <tag> <clipe> <t> <antes|depois>" | "limpar".
//  medir: no avatar VISÍVEL do jogador (AvatarJogador), cada quadro (30/s) de pipa_parado, puxar_linha e andar (Resources/AnimacoesJogadorGenies) é
//         amostrado e medido por pé: tornozelo, joelho, quadril e o fundo do calçado (vértice mais baixo dos ossos Foot/Toe, em relação à raiz).
//         Se o PesNoChao do jogador tiver LimitarTornozelos (patch em vigor), chama e mede de novo ("depois"). CSV: medidas/tzj_<tag>.csv.
//  foto:  cópia CONGELADA do avatar (Animator desligado depois de amostrar o quadro), longe do jogo; "depois" gira o pé com a mesma conta do patch;
//         câmera de lado na altura dos pés, HUD (Canvas) escondido; a foto é gravada no quadro seguinte. "limpar" apaga a cópia e devolve câmera/HUD.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization;
public static class Script { const string ARG = "medir x Digo|Vendedora";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p04_npcs/";
  static readonly CultureInfo CI = CultureInfo.InvariantCulture; static readonly string[] CLIPES = { "pipa_parado", "puxar_linha", "andar" };
  static Animator Visivel() { var j = PipaVerse.Jogador.Atual; if (j == null) return null; var av = j.GetComponentInChildren<PipaVerse.Avatares.AvatarJogador>(true); if (av == null) av = Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>(); return av != null ? av.AnimatorVisivel : null; }
  static float[] Neutro(Animator an) {
    var r = new[] { float.NaN, float.NaN }; if (an.avatar == null || !an.avatar.isHuman) return r;
    var sk = new Dictionary<string, SkeletonBone>(); foreach (var b in an.avatar.humanDescription.skeleton) sk[b.name] = b;
    Vector3 Rep(Transform t) { var c = new List<Transform>(); for (var x = t; x != null && x != an.transform; x = x.parent) c.Add(x); var m = Matrix4x4.identity;
      for (int i = c.Count - 1; i >= 0; i--) { var x = c[i]; m = sk.TryGetValue(x.name, out var b) ? m * Matrix4x4.TRS(b.position, b.rotation, b.scale) : m * Matrix4x4.TRS(x.localPosition, x.localRotation, x.localScale); } return m.GetColumn(3); }
    for (int k = 0; k < 2; k++) { var j = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg); var p = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); var d = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
      if (j && p && d) r[k] = Vector3.Angle(Rep(p) - Rep(j), Rep(d) - Rep(p)); }
    return r; }
  static float Ang(Animator an, HumanBodyBones a, HumanBodyBones b, HumanBodyBones c) { var A = an.GetBoneTransform(a); var B = an.GetBoneTransform(b); var C = an.GetBoneTransform(c); return A && B && C ? 180f - Vector3.Angle(A.position - B.position, C.position - B.position) : float.NaN; }
  static float Tz(Animator an, int k, float n) { var j = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg); var p = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); var d = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes); return j && p && d ? Vector3.Angle(p.position - j.position, d.position - p.position) - n : float.NaN; }
  static void Limitar(Animator an, float[] n) {   // a MESMA conta do patch (PesNoChao.LimitarTornozelos), para a cópia congelada da foto
    for (int k = 0; k < 2; k++) { if (float.IsNaN(n[k])) continue; var j = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg); var p = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot); var d = an.GetBoneTransform(k == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes); if (!j || !p || !d) continue;
      Vector3 c = p.position - j.position, pe = d.position - p.position; float rel = Vector3.Angle(c, pe) - n[k]; float alvo = rel > 19f ? 19f : rel < -34f ? -34f : rel; if (Mathf.Abs(alvo - rel) < 0.05f) continue;
      var e = Vector3.Cross(c, pe); if (e.sqrMagnitude < 1e-10f) continue; p.rotation = Quaternion.FromToRotation(pe, Quaternion.AngleAxis(alvo - rel, e.normalized) * pe) * p.rotation; } }
  static Mesh bake;
  static float FundoCalcado(Animator an) { if (bake == null) bake = new Mesh(); float menor = float.PositiveInfinity;
    foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) { if (!r.enabled || r.sharedMesh == null) continue; BoneWeight[] bw = null; try { bw = r.sharedMesh.boneWeights; } catch { } var bs = r.bones; if (bw == null || bs == null) continue;
      var eh = bs.Select(b => b != null && (b.name.Contains("Foot") || b.name.Contains("Toe"))).ToArray(); if (!eh.Any(x => x)) continue;
      r.BakeMesh(bake, true); var mt = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var vs = bake.vertices;
      for (int i = 0; i < vs.Length && i < bw.Length; i++) if (bw[i].boneIndex0 < eh.Length && eh[bw[i].boneIndex0]) menor = Mathf.Min(menor, mt.MultiplyPoint3x4(vs[i]).y); }
    return menor - an.transform.position.y; }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(' ');
    if (a[0] == "limpar") { var c = GameObject.Find("P04_TZJ_copia"); if (c) Object.Destroy(c); var cam = Camera.main; if (cam && SessionState.GetString("p04_tzj_cam", "") != "") { var v = SessionState.GetString("p04_tzj_cam", "").Split(';').Select(x => float.Parse(x, CI)).ToArray(); cam.transform.SetPositionAndRotation(new Vector3(v[0], v[1], v[2]), new Quaternion(v[3], v[4], v[5], v[6])); var cm = cam.GetComponent<MonoBehaviour>(); SessionState.EraseString("p04_tzj_cam"); }
      foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (SessionState.GetBool("p04_tzj_hud_" + cv.GetInstanceID(), false)) { cv.enabled = true; SessionState.EraseBool("p04_tzj_hud_" + cv.GetInstanceID()); }
      return "limpo"; }
    var an = Visivel(); if (an == null) return "sem o avatar visível do jogador";
    var neutro = Neutro(an); var clipes = Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies").Where(c => CLIPES.Contains(c.name)).ToDictionary(c => c.name);
    if (a[0] == "medir") {
      // 25/11 (P04 FIX4): o PesNoChao do AVATAR VISÍVEL (o do motor, sem humanoide, não limita nada — a medida das 16:30 chamou esse)
      var avj = Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>(); var pes = avj != null && avj.Raiz != null ? avj.Raiz.GetComponent<PipaVerse.PesNoChao>() : null; if (pes == null) pes = an.GetComponentInParent<PipaVerse.PesNoChao>(); var lim = pes != null ? pes.GetType().GetMethod("LimitarTornozelos") : null;
      var sb = new System.Text.StringBuilder("clipe;t;pe;tz_antes;tz_depois;joelho_antes;joelho_depois;quadril_antes;quadril_depois;fundo_antes;fundo_depois\n"); int n = 0;
      foreach (var nome in CLIPES) { if (!clipes.TryGetValue(nome, out var clip)) continue;
        for (float t = 0f; t <= clip.length + 1e-4f; t += 1f / 30f) { clip.SampleAnimation(an.gameObject, t);
          float[] tz0 = { Tz(an, 0, neutro[0]), Tz(an, 1, neutro[1]) }; float[] jo0 = { Ang(an, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot), Ang(an, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot) };
          float[] qu0 = { Ang(an, HumanBodyBones.Spine, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg), Ang(an, HumanBodyBones.Spine, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg) }; float f0 = FundoCalcado(an);
          if (lim != null) lim.Invoke(pes, null);
          float[] tz1 = { Tz(an, 0, neutro[0]), Tz(an, 1, neutro[1]) }; float[] jo1 = { Ang(an, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot), Ang(an, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot) };
          float[] qu1 = { Ang(an, HumanBodyBones.Spine, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg), Ang(an, HumanBodyBones.Spine, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg) }; float f1 = lim != null ? FundoCalcado(an) : f0;
          for (int k = 0; k < 2; k++) { sb.Append(nome).Append(';').Append(t.ToString("0.000", CI)).Append(';').Append(k == 0 ? "E" : "D").Append(';')
            .Append(string.Join(";", new[] { tz0[k], tz1[k], jo0[k], jo1[k], qu0[k], qu1[k], f0, f1 }.Select(x => x.ToString("0.00", CI)))).Append('\n'); n++; } } }
      System.IO.File.WriteAllText(PASTA + "tzj_" + a[1] + ".csv", sb.ToString());
      return $"medido {a[1]}: {n} linhas (pés×quadros), neutro E {neutro[0]:F1}° D {neutro[1]:F1}°, patch em vigor: {(lim != null ? "sim" : "não")}"; }
    if (a[0] == "foto") {
      string tag = a[1], nome = a[2]; float t = float.Parse(a[3], CI); bool depois = a[4] == "depois";
      var velho = GameObject.Find("P04_TZJ_copia"); if (velho) Object.Destroy(velho);
      var copia = Object.Instantiate(an.gameObject); copia.name = "P04_TZJ_copia"; copia.transform.position = an.transform.position + Vector3.up * 200f; copia.transform.rotation = Quaternion.identity;
      foreach (var mb in copia.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
      var ac = copia.GetComponent<Animator>(); clipes[nome].SampleAnimation(copia, t); ac.enabled = false; if (depois) Limitar(ac, Neutro(ac));
      var cam = Camera.main; if (!cam) return "sem câmera";
      if (SessionState.GetString("p04_tzj_cam", "") == "") { var p = cam.transform.position; var q = cam.transform.rotation; SessionState.SetString("p04_tzj_cam", string.Join(";", new[] { p.x, p.y, p.z, q.x, q.y, q.z, q.w }.Select(x => x.ToString("R", CI)))); }
      var pe = ac.GetBoneTransform(HumanBodyBones.LeftFoot).position; var lado = copia.transform.right;
      cam.transform.position = pe + lado * -0.9f + Vector3.up * 0.10f; cam.transform.LookAt(pe + copia.transform.forward * 0.05f);
      foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (cv.enabled) { cv.enabled = false; SessionState.SetBool("p04_tzj_hud_" + cv.GetInstanceID(), true); }
      string arq = FOTOS + $"tzj_{tag}_{nome}_{(depois ? "depois" : "antes")}.png"; ScreenCapture.CaptureScreenshot(arq);
      return $"foto pedida: {arq} (tornozelo E {Tz(ac, 0, Neutro(ac)[0]):F1}° D {Tz(ac, 1, Neutro(ac)[1]):F1}°)"; }
    return "modo desconhecido";
  }
}
