// 16/10/2026: quarto de criança do Prólogo, jogador na frente do espelho, câmera atrás dele
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var T = typeof(PipaVerse.Jogo);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  T.GetMethod("EntrarSalaPrologo", F).Invoke(j, new object[] { "prologo_crianca" });
  var sala = (Transform)T.GetField("salaPrologo", F).GetValue(j);
  Renderer esp = null; foreach (var r in sala.GetComponentsInChildren<Renderer>(true)) if (r.name == "Espelho") esp = r;
  var ep = esp.GetComponent<PipaVerse.EspelhoPlanar>(); if (ep == null) return "sem EspelhoPlanar";
  var e = sala.Find("entrada"); var n = esp.transform.forward; if (Vector3.Dot(n, e.position - esp.bounds.center) < 0) n = -n; n.y = 0; n.Normalize();
  var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j);
  var pe = esp.bounds.center + n * 1.3f; pe.y = sala.position.y + 0.02f;
  jog.Teleportar(pe); jog.Virar(PipaVerse.Tri.YawDe(-n));
  var rig = T.GetField("rig", F).GetValue(j); rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(-n.x, n.z)); rig.GetType().GetField("pitch").SetValue(rig, 0.05f);
  return "ok espelho n=" + n + " pe=" + pe; } }
