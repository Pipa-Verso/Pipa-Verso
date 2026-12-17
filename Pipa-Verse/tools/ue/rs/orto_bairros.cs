// [07/10/2026] Vista de cima (ortofoto) de cada bairro como está HOJE na cena, para a planta da malha viária mostrar a cidade de
// verdade (Eduardo: bairros apareciam como caixas lisas). Só FORA do Play: câmera ortográfica temporária, renderiza num
// RenderTexture, salva PNG e é apagada. Saída: tools/malha/orto/<bairro>.png (topo da imagem = norte, +Z).
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play (não usar câmera temporária em Play)";
    var pasta = "D:/Pipa Verse/Pipa-Verse/tools/malha/orto/"; System.IO.Directory.CreateDirectory(pasta);
    var B = new (string nome, float x0, float x1, float z0, float z1)[] {
        ("Vila", -95, 90, -110, 74), ("Laje Nova", -180, 160, 175, 406), ("Centro", 172, 508, 180, 506),
        ("Arena", 199, 542, -105, 168), ("Praça do Vento", 547, 925, 23, 279), ("Parque Solto", 540, 932, 293, 585) };
    var go = new GameObject("_orto_temp"); var cam = go.AddComponent<Camera>();
    cam.orthographic = true; cam.nearClipPlane = 1f; cam.farClipPlane = 700f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.44f, 0.5f, 0.27f);
    go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    var log = "";
    try {
        foreach (var b in B) {
            float w = b.x1 - b.x0, h = b.z1 - b.z0; float ppm = Mathf.Min(12f, 4096f / Mathf.Max(w, h));
            int W = Mathf.RoundToInt(w * ppm), H = Mathf.RoundToInt(h * ppm);
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.aspect = w / h; cam.orthographicSize = h / 2f;
            go.transform.position = new Vector3((b.x0 + b.x1) / 2f, 350f, (b.z0 + b.z1) / 2f);
            cam.Render();
            var ant = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            RenderTexture.active = ant; cam.targetTexture = null;
            System.IO.File.WriteAllBytes(pasta + b.nome + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
            log += $"{b.nome} {W}x{H} ({ppm:F1} px/m); ";
        }
    } finally { Object.DestroyImmediate(go); }
    return log;
} }
