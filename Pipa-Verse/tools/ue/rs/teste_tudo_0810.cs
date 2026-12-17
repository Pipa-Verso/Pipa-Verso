using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Linq;
// Teste em Play (08/10): escada de agarrar com Shift, sprint da BMX, entrar/sair das 3 lojas no mapa. Só números (sem foto).
// Saída: tools/ue/log_teste_0810.txt
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (j == null || jogo == null) return "sem jogador/jogo";
    var sb = new StringBuilder(); string LOG = "D:/Pipa Verse/Pipa-Verse/tools/ue/log_teste_0810.txt";
    void Salvar() => System.IO.File.WriteAllText(LOG, sb.ToString());
    IEnumerator Rot() {
        // ---------------- 1) escada de agarrar: a mais alta perto da Vila
        var esc = PipaVerse.EscadasMao.Todas.OrderByDescending(e => e.topo - e.chao).Where(e => e.topo - e.chao > 5f).OrderBy(e => (e.Pe - j.Posicao).sqrMagnitude).FirstOrDefault();
        if (esc != null) {
            var n = esc.Normal; j.Teleportar(new Vector3(esc.px, esc.chao + 0.05f, esc.pz) + n * (esc.afasta + 0.7f)); yield return new WaitForSeconds(0.6f);
            sb.AppendLine($"ESCADA {esc.id} ({esc.topo - esc.chao:F1} m)");
            PipaVerse.Jogo.DirTeste = -n; PipaVerse.Jogo.CorrerTeste = false;
            float y0 = 0; bool comecou = false;
            for (float t = 0; t < 7f; t += Time.deltaTime) {
                if (!comecou && j.PoseClipe != null && j.PoseClipe.Contains("escada_mao")) { comecou = true; y0 = j.transform.position.y; t = 0; }
                if (comecou && t > 3.2f) PipaVerse.Jogo.CorrerTeste = true;
                if (comecou && (Mathf.Abs(t - 1.5f) < 0.02f || Mathf.Abs(t - 3.1f) < 0.02f || Mathf.Abs(t - 3.5f) < 0.02f || Mathf.Abs(t - 4.5f) < 0.02f || Mathf.Abs(t - 6.2f) < 0.02f))
                    sb.AppendLine($"  t={t:F1} shift={PipaVerse.Jogo.CorrerTeste} clipe={j.PoseClipe} q={j.PoseQuadro:F1} clipe2={j.PoseClipe2} mistura={j.PoseMistura:F2} subiu={j.transform.position.y - y0:F2} m");
                yield return null;
            }
            float ya = j.transform.position.y; PipaVerse.Jogo.CorrerTeste = true; float ta = Time.time; yield return new WaitForSeconds(1.2f);
            sb.AppendLine($"  velocidade com Shift: {(j.transform.position.y - ya) / (Time.time - ta):F2} m/s (normal deveria ser 0,42; rápida 0,83)");
            PipaVerse.Jogo.CorrerTeste = false; ya = j.transform.position.y; ta = Time.time; yield return new WaitForSeconds(1.2f);
            sb.AppendLine($"  velocidade sem Shift: {(j.transform.position.y - ya) / (Time.time - ta):F2} m/s");
            PipaVerse.Jogo.DirTeste = n; for (float t = 0; t < 20f && j.congelado; t += Time.deltaTime) yield return null;     // desce até soltar
            PipaVerse.Jogo.DirTeste = null; sb.AppendLine($"  desceu e soltou: congelado={j.congelado} pos={j.Posicao}");
        } else sb.AppendLine("ESCADA: nenhuma > 5 m");
        Salvar();
        // ---------------- 2) BMX: sprint com Shift
        var pd = j.GetComponent<PipaVerse.Pedalar>(); var b = Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).Where(x => !x.Montada).OrderBy(x => (x.transform.position - j.Posicao).sqrMagnitude).FirstOrDefault();
        if (pd != null && b != null) {
            j.Teleportar(b.transform.position - b.transform.right * 0.8f); yield return new WaitForSeconds(0.6f);
            sb.AppendLine($"BMX {b.name}: montou={pd.AlternarMontar(true)}"); yield return new WaitForSeconds(2.2f);
            PipaVerse.Pedalar.FrenteTeste = 1f; PipaVerse.Pedalar.CorrerTeste = true; PipaVerse.Pedalar.LadoTeste = 0f;
            Vector3 p0 = j.Posicao; float th0 = b.Theta, t0 = Time.time, rollMax = 0f;
            for (float t = 0; t < 9f; t += Time.deltaTime) {
                float roll = Mathf.DeltaAngle(0f, b.transform.eulerAngles.z); if (t > 5f) rollMax = Mathf.Max(rollMax, Mathf.Abs(roll));
                if (Mathf.Abs(t - 2f) < 0.02f || Mathf.Abs(t - 4f) < 0.02f || Mathf.Abs(t - 6f) < 0.02f || Mathf.Abs(t - 8.5f) < 0.02f) {
                    float dtm = Time.time - t0; var p = j.Posicao; float vel = Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(p0.x, 0, p0.z)) / dtm;
                    float rpm = (b.Theta - th0) / (2 * Mathf.PI) / dtm * 60f;
                    sb.AppendLine($"  t={t:F1} vel média janela={vel:F2} m/s cadência={rpm:F0} rpm clipe={j.PoseClipe} clipe2={j.PoseClipe2} mistura={j.PoseMistura:F2} roll={roll:F1}°");
                    p0 = p; th0 = b.Theta; t0 = Time.time;
                }
                yield return null;
            }
            sb.AppendLine($"  balanço máx (sprint) {rollMax:F1}° (esperado ~6 + curva 0)");
            PipaVerse.Pedalar.FrenteTeste = 0f; PipaVerse.Pedalar.CorrerTeste = false; yield return new WaitForSeconds(4f);
            pd.AlternarMontar(false); yield return new WaitForSeconds(3f);
            PipaVerse.Pedalar.FrenteTeste = null; PipaVerse.Pedalar.CorrerTeste = null; PipaVerse.Pedalar.LadoTeste = null;
            sb.AppendLine($"  desceu: ativo={pd.Ativo}");
        }
        Salvar();
        // ---------------- 3) lojas: entrar e sair (intro ligada só durante o teste)
        var fEst = typeof(PipaVerse.Jogo).GetField("estado", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        var est = fEst.GetValue(jogo); var fIntro = est.GetType().GetField("introConcluida"); bool introAntes = (bool)fIntro.GetValue(est);
        fIntro.SetValue(est, true);
        var entrar = typeof(PipaVerse.Jogo).GetMethod("EntrarInterior", BindingFlags.Instance | BindingFlags.NonPublic);
        var sair = typeof(PipaVerse.Jogo).GetMethod("SairInterior", BindingFlags.Instance | BindingFlags.NonPublic);
        var pontos = new[] { ("pipas", new Vector3(26f, 0.3f, 56.5f)), ("roupas", new Vector3(15f, 0.3f, 56.5f)), ("barbearia", new Vector3(39.8f, 0.3f, 56.3f)) };
        foreach (var (loja, fora) in pontos) {
            j.Teleportar(fora); yield return new WaitForSeconds(0.5f);
            entrar.Invoke(jogo, new object[] { loja }); yield return new WaitForSeconds(1.4f);
            var sala = GameObject.Find("Interiores/Interior_" + loja);
            var sol = RenderSettings.sun;
            sb.AppendLine($"LOJA {loja}: dentro={jogo.DentroDeLoja} pos={j.Posicao} sala ativa={(sala != null)} sol={(sol ? sol.enabled.ToString() : "?")} chão sob o pé={(Physics.Raycast(j.Posicao + Vector3.up, Vector3.down, out var h, 3f, ~0, QueryTriggerInteraction.Ignore) ? h.collider.name + "@" + h.point.y.ToString("F2") : "nada")}");
            // anda 1 s para dentro (colisão das paredes/móveis)
            PipaVerse.Jogo.DirTeste = Vector3.back; yield return new WaitForSeconds(1.0f); PipaVerse.Jogo.DirTeste = null;
            sb.AppendLine($"   andou para dentro: pos={j.Posicao}");
            sair.Invoke(jogo, null); yield return new WaitForSeconds(1.4f);
            sb.AppendLine($"   saiu: dentro={jogo.DentroDeLoja} pos={j.Posicao} sol={(sol ? sol.enabled.ToString() : "?")}");
        }
        fIntro.SetValue(est, introAntes);
        sb.AppendLine($"intro restaurada: {fIntro.GetValue(est)}"); sb.AppendLine("FIM"); Salvar();
    }
    j.StartCoroutine(Rot()); return "teste iniciado";
} }
