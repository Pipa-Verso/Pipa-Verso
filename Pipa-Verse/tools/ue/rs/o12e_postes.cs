// o12e: lista renderers com EN_Aco_Galvanizado perto do jogador (nome, centro, tamanho)
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var j = PipaVerse.Jogador.Atual; var sb = new StringBuilder("jog " + j.Posicao + "\n");
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.sharedMaterials.Any(m => m && m.name.StartsWith("EN_Aco_Galvanizado"))).OrderBy(r => (r.bounds.center - j.Posicao).sqrMagnitude).Take(8))
    sb.AppendLine($"{r.transform.parent?.name}/{r.name} c={r.bounds.center:F0} s={r.bounds.size:F1} mats={r.sharedMaterials.Length}");
  return sb.ToString(); } }
