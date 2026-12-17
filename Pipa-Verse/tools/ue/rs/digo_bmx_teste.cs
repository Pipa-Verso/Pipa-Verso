using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Linq;
// Em Play (11/10): dispara só a chegada de BMX do Digo novo (DigoNaBike) ao lado do jogador e fotografa pedalando, parado,
// descendo e no fim; mede a altura do quadril da cópia e se o pé fica perto do pedal. Saída: tools/ue/fotos_digo_novo/c_*.png
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    var digo = (GameObject.Find("Moradores/Digo") ?? GameObject.Find("Digo")).GetComponent<PipaVerse.Personagem>();
    var bmx = GameObject.Find("BMX_Preta_mirante") ?? GameObject.Find("BMX_Lilas_campinho"); if (bmx == null) return "sem BMX";
    string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_digo_novo/"; var sb = new StringBuilder();
    void Salvar() => System.IO.File.WriteAllText(F + "log_bmx.txt", sb.ToString());
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jogo); var t = rig.GetType();
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(3); System.IO.File.WriteAllBytes(F + "c_" + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
    IEnumerator Rot() {
        var fr = j.transform.forward; fr.y = 0; fr.Normalize(); var di = Vector3.Cross(Vector3.up, fr).normalized;
        var parada = j.Posicao + fr * 2.8f; var inicio = parada - di * 12f;     // passa da esquerda para a direita, na frente do jogador
        bool fim = false; Vector3 pes = Vector3.zero;
        var d = PipaVerse.Demo.DigoNaBike.Comecar(inicio, parada, digo, bmx, (p, y) => { fim = true; pes = p; });
        if (d == null) { sb.AppendLine("Comecar devolveu null"); Salvar(); yield break; }
        var mod = d.transform.Find("digo_na_bike"); Transform O(string n) => PipaVerse.Tri.Achar(mod, n);
        int k = 0; float tt = 0;
        while (!fim && tt < 20f) {
            var al = parada - j.Posicao; al.y = 0; al.Normalize();
            var alv = d.transform.Find("digo_na_bike").position - j.Posicao; alv.y = 0; alv.Normalize(); t.GetField("yaw").SetValue(rig, Mathf.Atan2(alv.x, -alv.z)); t.GetField("pitch").SetValue(rig, 0.12f); t.GetField("distancia")?.SetValue(rig, 1.2f);
            tt += Time.deltaTime;
            if (tt > 0.6f * (k + 1) && k < 30) {
                var fase = typeof(PipaVerse.Demo.DigoNaBike).GetField("fase", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(d);
                var bk = GameObject.Find("BMX_do_Digo");
                var ped = bk ? bk.GetComponentsInChildren<Transform>().Where(x => x.name.StartsWith("Pedal")).Select(x => x.position).ToArray() : new Vector3[0];
                var pe = O("RightToeBase").position; float dp = ped.Length > 0 ? ped.Min(p => Vector3.Distance(p, pe)) : -1;
                sb.AppendLine($"{tt:F1}s {fase}: quadril {O("Hips").position.y - bk.transform.position.y:F3} m acima da bike, ponta do pé D → pedal mais perto {dp:F3} m");
                yield return Foto($"{k:00}_{fase}"); k++; Salvar();
            }
            yield return null;
        }
        sb.AppendLine($"fim: {fim}, pés do Digo em {pes}"); sb.AppendLine("FIM"); Salvar();
        Object.Destroy(d.gameObject); var b2 = GameObject.Find("BMX_do_Digo"); if (b2) Object.Destroy(b2);
    }
    j.StartCoroutine(Rot()); return "teste da BMX iniciado";
} }
