// 29/10/2026: Play de teste — sai do quarto do Prólogo pelo método do próprio jogo (SairParaORuaDepoisDoVideo: o mesmo que roda
// depois do vídeo P3; ele chama LuzDeDentro(false), que devolve o sol). Não grava nada (sem_gravar).
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  typeof(PipaVerse.Jogo).GetField("everLocked", F)?.SetValue(j, true);
  var s0 = RenderSettings.sun; string antes = "sol antes ligado=" + (s0 != null && s0.isActiveAndEnabled);
  typeof(PipaVerse.Jogo).GetMethod("SairParaORuaDepoisDoVideo", F).Invoke(j, null);
  return antes + "; saindo do quarto (transição)"; } }
