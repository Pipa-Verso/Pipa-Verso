using UnityEngine; using System.Reflection; using System.Collections;
// Em Play: leva o jogador a vários pontos da rua da Vila, vira a câmera do jogo para as lojas e tira print (ScreenCapture).
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_lojas_v3/"; System.IO.Directory.CreateDirectory(F);
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jogo);
    var pontos = new (string n, float x, float z, float ax, float az, float pitch)[] {
        ("pipas_perto", 26f, 59.2f, 26f, 55f, -0.02f), ("wear_perto", 14.5f, 59.2f, 14.5f, 55f, -0.02f), ("barb_perto", 38.7f, 59.0f, 38.7f, 55f, -0.02f),
        ("pipas_rua", 26f, 64f, 26f, 55f, -0.06f), ("wear_rua", 14f, 64f, 14f, 55f, -0.06f), ("barb_rua", 38.7f, 64f, 38.7f, 55f, -0.06f),
        ("medio", 2f, 62f, 30f, 55.5f, -0.04f), ("longe", -18f, 63f, 30f, 55.5f, -0.04f), ("diagonal_barb", 48f, 61f, 34f, 55f, -0.04f) };
    IEnumerator Rot() {
        for (float t = 0; t < 120f; t += 0.5f) {             // espera a tela de carregamento sumir
            bool carregando = false; foreach (var c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (c.GetType().Name == "TelaCarregando" && c.isActiveAndEnabled && c.GetType().GetProperty("Aberta") is var pa && pa != null && (bool)pa.GetValue(c)) carregando = true;
            if (!carregando) break; yield return new WaitForSeconds(0.5f); }
        yield return new WaitForSeconds(1f);
        var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
        foreach (var p in pontos) {
            float y = 9f; foreach (var h in Physics.RaycastAll(new Vector3(p.x, 30f, p.z), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore)) y = Mathf.Min(y, h.point.y);
            j.Teleportar(new Vector3(p.x, y + 0.45f, p.z));     // acima do chão mais baixo: cai na calçada/asfalto, nunca em cima de carro
            var f = new Vector3(p.ax - p.x, 0, p.az - p.z).normalized; j.facing = PipaVerse.Tri.YawDe(f); j.transform.rotation = PipaVerse.Tri.Rot(j.facing);
            for (float t = 0; t < 1.6f; t += Time.deltaTime) {
                rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(f.x, -f.z)); rig.GetType().GetField("pitch").SetValue(rig, p.pitch); yield return null; }
            yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(F + p.n + ".png", tx.EncodeToPNG());
            float br = 0; var px = tx.GetPixels(); for (int i = 0; i < px.Length; i += 991) br += px[i].grayscale; System.IO.File.AppendAllText(F + "brilho.txt", p.n + " " + (br / (px.Length / 991f)).ToString("F3") + System.Environment.NewLine); Object.Destroy(tx); yield return new WaitForSeconds(0.3f);
        }
        System.IO.File.WriteAllText(F + "pronto.txt", "ok");
    }
    if (System.IO.File.Exists(F + "pronto.txt")) System.IO.File.Delete(F + "pronto.txt");
    j.StartCoroutine(Rot()); return "fotos das lojas iniciadas";
} }
