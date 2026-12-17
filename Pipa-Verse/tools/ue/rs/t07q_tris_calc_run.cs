// 29/10 T07 desempenho: SÓ LEITURA (edição) — triângulos que a câmera do jogo desenha num ponto: frustum + nível de LOD calculado
// igual ao Unity (altura relativa na tela x lodBias 2 do jogo). Soma casas novas e cidade inteira. print40;578;3;126;584;2;30|vila;-60;3;-36;-60;2;0|laje;20;3;294;20;2;330|praca_alto;540;55;40;600;0;40 = nome;px;py;pz;tx;ty;tz|...
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  static long T(Renderer r) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) return 0; long t = 0; var m = mf.sharedMesh; for (int s = 0; s < m.subMeshCount; s++) t += m.GetIndexCount(s) / 3; return t; }
  public static string Run() {
    var I = System.Globalization.CultureInfo.InvariantCulture; var sb = new StringBuilder();
    var main = Camera.main; float fov = 60f, far = main ? main.farClipPlane : 1000f, bias = 2f; float asp = 16f / 9f;
    var raiz = GameObject.Find("ReeloCityBairros"); var casasT = GameObject.Find("ReeloCityBairros/CasasNovas").transform;
    var lgs = raiz.GetComponentsInChildren<LODGroup>(false); var emLod = new HashSet<Renderer>(); foreach (var lg in lgs) foreach (var l in lg.GetLODs()) foreach (var r in l.renderers) if (r) emLod.Add(r);
    var soltos = raiz.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.enabled && !emLod.Contains(r)).ToArray();
    foreach (var v in "print40;578;3;126;584;2;30|vila;-60;3;-36;-60;2;0|laje;20;3;294;20;2;330|praca_alto;540;55;40;600;0;40".Split('|')) { var a = v.Split(';'); var pos = new Vector3(float.Parse(a[1], I), float.Parse(a[2], I), float.Parse(a[3], I)); var alvo = new Vector3(float.Parse(a[4], I), float.Parse(a[5], I), float.Parse(a[6], I));
      var m = Matrix4x4.Perspective(fov, asp, 0.2f, far) * Matrix4x4.TRS(pos, Quaternion.LookRotation(alvo - pos), new Vector3(1, 1, -1)).inverse; var planos = GeometryUtility.CalculateFrustumPlanes(m);
      long cid = 0, cas = 0; int nr = 0; var grp = new Dictionary<string, long>(); System.Action<Renderer, long> G = (rr, tt) => { var p = rr.transform; var lst = new List<string>(); while (p && p != raiz.transform) { lst.Add(p.name); p = p.parent; } lst.Reverse(); var key = string.Join("/", lst.Take(2)); key = System.Text.RegularExpressions.Regex.Replace(key, @"[_\d]+$", ""); grp[key] = grp.TryGetValue(key, out var x) ? x + tt : tt; }; float k = 2f * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
      foreach (var lg in lgs) { if (!lg.enabled) continue; var L = lg.GetLODs(); if (L.Length == 0) continue;
        var c = lg.transform.TransformPoint(lg.localReferencePoint); var esc = lg.transform.lossyScale; float tam = lg.size * Mathf.Max(Mathf.Abs(esc.x), Mathf.Max(Mathf.Abs(esc.y), Mathf.Abs(esc.z)));
        float d = Vector3.Distance(pos, c); float h = tam / (Mathf.Max(d, 0.01f) * k) * bias; int nivel = -1; for (int i = 0; i < L.Length; i++) if (h >= L[i].screenRelativeTransitionHeight) { nivel = i; break; }
        if (nivel < 0) continue; bool casa = lg.transform.IsChildOf(casasT);
        foreach (var r in L[nivel].renderers) { if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue; if (!GeometryUtility.TestPlanesAABB(planos, r.bounds)) continue; long t = T(r); cid += t; nr++; G(r, t); if (casa) cas += t; } }
      foreach (var r in soltos) { if (!GeometryUtility.TestPlanesAABB(planos, r.bounds)) continue; long t = T(r); cid += t; nr++; G(r, t); if (r.transform.IsChildOf(casasT)) cas += t; }
      sb.AppendLine($"{a[0]}: tris_desenhados_cidade={cid:N0} casas_novas={cas:N0} renderers={nr} :: " + string.Join(", ", grp.OrderByDescending(x => x.Value).Take(10).Select(x => x.Key + "=" + (x.Value / 1000) + "k"))); }
    var outp = "D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/t07/tris_calc_depois_t07q.txt"; System.IO.File.WriteAllText(outp, sb.ToString()); return sb.ToString().Replace("\n", " | ");
  }
}
