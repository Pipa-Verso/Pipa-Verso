// 04/11/2026: o que a câmera principal desenha de fato (frustum + regra do LODGroup), por raiz da cena, tamanho e distância
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var cam = Camera.main; var pl = GeometryUtility.CalculateFrustumPlanes(cam); var o = cam.transform.position;
  float k = 1f / (2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)); float bias = QualitySettings.lodBias;
  var lodDe = new Dictionary<Renderer,(LODGroup g, int nivel)>();
  foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) { var lods = g.GetLODs(); for (int i = 0; i < lods.Length; i++) foreach (var r in lods[i].renderers) if (r != null) lodDe[r] = (g, i); }
  var porRaiz = new Dictionary<string,int>(); var porNome = new Dictionary<string,int>();
  int vis = 0, tot = 0, semLod = 0; long tris = 0; int[] faixaDist = new int[6]; int[] faixaTam = new int[5]; float[] lim = {25,60,120,250,500,9999}; float[] limT = {0.5f,1.5f,4f,12f,9999};
  var trisRaiz = new Dictionary<string,long>();
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    if (!r.enabled || !r.gameObject.activeInHierarchy || r.forceRenderingOff) continue; if ((cam.cullingMask & (1 << r.gameObject.layer)) == 0) continue; tot++;
    var b = r.bounds; float dist = Vector3.Distance(o, b.center);
    float lcd = cam.layerCullDistances[r.gameObject.layer]; if (lcd > 0 && dist > lcd) continue; if (dist > cam.farClipPlane + b.extents.magnitude) continue;
    if (!GeometryUtility.TestPlanesAABB(pl, b)) continue;
    if (lodDe.TryGetValue(r, out var lg)) { var g = lg.g; var lods = g.GetLODs(); float tam = g.size * Mathf.Max(Mathf.Abs(g.transform.lossyScale.x), Mathf.Abs(g.transform.lossyScale.y), Mathf.Abs(g.transform.lossyScale.z));
      float dG = Vector3.Distance(o, g.transform.TransformPoint(g.localReferencePoint)); float rel = tam / Mathf.Max(dG, 0.01f) * k * bias;
      int atual = lods.Length; for (int i = 0; i < lods.Length; i++) if (rel >= lods[i].screenRelativeTransitionHeight) { atual = i; break; }
      if (atual != lg.nivel) continue; } else semLod++;
    vis++; var mf = r.GetComponent<MeshFilter>(); long t = mf != null && mf.sharedMesh != null ? (long)mf.sharedMesh.triangles.Length / 3 : 0; tris += t;
    var root = r.transform.root.name; var sub = r.transform.root.childCount > 0 && r.transform.parent != null ? r.transform.root.name + "/" + PrimeiroFilho(r.transform) : root;
    porRaiz[sub] = porRaiz.TryGetValue(sub, out var c) ? c + 1 : 1; trisRaiz[sub] = (trisRaiz.TryGetValue(sub, out var tt) ? tt : 0) + t;
    string nb = System.Text.RegularExpressions.Regex.Replace(r.name, @"[_\.\s]?\d+.*$", ""); porNome[nb] = porNome.TryGetValue(nb, out var cn) ? cn + 1 : 1;
    for (int i = 0; i < 6; i++) if (dist < lim[i]) { faixaDist[i]++; break; }
    float s = b.size.magnitude; for (int i = 0; i < 5; i++) if (s < limT[i]) { faixaTam[i]++; break; }
  }
  var sb = new StringBuilder();
  sb.AppendLine($"câmera {o} fov {cam.fieldOfView:F0} far {cam.farClipPlane} lodBias {bias}: MeshRenderers ativos na máscara {tot}, DESENHADOS {vis} (sem LOD {semLod}), triângulos {tris/1000} mil");
  sb.AppendLine("distância <25/60/120/250/500/+: " + string.Join(" / ", faixaDist));
  sb.AppendLine("tamanho (diagonal) <0,5/1,5/4/12/+ m: " + string.Join(" / ", faixaTam));
  sb.AppendLine("por grupo (renderers | mil tris):"); foreach (var kv in porRaiz.OrderByDescending(x=>x.Value).Take(25)) sb.AppendLine($"  {kv.Value,6} | {trisRaiz[kv.Key]/1000,6} | {kv.Key}");
  sb.AppendLine("por nome:"); foreach (var kv in porNome.OrderByDescending(x=>x.Value).Take(30)) sb.Append($"{kv.Key}={kv.Value}; ");
  return sb.ToString();
}
static string PrimeiroFilho(Transform t) { while (t.parent != null && t.parent.parent != null) t = t.parent; return t.name; }
}
