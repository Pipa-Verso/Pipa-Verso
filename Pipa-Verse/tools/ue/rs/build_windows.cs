// Gera a build Windows (Pipa Verse/Windows/Gerar build Windows) e devolve o resumo. Só fora do Play.
using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    PipaVerse.EditorTools.BuildWindows.Gerar();
    var exe = System.IO.Path.GetFullPath("Build/Windows/PipaVerse.exe");
    return System.IO.File.Exists(exe) ? $"ok: {exe} ({new System.IO.FileInfo(exe).LastWriteTime})" : "sem exe";
} }
