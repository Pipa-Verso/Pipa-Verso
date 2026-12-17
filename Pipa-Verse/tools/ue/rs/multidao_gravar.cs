// [08/10/2026] #7 multidão: em Play, grava a caminhada aprovada (AnimacoesJogadorGenies/andar, guinada média descontada como no
// AndarGenies) de cada avatar Genies de morador já carregado (uma ficha por variante), 24 quadros do ciclo, malha inteira (pele
// SMR + objetos presos nos ossos), no referencial do avatar (pés na origem, frente +Z). Saída: tools/multidao/dump/<ficha>.bin
// + <ficha>.json (materiais por submalha). Não mexe em nada da cena (a pose volta no quadro seguinte).
using UnityEngine; using UnityEngine.Animations; using UnityEngine.Playables; using System.Linq; using System.Collections.Generic; using System.IO; using System.Text;
public static class Script {
  const int F = 24; static readonly string Pasta = "D:/Pipa Verse/Pipa-Verse/tools/multidao/dump/";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var clip = Resources.Load<AnimationClip>("AnimacoesJogadorGenies/andar"); var feitos = new HashSet<string>(); var sb = new StringBuilder();
    foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)) {
      var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>(); if (av == null || !av.Pronto || av.AnimatorVisivel == null) continue;
      var slug = PipaVerse.Avatares.NpcsGenies.Slug(m.name); if (!feitos.Add(slug) || File.Exists(Pasta + slug + ".bin")) continue;
      try { sb.Append(Gravar(slug, av, clip) + "; "); } catch (System.Exception e) { sb.Append(slug + " ERRO " + e.Message + "; "); }
      if (feitos.Count >= 40) break; }
    return sb.ToString(); }

  static string Gravar(string slug, PipaVerse.Avatares.AvatarJogador av, AnimationClip clip) {
    var raiz = av.Raiz; var an = av.AnimatorVisivel;
    var smrs = raiz.GetComponentsInChildren<SkinnedMeshRenderer>(false).Where(s => s.sharedMesh && s.gameObject.activeInHierarchy).ToList();
    var mfs = raiz.GetComponentsInChildren<MeshFilter>(false).Where(f => f.sharedMesh && f.GetComponent<MeshRenderer>() is var r && r && f.sharedMesh.isReadable).ToList();
    // pose: caminhada no lugar
    var graph = PlayableGraph.Create("gravar_multidao"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
    var cp = AnimationClipPlayable.Create(graph, clip); cp.SetApplyFootIK(false); AnimationPlayableOutput.Create(graph, "a", an).SetSourcePlayable(cp);
    var hp = new HumanPoseHandler(an.avatar, an.transform); var pose = new HumanPose(); var p0 = new HumanPose(); hp.GetHumanPose(ref p0);
    // guinada média do clipe
    var soma = Vector3.zero; for (int i = 0; i < 8; i++) { cp.SetTime(clip.length * i / 8f); graph.Evaluate(0f); hp.GetHumanPose(ref pose); var f = pose.bodyRotation * Vector3.forward; f.y = 0; soma += f.normalized; }
    var corr = Quaternion.Inverse(Quaternion.LookRotation(soma.normalized, Vector3.up));
    var quadril = an.GetBoneTransform(HumanBodyBones.Hips);
    var Rinv = Quaternion.Inverse(Quaternion.Euler(0, raiz.eulerAngles.y, 0)); var O = raiz.position;
    // malha de referência (topologia) e quadros
    var bake = new Mesh(); int nv = 0; var uvs = new List<Vector2>(); var subs = new List<(int[] tri, string mat, int fonte, int sub)>(); var matsJ = new List<string>();
    var offs = new List<int>();
    foreach (var s in smrs) { offs.Add(nv); var sm = s.sharedMesh; var u = new List<Vector2>(); sm.GetUVs(0, u); if (u.Count != sm.vertexCount) u = Enumerable.Repeat(Vector2.zero, sm.vertexCount).ToList(); uvs.AddRange(u);
      for (int k = 0; k < sm.subMeshCount; k++) { var mat = k < s.sharedMaterials.Length ? s.sharedMaterials[k] : null; subs.Add((sm.GetTriangles(k).Select(x => x + nv).ToArray(), mat ? mat.name : "", smrs.IndexOf(s), k)); }
      nv += sm.vertexCount; }
    foreach (var f in mfs) { offs.Add(nv); var sm = f.sharedMesh; var u = new List<Vector2>(); sm.GetUVs(0, u); if (u.Count != sm.vertexCount) u = Enumerable.Repeat(Vector2.zero, sm.vertexCount).ToList(); uvs.AddRange(u);
      var mr = f.GetComponent<MeshRenderer>();
      for (int k = 0; k < sm.subMeshCount; k++) { var mat = k < mr.sharedMaterials.Length ? mr.sharedMaterials[k] : null; subs.Add((sm.GetTriangles(k).Select(x => x + nv).ToArray(), mat ? mat.name : "", 1000 + mfs.IndexOf(f), k)); }
      nv += sm.vertexCount; }
    var P = new Vector3[F][]; var N = new Vector3[F][];
    float quadrilY = 0f;
    for (int fr = 0; fr < F; fr++) {
      cp.SetTime(clip.length * fr / F); graph.Evaluate(0f); hp.GetHumanPose(ref pose);
      pose.bodyPosition = new Vector3(p0.bodyPosition.x, pose.bodyPosition.y, p0.bodyPosition.z); pose.bodyRotation = corr * pose.bodyRotation; hp.SetHumanPose(ref pose);
      if (fr == 0) quadrilY = quadril.position.y - O.y;
      var pa = new Vector3[nv]; var na = new Vector3[nv]; int o = 0;
      foreach (var s in smrs) { s.BakeMesh(bake, true); var v = bake.vertices; var n = bake.normals; var M = s.transform.localToWorldMatrix;
        // BakeMesh(useScale) devolve no espaço local do SMR já com a escala: só rotação+posição do transform
        var Mrt = Matrix4x4.TRS(s.transform.position, s.transform.rotation, Vector3.one);
        for (int i = 0; i < v.Length; i++) { pa[o + i] = Rinv * (Mrt.MultiplyPoint3x4(v[i]) - O); na[o + i] = Rinv * (s.transform.rotation * (i < n.Length ? n[i] : Vector3.up)); } o += v.Length; }
      foreach (var f in mfs) { var sm = f.sharedMesh; var v = sm.vertices; var n = sm.normals; var M = f.transform.localToWorldMatrix;
        for (int i = 0; i < v.Length; i++) { pa[o + i] = Rinv * (M.MultiplyPoint3x4(v[i]) - O); na[o + i] = Rinv * (M.MultiplyVector(i < n.Length ? n[i] : Vector3.up)).normalized; } o += v.Length; }
      P[fr] = pa; N[fr] = na; }
    graph.Destroy(); hp.Dispose(); Object.Destroy(bake);
    // pés na origem: menor y do quadro 0
    float ymin = P[0].Min(p => p.y);
    using (var w = new BinaryWriter(File.Create(Pasta + slug + ".bin"))) {
      w.Write(nv); w.Write(F); w.Write(clip.length); w.Write(quadrilY - ymin);
      foreach (var u in uvs) { w.Write(u.x); w.Write(u.y); }
      w.Write(subs.Count); foreach (var s in subs) { w.Write(s.tri.Length); foreach (var t in s.tri) w.Write(t); }
      for (int fr = 0; fr < F; fr++) for (int i = 0; i < nv; i++) { var p = P[fr][i]; p.y -= ymin; w.Write(p.x); w.Write(p.y); w.Write(p.z); var n = N[fr][i]; w.Write(n.x); w.Write(n.y); w.Write(n.z); } }
    var js = new StringBuilder("{\"ficha\":\"" + slug + "\",\"vertices\":" + nv + ",\"quadril\":" + (quadrilY - ymin).ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"submalhas\":[");
    js.Append(string.Join(",", subs.Select(s => $"{{\"mat\":\"{s.mat.Replace("\"", "")}\",\"fonte\":{s.fonte},\"sub\":{s.sub},\"tri\":{s.tri.Length / 3}}}"))); js.Append("]}");
    File.WriteAllText(Pasta + slug + ".json", js.ToString());
    return $"{slug} v{nv} sub{subs.Count} smr{smrs.Count} presos{mfs.Count} quadril {quadrilY - ymin:F2}"; } }
