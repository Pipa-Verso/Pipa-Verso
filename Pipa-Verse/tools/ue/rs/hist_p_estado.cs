using System.Linq; using System.Reflection; using UnityEngine; using UnityEngine.UI;
public static class Script { public static string Run() {
  var s = ""; var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo (play?)";
  PipaVerse.Jogador jog = null;
  try { jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j); s += $"pos={jog.Posicao} "; } catch (System.Exception e) { s += "E1 " + e.Message; }
  try { s += $"emPrologo={j.EmPrologo} "; } catch (System.Exception e) { s += "E2 " + e.Message; }
  try { var sala = (Transform)typeof(PipaVerse.Jogo).GetField("salaPrologo", F).GetValue(j); s += $"sala={(sala ? sala.name : "-")} "; } catch (System.Exception e) { s += "E3 " + e.Message; }
  try { var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(j); s += $"1aPessoa={rig.primeiraPessoa} "; } catch (System.Exception e) { s += "E4 " + e.Message; }
  try { var dlg = (PipaVerse.Demo.Dialogo)typeof(PipaVerse.Jogo).GetField("dialogo", F).GetValue(j); s += $"dialogo={dlg.Ativo}:'{typeof(PipaVerse.Demo.Dialogo).GetField("textoCompleto", F).GetValue(dlg)}' "; } catch (System.Exception e) { s += "E5 " + e.Message; }
  try { foreach (var i in Object.FindObjectsByType<PipaVerse.Demo.Interativo>(FindObjectsSortMode.None)) if (i.name.Contains("prologo")) s += $"[{i.name}@{Vector3.Distance(i.transform.position, jog.Posicao):F1}] "; } catch (System.Exception e) { s += "E6 " + e.Message; }
  try { var hud = typeof(PipaVerse.Jogo).GetField("hud", F).GetValue(j); var ot = hud.GetType().GetField("objetivoTxt", F) ?? hud.GetType().GetField("objTxt", F); s += $"obj='{(ot != null ? ((Text)ot.GetValue(hud)).text : "?")}' "; } catch (System.Exception e) { s += "E7 " + e.Message; }
  try { var e = (PipaVerse.Demo.EstadoDemo)typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j); s += $"prologo={e.campanha.prologoConcluido} nome='{e.nome}' apelido='{e.apelido}'"; } catch (System.Exception e) { s += "E8 " + e.Message; }
  return s.Replace("\"", "'"); } }
