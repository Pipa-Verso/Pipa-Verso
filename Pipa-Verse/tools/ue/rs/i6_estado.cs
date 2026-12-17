// 11/11/2026 (agente item 6): estado da campanha e do Cap. 1 no Play (missão/passo, molecada, interativos, mandado/cão).
using UnityEngine; using System.Reflection; using System.Text;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  const BindingFlags B = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo | menu " + PipaVerse.Demo.TelaAbertura.MenuAberto;
  var T = typeof(PipaVerse.Jogo);
  var est = T.GetField("estado", B)?.GetValue(j) as PipaVerse.Demo.EstadoDemo;
  var mis = T.GetField("missao", B)?.GetValue(j) as PipaVerse.Demo.Missao;
  var jog = T.GetField("jogador", B)?.GetValue(j) as Component;
  var dlg = T.GetField("dialogo", B)?.GetValue(j) as PipaVerse.Demo.Dialogo;
  var sb = new StringBuilder();
  sb.Append($"t={Time.time:F1} semGravar={PipaVerse.Demo.EstadoDemo.SemGravar} ");
  if (est != null) { var c = est.campanha; sb.Append($"| campanha {c.capitulo}/{c.missao} passo {c.passo} concluídas [{string.Join(",", c.missoesConcluidas)}] prologo {c.prologoConcluido} "); }
  if (mis != null) sb.Append($"| montandoMundo {mis.MontandoMundo} crianças {mis.CriancasCriadas} ");
  if (jog != null) sb.Append($"| jogador {jog.transform.position} ");
  sb.Append($"| diálogo ativo {(dlg != null && dlg.Ativo)} ");
  int perto = 0; foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) if (p.name.StartsWith("Empinador_") && Vector3.Distance(p.transform.position, new Vector3(-24f, 6.03f, -24f)) < 40f) perto++;
  sb.Append($"| empinadores a 40 m da Pracinha {perto} ");
  foreach (var i in PipaVerse.Demo.Interativo.Todos) if (i != null && i.name.StartsWith("interativo_cap1_")) sb.Append($"| interativo {i.name} '{i.rotulo}' em {i.transform.position} ");
  sb.Append($"| Cachorro_Mandado {(GameObject.Find("Cachorro_Mandado") != null)} Mandado {(GameObject.Find("Mandado") != null)}");
  return sb.ToString(); } }
