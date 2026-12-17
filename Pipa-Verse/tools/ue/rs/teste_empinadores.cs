using UnityEngine; using UnityEngine.AI; using System.Collections; using System.Reflection; using System.Text; using System.Linq;
// Em Play (13/10/2026, Eduardo: "quando pular a missão deveria aparecer os npcs empinando na Vila, Arena e Laje Nova"):
// pula as missões se precisar, vai a cada lugar e conta os empinadores com pipa no ar + Genies. Saída: tools/ue/teste_empinadores/
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var T = typeof(PipaVerse.Jogo); const BindingFlags I = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/teste_empinadores/"; System.IO.Directory.CreateDirectory(F);
    var sb = new StringBuilder(); int erros = 0; var errosTxt = new StringBuilder();
    Application.LogCallback cb = (msg, st, tipo) => { if ((tipo == LogType.Exception || tipo == LogType.Error) && !msg.Contains("non-degenerate") && erros < 30) { erros++; errosTxt.AppendLine("   " + tipo + ": " + msg.Split('\n')[0]); } if (msg.StartsWith("[Missao]")) sb.AppendLine("   log: " + msg); };
    Application.logMessageReceived += cb;
    void Salvar() => System.IO.File.WriteAllText(F + "log.txt", sb.ToString() + "\nERROS/EXCEÇÕES: " + erros + "\n" + errosTxt);
    var rig = T.GetField("rig", I).GetValue(jogo);
    IEnumerator Olhar(Vector3 dir, float pitch, float t) { dir.y = 0; dir.Normalize(); for (float k = 0; k < t; k += Time.deltaTime) { rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(dir.x, -dir.z)); rig.GetType().GetField("pitch").SetValue(rig, pitch); yield return null; } }
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(F + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
    Vector3 Chao(Vector3 p) { return NavMesh.SamplePosition(p, out var h, 40f, NavMesh.AllAreas) ? h.position : p; }
    IEnumerator Rot() {
        for (float t = 0; t < 150f; t += 0.5f) {
            bool carregando = false; foreach (var c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (c.GetType().Name == "TelaCarregando" && c.GetType().GetProperty("Aberta") is var pa && pa != null && (bool)pa.GetValue(c)) carregando = true;
            if (!carregando) break; yield return new WaitForSeconds(0.5f); }
        yield return new WaitForSeconds(2f);
        var missao = (PipaVerse.Demo.Missao)T.GetField("missao", I).GetValue(jogo);
        sb.AppendLine($"início: fase {missao.fase}");
        if (missao.fase != PipaVerse.Demo.Missao.Fase.Livre) {
            typeof(PipaVerse.Demo.Missao).GetMethod("PularMissoes", I).Invoke(missao, null);
            var dl = (PipaVerse.Demo.Dialogo)T.GetField("dialogo", I).GetValue(jogo);
            var av = typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", I);
            for (int k = 0; k < 12 && dl.Ativo; k++) { av.Invoke(dl, null); yield return new WaitForSeconds(0.2f); }
            sb.AppendLine($"pulou: fase {missao.fase}");
        }
        var lista = (IList)typeof(PipaVerse.Demo.Missao).GetField("praca_", I).GetValue(missao);
        sb.AppendLine($"empinadores no total: {lista.Count}");
        var lugares = new (string n, Vector3 p)[] { ("Vila", new Vector3(-26f, 6f, -26f)), ("Arena", new Vector3(371f, 0, 49f)), ("Laje Nova", new Vector3(-33.5f, 0.3f, 233f)), ("Praça do Vento", new Vector3(775f, 0.4f, 36f)) };
        foreach (var (n, p) in lugares) {
            var c = Chao(p); j.Teleportar(c + Vector3.up * 0.3f - new Vector3(0, 0, 12f));
            yield return new WaitForSeconds(20f);
            int perto = 0, noAr = 0, gen = 0; float hMin = 999, hMax = 0; Vector3 meio = Vector3.zero;
            foreach (var e in lista) {
                var go = (GameObject)e.GetType().GetField("go").GetValue(e); var kite = (PipaVerse.Pipa)e.GetType().GetField("kite").GetValue(e);
                if ((go.transform.position - c).magnitude > 40f) continue; perto++;
                if (kite.Active) { noAr++; float h = kite.AlturaAcimaDaMao(); hMin = Mathf.Min(hMin, h); hMax = Mathf.Max(hMax, h); meio += kite.position; }
                var avj = go.GetComponent<PipaVerse.Avatares.AvatarJogador>(); if (avj != null && avj.Raiz != null) gen++;
            }
            sb.AppendLine($"{n}: {perto} empinadores, {noAr} com pipa no ar (altura {hMin:F0}–{hMax:F0} m), {gen} com Genies"); Salvar();
            if (noAr > 0) { meio /= noAr; yield return Olhar(meio - j.Posicao, 0.3f, 0.8f); }
            yield return Foto(n.Replace(' ', '_'));
        }
        Application.logMessageReceived -= cb;
        sb.AppendLine("FIM"); Salvar();
    }
    if (System.IO.File.Exists(F + "log.txt")) System.IO.File.Delete(F + "log.txt");
    j.StartCoroutine(Rot()); return "teste empinadores iniciado";
} }
