// 16/10/2026: quarto do adulto do Prólogo, jogador olhando a fotografia da caixa
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var T = typeof(PipaVerse.Jogo);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  T.GetMethod("EntrarSalaPrologo", F).Invoke(j, new object[] { "prologo_adulto" });
  var sala = (Transform)T.GetField("salaPrologo", F).GetValue(j);
  Renderer f = null; foreach (var r in sala.GetComponentsInChildren<Renderer>(true)) if (r.name == "Foto_Equipe") f = r;
  if (f == null) return "sem foto"; var img = f.transform.Find("imagem"); if (img == null) return "sem imagem";
  var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j);
  var c = f.bounds.center; var dir = new Vector3(0.3f, 0, 1f).normalized; var pe = c + dir * 0.75f; pe.y = sala.position.y + 0.02f;
  jog.Teleportar(pe); jog.Virar(PipaVerse.Tri.YawDe(-dir));
  var rig = T.GetField("rig", F).GetValue(j); rig.GetType().GetField("primeiraPessoa").SetValue(rig, true);
  rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(-dir.x, dir.z)); rig.GetType().GetField("pitch").SetValue(rig, -1.0f);
  return $"ok foto={c} img={img.position} normal={img.forward}"; } }
