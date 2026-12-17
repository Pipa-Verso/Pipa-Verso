// t15 (12/11/2026, NPCs à noite): conta quem está VISÍVEL num raio em volta de um ponto (ARG "x;z;raio;rotulo").
// Gente = Animator humanoide com malha ligada (o motor antigo desligado não conta); bicho = Animator não humanoide com malha ligada.
// Por tipo: empinador (Missao), morador parado, morador pedestre, outros. Grava em tools/agentes_12-11/t15_npcs_noite/contagem.txt.
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var a = "@ARG@".Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture;
  var c = new Vector3(float.Parse(a[0], ci), 0f, float.Parse(a[1], ci)); float r = float.Parse(a[2], ci); string rot = a.Length > 3 ? a[3] : "";
  var jog = PipaVerse.Jogador.Atual; int emp = 0, par = 0, ped = 0, out_ = 0, bich = 0; var nomesG = new List<string>(); var nomesB = new List<string>();
  var vistos = new HashSet<Transform>();
  foreach (var an in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)) {
    if (!an.isActiveAndEnabled) continue;
    var p = an.transform.position; var d = p - c; d.y = 0; if (d.magnitude > r) continue;
    bool malha = an.GetComponentsInChildren<Renderer>().Any(x => x.enabled && x.gameObject.activeInHierarchy && (x is SkinnedMeshRenderer));
    if (!malha) continue;
    if (jog != null && an.transform.IsChildOf(jog.transform)) continue;
    // sobe até o dono lógico (Morador, Personagem de empinador, bicho)
    Transform dono = an.transform; Transform t = an.transform;
    while (t != null) { if (t.GetComponent<PipaVerse.Morador>() != null || t.name.StartsWith("Empinador_") || t.GetComponent<PipaVerse.CaoDeRua>() != null) { dono = t; break; } t = t.parent; }
    if (!vistos.Add(dono)) continue;
    if (an.isHuman) {
      var mo = dono.GetComponent<PipaVerse.Morador>();
      if (dono.name.StartsWith("Empinador_")) emp++; else if (mo != null && mo.info != null && mo.info.kind == "parado") par++; else if (mo != null) ped++; else out_++;
      nomesG.Add(dono.name);
    } else { bich++; nomesB.Add(dono.name); }
  }
  string s = $"{rot} hora={PipaVerse.CicloDiaNoite.Hora:F2} noite={PipaVerse.CicloDiaNoite.Noite:F2} raio {r} m em ({c.x};{c.z}): GENTE {emp + par + ped + out_} (empinadores {emp}, parados {par}, pedestres {ped}, outros {out_}) | BICHOS {bich}";
  string det = "  gente: " + string.Join(", ", nomesG.GroupBy(n => System.Text.RegularExpressions.Regex.Replace(n, @"[\s_]*\(?\d+\)?$", "")).Select(g => g.Key + (g.Count() > 1 ? " x" + g.Count() : ""))) + "\n  bichos: " + string.Join(", ", nomesB.GroupBy(n => n).Select(g => g.Key + (g.Count() > 1 ? " x" + g.Count() : "")));
  System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t15_npcs_noite/contagem.txt", System.DateTime.Now.ToString("HH:mm:ss") + " " + s + "\n" + det + "\n");
  return s; } }
