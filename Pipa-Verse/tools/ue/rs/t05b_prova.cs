using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections;
// T05 (21/10, 2ª tentativa): prova com o CÓDIGO COMPILADO do jogo (Objetos.Prender → FixarAmarelinha, Morador.Reposicionar →
// SincronizarVisual → SeguirPes, Objetos.AtualizarObjeto) num CLONE temporário da "Criança na amarelinha 1". Nada é salvo.
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T05_amarelinha/tentativa2/";
  static System.Type T(string n) => System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(n)).First(x => x != null);
  const BindingFlags BF = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
  static Camera cam;
  static string Foto(string nome, Vector3 de, Vector3 para) {
    cam.transform.position = de; cam.transform.LookAt(para);
    var rt = RenderTexture.GetTemporary(1400, 900, 24); cam.targetTexture = rt; cam.Render();
    RenderTexture.active = rt; var t = new Texture2D(1400, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1400, 900), 0, 0); t.Apply();
    var f = PASTA + nome + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG());
    RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
    return f + "\n";
  }
  // vértices dos pés (malha até 0,25 m acima da sola) dentro do retângulo do desenho (1 × 3 m)
  static string Pes(Transform k, Transform piv, string rot) {
    int dentro = 0, n = 0; float minDist = 99f, sola = float.PositiveInfinity;
    var pts = new System.Collections.Generic.List<Vector3>();
    foreach (var r in k.GetComponentsInChildren<Renderer>()) {
      if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
      Mesh m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
      if (m == null || !m.isReadable) continue;
      Mesh baked = m; if (r is SkinnedMeshRenderer sk2) { baked = new Mesh(); sk2.BakeMesh(baked, true); }
      foreach (var v in baked.vertices) { var w = r.transform.TransformPoint(v); pts.Add(w); sola = Mathf.Min(sola, w.y); }
      if (baked != m) Object.DestroyImmediate(baked);
    }
    foreach (var w in pts) {
      if (w.y > sola + 0.25f) continue; n++;
      var l = piv.InverseTransformPoint(w);
      float dx = Mathf.Max(0f, Mathf.Abs(l.x) - 0.5f), dz = Mathf.Max(0f, Mathf.Abs(l.z) - 1.5f);
      if (dx == 0f && dz == 0f) dentro++;
      minDist = Mathf.Min(minDist, Mathf.Sqrt(dx * dx + dz * dz));
    }
    return $"  {rot}: vertices dos pes={n} DENTRO do desenho={dentro} distancia minima pe->borda do desenho={minDist:F3} m (sola y={sola:F3})\n";
  }
  public static string Run() {
    string s = "";
    var tMor = T("PipaVerse.Morador"); var tObj = T("PipaVerse.Objetos"); var tMat = T("PipaVerse.MateriaisBase"); var tTri = T("PipaVerse.Tri");
    var margem = tObj.GetField("AMARELINHA_MARGEM", BF);
    s += "codigo compilado: AMARELINHA_MARGEM=" + (margem != null ? margem.GetRawConstantValue() : "??") + "\n";
    var kid = Resources.FindObjectsOfTypeAll<Transform>().First(t => t.name == "Criança na amarelinha 1" && t.gameObject.scene.IsValid());
    var kid2 = Resources.FindObjectsOfTypeAll<Transform>().First(t => t.name == "Criança na amarelinha 2" && t.gameObject.scene.IsValid());
    var cena = kid.gameObject.scene; bool sujaAntes = cena.isDirty;
    var posOrig = kid.position; var rotOrig = kid.rotation;
    // clone temporário (não salvo) com Morador do jogo
    var clone = Object.Instantiate(kid.gameObject, kid.parent); clone.name = "t05_clone"; clone.hideFlags = HideFlags.DontSave;
    clone.transform.SetPositionAndRotation(posOrig, rotOrig);
    foreach (var mb in clone.GetComponentsInChildren<MonoBehaviour>()) if (mb != null) mb.enabled = false;
    // pose: um clipe de espera do próprio personagem (sem T-pose)
    var pers = kid.GetComponent("Personagem"); var clipes = (AnimationClip[])pers.GetType().GetField("clipes").GetValue(pers);
    s += "clipes: " + string.Join(",", clipes.Where(c => c != null).Select(c => c.name)) + "\n";
    var clip = clipes.FirstOrDefault(c => c != null && c.name.ToLower().Contains("amarel")) ?? clipes.FirstOrDefault(c => c != null && (c.name.ToLower().Contains("idle") || c.name.ToLower().Contains("espera")));
    var modelo = clone.GetComponentInChildren<Animator>() != null ? clone.GetComponentInChildren<Animator>().gameObject : clone.transform.GetChild(0).gameObject;
    if (clip != null) { clip.SampleAnimation(modelo, clip.length * 0.3f); s += "pose do clone: " + clip.name + "\n"; }
    var mo = clone.AddComponent(tMor);
    tMor.GetField("info", BF).SetValue(mo, clone.GetComponent("MoradorInfo"));
    tMor.GetField("model", BF)?.SetValue(mo, clone.GetComponent("Personagem"));
    var tri = tTri.GetMethod("YawDe", new[] { typeof(Transform) });
    float yaw = (float)tri.Invoke(null, new object[] { clone.transform });
    tMor.GetField("yaw", BF).SetValue(mo, yaw); tMor.GetField("basePos", BF).SetValue(mo, posOrig);
    // desenho igual ao do jogo (Objetos.Amarelinha usa Destroy, que não roda em edição: mesma malha/material montados aqui)
    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PipaVerse/Texturas/amarelinha.png");
    var mat = (Material)tMat.GetMethod("Unlit").Invoke(null, new object[] { Color.white, true, false }); mat.SetTexture("_BaseMap", tex);
    var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>()); q.name = "amarelinha_chao";
    q.transform.localRotation = Quaternion.Euler(90, 0, 0); q.transform.localScale = new Vector3(1f, 3f, 1f);
    q.GetComponent<MeshRenderer>().sharedMaterial = mat; q.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    var grupo = new GameObject("t05_grupo"); grupo.hideFlags = HideFlags.DontSave;
    var preso = tObj.GetMethod("Prender").Invoke(null, new object[] { mo, "amarelinha_chao", q, grupo.transform });
    var piv = (Transform)preso.GetType().GetField("pivot", BF).GetValue(preso);
    var listaProps = (IList)tMor.GetField("props", BF).GetValue(mo); listaProps.Add(preso);
    var fixo = piv.position; var fixoRot = piv.rotation;
    s += $"criança 1 pés={posOrig.ToString("F3")} yaw={yaw * Mathf.Rad2Deg:F1}° | desenho (Objetos.Prender do jogo): centro={fixo.ToString("F3")} rotY={fixoRot.eulerAngles.y:F1}\n";
    var frente = clone.transform.forward; var lado = clone.transform.right;
    var lp = piv.InverseTransformPoint(posOrig); s += $"  pés da criança 1 no espaço do desenho: x={lp.x:F3} z={lp.z:F3} (desenho vai de z=-1,5 a +1,5; CÉU em +z)\n";
    var lp2 = piv.InverseTransformPoint(kid2.position); s += $"  pés da criança 2 no espaço do desenho: x={lp2.x:F3} z={lp2.z:F3}\n";
    // chão sob o desenho: 15 pontos (3 × 5) comparados com a altura do desenho
    int mask = (int)tTri.GetField("MascaraCenario", BF).GetValue(null); float maxDif = 0f; string chaoTxt = "";
    for (int i = -1; i <= 1; i++) for (int j = -2; j <= 2; j++) {
      var p = piv.TransformPoint(new Vector3(i * 0.48f, 0f, j * 0.73f));
      if (Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out var h, 1.2f, mask, QueryTriggerInteraction.Ignore)) { float d = fixo.y - h.point.y; maxDif = Mathf.Max(maxDif, Mathf.Abs(d)); chaoTxt += $"{d * 100f:F1} "; }
      else chaoTxt += "SEMCHAO ";
    }
    s += $"  altura do desenho - chão (cm) em 15 pontos: {chaoTxt}| maior |dif|={maxDif * 100f:F1} cm\n";
    // teto sobre o desenho (toldo/galho): raio para cima
    int teto = 0; for (int j = -2; j <= 2; j++) if (Physics.Raycast(piv.TransformPoint(new Vector3(0, 0.05f, j * 0.73f)), Vector3.up, 6f, mask, QueryTriggerInteraction.Ignore)) teto++;
    s += $"  pontos com algo por cima (até 6 m): {teto}/5\n";
    s += "MEDIÇÃO 1 (lugar original):\n" + Pes(clone.transform, piv, "criança 1") + Pes(kid2, piv, "criança 2");
    cam = new GameObject("t05_cam_tmp").AddComponent<Camera>(); cam.gameObject.hideFlags = HideFlags.HideAndDontSave;
    cam.fieldOfView = 45; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400;
    kid.gameObject.SetActive(false);   // o clone fica no lugar dele durante as fotos
    var meio = fixo + Vector3.up * 0.3f;
    s += Foto("1_lugar_lado", fixo + lado * 5.5f + Vector3.up * 3.2f, meio);
    s += Foto("1_lugar_cima", fixo + Vector3.up * 8.5f + lado * 0.01f, fixo);
    s += Foto("1_lugar_atras_crianca", posOrig - frente * 4.5f + lado * 1.2f + Vector3.up * 2.4f, meio);
    // quadra verde do print 39: grama_obj12_df do outro lado da mureta (Colisor_1, topo 4,30), no MESMO nível (3,03);
    // a criança fica encostada na mureta, do lado da quadra, como no print
    Vector3 quadra = posOrig - lado * 3.0f; float melhor = 3.0f; string nomeQ = "";
    if (Physics.Raycast(quadra + Vector3.up * 1f, Vector3.down, out var hq, 3f, mask, QueryTriggerInteraction.Ignore)) { quadra = hq.point; nomeQ = hq.collider.name; }
    s += $"quadra (lado da quadra, a {melhor:F1} m): {quadra.ToString("F3")} colisor={nomeQ}\n";
    // simulação do caso do print 39: a criança vai parar na quadra (Reposicionar → SincronizarVisual → SeguirPes) e vira
    var repos = tMor.GetMethod("Reposicionar"); var seguir = tObj.GetMethod("SeguirPes"); var atual = tObj.GetMethod("AtualizarObjeto");
    float maxMov = 0f;
    foreach (var (pos, y) in new[] { (quadra, yaw), (quadra + Vector3.right * 0.7f, yaw + 1.2f), (quadra, yaw + Mathf.PI), (posOrig, yaw), (posOrig, yaw + Mathf.PI), (posOrig + frente * 0.4f, yaw + 0.6f) }) {
      repos.Invoke(mo, new object[] { pos, y }); seguir.Invoke(null, new object[] { preso, mo }); atual.Invoke(null, new object[] { preso, mo });
      maxMov = Mathf.Max(maxMov, Vector3.Distance(piv.position, fixo), Quaternion.Angle(piv.rotation, fixoRot));
    }
    s += $"desenho depois de 6 Reposicionar (quadra, girada, de volta ao lugar, de costas, 0,4 m à frente): maior deslocamento={maxMov:F4} (m ou °)\n";
    repos.Invoke(mo, new object[] { quadra, yaw }); atual.Invoke(null, new object[] { preso, mo });
    var cq = quadra + Vector3.up * 0.5f;
    s += "MEDIÇÃO 2 (criança na quadra):\n" + Pes(clone.transform, piv, "criança 1 na quadra");
    int giz = 0; foreach (var r in Physics.RaycastAll(quadra + Vector3.up * 2f, Vector3.down, 3f)) if (r.collider.name.Contains("amarelinha")) giz++;
    float distDes = Vector3.Distance(new Vector3(quadra.x, 0, quadra.z), new Vector3(fixo.x, 0, fixo.z));
    s += $"  distância horizontal criança(quadra) → centro do desenho = {distDes:F2} m; desenho continua em y={piv.position.y:F3}\n";
    s += Foto("2_quadra_crianca", cq - lado * 5f + frente * 2.5f + Vector3.up * 2.5f, cq + lado * 0.5f);
    s += Foto("2_quadra_e_desenho", (cq + fixo) * 0.5f - lado * 9f + Vector3.up * 9f, (cq + fixo) * 0.5f);
    // limpar (nada salvo)
    kid.gameObject.SetActive(true);
    Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(clone); Object.DestroyImmediate(grupo); Object.DestroyImmediate(mat);
    s += $"limpo: criança 1 de volta em {kid.position.ToString("F3")} ativa={kid.gameObject.activeSelf}; cena suja antes={sujaAntes} agora={cena.isDirty}\n";
    return s;
  }
  static Vector3 Tri(Vector3 v) => v;
}
