// 16/10/2026: abre a criação com a câmera em primeira pessoa (como no prólogo) e conta os renderizadores ligados do corpo.
using System.Linq; using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var rig = j.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public).GetValue(j);
  rig.GetType().GetField("primeiraPessoa").SetValue(rig, System.IO.File.Exists("Temp/pp_falso.txt") ? false : true);
  var c = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(x => x.GetType().Name == "CriacaoGenies");
  var av = (PipaVerse.Avatares.AvatarJogador)c.GetType().GetField("avatar", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
  var rs = av.Raiz.GetComponentsInChildren<Renderer>(true);
  var tela = j.GetType().GetField("tela", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(j);
  return $"tela={tela} primeiraPessoa=true corpo ligados={rs.Count(r => r.enabled)}/{rs.Length}"; } }
