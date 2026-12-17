// [10/10/2026] Só leitura: pares barrados (Bate) — ângulo entre os dois, quem está na frente de quem, tipo do trecho de cada.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Text; using System.Collections.Generic;
public static class Script { const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
 static object F(object o, string n) => o.GetType().GetField(n, BF)?.GetValue(o);
 static string T(PipaVerse.Motorista m) { var a = m.Atual; return a == null ? "-" : (a.conexao ? "conv:" + a.tipo : a.classe) + "#" + a.id; }
 public static string Run() { var tr = PipaVerse.TrafegoCidade.Instancia; var sb = new StringBuilder(); var tipos = new Dictionary<string,int>();
  foreach (var m in tr.Motoristas.Where(x => x != null && x.isActiveAndEnabled && x.v < 0.2f)) {
   var b = F(m, "barrado") as PipaVerse.Motorista; if (b == null) continue;
   var d = b.pos - m.pos; d.y = 0; float ang = Vector3.Angle(m.frenteV, b.frenteV); float fr = Vector3.Dot(d, m.frenteV), la = Vector3.Dot(d, m.direitaV);
   string k = $"{(ang < 30 ? "mesmo sentido" : ang > 150 ? "contramão" : "cruzando")} {(fr > 0 ? "outro à frente" : "outro atrás")}"; tipos[k] = tipos.TryGetValue(k, out var q) ? q + 1 : 1;
   if (sb.Length < 2500) sb.AppendLine($"{m.name}[{T(m)} parado {F(m,"parado"):0}] barrado por {b.name}[{T(b)} v{b.v:0.0} barradoPorMim={(F(b,"barrado") == (object)m)}] ang {ang:0} fr {fr:0.0} la {la:0.0} d {d.magnitude:0.0} @ {m.pos}");
  }
  return string.Join("; ", tipos.Select(x => x.Key + "=" + x.Value)) + "\n" + sb; } }
