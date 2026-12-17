// o12c: confere as vagas escolhidas (só leitura): distância do contorno à conversão/ponta de faixa mais perta, altura acima do asfalto
using UnityEngine; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var tr = PipaVerse.TrafegoCidade.Instancia; var pov = GameObject.Find("PovoamentoCidade"); var sb = new StringBuilder(); int n = 0; float pior = 999f;
  foreach (Transform c in pov.transform) { var ce = c.GetComponent<PipaVerse.CarroEstacionado>(); if (ce == null || ce.precisaVaga) continue;
    if (!PipaVerse.CarroEstacionado.Limites(c, out var b)) continue; var q = new Vector2(b.center.x, b.center.z); float raio = Mathf.Max(b.extents.x, b.extents.z);
    float dm = 999f; foreach (var f in tr.conexoes) for (int i = 1; i < f.p.Length; i++) { var a = new Vector2(f.p[i-1].x, f.p[i-1].z); var ab = new Vector2(f.p[i].x, f.p[i].z) - a; float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)); dm = Mathf.Min(dm, (a + ab * t - q).magnitude); }
    foreach (var f in tr.faixas) { dm = Mathf.Min(dm, (new Vector2(f.p[0].x, f.p[0].z) - q).magnitude, (new Vector2(f.p[f.p.Length-1].x, f.p[f.p.Length-1].z) - q).magnitude); }
    float borda = dm - raio; pior = Mathf.Min(pior, borda); n++;
    sb.AppendLine($"{c.name} {ce.modelo} y={c.position.y:F2} centro→esquina {dm:F1} m (borda≥{borda:F1})"); }
  return $"{n} com vaga; pior borda→esquina {pior:F1} m\n" + sb; } }
