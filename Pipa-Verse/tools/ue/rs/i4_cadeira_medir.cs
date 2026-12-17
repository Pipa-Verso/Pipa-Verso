// 11/11/2026 agente item4: SÓ LEITURA. Cada morador com cadeira ("banquinho"): estado do ciclo, medida da cadeira, elevação,
// pés, e a malha do corpo (Genies visível, BakeMesh) contra a MALHA da cadeira: vértices dentro (voltas da malha acima do ponto)
// e folga mínima dos vértices sobre o assento. Também por região: coxas/bumbum (entre joelho e quadril) e canelas/pés.
using UnityEngine; using System.Text; using System.Collections.Generic; using System.Reflection;
public static class Script {
  static object F(object o, string n) { var f = o.GetType().GetField(n, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public); return f != null ? f.GetValue(o) : null; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var sb = new StringBuilder(); var pj = PipaVerse.Jogador.Atual != null ? PipaVerse.Jogador.Atual.Posicao : Vector3.zero;
    sb.AppendLine($"jogador {pj:F1} hora {PipaVerse.CicloDiaNoite.Hora:F1}");
    foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      PipaVerse.Objetos.ObjetoPreso cad = null; foreach (var p in m.props) if (p != null && p.prop == "banquinho") cad = p;
      if (cad == null) continue;
      var pes = m.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>();
      var ag = m.GetComponent<PipaVerse.AgendaNpc>();
      sb.AppendLine($"== {m.name} pos {m.transform.position:F2} ativo {m.gameObject.activeInHierarchy} dist {Vector3.Distance(m.transform.position, pj):F0} m | fase {F(m, "seatPhase") ?? "null"} anim {m.model?.Animacao} sentadoHa {F(m, "sentadoHa")} elevSuave {F(m, "elevSuave")} | agenda {(ag != null)} rotaPropria {m.rotaPropria}");
      sb.AppendLine($"   cadeira medidaNoVisual {cad.medidaNoVisual} raizVisual {(cad.raizVisual != null ? cad.raizVisual.name : "null")} fixa {cad.fixa} elevacao {cad.elevacao * 100f:F1} cm dentro {cad.malhaDentro} folgaMin {cad.folgaMin * 1000f:F1} mm bumbum {cad.folgaBumbum * 1000f:F1} mm | escala {cad.pivot?.localScale} pos {cad.pivot?.position:F3} ativa {cad.pivot != null && cad.pivot.gameObject.activeInHierarchy}");
      sb.AppendLine($"   pes {(pes != null)} elevacao {(pes != null ? pes.elevacao * 100f : 0f):F1} cm aplicada {(pes != null ? pes.ElevacaoAplicada * 100f : 0f):F1} suspenso {(pes != null && pes.suspenso)} | avatar {(av != null && av.Raiz != null ? av.Raiz.name : "null")}");
      if (av == null || av.Raiz == null || cad.pivot == null || cad.pivot.childCount == 0) continue;
      // triângulos da cadeira (mundo)
      var tris = new List<Vector3>(); double vol = 0;
      foreach (var mf in cad.pivot.GetComponentsInChildren<MeshFilter>()) { var mm = mf.sharedMesh; if (mm == null || !mm.isReadable) continue; var M = mf.transform.localToWorldMatrix; var vs = mm.vertices;
        for (int sm = 0; sm < mm.subMeshCount; sm++) { if (mm.GetTopology(sm) != MeshTopology.Triangles) continue; var tr = mm.GetTriangles(sm);
          for (int i = 0; i + 2 < tr.Length; i += 3) { var a = M.MultiplyPoint3x4(vs[tr[i]]); var b = M.MultiplyPoint3x4(vs[tr[i+1]]); var c = M.MultiplyPoint3x4(vs[tr[i+2]]); tris.Add(a); tris.Add(b); tris.Add(c); vol += Vector3.Dot(a - cad.pivot.position, Vector3.Cross(b - cad.pivot.position, c - cad.pivot.position)); } } }
      float sgnVol = vol < 0 ? -1f : 1f;
      var cb = new Bounds(cad.pivot.position, Vector3.zero); foreach (var t in tris) cb.Encapsulate(t);
      var an = av.AnimatorVisivel; Transform hips = an != null ? an.GetBoneTransform(HumanBodyBones.Hips) : null, jE = an != null ? an.GetBoneTransform(HumanBodyBones.LeftLowerLeg) : null;
      float yJoelho = jE != null ? jE.position.y : float.NaN;
      int dentroCoxa = 0, dentroPerna = 0, n = 0; float folga = float.PositiveInfinity, maisFundo = 0f; Vector3 pior = Vector3.zero;
      var malha = new Mesh();
      foreach (var smr in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) {
        if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
        smr.BakeMesh(malha, true); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
        foreach (var v0 in malha.vertices) { var v = M.MultiplyPoint3x4(v0);
          if (!cb.Contains(v)) continue; n++;
          float s = 0f, abaixo = float.NegativeInfinity, acima = float.PositiveInfinity;
          for (int t = 0; t < tris.Count; t += 3) { Vector3 a = tris[t], b = tris[t+1], c = tris[t+2];
            float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-12f) continue;
            float l1 = ((b.z - c.z) * (v.x - c.x) + (c.x - b.x) * (v.z - c.z)) / d, l2 = ((c.z - a.z) * (v.x - c.x) + (a.x - c.x) * (v.z - c.z)) / d, l3 = 1f - l1 - l2;
            if (l1 < 0f || l2 < 0f || l3 < 0f) continue;
            float yc = l1 * a.y + l2 * b.y + l3 * c.y; float ny = Vector3.Cross(b - a, c - a).y * sgnVol;
            if (yc > v.y) { s += Mathf.Sign(ny); if (yc < acima) acima = yc; } else if (ny > 0f && yc > abaixo) abaixo = yc; }
          if (Mathf.RoundToInt(s) > 0) { bool coxa = float.IsNaN(yJoelho) || v.y > yJoelho - 0.09f; if (coxa) dentroCoxa++; else dentroPerna++;
            float prof = acima - v.y; if (prof > maisFundo) { maisFundo = prof; pior = v; } }
          else if (!float.IsNegativeInfinity(abaixo) && v.y - abaixo < folga) folga = v.y - abaixo; } }
      Object.Destroy(malha);
      sb.AppendLine($"   MALHA: {n} vértices do corpo na caixa da cadeira | DENTRO coxa/bumbum {dentroCoxa}, canela/pé {dentroPerna} | mais fundo {maisFundo * 1000f:F0} mm em {pior:F3} | folga mín (fora) {folga * 1000f:F1} mm | quadril y {(hips != null ? hips.position.y : 0f):F3} joelho y {yJoelho:F3} chão {m.transform.position.y:F3} cadeira {cb.min.y:F3}..{cb.max.y:F3}");
    }
    return sb.ToString();
  }
}
