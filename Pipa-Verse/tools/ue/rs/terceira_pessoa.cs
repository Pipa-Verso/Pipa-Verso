// 13/11 (Fase F rodou toda em 1ª pessoa — tecla V): põe a câmera do jogo em TERCEIRA pessoa antes das provas. Só em Play.
using UnityEngine; using System.Reflection;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!UnityEditor.EditorApplication.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var rg = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(j);
    bool antes = rg.primeiraPessoa; rg.primeiraPessoa = false;
    return $"terceira pessoa: antes primeira={antes} agora primeira={rg.primeiraPessoa} dist={rg.distancia:0.0}";
  }
}
