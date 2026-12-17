// [10/10/2026] Só leitura: dos carros parados sem causa da colisão, quantos estão no vermelho/amarelo, atrás de outro carro, ou nada.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
 public static string Run() { var tr = PipaVerse.TrafegoCidade.Instancia; int sem = 0, fila = 0, nada = 0; string ex = "";
  foreach (var m in tr.Motoristas.Where(x => x != null && x.isActiveAndEnabled && x.v < 0.2f)) {
   float regras = (float)m.GetType().GetMethod("Regras", BF).Invoke(m, new object[] { 20f });
   bool atras = tr.Motoristas.Any(o => o != null && o != m && Vector3.Dot(o.pos - m.pos, m.frenteV) > 0 && Vector3.Dot(o.pos - m.pos, m.frenteV) < 14 && Mathf.Abs(Vector3.Dot(o.pos - m.pos, m.direitaV)) < 2f);
   if (regras < 1f) sem++; else if (atras) fila++; else { nada++; if (ex.Length < 300) ex += $"{m.name} {m.pos}; "; } }
  return $"vermelho/PARE {sem}, fila {fila}, sem motivo {nada} :: {ex}"; } }
