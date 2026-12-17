// 17/10/2026 (grind, diagnóstico): em Play, já na cidade (rodas_entrar.cs), monta o skate na pista da Vila e
// testa kickflip (vaga 1), tre flip (vaga 2) e boardslide no flatbar (vaga 3): mede o giro máximo do shape no voo, se pousou,
// se entrou no trilho e quanto deslizou; fotos em tools/ue/fotos_manobras. Vagas só em memória (o save não muda).
using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Linq;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var sk = j.GetComponent<PipaVerse.Skate>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var meu = (PipaVerse.Skateboard)typeof(PipaVerse.Jogo).GetField("meuSkate", F).GetValue(jogo);
    string P = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_manobras/"; System.IO.Directory.CreateDirectory(P);
    foreach (var f in System.IO.Directory.GetFiles(P)) System.IO.File.Delete(f);
    var vagas = new[] { "kickflip", "tre_flip", "boardslide", "manual" };
    PipaVerse.Skate.ManobraNaVaga = i => vagas[i];
    var rel = new StringBuilder(); var rig = typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jogo);
    var pista = GameObject.Find("Pontos/pista_skate_vila").transform;
    var trilho = GameObject.Find("Lojas_Rodas/PF_pista_skate_vila/Grind/Grind_rail_flatbar").transform;
    void V(float v) => typeof(PipaVerse.Skate).GetField("v", F).SetValue(sk, v);
    object Campo(string n) => typeof(PipaVerse.Skate).GetField(n, F).GetValue(sk);
    void Camera(Vector3 alvo, Vector3 de) { var d = alvo - de; rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(d.x, -d.z)); rig.GetType().GetField("pitch").SetValue(rig, -0.15f); }
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(P + n + ".png", t.EncodeToPNG()); Object.Destroy(t); }
    IEnumerator Montar(Vector3 p, Vector3 frente) {
      if (sk.Ativo) sk.Desmontar(); yield return null;
      meu.Estacionar(p, PipaVerse.Tri.YawDe(frente)); j.Teleportar(p + Vector3.Cross(Vector3.up, frente).normalized * -0.6f); yield return new WaitForSeconds(0.5f);
      sk.AlternarMontar(true); yield return new WaitForSeconds(0.6f);
    }
    IEnumerator Ar(int vaga, string nome) {
      var frente = pista.right; var p = pista.TransformPoint(new Vector3(-6f, 0f, -2f));
      yield return Montar(p, frente); V(4.5f); yield return new WaitForSeconds(0.3f);
      sk.vaga = vaga; float maxAng = 0f; bool voou = false; int fotos = 0; float t0 = Time.time;
      while (Time.time - t0 < 1.6f) {
        V(4.5f); var b = meu.transform; float ang = Quaternion.Angle(b.rotation, Quaternion.LookRotation(PipaVerse.Tri.Frente((float)Campo("yaw")), Vector3.up));
        maxAng = Mathf.Max(maxAng, ang); if (sk.NoAr) voou = true;
        Camera(b.position, b.position - Vector3.Cross(Vector3.up, frente) * 3f);
        if (sk.NoAr && fotos < 4 && Time.time - t0 > 0.12f + fotos * 0.07f) { yield return Foto($"{nome}_{fotos}"); fotos++; }
        yield return null;
      }
      rel.AppendLine($"{nome}: voou={voou} giro máximo do shape {maxAng:0}° | fakie={Campo("fakie")} virado={Campo("shapeVirado")} | no chão={!sk.NoAr}");
    }
    IEnumerator Grind() {
      var a = trilho.position - trilho.forward * 2.5f; var lado = Vector3.Cross(Vector3.up, trilho.forward).normalized;
      var p = a - trilho.forward * 0.6f; p.y = pista.position.y + 0.1f;
      yield return Montar(p, trilho.forward); V(5f); yield return new WaitForSeconds(0.25f);
      sk.vaga = 2; float t0 = Time.time, tg = 0f; bool entrou = false; Vector3 ini = Vector3.zero, fim = Vector3.zero; int fotos = 0;
      while (Time.time - t0 < 3f) {
        bool g = (bool)Campo("grindando");
        if (sk.NoAr) { var pc = j.transform.position - Vector3.up * meu.AlturaShape; var d = trilho.forward; var w = pc - (trilho.position - d * 2.9f); float s = Mathf.Clamp(Vector3.Dot(w, d), 0.15f, 5.65f); var pt = trilho.position - d * 2.9f + d * s; rel.AppendLine($"   ar: s={Vector3.Dot(w, d):0.00} dh={new Vector2(pc.x - pt.x, pc.z - pt.z).magnitude:0.00} dy={pc.y - pt.y:0.00} armado={Campo("grindArmado")}"); }
        if (g && !entrou) { entrou = true; ini = j.transform.position; }
        if (g) { tg += Time.deltaTime; fim = j.transform.position; if (fotos < 3 && tg > 0.1f + fotos * 0.25f) { Camera(meu.transform.position, meu.transform.position - lado * 3f); yield return Foto($"boardslide_{fotos}"); fotos++; } }
        yield return null;
      }
      rel.AppendLine($"boardslide: entrou no trilho={entrou} deslizou {Vector3.Distance(ini, fim):0.00} m em {tg:0.00} s | shape→trilho {Vector3.Distance(meu.transform.position, trilho.position):0.00} m no fim");
    }
    IEnumerator Tudo() {
      yield return new WaitForSeconds(1f);
      yield return Grind();
      if (sk.Ativo) sk.Desmontar();
      System.IO.File.WriteAllText(P + "relatorio.txt", rel.ToString()); System.IO.File.WriteAllText(P + "pronto.txt", "ok");
    }
    j.StartCoroutine(Tudo()); return "teste iniciado";
  }
}
