// T15_anim_pipas (21/10): monta a pipa do jogador como ConsertoLaje (clássica fina), mede e APAGA na mesma chamada (não salva a cena)
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using PipaVerse;
public static class Script { public static string Run() {
  var l = new List<string>(); var ci = System.Globalization.CultureInfo.InvariantCulture;
  string M(Matrix4x4 m) => string.Join(",", Enumerable.Range(0, 16).Select(i => m[i % 4, i / 4].ToString("F5", ci)));
  var g = PipaRealista.Construir(Color.white, Color.white, false, null, 1f, PipaRealista.Modelo("classica", "fina"), new ImperfeicoesPipa(), null);
  try {
    g.transform.localScale = Vector3.one * 0.608f;
    var ponto = new Vector3(-25.25f, 5.78f, 51.45f);
    foreach (var r in g.GetComponentsInChildren<MeshFilter>(true))
      if (r.sharedMesh != null && r.transform != g.transform && r.GetComponent<Renderer>().bounds.min.y < g.transform.position.y - 0.4f) r.gameObject.SetActive(false);
    g.transform.SetPositionAndRotation(ponto, Quaternion.LookRotation(Vector3.up, Vector3.back));
    float menor = float.MaxValue; foreach (var r in g.GetComponentsInChildren<Renderer>()) menor = Mathf.Min(menor, r.bounds.min.y);
    g.transform.position += Vector3.up * (ponto.y + 0.003f - menor);
    l.Add("RAIZ " + M(g.transform.localToWorldMatrix));
    foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) l.Add((mf.gameObject.activeInHierarchy ? "  on " : "  off ") + mf.name + " mesh=" + mf.sharedMesh?.name + " L2W=" + M(mf.transform.localToWorldMatrix));
    // PontoNoPapel (mesma conta do JogoCapitulo2Resenha)
    var t = g.transform; bool tem = false; var b = new Bounds();
    foreach (var r in g.GetComponentsInChildren<Renderer>()) { var c = r.bounds.center; var e = r.bounds.extents;
      for (int i = 0; i < 8; i++) { var p = t.InverseTransformPoint(c + Vector3.Scale(e, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2f - 1))); if (!tem) { b = new Bounds(p, Vector3.zero); tem = true; } else b.Encapsulate(p); } }
    var loc = new Vector3(b.center.x - 0.22f * b.extents.x, b.center.y - 0.18f * b.extents.y, 0f);
    l.Add("RASGO_local " + loc.ToString("F4") + " mundo=" + t.TransformPoint(loc + new Vector3(0, 0, 0.002f)).ToString("F4") + " remendo_mundo=" + t.TransformPoint(loc + new Vector3(0, 0, 0.004f)).ToString("F4") + " boundsLocal=" + b.center.ToString("F4") + "/" + b.size.ToString("F4"));
    var wb = new Bounds(); tem = false; foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (!tem) { wb = r.bounds; tem = true; } else wb.Encapsulate(r.bounds); }
    l.Add("BOUNDS_mundo " + wb.center.ToString("F4") + "/" + wb.size.ToString("F4"));
  } finally { Object.DestroyImmediate(g); }
  return string.Join("\n", l); } }
