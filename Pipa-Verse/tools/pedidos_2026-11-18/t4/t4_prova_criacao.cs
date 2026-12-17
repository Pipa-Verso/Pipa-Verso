// 20/10/2026 T4 — prova em MODO DE EDIÇÃO (sem Play, sem salvar a cena): monta o avatar do save do Eduardo longe do mapa,
// veste peças da Reelo Wear como o jogo veste (RoupasGenies.Vestir) e compara o comportamento ANTIGO (OcultarVagas só)
// com o NOVO (VagasDeFora: esconde a peça do catálogo + recorta o corpo base sob a roupa da loja). Conta por vaga e
// tira foto de frente de cada caso. Tudo o que é criado é destruído na mesma chamada.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T4/";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T4/fotos/";
  public static string Run() {
    if (Application.isPlaying) return "em Play: não rodo";
    System.IO.Directory.CreateDirectory(FOTOS);
    var save = System.IO.File.ReadAllText(DIR + "jogador.json.copia");
    var ficha = (string)Newtonsoft.Json.Linq.JObject.Parse(save)["avatarGenies"];
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(FindObjectsInactive.Include);
    var defs = jogo.roupasGenies.Where(d => d != null && d.modelo != null).ToDictionary(d => d.id);
    var antesRaizes = new HashSet<GameObject>(UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects());
    var criados = new List<Object>();
    var sb = new StringBuilder();
    bool fogAntes = RenderSettings.fog;
    try {
      int camada = PipaVerse.Tri.CamadaJogador;
      var raizGo = PipaVerse.AvatarProprio.MontadorAvatar.Montar(ficha, "T4_prova_avatar"); criados.Add(raizGo);
      // num pai a 900 m de altura: a remontagem devolve a raiz do esqueleto à posição local de repouso (0)
      var base0 = new GameObject("T4_prova_base"); criados.Add(base0); base0.transform.position = new Vector3(0f, 900f, 0f);
      var raiz = raizGo.transform; raiz.SetParent(base0.transform, false); raiz.localPosition = Vector3.zero; raiz.localRotation = Quaternion.identity;
      foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = camada;
      var mont = raizGo.GetComponent<PipaVerse.AvatarProprio.AvatarMontado>();
      // câmera e luz temporárias (modo de edição: permitido)
      var camGo = new GameObject("T4_prova_cam"); criados.Add(camGo); var cam = camGo.AddComponent<Camera>();
      cam.cullingMask = 1 << camada; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.6f, 0.68f);
      cam.fieldOfView = 24f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 50f;
      var luzGo = new GameObject("T4_prova_luz"); criados.Add(luzGo); var luz = luzGo.AddComponent<Light>(); luz.type = LightType.Directional; luz.intensity = 1.3f; luz.cullingMask = 1 << camada;
      luzGo.transform.rotation = Quaternion.Euler(25f, 160f, 0f);
      var rt = new RenderTexture(900, 1200, 24); criados.Add(rt); cam.targetTexture = rt;
      RenderSettings.fog = false;
      // de frente: o avatar olha para +Z
      var rs0 = raiz.GetComponentsInChildren<SkinnedMeshRenderer>(); var bb = rs0[0].bounds; foreach (var r0 in rs0) bb.Encapsulate(r0.bounds);
      var hips = raiz.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Hips" || t.name == "HipsBind");
      var pe = raiz.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "LeftFoot" || t.name == "LeftFootBind");
      var cab = raiz.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Head" || t.name == "HeadBind");
      sb.AppendLine($"bounds {bb.center} {bb.size} | quadril {hips?.position} pé {pe?.position} cabeça {cab?.position} | camada {camada} renderers {rs0.Length} camadas {string.Join(",", rs0.Select(x => x.gameObject.layer).Distinct())}");
      var centro = cab != null && pe != null ? (cab.position + pe.position) * 0.5f : bb.center;
      float alt = cab != null && pe != null ? Mathf.Abs(cab.position.y - pe.position.y) + 0.3f : 1.9f;
      var frente = hips != null ? Vector3.ProjectOnPlane(raiz.forward, Vector3.up).normalized : Vector3.forward;
      cam.transform.position = centro + frente * (alt * 0.5f / Mathf.Tan(12f * Mathf.Deg2Rad) + 0.3f); cam.transform.LookAt(centro);

      // ---- tela de criação: o avatar veste blusa+calça da loja (como o JogoDemo veste) e o jogador escolhe peças do catálogo
      const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
      var catA = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia;
      string camisa = catA.Lista(PipaVerse.AvatarProprio.TipoPeca.Roupa, "Shirt").First().id;
      string short_ = catA.Lista(PipaVerse.AvatarProprio.TipoPeca.Roupa, "Shorts").First().id;
      System.Func<(GameObject, GameObject)> vestirLoja = () => {
        mont.OcultarVagas(true, true);
        var a = PipaVerse.Demo.RoupasGenies.Vestir(raiz, defs["roupa_shirt_1_ad"].modelo, camada);
        var b = PipaVerse.Demo.RoupasGenies.Vestir(raiz, defs["roupa_pants_1_ad"].modelo, camada);
        LimparClones(antesRaizes, criados); mont.VagasDeFora(a, b, false); return (a, b); };
      var fichaOrig = new List<string>(mont.pecas);
      // ANTIGO: só m.Vestir (o que a célula fazia)
      var (la, lb) = vestirLoja();
      sb.AppendLine($"CRIAÇÃO loja vestida: {Medir(mont, raiz, defs)}"); Foto(cam, rt, "criacao_0_loja");
      mont.Vestir(camisa);
      sb.AppendLine($"CRIAÇÃO ANTES  clicou Camisa do catálogo: {Medir(mont, raiz, defs)}"); Foto(cam, rt, "criacao_1_antes_camisa");
      Object.DestroyImmediate(la); Object.DestroyImmediate(lb); mont.VagasDeFora(null, null, false);
      mont.pecas.Clear(); mont.pecas.AddRange(fichaOrig); mont.Remontar();
      // NOVO: CriacaoGenies de verdade (componente temporário ligado a este avatar)
      (la, lb) = vestirLoja();
      var cgGo = new GameObject("T4_prova_criacao"); criados.Add(cgGo);
      var aj = cgGo.AddComponent<PipaVerse.Avatares.AvatarJogador>();
      typeof(PipaVerse.Avatares.AvatarJogador).GetField("<Raiz>k__BackingField", BF).SetValue(aj, raiz);
      typeof(PipaVerse.Avatares.AvatarJogador).GetField("montado", BF).SetValue(aj, mont);
      var cg = cgGo.AddComponent<PipaVerse.Demo.CriacaoGenies>();
      var tCg = typeof(PipaVerse.Demo.CriacaoGenies);
      tCg.GetField("avatar", BF).SetValue(cg, aj);
      tCg.GetField("roupasLocais", BF).SetValue(cg, jogo.roupasGenies);
      int chamadas = 0; cg.aoCatalogoNaVaga = (c, b) => chamadas++;
      System.Action<string, string> clicar = (categoria, id) => {   // o que a célula de roupa faz agora
        tCg.GetMethod("LimparRoupaLocalDaCategoria", BF).Invoke(cg, new object[] { categoria });
        tCg.GetMethod("MarcarVagaDoCatalogo", BF).Invoke(cg, new object[] { categoria });
        if (mont.Vestida(id)) mont.Tirar(id); else mont.Vestir(id);
        tCg.GetMethod("SincronizarVagasDeFora", BF).Invoke(cg, null); };
      clicar("Shirt", camisa);
      sb.AppendLine($"CRIAÇÃO DEPOIS clicou Camisa do catálogo: {Medir(mont, raiz, defs)} | aoCatalogoNaVaga chamado {chamadas}x"); Foto(cam, rt, "criacao_2_depois_camisa");
      clicar("Shorts", short_);
      sb.AppendLine($"CRIAÇÃO DEPOIS clicou Short do catálogo: {Medir(mont, raiz, defs)} | aoCatalogoNaVaga chamado {chamadas}x"); Foto(cam, rt, "criacao_3_depois_short");
      Object.DestroyImmediate(la); Object.DestroyImmediate(lb); mont.VagasDeFora(null, null, false);
      mont.pecas.Clear(); mont.pecas.AddRange(fichaOrig); mont.Remontar();
      sb.AppendLine($"\nvolta sem roupa da loja: {Medir(mont, raiz, defs)}");
    } catch (System.Exception e) { sb.AppendLine("ERRO " + e); }
    finally {
      RenderSettings.fog = fogAntes;
      foreach (var o in criados) if (o != null) Object.DestroyImmediate(o);
      LimparClones(antesRaizes, null);
    }
    var sobra = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Count(g => !antesRaizes.Contains(g));
    sb.AppendLine($"objetos que sobraram na cena: {sobra}");
    System.IO.File.WriteAllText(DIR + "prova_edicao.txt", sb.ToString());
    return "ok sobra=" + sobra;
  }

  static void LimparClones(HashSet<GameObject> antes, List<Object> criados) {
    foreach (var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
      if (!antes.Contains(g) && g.name.EndsWith("(Clone)")) Object.DestroyImmediate(g);
  }

  static string Ficha(PipaVerse.AvatarProprio.AvatarMontado m) {
    var cat = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia;
    return string.Join(", ", m.pecas.Where(id => cat.Entrada(id)?.tipo == PipaVerse.AvatarProprio.TipoPeca.Roupa).Select(id => cat.Entrada(id).categoria));
  }

  static string Medir(PipaVerse.AvatarProprio.AvatarMontado m, Transform raiz, Dictionary<string, PipaVerse.Demo.RoupaGeniesDef> defs) {
    var cat = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia;
    var porNome = new Dictionary<string, string>();
    foreach (var id in m.pecas) { var p = cat.Peca(id); var e = cat.Entrada(id); if (p != null && e != null && e.tipo == PipaVerse.AvatarProprio.TipoPeca.Roupa) porNome[p.name] = e.categoria; }
    var cima = new HashSet<string>(); var baixo = new HashSet<string>(); int tRoupaBase = 0, tPele = 0; var rb = new List<string>();
    void Por(string vaga, string x) { if (vaga == "cima" || vaga == "inteira") cima.Add(x); if (vaga == "baixo" || vaga == "inteira") baixo.Add(x); }
    foreach (var r in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      if (!r.enabled || r.sharedMesh == null) continue;
      var pai = r.transform.parent;
      if (pai != null && pai.name.StartsWith("roupa_genies_")) { var d = defs.Values.FirstOrDefault(x => pai.name == "roupa_genies_" + x.modelo.name); if (d != null) Por(d.parte, "loja:" + d.id); continue; }
      var nm = r.name; int us = nm.LastIndexOf('_'); var b0 = us > 0 ? nm.Substring(0, us) : nm;
      if (porNome.TryGetValue(b0, out var catg)) { Por(PipaVerse.AvatarProprio.AvatarMontado.Vaga(catg), "catálogo:" + catg); continue; }
      if (nm.StartsWith("AvatarBase")) { m.papeis.TryGetValue(r, out var pp); int nt = r.sharedMesh.triangles.Length / 3;
        if (pp == "roupa") { tRoupaBase += nt; rb.Add(nm.Substring(us) + ":" + nt); } else if (pp == "pele") tPele += nt; }
    }
    return $"vaga cima={cima.Count} [{string.Join(",", cima)}] baixo={baixo.Count} [{string.Join(",", baixo)}] | corpo base visível: regata/cueca {tRoupaBase} tri [{string.Join(",", rb)}], pele {tPele} tri";
  }

  static void Foto(Camera cam, RenderTexture rt, string nome) {
    cam.Render();
    var ant = RenderTexture.active; RenderTexture.active = rt;
    var tx = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tx.Apply();
    RenderTexture.active = ant;
    System.IO.File.WriteAllBytes(FOTOS + "t4_" + nome + ".png", tx.EncodeToPNG()); Object.DestroyImmediate(tx);
  }
}
