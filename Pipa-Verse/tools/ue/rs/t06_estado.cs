// 06/12 teste: estado do Play para provas dos itens (só lê)
using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
  var jog = PipaVerse.Jogador.Atual; string pos = jog != null ? jog.transform.position.ToString("F1") : "?";
  var muro = Object.FindObjectsByType<PipaVerse.Mundo.MuroInvisivelCidade>(FindObjectsSortMode.None);
  int paredes = muro.Length > 0 ? muro[0].GetComponentsInChildren<BoxCollider>(true).Length : -1;
  var hz = GameObject.Find("HorizonteSilhuetas");
  var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>();
  var pipas = new PipaVerse.Pipa[0];
  int ar = 0;
  return $"pos={pos} timeScale={Time.timeScale} muro={muro.Length} paredes={paredes} horizonte={(hz!=null)} missao={(mis!=null?mis.fase.ToString():"null")} criancas={(mis!=null&&mis.criancas!=null?mis.criancas.Length:-1)} pipas={pipas.Length} ativas={ar}";
} }
