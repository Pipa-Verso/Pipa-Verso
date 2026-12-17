using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T05_amarelinha/";
  static Vector3 Frente(float y) => new Vector3(-Mathf.Sin(y), 0f, Mathf.Cos(y));
  static Vector3 Direita(float y) => new Vector3(-Mathf.Cos(y), 0f, -Mathf.Sin(y));
  static Quaternion Rot(float y) => Quaternion.Euler(0f, -y * Mathf.Rad2Deg, 0f);
  static int Mascara = ~((1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12));
  public static string Run() {
    string s = "";
    var kid = Resources.FindObjectsOfTypeAll<Transform>().First(t => t.name == "Criança na amarelinha 1" && t.gameObject.scene.IsValid());
    var kid2 = Resources.FindObjectsOfTypeAll<Transform>().First(t => t.name == "Criança na amarelinha 2" && t.gameObject.scene.IsValid());
    float yaw = Mathf.Atan2(-kid.forward.x, kid.forward.z);
    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PipaVerse/Texturas/amarelinha.png");
    var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("PipaVerse.MateriaisBase")).First(x => x != null);
    var mat = (Material)tipo.GetMethod("Unlit").Invoke(null, new object[] { Color.white, true, false });
    mat.SetTexture("_BaseMap", tex);
    // ANTES: lógica antiga (SeguirPes): pivô = pés + Rot(yaw)*(0,0.06,-1.6), Rot(yaw)
    var pivA = new GameObject("t05_antes"); pivA.hideFlags = HideFlags.HideAndDontSave;
    pivA.transform.SetPositionAndRotation(kid.position + Rot(yaw) * new Vector3(0f, 0.06f, -1.6f), Rot(yaw));
    // DEPOIS: lógica nova (FixarAmarelinha)
    var frente = Frente(yaw); var lado = Direita(yaw); var pe = kid.position;
    var centro = pe - frente * (0.35f + 1.5f);
    float chao = float.NegativeInfinity;
    foreach (var d in new[] { Vector3.zero, frente * 1.5f + lado * 0.5f, frente * 1.5f - lado * 0.5f, -frente * 1.5f + lado * 0.5f, -frente * 1.5f - lado * 0.5f })
      if (Physics.Raycast(centro + d + Vector3.up * 2f, Vector3.down, out var h, 4f, Mascara, QueryTriggerInteraction.Ignore)) { chao = Mathf.Max(chao, h.point.y); s += $"chao amostra {h.point.y:F3} ({h.collider.name}); "; }
    var pivD = new GameObject("t05_depois"); pivD.hideFlags = HideFlags.HideAndDontSave;
    pivD.transform.SetPositionAndRotation(new Vector3(centro.x, chao + 0.01f, centro.z), Rot(yaw + Mathf.PI));
    foreach (var piv in new[] { pivA, pivD }) {
      var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.hideFlags = HideFlags.HideAndDontSave;
      Object.DestroyImmediate(q.GetComponent<Collider>());
      q.transform.SetParent(piv.transform, false); q.transform.localRotation = Quaternion.Euler(90, 0, 0); q.transform.localScale = new Vector3(1f, 3f, 1f);
      q.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }
    s += "\n";
    // medição: vértices dos pés das crianças (malha até 0,25 m do chão) dentro do retângulo do desenho
    foreach (var (nome, piv) in new[] { ("ANTES", pivA), ("DEPOIS", pivD) }) {
      foreach (var k in new[] { kid, kid2 }) {
        int dentro = 0, n = 0; float minDist = 99f;
        foreach (var r in k.GetComponentsInChildren<Renderer>()) {
          Mesh m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
          if (m == null || !m.isReadable) continue;
          Mesh baked = m;
          if (r is SkinnedMeshRenderer sk2) { baked = new Mesh(); sk2.BakeMesh(baked, true); }
          foreach (var v in baked.vertices) {
            var w = r.transform.TransformPoint(v);
            if (w.y > k.position.y + 0.25f) continue; n++;
            var l = piv.transform.InverseTransformPoint(w); // pivô: x lateral (±0,5), z comprido (±1,5)
            float dx = Mathf.Max(0f, Mathf.Abs(l.x) - 0.5f), dz = Mathf.Max(0f, Mathf.Abs(l.z) - 1.5f);
            if (dx == 0f && dz == 0f) dentro++;
            minDist = Mathf.Min(minDist, Mathf.Sqrt(dx * dx + dz * dz));
          }
          if (baked != m) Object.DestroyImmediate(baked);
        }
        s += $"{nome} {k.name}: vertices dos pes={n} dentro do desenho={dentro} distancia minima pe->desenho={minDist:F3} m\n";
      }
      s += $"{nome} desenho: centro={piv.transform.position.ToString("F3")} rot={piv.transform.eulerAngles.y:F1} \n";
    }
    // fotos: 2 ângulos, só antes ligado / só depois ligado
    var go = new GameObject("t05_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
    c.fieldOfView = 45; c.nearClipPlane = 0.1f; c.farClipPlane = 300;
    var alvo = pe - frente * 1.6f;
    var vistas = new (string, Vector3)[] { ("lado", pe + lado * 4.5f + frente * 1.5f + Vector3.up * 3.2f), ("cima", alvo + Vector3.up * 7.5f + lado * 0.8f), ("costas", pe - frente * 6.5f + lado * 1.5f + Vector3.up * 2.6f) };
    foreach (var (fase, ativo, outro) in new[] { ("antes", pivA, pivD), ("depois", pivD, pivA) }) {
      ativo.SetActive(true); outro.SetActive(false);
      foreach (var (n, p) in vistas) {
        go.transform.position = p; go.transform.LookAt(alvo + Vector3.up * 0.4f);
        var rt = RenderTexture.GetTemporary(1400, 900, 24); c.targetTexture = rt; c.Render();
        RenderTexture.active = rt; var t = new Texture2D(1400, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1400, 900), 0, 0); t.Apply();
        var f = PASTA + fase + "_" + n + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); s += f + "\n";
        RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
      }
    }
    Object.DestroyImmediate(go); Object.DestroyImmediate(pivA); Object.DestroyImmediate(pivD); Object.DestroyImmediate(mat);
    s += "cena suja=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;
    return s;
  }
}
