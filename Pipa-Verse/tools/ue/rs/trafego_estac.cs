// [11/10/2026] Só leitura: carros de ModelosCenario (centro, tamanho) e as faixas que passam a < 8 m (id, lado, sentido, distância com sinal).
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder(); var tr = PipaVerse.TrafegoCidade.Instancia;
  foreach (Transform c in GameObject.Find("ModelosCenario").transform) { if (!c.name.StartsWith("carro_")) continue;
   var rs = c.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
   sb.AppendLine($"{c.name} centro {b.center} tam {b.size}");
   foreach (var f in tr.faixas) { float best = 99; Vector3 dir = Vector3.zero; float sgn = 0;
     for (int i = 1; i < f.p.Length; i++) { var a = f.p[i-1]; var ab = f.p[i] - a; ab.y = 0; if (ab.sqrMagnitude < 1e-6f) continue; float t = Mathf.Clamp01(Vector3.Dot(b.center - a, ab) / ab.sqrMagnitude); var d = b.center - (a + ab * t); d.y = 0; if (d.magnitude < best) { best = d.magnitude; dir = ab.normalized; sgn = Mathf.Sign(Vector3.Dot(d, new Vector3(dir.z, 0, -dir.x))); } }
     if (best < 8) sb.AppendLine($"   faixa {f.id} {f.classe} dir {dir.x:0.0},{dir.z:0.0} dist {best * sgn:0.00} (+ = à direita da faixa)"); }
  } return sb.ToString(); } }
