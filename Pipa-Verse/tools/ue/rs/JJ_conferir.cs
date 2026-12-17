// JJ (06/11/2026): conferência ao ganhar o controle — contagem de NPCs, animais, carros, lâmpadas, interface; arquivo JJ_conf_<rotulo>.txt
using System.Linq; using UnityEngine; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  const string M = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/JJ_entrada/medicoes/";
  var rot = System.IO.File.ReadAllText(M + "rotulo.txt").Trim();
  var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
  int N<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;
  var sb = new System.Text.StringBuilder();
  sb.Append("rotulo=" + rot + " t=" + Time.realtimeSinceStartup.ToString("F1"));
  sb.Append(" | Morador=" + N<PipaVerse.Morador>() + " MoradorInfo=" + N<PipaVerse.MoradorInfo>() + " NpcsGenies=" + PipaVerse.Avatares.NpcsGenies.Prontos + "/" + PipaVerse.Avatares.NpcsGenies.Total);
  sb.Append(" AvatarJogador=" + N<PipaVerse.Avatares.AvatarJogador>() + " Motorista=" + N<PipaVerse.Motorista>());
  sb.Append(" | CaoDeRua=" + N<PipaVerse.CaoDeRua>() + " CaoDoDono=" + N<PipaVerse.CaoDoDono>() + " caesLista=" + PipaVerse.AnimaisCidade.caes.Count + " pontosRua=" + PipaVerse.AnimaisCidade.pontosRua.Count + " Gato=" + N<PipaVerse.Gato>() + " Galinha=" + N<PipaVerse.Galinha>());
  var pov = GameObject.Find("PovoamentoCidade");
  int carrosPov = 0, carrosPovAtivos = 0; if (pov != null) foreach (Transform c in pov.transform) if (c.name.StartsWith("carro_")) { carrosPov++; if (c.gameObject.activeSelf) carrosPovAtivos++; }
  sb.Append(" | carrosPovoar=" + carrosPov + " (ativos " + carrosPovAtivos + ") VeiculoRodas=" + N<PipaVerse.VeiculoRodas>());
  var ciclo = Object.FindFirstObjectByType<PipaVerse.CicloDiaNoite>();
  if (ciclo != null) {
    var t = typeof(PipaVerse.CicloDiaNoite);
    var lamp = t.GetField("lampadas", bf).GetValue(ciclo) as System.Collections.Generic.List<Vector3>;
    var perto = t.GetField("lampadaPertoDeSala", bf).GetValue(ciclo) as System.Collections.Generic.List<bool>;
    var led = t.GetField("lampadaLed", bf).GetValue(ciclo) as System.Collections.Generic.List<bool>;
    double sl = 0; if (lamp != null) foreach (var v in lamp) sl += v.x * 1.3 + v.y * 1.7 + v.z * 1.1;
    sb.Append(" | lampadas=" + (lamp?.Count ?? -1) + " led=" + (led?.Count(x => x) ?? -1) + " pertoSala=" + (perto?.Count(x => x) ?? -1) + " somaLamp=" + sl.ToString("F3"));
  }
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  if (j != null) {
    var tj = typeof(PipaVerse.Jogo);
    var hud = tj.GetField("hud", bf).GetValue(j) as PipaVerse.UI.HudUI;
    var missao = tj.GetField("missao", bf).GetValue(j) as PipaVerse.Demo.Missao;
    sb.Append(" | jogo.enabled=" + j.enabled + " tela=" + tj.GetField("tela", bf).GetValue(j) + " hud=" + (hud != null && hud.canvas.enabled) + " gps=" + (tj.GetField("gps", bf).GetValue(j) != null) + " criancas=" + (missao != null ? missao.CriancasCriadas : -1));
    var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (jog != null) sb.Append(" jogador=" + jog.transform.position.ToString("F2"));
  }
  sb.Append(" | Renderer=" + N<Renderer>() + " Collider=" + N<Collider>() + " Light=" + N<Light>() + " transforms=" + Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
  var city = SceneManager.GetSceneByName("ReeloCity");
  var roots = city.IsValid() ? city.GetRootGameObjects() : new GameObject[0];
  sb.Append(" raizes=" + roots.Length + " cenas=" + SceneManager.sceneCount + " ativa=" + SceneManager.GetActiveScene().name);
  System.IO.File.WriteAllLines(M + "raizes_" + rot + ".txt", roots.Select(r => r.name + (r.activeSelf ? "" : " (off)")).OrderBy(x => x).ToArray());
  System.IO.File.WriteAllText(M + "conf_" + rot + ".txt", sb.ToString());
  return sb.ToString(); } }
