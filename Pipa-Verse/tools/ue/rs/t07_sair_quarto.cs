// T7 12/12: no Play, no quarto do jogador, faz o que a porta faz ("sair para a rua"): IrParaCidadeDoQuarto(SaiuDoQuarto).
using System.Collections; using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
  var fl = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic; var t = typeof(PipaVerse.Jogo);
  t.GetMethod("LimparInterativos", fl)?.Invoke(j, null);
  var it = (IEnumerator)t.GetMethod("IrParaCidadeDoQuarto", fl).Invoke(j, new object[] { PipaVerse.Demo.TelaAbertura.Escolha.SaiuDoQuarto });
  j.StartCoroutine(it); return "saindo do quarto pela porta (cena=" + j.gameObject.scene.name + ")"; } }
