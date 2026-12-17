// T1 só leitura: mapa PNG do chão (hit mais alto com y < 1 m) em x0..x1, z0..z1, passo S; cor por objeto|material, legenda em .txt
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() { Physics.SyncTransforms();
  float x0 = @X0@, x1 = @X1@, z0 = @Z0@, z1 = @Z1@, S = @S@; int W = Mathf.RoundToInt((x1 - x0) / S), H = Mathf.RoundToInt((z1 - z0) / S);
  var tex = new Texture2D(W, H, TextureFormat.RGB24, false); var cod = new Dictionary<string, Color>(); var cnt = new Dictionary<string, int>(); var rnd = new System.Random(7);
  for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) { float x = x0 + (i + 0.5f) * S, z = z0 + (j + 0.5f) * S; var hits = Physics.RaycastAll(new Vector3(x, 1.0f, z), Vector3.down, 3f);
      Color c = Color.black; if (hits.Length > 0) { var h = hits.OrderByDescending(q => q.point.y).First(); var mr = h.collider.GetComponent<MeshRenderer>(); var mc = h.collider as MeshCollider; string mat = "?";
        if (mr && mc && mc.sharedMesh && h.triangleIndex >= 0) { var m = mc.sharedMesh; int sub = 0; for (int q = 0; q < m.subMeshCount; q++) { var st = m.GetSubMesh(q); if (h.triangleIndex * 3 >= st.indexStart && h.triangleIndex * 3 < st.indexStart + st.indexCount) sub = q; } if (mr.sharedMaterials.Length > sub && mr.sharedMaterials[sub]) mat = mr.sharedMaterials[sub].name; }
        var k = h.collider.name + "|" + mat + "|" + h.point.y.ToString("F2"); if (!cod.ContainsKey(k)) cod[k] = new Color((float)rnd.NextDouble(), (float)rnd.NextDouble(), (float)rnd.NextDouble()); c = cod[k]; cnt[k] = cnt.TryGetValue(k, out var n) ? n + 1 : 1; }
      tex.SetPixel(i, j, c); }
  var d = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T1_calcada/@N@"; System.IO.File.WriteAllBytes(d + ".png", tex.EncodeToPNG());
  System.IO.File.WriteAllText(d + ".txt", string.Join("\n", cod.Select(kv => $"{(int)(kv.Value.r * 255)},{(int)(kv.Value.g * 255)},{(int)(kv.Value.b * 255)}\t{cnt[kv.Key]}\t{kv.Key}")));
  return "ok " + cod.Count; } }
