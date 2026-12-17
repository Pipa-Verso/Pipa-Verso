using UnityEngine;
public static class Script { public static string Run() { var p = System.IO.Path.GetFullPath("../tools/historia/fotos/play/@ARG@.png"); ScreenCapture.CaptureScreenshot(p); return "foto " + p; } }
