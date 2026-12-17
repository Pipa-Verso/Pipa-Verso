using UnityEngine; using UnityEngine.Rendering.Universal;
public static class Script { public static string Run() { var d = Camera.main.GetComponent<UniversalAdditionalCameraData>(); d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; return "AA " + d.antialiasing; } }
