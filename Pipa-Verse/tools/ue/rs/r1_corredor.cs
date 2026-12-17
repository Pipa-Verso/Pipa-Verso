// R1: SÓ LEITURA — procura corredores estreitos (< 1,6 m entre paredes, a 1,2 m do piso) sobre a calçada/pista nova, e se há teto
using UnityEngine; using UnityEditor; using System.IO; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
  var R = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R1/saida/"; float[] xz; int[] tp; int n;
  using (var b = new BinaryReader(File.OpenRead(R + "unity/varredura_pts.bin"))) { n = b.ReadInt32(); xz = new float[n * 2]; for (int i = 0; i < n * 2; i++) xz[i] = b.ReadSingle(); tp = new int[n]; for (int i = 0; i < n; i++) tp[i] = b.ReadInt32(); }
  var sb = new StringBuilder(); int c = 0; var hits = new RaycastHit[32];
  var dirs = new[] { new Vector3(1, 0, 0), new Vector3(0, 0, 1), new Vector3(0.7071f, 0, 0.7071f), new Vector3(0.7071f, 0, -0.7071f) };
  for (int i = 0; i < n; i += 2) {
    float x = xz[2 * i], z = xz[2 * i + 1];
    if (!Physics.Raycast(new Vector3(x, 80, z), Vector3.down, out var h0, 200, ~0, QueryTriggerInteraction.Ignore)) continue;
    var o = h0.point + Vector3.up * 1.2f;
    foreach (var d in dirs) {
      bool a = Physics.Raycast(o, d, out var ha, 1.6f, ~0, QueryTriggerInteraction.Ignore), bb = Physics.Raycast(o, -d, out var hb, 1.6f, ~0, QueryTriggerInteraction.Ignore);
      if (a && bb && ha.distance + hb.distance < 1.6f) {
        bool teto = Physics.Raycast(o, Vector3.up, out var ht, 15f, ~0, QueryTriggerInteraction.Ignore);
        sb.Append($"{x:F2};{z:F2};{h0.point.y:F2};{ha.distance + hb.distance:F2};{ha.collider.name};{hb.collider.name};{(teto ? ht.collider.name + "@" + ht.distance.ToString("F1") : "-")}\n"); c++; break; } }
  }
  File.WriteAllText(R + "corredores.txt", sb.ToString()); return "corredores " + c;
} }
