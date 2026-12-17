// R1: SÓ LEITURA — 15 cm para fora da borda de cada calçada nova: o que há embaixo? (vão = cai abaixo do esperado, grama da cidade ou nada)
using UnityEngine; using UnityEditor; using System.IO; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
  var R = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R1/saida/"; int n; float[] a;
  using (var b = new BinaryReader(File.OpenRead(R + "unity/bordas_pts.bin"))) { n = b.ReadInt32(); a = new float[n * 4]; for (int i = 0; i < n * 4; i++) a[i] = b.ReadSingle(); }
  var sb = new StringBuilder(); int vao = 0; var por = new Dictionary<string, int>();
  for (int i = 0; i < n; i++) {
    float x = a[4 * i], z = a[4 * i + 1], topo = a[4 * i + 2], T = a[4 * i + 3];
    float esperado = Mathf.Max(T, -0.05f);
    bool h = Physics.Raycast(new Vector3(x, 60f, z), Vector3.down, out var hit, 120, ~0, QueryTriggerInteraction.Ignore);
    string nome = h ? hit.collider.name : "NADA"; float y = h ? hit.point.y : -99;
    bool ruim = !h || nome.Contains("grama") || y < esperado - 0.12f;
    if (ruim) { vao++; por[nome] = por.TryGetValue(nome, out var c) ? c + 1 : 1; if (vao < 3000) sb.Append($"{x:F2};{z:F2};{topo:F2};{T:F2};{y:F2};{nome}\n"); }
  }
  File.WriteAllText(R + "vaos.txt", sb.ToString());
  var r = new StringBuilder($"pontos {n} vaos {vao} |"); foreach (var kv in por) r.Append($" {kv.Key}:{kv.Value}"); return r.ToString();
} }
