// 14/10/2026: editor sem foco em Play só roda ~1 quadro/s se Run In Background estiver desligado → testes automáticos ficam inválidos.
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() { bool antes = PlayerSettings.runInBackground; PlayerSettings.runInBackground = true; Application.runInBackground = true; return $"runInBackground: antes={antes} agora={PlayerSettings.runInBackground}"; } }
