using System.Reflection; using UnityEngine; using UnityEngine.UI;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var s = "";
  try { var e = (PipaVerse.Demo.EstadoDemo)typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j); s += $"missao={e.campanha.missao} passo={e.campanha.passo} feitas=[{string.Join(",", e.campanha.missoesConcluidas)}] "; } catch (System.Exception x) { s += "E1 " + x.Message; }
  try { var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j); s += $"jog={jog.Posicao.ToString("F1")} "; 
        var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j); if (m.digo) s += $"digo={m.digo.transform.position.ToString("F1")} ativo={m.digo.gameObject.activeInHierarchy} navmesh={(m.digo.agente ? m.digo.agente.isOnNavMesh : false)} dist={Vector3.Distance(m.digo.transform.position, jog.Posicao):F1} "; } catch (System.Exception x) { s += "E2 " + x.Message; }
  try { var dlg = (PipaVerse.Demo.Dialogo)typeof(PipaVerse.Jogo).GetField("dialogo", F).GetValue(j); s += $"dialogo={dlg.Ativo}:'{typeof(PipaVerse.Demo.Dialogo).GetField("textoCompleto", F).GetValue(dlg)}' "; } catch (System.Exception x) { s += "E3 " + x.Message; }
  try { var hud = typeof(PipaVerse.Jogo).GetField("hud", F).GetValue(j); s += $"obj='{((Text)hud.GetType().GetField("objetivoTxt", F).GetValue(hud)).text}' "; } catch (System.Exception x) { s += "E4 " + x.Message; }
  try { foreach (var i in Object.FindObjectsByType<PipaVerse.Demo.Interativo>(FindObjectsSortMode.None)) if (i.name.Contains("cap1")) s += $"[{i.name}] "; } catch { }
  var esc = Object.FindFirstObjectByType<PipaVerse.Historia.EscolhaUI>(); if (esc && esc.Ativa) s += "ESCOLHA ABERTA ";
  var mar = GameObject.Find("Empinador_Marreco"); if (mar) s += $"marreco={mar.transform.position.ToString("F1")} ";
  var cao = GameObject.Find("Cachorro_Mandado"); if (cao) s += $"cachorro={cao.transform.position.ToString("F1")} ";
  return s.Replace("\"", "'"); } }
