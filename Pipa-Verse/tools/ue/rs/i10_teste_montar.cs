using UnityEngine; using System.Linq;
// 29/10 ITEM 10 — EM PLAY: para cada BMX "*_bicicletario_*": jogador 0,8 m à esquerda da bike, E (AlternarMontar), espera o
// montar, confere que montou NESSA bike, desce, confere que desceu e onde a bike ficou (pneu no chão por raio). Prints no montar.
public static class Script {
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/item10_mais_bikes/";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = PipaVerse.Jogador.Atual ?? Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    var pd = j.GetComponent<PipaVerse.Pedalar>(); var sb = new System.Text.StringBuilder(); System.IO.File.Delete(D + "play_pronto.txt");
    var bikes = PipaVerse.Bicicleta.Todos.Where(b => b.name.Contains("_bicicletario_")).OrderBy(b => b.name).ToList();
    sb.AppendLine($"bikes do bicicletário ativas no Play: {bikes.Count}");
    System.Collections.IEnumerator Rec() {
      int k = 0;
      foreach (var b in bikes) { k++;
        if (pd.Ativo) { pd.Desmontar(); yield return new WaitForSeconds(0.5f); }
        var p0 = b.transform.position; var r0 = b.transform.rotation;
        j.Teleportar(p0 - b.transform.right * 0.8f); j.Virar(PipaVerse.Tri.YawDe(b.transform.right)); yield return new WaitForSeconds(0.8f);
        float dist = pd.DistanciaBike(); bool pediu = pd.AlternarMontar(true);
        yield return new WaitForSeconds(0.45f);
        if (k <= 2) { ScreenCapture.CaptureScreenshot(D + $"fotos/PLAY_montando_{k}.png"); }
        float t0 = Time.time; while (pd.Animando && Time.time - t0 < 6f) yield return null;
        bool montou = pd.Ativo && pd.Bike == b; float tMontar = Time.time - t0 + 0.45f;
        yield return new WaitForSeconds(0.6f);
        if (k <= 2) { ScreenCapture.CaptureScreenshot(D + $"fotos/PLAY_montado_{k}.png"); yield return new WaitForSeconds(0.3f); }
        pd.AlternarMontar(false); t0 = Time.time; while (pd.Ativo && Time.time - t0 < 6f) yield return null; bool desceu = !pd.Ativo;
        yield return new WaitForSeconds(1.5f);
        // pneu × chão depois de descer (raio sob o vértice mais baixo de cada roda)
        string pn = "";
        foreach (var r in b.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.Contains("Wheel"))) { var M = r.transform.localToWorldMatrix; float my = 99; Vector3 pt = Vector3.zero;
          foreach (var v in r.GetComponent<MeshFilter>().sharedMesh.vertices) { var w = M.MultiplyPoint3x4(v); if (w.y < my) { my = w.y; pt = w; } }
          float ch = float.MinValue; foreach (var h in Physics.RaycastAll(pt + Vector3.up * 0.5f, Vector3.down, 1.5f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) if (h.collider.GetComponentInParent<PipaVerse.Bicicleta>() == null) ch = Mathf.Max(ch, h.point.y);
          pn += $"{r.name} {(my - ch) * 1000:F1}mm "; }
        sb.AppendLine($"{b.name}: alcance E {dist:F2} m, pediu={pediu}, montou nesta={montou} ({tMontar:F1} s), desceu={desceu}, bike andou {Vector3.Distance(p0, b.transform.position) * 100:F0} cm, giro {Quaternion.Angle(r0, b.transform.rotation):F1}°, pneus {pn}");
        // devolve a bike exatamente para a vaga (no Play não grava nada)
        b.transform.SetPositionAndRotation(p0, r0);
      }
      System.IO.File.WriteAllText(D + "play_teste.txt", sb.ToString()); System.IO.File.WriteAllText(D + "play_pronto.txt", "ok");
    }
    j.StartCoroutine(Rec()); return "teste iniciado com " + bikes.Count + " bikes";
  }
}
