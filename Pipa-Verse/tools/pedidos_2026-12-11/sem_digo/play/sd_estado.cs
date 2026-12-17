// 11/12/2026: no Play (sem gravar) — missão da história, marcadores, linhas do mapa, arco do Otávio, desafio do Digo
using System.Reflection; using System.Linq; using UnityEngine; using PipaVerse; using PipaVerse.Demo;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  EstadoDemo.SemGravar = true; var j = Object.FindFirstObjectByType<Jogo>(); if (j == null) return "sem Jogo";
  var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var T = typeof(Jogo);
  object G(string n) { var f = T.GetField(n, F); if (f != null) return f.GetValue(j); var p = T.GetProperty(n, F); return p?.GetValue(j); }
  var est = (EstadoDemo)G("estado"); var hist = (PipaVerse.Historia.MotorHistoria)G("historia");
  var marc = G("marcadoresMissao") as System.Collections.IList; int ativosHist = 0, total = 0; string ids = "";
  if (marc != null) foreach (var m in marc) { total++; var t = m.GetType(); bool at = (bool)t.GetField("ativo").GetValue(m); string tipo = (string)t.GetField("tipo").GetValue(m); string id = (string)t.GetField("id").GetValue(m); ids += id + (at ? "*" : "") + ","; if (tipo == "historia") ativosHist++; }
  var gps = G("gps"); var linhas = gps?.GetType().GetField("linhasMissoes")?.GetValue(gps) as System.Collections.Generic.List<string>;
  var podeDesafio = T.GetMethod("DigoLivreParaPraca", F);
  var letras = gps?.GetType().GetField("letras", F)?.GetValue(gps) as System.Collections.IDictionary; string marcasGps = ""; if (letras != null) foreach (var k in letras.Keys) marcasGps += k + ","; var fd = T.GetField("falarDigoTutorial", F)?.GetValue(j) as PipaVerse.Demo.Interativo;
  return $"gpsMarcas=[{marcasGps}] falarDigoTutorial={(fd != null ? fd.ativo.ToString() : "null")} intro={est.introConcluida} | tela={G("tela")} cena={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} | historia.TemMissao={hist?.TemMissao} carregado={hist?.Carregado} missao='{est.campanha.missao}' tutorialDigoAtivo={G("tutorialDigoAtivo")} emPrologo={G("emPrologo")} | marcadores={total} (historia na lista={ativosHist}) [{ids}] | linhasMapa=[{(linhas == null ? "?" : string.Join(" / ", linhas))}] | roda etapa={est.rodaVila?.etapa} tutFeito={est.rodaVila?.tutorialFeito} | {podeDesafio?.Name}={podeDesafio?.Invoke(j, null)}"; } }
