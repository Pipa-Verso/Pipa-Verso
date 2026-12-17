// 20/10/2026: força o Package Manager a ler o manifest (simplificador de malha para o LOD dos prédios)
public static class Script { public static string Run() { UnityEditor.PackageManager.Client.Resolve(); return "resolve pedido"; } }
