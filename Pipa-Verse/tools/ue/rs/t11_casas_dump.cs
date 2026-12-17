// T11 (20/10/2026) SÓ LEITURA: todas as casas de CasasNovas/LajeNova e LajeNova_mais (pivô, giro, caixa LOCAL das malhas, pé) +
// grade de terreno (0,5 m) da Laje Nova inteira (só Patamar/Chao/Asfalto/Calcada/MalhaViaria/Escada) -> T11/casas_ln.json, chao_ln.bin
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  static string Cam(Transform t) { string c = t.name; for (var p = t.parent; p; p = p.parent) c = p.name + "/" + c; return c; }
  public static string Run() {
    var D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T11/";
    var cn = GameObject.Find("ReeloCityBairros/CasasNovas").transform; var arr = new JArray();
    foreach (var g in new[] { "LajeNova", "LajeNova_mais" }) { var gt = cn.Find(g); if (!gt) continue;
      foreach (Transform t in gt) {
        var mn = Vector3.positiveInfinity; var mx = Vector3.negativeInfinity; float pe = float.MaxValue; var porta = Vector3.zero; int np = 0;
        foreach (var mf in t.GetComponentsInChildren<MeshFilter>()) { if (!mf.sharedMesh) continue; var b = mf.sharedMesh.bounds;
          for (int i = 0; i < 8; i++) { var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            var w = mf.transform.TransformPoint(c); var l = t.InverseTransformPoint(w); mn = Vector3.Min(mn, l); mx = Vector3.Max(mx, l); pe = Mathf.Min(pe, w.y); } }
        if (float.IsInfinity(mn.x)) continue;
        arr.Add(new JObject { ["raiz"] = Cam(t), ["pos"] = new JArray(t.position.x, t.position.y, t.position.z), ["rotY"] = t.eulerAngles.y, ["rotX"] = t.eulerAngles.x, ["rotZ"] = t.eulerAngles.z,
          ["esc"] = new JArray(t.lossyScale.x, t.lossyScale.y, t.lossyScale.z), ["lmin"] = new JArray(mn.x, mn.y, mn.z), ["lmax"] = new JArray(mx.x, mx.y, mx.z), ["pe"] = pe });
      } }
    System.IO.File.WriteAllText(D + "casas_ln.json", arr.ToString(Newtonsoft.Json.Formatting.None));
    float x0 = -205, x1 = 185, z0 = 185, z1 = 465, st = 0.5f; int nx = (int)((x1 - x0) / st) + 1, nz = (int)((z1 - z0) / st) + 1;
    using (var bw = new System.IO.BinaryWriter(System.IO.File.Create(D + "chao_ln.bin"))) {
      bw.Write(x0); bw.Write(z0); bw.Write(st); bw.Write(nx); bw.Write(nz);
      var hits = new RaycastHit[16];
      for (int iz = 0; iz < nz; iz++) for (int ix = 0; ix < nx; ix++) {
        float x = x0 + ix * st, z = z0 + iz * st; float y = float.NaN; byte tp = 0;
        int n = Physics.RaycastNonAlloc(new Vector3(x, 80, z), Vector3.down, hits, 160, ~0, QueryTriggerInteraction.Ignore);
        float best = 1e9f;
        for (int k = 0; k < n; k++) { var h = hits[k]; if (h.distance >= best) continue; var nm = h.collider.name; var pn = h.collider.transform.parent ? h.collider.transform.parent.name : "";
          byte tt = nm.Contains("Asfalto") ? (byte)1 : nm.Contains("Calcada") ? (byte)2 : nm.Contains("Patamar") ? (byte)3 : nm.Contains("Chao") ? (byte)4 : (nm.Contains("Escada") || nm.Contains("Rampa") || nm.Contains("Ponte") || nm.Contains("Passarela")) && pn == "Bairro_LajeNova" ? (byte)5 : pn == "MalhaViaria" ? (byte)2 : (byte)0;
          if (tt == 0) continue; best = h.distance; y = h.point.y; tp = tt; }
        bw.Write(y); bw.Write(tp); }
    }
    return $"casas {arr.Count}, grade {nx}x{nz}";
  }
}
