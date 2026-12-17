// 11/11/2026 (item 3): fecha a conversa da missão em andamento (TesteAvancar até acabar) para a câmera voltar ao normal (Play sem gravar).
using UnityEngine; using System.Collections;
public static class Script { public static string Run() {
  var d = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>(); var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (d == null || j == null) return "sem dialogo";
  IEnumerator R() { for (int i = 0; i < 40 && d.Ativo; i++) { if (d.Perguntando) d.TesteEscolher(0); else d.TesteAvancar(); for (int k = 0; k < 10; k++) yield return null; } }
  j.StartCoroutine(R()); return $"ativo={d.Ativo} emConversa={PipaVerse.Demo.Dialogo.EmConversa}"; } }
