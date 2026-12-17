// R1 (20/10/2026): SÓ LEITURA — varredura a cada 0,25 m de toda a pista e calçada nova da Laje Nova:
// acha a superfície (colisor LN_R1_Q*) e procura qualquer colisor acima dela (pista até 4,5 m; calçada até 2,3 m). Faixa de serviço: poste/árvore permitido.
using UnityEngine; using UnityEditor; using System.IO; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var R = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R1/saida/"; Physics.SyncTransforms();
  float[] xz; int[] tp; int n;
  using (var b = new BinaryReader(File.OpenRead(R + "unity/varredura_pts.bin"))) { n = b.ReadInt32(); xz = new float[n * 2]; for (int i = 0; i < n * 2; i++) xz[i] = b.ReadSingle(); tp = new int[n]; for (int i = 0; i < n; i++) tp[i] = b.ReadInt32(); }
  int sem = 0; var obst = new Dictionary<string, int[]>(); var exemplos = new Dictionary<string, Vector3>(); var semPts = new StringBuilder();
  var hits = new RaycastHit[32];
  for (int i = 0; i < n; i++) {
    float x = xz[2 * i], z = xz[2 * i + 1];
    int k = Physics.RaycastNonAlloc(new Vector3(x, 80, z), Vector3.down, hits, 200, ~0, QueryTriggerInteraction.Ignore);
    float ys = float.NegativeInfinity;
    for (int j = 0; j < k; j++) { var c = hits[j].collider; if (c.transform.name.StartsWith("LN_R1_Q") && hits[j].point.y > ys) ys = hits[j].point.y; }
    if (float.IsNegativeInfinity(ys)) { sem++; if (sem < 200) semPts.Append($"{x:F2};{z:F2}\n"); continue; }
    float alt = tp[i] == 0 ? 4.5f : 2.1f; var o = new Vector3(x, ys + 0.06f, z);
    int m = Physics.RaycastNonAlloc(o, Vector3.up, hits, alt, ~0, QueryTriggerInteraction.Ignore);
    for (int j = 0; j < m; j++) { var c = hits[j].collider; if (c.transform.name.StartsWith("LN_R1_Q")) continue;
      var t = c.transform; string nome = t.name; while (t.parent && t.parent.name != "Bairro_LajeNova" && t.parent.name != "CasasNovas" && t.parent.name != "RE_Postes" && t.parent.name != "MalhaViaria" && t.parent.parent != null && t.parent.parent.name != "CasasNovas") { t = t.parent; nome = t.name; }
      bool poste = nome.Contains("Poste") || nome.Contains("Arvore");
      if (tp[i] == 1 && poste) continue;
      if (!obst.ContainsKey(nome)) { obst[nome] = new int[3]; exemplos[nome] = hits[j].point; } obst[nome][tp[i]]++; }
  }
  var sb = new StringBuilder($"pontos {n}; sem superfície nova (buraco/fora): {sem}\nobjeto\tpista\tservico\tlivre\texemplo\n");
  foreach (var kv in obst.OrderByDescending(k => k.Value.Sum())) sb.Append($"{kv.Key}\t{kv.Value[0]}\t{kv.Value[1]}\t{kv.Value[2]}\t{exemplos[kv.Key]}\n");
  File.WriteAllText(R + "varredura.txt", sb.ToString()); File.WriteAllText(R + "varredura_sem_superficie.txt", semPts.ToString());
  return $"pontos {n} sem_superficie {sem} objetos_sobre {obst.Count}";
} }
