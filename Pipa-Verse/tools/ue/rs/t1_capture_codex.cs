using UnityEngine;

public static class Script
{
    public static string Run(string path)
    {
        if (!Application.isPlaying) return "fora do Play";
        if (string.IsNullOrWhiteSpace(path)) return "caminho vazio";
        ScreenCapture.CaptureScreenshot(path);
        return "captura solicitada: " + path;
    }
}
