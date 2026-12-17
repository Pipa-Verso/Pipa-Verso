using UnityEngine; using UnityEngine.AI; using System.Collections; using System.Reflection; using System.Text; using System.Linq;
// Em Play (12/10): empinar na Vila / Arena / Laje Nova com o piloto de teste (Jogo.PilotoTeste) e trânsito por distância.
// Saída: tools/ue/teste_geral/log2.txt + fotos
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var T = typeof(PipaVerse.Jogo); const BindingFlags I = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/teste_geral/"; var sb = new StringBuilder();
    void Salvar() => System.IO.File.WriteAllText(F + "log2.txt", sb.ToString());
    var rig = T.GetField("rig", I).GetValue(jogo);
    IEnumerator Olhar(Vector3 dir, float pitch, float t) { dir.y = 0; dir.Normalize(); for (float k = 0; k < t; k += Time.deltaTime) { rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(dir.x, -dir.z)); rig.GetType().GetField("pitch").SetValue(rig, pitch); yield return null; } }
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(F + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
    Vector3 Chao(Vector3 p) { return NavMesh.SamplePosition(p, out var h, 40f, NavMesh.AllAreas) ? h.position : p; }
    IEnumerator Rot() {
        var pipa = (PipaVerse.Pipa)T.GetField("pipa", I).GetValue(jogo);
        foreach (var (n, p) in new[] { ("Vila", (Vector3)T.GetField("spawn", I).GetValue(jogo)), ("Arena", new Vector3(371f, 0, 49f)), ("Laje Nova", new Vector3(-33.5f, 0.3f, 233f)) }) {
            PipaVerse.Jogo.PilotoTeste = false;
            if (pipa.Active || pipa.state != PipaVerse.EstadoPipa.Guardada) { pipa.Recolher(); for (int k = 0; k < 40 && pipa.state != PipaVerse.EstadoPipa.Guardada; k++) yield return new WaitForSeconds(0.25f); }
            if (pipa.state != PipaVerse.EstadoPipa.Guardada) pipa.Pegar();
            T.GetField("empinando", I).SetValue(jogo, false);
            var c = Chao(p); j.Teleportar(c + Vector3.up * 0.3f); yield return new WaitForSeconds(1.5f);
            pipa.Lancar(j.PosicaoMao()); T.GetField("empinando", I).SetValue(jogo, true);
            PipaVerse.Jogo.AlvoPilotoTeste = null; PipaVerse.Jogo.PilotoTeste = true;
            float maxH = 0; for (float t = 0; t < 14f; t += 0.5f) { maxH = Mathf.Max(maxH, pipa.AlturaAcimaDaMao()); yield return new WaitForSeconds(0.5f); }
            var vento = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>();
            sb.AppendLine($"EMPINAR {n}: estado {pipa.state}, altura agora {pipa.AlturaAcimaDaMao():F1} m (máx {maxH:F1} m), distância {Vector3.Distance(pipa.position, j.PosicaoMao()):F1} m");
            yield return Olhar(pipa.position - j.Posicao, 0.3f, 0.6f); yield return Foto("5_piloto_" + n.Replace(' ', '_')); Salvar();
        }
        PipaVerse.Jogo.PilotoTeste = false; if (pipa.Active) pipa.Recolher();
        // trânsito: 15 s, por distância da câmera
        var cam = Camera.main.transform.position;
        var mots = Object.FindObjectsByType<PipaVerse.Motorista>(FindObjectsSortMode.None);
        var p0 = mots.Select(m => m.transform.position).ToArray(); yield return new WaitForSeconds(15f);
        int[] n2 = new int[3], an = new int[3]; float[] soma = new float[3];
        for (int k = 0; k < mots.Length; k++) { if (!mots[k]) continue; float dc = Vector3.Distance(p0[k], cam); int f = dc < 200 ? 0 : dc < 400 ? 1 : 2; n2[f]++; float m = (mots[k].transform.position - p0[k]).magnitude; soma[f] += m; if (m > 1f) an[f]++; }
        string[] nome = { "até 200 m", "200–400 m", "além de 400 m" };
        for (int f = 0; f < 3; f++) sb.AppendLine($"TRÂNSITO {nome[f]}: {n2[f]} veículos, {an[f]} andaram em 15 s, média {(n2[f] > 0 ? soma[f] / n2[f] : 0):F1} m");
        sb.AppendLine("FIM"); Salvar();
    }
    j.StartCoroutine(Rot()); return "teste pipa+trânsito iniciado";
} }
