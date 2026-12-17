using UnityEngine; using UnityEngine.AI; using System.Collections; using System.Reflection; using System.Text; using System.Linq;
// Em Play (12/10/2026, pedido do Eduardo: "faça todos os testes no play"): porta da T3 (andar para dentro), pular as missões,
// empinar na Vila / Arena / Laje Nova, Genies dos moradores por região, trânsito, erros do console. Saída: tools/ue/teste_geral/log.txt + fotos
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var T = typeof(PipaVerse.Jogo); const BindingFlags I = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/teste_geral/"; System.IO.Directory.CreateDirectory(F);
    var sb = new StringBuilder(); int erros = 0; var errosTxt = new StringBuilder();
    Application.LogCallback cb = (msg, st, tipo) => { if ((tipo == LogType.Exception || tipo == LogType.Error) && !msg.Contains("non-degenerate") && erros < 30) { erros++; errosTxt.AppendLine("   " + tipo + ": " + msg.Split('\n')[0]); } };
    Application.logMessageReceived += cb;
    void Salvar() => System.IO.File.WriteAllText(F + "log.txt", sb.ToString() + "\nERROS/EXCEÇÕES no teste: " + erros + "\n" + errosTxt);
    var rig = T.GetField("rig", I).GetValue(jogo);
    IEnumerator Olhar(Vector3 dir, float pitch, float t) { dir.y = 0; dir.Normalize(); for (float k = 0; k < t; k += Time.deltaTime) { rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(dir.x, -dir.z)); rig.GetType().GetField("pitch").SetValue(rig, pitch); yield return null; } }
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(F + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
    Vector3 Chao(Vector3 p) { return NavMesh.SamplePosition(p, out var h, 40f, NavMesh.AllAreas) ? h.position : p; }
    string Genies(Vector3 c, float r) {
        int mor = 0, gen = 0;
        foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)) {
            if ((m.transform.position - c).sqrMagnitude > r * r) continue; mor++;
            var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>(); if (av != null && av.Raiz != null) gen++; }
        return $"{mor} moradores a até {r:F0} m, {gen} já com avatar Genies";
    }
    IEnumerator Rot() {
        for (float t = 0; t < 150f; t += 0.5f) {
            bool carregando = false; foreach (var c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (c.GetType().Name == "TelaCarregando" && c.GetType().GetProperty("Aberta") is var pa && pa != null && (bool)pa.GetValue(c)) carregando = true;
            if (!carregando) break; yield return new WaitForSeconds(0.5f); }
        yield return new WaitForSeconds(2f);
        var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>();
        var missao = (PipaVerse.Demo.Missao)T.GetField("missao", I).GetValue(jogo);
        sb.AppendLine($"início: fase da missão {missao.fase}; total moradores {Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).Length}");

        // 1) porta da T3: anda da calçada para dentro
        var el = Object.FindObjectsByType<PipaVerse.Centro.ElevadorTorre>(FindObjectsSortMode.None).FirstOrDefault(e => e.torre == "T3");
        if (el != null) {
            var d = el.terreo.chamar - el.entrada; d.y = 0; d.Normalize();
            j.Teleportar(el.entrada - d * 3f + Vector3.up * 0.3f); yield return Olhar(d, -0.05f, 1.0f);
            PipaVerse.Jogo.DirTeste = d; yield return new WaitForSeconds(3.5f); PipaVerse.Jogo.DirTeste = null;
            float dentro = Vector3.Dot(j.Posicao - el.entrada, d);
            sb.AppendLine($"1) PORTA T3: andou 3,5 s da calçada → {dentro:F2} m além da porta ({(dentro > 1f ? "ENTROU" : "TRAVOU")})");
            yield return Olhar(d, -0.05f, 0.5f); yield return Foto("1_porta_T3");
        } else sb.AppendLine("1) sem elevador T3");

        // 2) NPCs por região (Genies por proximidade): vai a cada bairro e espera montar
        var regioes = new (string n, Vector3 p)[] { ("Centro", new Vector3(371f, 0, 371.5f)), ("Parque", new Vector3(778f, 0, 354f)), ("Praça", new Vector3(771f, 0, 40f)), ("Arena", new Vector3(371f, 0, 49f)), ("Laje Nova", new Vector3(-10f, 0, 323f)), ("Vila", new Vector3(0, 0, -50f)) };
        foreach (var (n, p) in regioes) {
            var c = Chao(p); j.Teleportar(c + Vector3.up * 0.3f);
            yield return new WaitForSeconds(12f);
            sb.AppendLine($"2) NPCs {n}: {Genies(c, 180f)}"); Salvar();
            yield return Olhar(new Vector3(1, 0, 1), -0.02f, 0.5f); yield return Foto("2_npcs_" + n.Replace(' ', '_'));
        }

        // 3) pular as missões (a mesma função da tecla P)
        if (missao.fase != PipaVerse.Demo.Missao.Fase.Livre) {
            typeof(PipaVerse.Demo.Missao).GetMethod("PularMissoes", I).Invoke(missao, null);
            var dl = (PipaVerse.Demo.Dialogo)T.GetField("dialogo", I).GetValue(jogo);
            var av = typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", I);
            for (int k = 0; k < 12 && dl.Ativo; k++) { av.Invoke(dl, null); yield return new WaitForSeconds(0.2f); }
        }
        var est = (PipaVerse.Demo.EstadoDemo)T.GetField("estado", I).GetValue(jogo);
        bool lib = (bool)T.GetMethod("PipaLiberada", I).Invoke(jogo, null);
        sb.AppendLine($"3) PULAR MISSÕES: fase {missao.fase}, pipa liberada {lib}, intro concluída {est.introConcluida}");

        // 4) empinar na Vila, Arena e Laje Nova
        var pipa = (PipaVerse.Pipa)T.GetField("pipa", I).GetValue(jogo);
        foreach (var (n, p) in new[] { ("Vila", (Vector3)T.GetField("spawn", I).GetValue(jogo)), ("Arena", new Vector3(371f, 0, 49f)), ("Laje Nova", new Vector3(-10f, 0, 323f)) }) {
            if (pipa.Active) { pipa.Recolher(); yield return new WaitForSeconds(4f); }
            T.GetField("empinando", I).SetValue(jogo, false);
            var c = Chao(p); j.Teleportar(c + Vector3.up * 0.3f); yield return new WaitForSeconds(1.5f);
            bool chao = j.grounded;
            pipa.Lancar(j.PosicaoMao()); T.GetField("empinando", I).SetValue(jogo, true);
            PipaVerse.Jogo.SoltarTeste = true; yield return new WaitForSeconds(5f); PipaVerse.Jogo.SoltarTeste = null;
            PipaVerse.Jogo.PuxarTeste = true; yield return new WaitForSeconds(2f); PipaVerse.Jogo.PuxarTeste = null;
            yield return new WaitForSeconds(2f);
            sb.AppendLine($"4) EMPINAR {n}: no chão {chao}, estado {pipa.state}, altura acima da mão {pipa.AlturaAcimaDaMao():F1} m");
            yield return Olhar(pipa.position - j.Posicao, 0.25f, 0.6f); yield return Foto("4_pipa_" + n.Replace(' ', '_')); Salvar();
        }
        if (pipa.Active) pipa.Recolher();

        // 5) trânsito e carros parados
        var mots = Object.FindObjectsByType<PipaVerse.Motorista>(FindObjectsSortMode.None);
        var pos0 = mots.Select(m => m.transform.position).ToArray(); yield return new WaitForSeconds(5f);
        int andaram = 0; for (int k = 0; k < mots.Length; k++) if (mots[k] && (mots[k].transform.position - pos0[k]).magnitude > 1f) andaram++;
        int parados = 0; foreach (var r in new[] { "PovoamentoCidade", "ModelosCenario" }) { var g = GameObject.Find(r); if (g) parados += g.GetComponentsInChildren<Transform>(false).Count(x => x.name.StartsWith("carro_") && !(x.parent && x.parent.name.StartsWith("carro_"))); }
        sb.AppendLine($"5) TRÂNSITO: {mots.Length} veículos, {andaram} andaram em 5 s; carros parados ativos na rua: {parados}");

        Application.logMessageReceived -= cb;
        sb.AppendLine("FIM"); Salvar();
    }
    if (System.IO.File.Exists(F + "log.txt")) System.IO.File.Delete(F + "log.txt");
    j.StartCoroutine(Rot()); return "teste geral iniciado";
} }
