var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var cc = j.GetComponent<UnityEngine.CharacterController>();
var raiz = "D:/Pipa Verse/Pipa-Verse/tools/";
var rotas = new System.Collections.Generic.List<(string nome, System.Collections.Generic.List<UnityEngine.Vector3> pts)>();
foreach (var arq in new[] { "escadas_laje_plano.json", "escadas_ferro_plano.json" })
foreach (Newtonsoft.Json.Linq.JObject e in Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(raiz + arq))["escadas"])
{
    var pts = new System.Collections.Generic.List<UnityEngine.Vector3>();
    foreach (Newtonsoft.Json.Linq.JObject s in e["segmentos"])
    {
        var a = new UnityEngine.Vector3((float)s["ax"], (float)s["ay"], (float)s["az"]); var d = new UnityEngine.Vector3((float)s["dx"], 0, (float)s["dz"]);
        bool lance = (bool)s["lance"]; float comp = (float)s["comp"];
        if (pts.Count == 0) pts.Add(a - d * 1.2f);
        if (!lance && arq.Contains("ferro") && (float)s["largura"] > 1f) { pts.Add(a + d * (comp * 0.5f)); continue; } // patamar duplo do zigue-zague: passa pelo meio
        if (lance) { pts.Add(a + d * 0.05f); pts.Add(a + d * (comp - 0.05f)); }
        else pts.Add(a + d * (comp * 0.5f));                                      // patamar: pelo meio (as pontas têm guarda-corpo)
    }
    // sai para dentro da laje
    var ul = (Newtonsoft.Json.Linq.JObject)e["segmentos"].Last; var f = new UnityEngine.Vector3((float)ul["fx"], 0, (float)ul["fz"]);
    var fim = pts[pts.Count - 1]; pts.Add(fim - f * 1.6f);
    if (System.Array.IndexOf(new[]{2018,2021}, (int)e["id"]) >= 0) rotas.Add(((string)e["id"].ToString() + "_" + e["predio"], pts));
}
var sb = new System.Text.StringBuilder();
System.Func<UnityEngine.Vector3, string> Diag = (dd) => {
    var p = j.Posicao; float r = cc.radius, h = cc.height; var c0 = j.transform.position + cc.center;
    var p1 = c0 + UnityEngine.Vector3.up * (h * 0.5f - r); var p2 = c0 - UnityEngine.Vector3.up * (h * 0.5f - r);
    string o = $"[centro={c0:F2} r={r:F2} h={h:F2} step={cc.stepOffset:F2} slope={cc.slopeLimit}] hits:";
    foreach (var hh in UnityEngine.Physics.CapsuleCastAll(p1, p2, r * 0.98f, dd.normalized, 0.3f, ~0, UnityEngine.QueryTriggerInteraction.Ignore))
        if (hh.collider != cc) o += $" {hh.collider.name}(raiz {hh.collider.transform.root.name}) pt={hh.point:F2} n={hh.normal:F2};";
    foreach (var hh in UnityEngine.Physics.OverlapCapsule(p1 + UnityEngine.Vector3.up * 0.15f, p2 + UnityEngine.Vector3.up * 0.15f, r, ~0, UnityEngine.QueryTriggerInteraction.Ignore))
        if (hh != cc) o += $" OV:{hh.name}({hh.transform.root.name});";
    return o; };
System.Collections.IEnumerator Rec()
{
    foreach (var r in rotas)
    {
        cc.enabled = false; j.transform.position = r.pts[0] + UnityEngine.Vector3.up * 0.3f; cc.enabled = true;
        yield return new UnityEngine.WaitForSeconds(0.4f);
        int k = 1; float t0 = UnityEngine.Time.time, parado = 0f; var ant = j.Posicao; string res = "OK"; int calc = 0, quadros = 0;
        while (k < r.pts.Count)
        {
            var alvo = r.pts[k]; var d = alvo - j.Posicao; d.y = 0;
            if (d.magnitude < 0.25f) { k++; continue; }
            PipaVerse.Jogo.DirTeste = d.normalized;
            yield return null; quadros++; if (j.EscadaCalculada) calc++;
            var mv = j.Posicao - ant; mv.y = 0; ant = j.Posicao;
            parado = mv.magnitude < 0.002f ? parado + UnityEngine.Time.deltaTime : 0f;
            if (parado > 1.0f) { res = Diag(d) + $" TRAVOU ponto {k}/{r.pts.Count - 1} em {j.Posicao:F2} alvo {alvo:F2}"; break; }
            if (UnityEngine.Time.time - t0 > 45f) { res = $"TEMPO ponto {k}/{r.pts.Count - 1} em {j.Posicao:F2}"; break; }
        }
        sb.AppendLine($"{r.nome}: {res} y={j.Posicao.y:F2} anim_escada={(quadros > 0 ? 100 * calc / quadros : 0)}%");
    }
    PipaVerse.Jogo.DirTeste = null;
    System.IO.File.WriteAllText(raiz + "ue/log_diag.txt", sb.ToString());
}
j.StartCoroutine(Rec());
return "rotas=" + rotas.Count;
