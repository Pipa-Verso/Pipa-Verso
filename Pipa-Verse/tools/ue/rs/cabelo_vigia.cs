using UnityEngine;
public static class Script { public static string Run() { return Application.isPlaying ? $"recolocados {PipaVerse.CabeloAposPose.Recolocados} | último: {PipaVerse.CabeloAposPose.UltimoRecolocado}" : "fora"; } }
