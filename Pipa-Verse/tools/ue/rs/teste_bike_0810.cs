using UnityEngine; using System.Collections; using System.Text; using System.Linq;
// Teste em Play do sprint da BMX numa área aberta (Praça do Vento), com Shift: velocidade, cadência, pose e balanço da bike.
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var pd = j ? j.GetComponent<PipaVerse.Pedalar>() : null;
    var b = Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).FirstOrDefault(x => !x.Montada);
    if (pd == null || b == null) return "sem jogador/bike";
    var sb = new StringBuilder(); string LOG = "D:/Pipa Verse/Pipa-Verse/tools/ue/log_teste_0810.txt";
    IEnumerator Rot() {
        // pista livre: testa saídas (chão plano + 120 m sem obstáculo a 0,3–1,6 m de altura, sem água)
        Vector3 pb = Vector3.zero, dirP = Vector3.right; bool achou = false;
        foreach (var c in new[] { new Vector3(-150f, 0, 62f), new Vector3(200f, 0, 62f), new Vector3(300f, 0, 150f), new Vector3(600f, 0, 100f), new Vector3(100f, 0, 200f), new Vector3(-100f, 0, 150f), new Vector3(500f, 0, 300f), new Vector3(800f, 0, 250f) })
            foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) {
                if (achou) break;
                float yc = 99f; foreach (var hh in Physics.RaycastAll(c + Vector3.up * 30f, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore)) if (hh.point.y > -0.5f) yc = Mathf.Min(yc, hh.point.y);
                if (yc > 50f) continue; var o = new Vector3(c.x, yc, c.z);
                if (Physics.SphereCast(o + Vector3.up * 0.95f, 0.6f, d, out _, 120f, ~0, QueryTriggerInteraction.Ignore)) continue;
                bool plano = true; for (int k = 1; k <= 12; k++) { var q = o + d * (k * 10f); if (!Physics.Raycast(q + Vector3.up * 3f, Vector3.down, out var hq, 6f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hq.point.y - yc) > 0.8f || PipaVerse.AguaMundo.Nivel(q).HasValue) plano = false; }
                if (!plano) continue; pb = o; dirP = d; achou = true;
            }
        sb.AppendLine(achou ? $"pista livre em {pb} rumo {dirP}" : "SEM PISTA LIVRE");
        var origem = b.transform.position; float yawOrig = PipaVerse.Tri.YawDe(b.transform.forward);
        b.Estacionar(pb, PipaVerse.Tri.YawDe(dirP)); yield return new WaitForSeconds(0.3f);
        j.Teleportar(b.transform.position - b.transform.right * 0.8f); yield return new WaitForSeconds(0.8f);
        sb.AppendLine($"bike {b.name} em {b.transform.position} frente {b.transform.forward}; montou={pd.AlternarMontar(true)}"); yield return new WaitForSeconds(2.2f);
        PipaVerse.Pedalar.FrenteTeste = 1f; PipaVerse.Pedalar.CorrerTeste = true; PipaVerse.Pedalar.LadoTeste = 0f;
        Vector3 p0 = j.Posicao; float th0 = b.Theta, t0 = Time.time, rollMax = -99f, rollMin = 99f, arco = 0f; var pAnt = j.Posicao;
        for (float t = 0; t < 9f; t += Time.deltaTime) {
            float roll = Mathf.DeltaAngle(0f, b.transform.eulerAngles.z); arco += Vector3.Distance(new Vector3(j.Posicao.x, 0, j.Posicao.z), new Vector3(pAnt.x, 0, pAnt.z)); pAnt = j.Posicao;
            if (t > 6f) { rollMax = Mathf.Max(rollMax, roll); rollMin = Mathf.Min(rollMin, roll); }
            foreach (var m in new[] { 2f, 4f, 5.5f, 7f, 8.8f }) if (Mathf.Abs(t - m) < 0.017f) {
                float dtm = Time.time - t0; var p = j.Posicao;
                float vel = arco / dtm, rpm = (b.Theta - th0) / (2 * Mathf.PI) / dtm * 60f;
                sb.AppendLine($"  t={t:F1} vel={vel:F2} m/s cadência={rpm:F0} rpm clipe={j.PoseClipe} roll={roll:F1}° pos={p}");
                p0 = p; th0 = b.Theta; t0 = Time.time; arco = 0f;
            }
            yield return null;
        }
        sb.AppendLine($"  balanço da bike no sprint: {rollMin:F1}° .. {rollMax:F1}° (esperado ±6°)");
        PipaVerse.Pedalar.FrenteTeste = 0f; PipaVerse.Pedalar.CorrerTeste = false; yield return new WaitForSeconds(5f);
        pd.AlternarMontar(false); yield return new WaitForSeconds(3f);
        PipaVerse.Pedalar.FrenteTeste = null; PipaVerse.Pedalar.CorrerTeste = null; PipaVerse.Pedalar.LadoTeste = null;
        b.Estacionar(origem, yawOrig);                                   // devolve a bike ao lugar dela
        sb.AppendLine($"  desceu: ativo={pd.Ativo}; bike devolvida a {origem}"); sb.AppendLine("FIM");
        System.IO.File.WriteAllText(LOG, sb.ToString());
    }
    j.StartCoroutine(Rot()); return "teste bike iniciado";
} }
