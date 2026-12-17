// T13 (21/10/2026) — fotos das equipes campeãs do Hall da Fama: avatares dos NPCs do jogo (MontadorAvatar, fichas de
// Resources/GeniesNpcs), pose APROVADA segurar_pipa (PoseCalculadaGenies) + pipa do jogo (Pipa.ConstruirMalha) no lugar
// medido no Blender (pipa_na_mao.json), fundo = a cidade. Render em MODO DE EDIÇÃO com câmera temporária; tudo temporário é
// HideAndDontSave e destruído no fim (não grava a cena). ARG = lista de equipes (ex.: 0,1,2); saída tools/agentes_21-10/T13_hall_fotos/fotos/
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Reflection; using PipaVerse; using PipaVerse.AvatarProprio;
public static class Script {
  class Fonte : IFontePose { public string clipe; public float q; public Vector3 O; public Quaternion R = Quaternion.identity; public float esc = 1f;
    public bool PoseAtiva => true; public string PoseClipe => clipe; public float PosePeso => 1f; public float PoseQuadro => q; public Vector3 PoseOrigem => O; public Quaternion PoseRot => R;
    public string PoseClipe2 => null; public float PoseMistura => 0f; public bool PoseZerarLateral => false; public bool PoseTransicao => false; public Quaternion PoseGiro => Quaternion.identity;
    public float PoseQuadro2 => 0f; public Vector3 PoseOrigem2 => Vector3.zero; public Quaternion PoseRot2 => Quaternion.identity; public float PoseEscala => esc; }
  [System.Serializable] class DadosPipa { public int quadros; public float escala; public float[] q; }
  [System.Serializable] class Vis { public float altura; public float escala; }
  class Equipe { public string nome; public int ano; public Color cor; public string[] membros; public int[] pipa; public Vector3 centro; public float yaw; public float q; }
  const string SAI = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T13_hall_fotos/fotos/";
  const int W = 1462, H = 1000;
  static Equipe[] Equipes() => new[] {
    new Equipe{ nome="Os Ventania", ano=1998, cor=new Color(0.9f,0.2f,0.2f), membros=new[]{"morador_da_cidade_01","morador_da_cidade_02","morador_da_cidade_03","morador_da_cidade_04","morador_da_cidade_05"}, pipa=new[]{1,3}, centro=new Vector3(4.5f,13f,-82f), yaw=180f, q=0 },
    new Equipe{ nome="Linha Fina da Vila", ano=2003, cor=new Color(0.95f,0.8f,0.15f), membros=new[]{"morador_da_cidade_06","morador_da_cidade_07","morador_da_cidade_08","morador_da_cidade_09"}, pipa=new[]{0,2}, centro=new Vector3(3.5f,13f,-81.5f), yaw=165f, q=10 },
    new Equipe{ nome="Céu de Lata", ano=2007, cor=new Color(0.2f,0.5f,0.9f), membros=new[]{"morador_da_cidade_10","morador_da_cidade_11","morador_da_cidade_12","morador_da_cidade_13","morador_da_cidade_14","morador_da_cidade_15"}, pipa=new[]{1,4}, centro=new Vector3(771f,0.5f,52f), yaw=135f, q=20 },
    new Equipe{ nome="Rabiola Brava", ano=2011, cor=new Color(0.3f,0.75f,0.35f), membros=new[]{"morador_da_cidade_16","morador_da_cidade_17","moradora_alegre","morador_da_cidade_18","morador_da_cidade_19"}, pipa=new[]{0,2,4}, centro=new Vector3(5.5f,13f,-82.5f), yaw=195f, q=30 },
    new Equipe{ nome="Linha de Frente", ano=2019, cor=new Color(0.12f,0.12f,0.15f), membros=new[]{"adolescente_do_campinho","jovem_descolado","malandro_da_praca","adolescente_no_topo_da_escadaria"}, pipa=new[]{1,2}, centro=new Vector3(764f,0.5f,56f), yaw=120f, q=5 },
    new Equipe{ nome="Linha de Frente", ano=2021, cor=new Color(0.12f,0.12f,0.15f), membros=new[]{"adolescente_do_campinho","jovem_descolado","malandro_da_praca","adolescente_no_topo_da_escadaria","morador_da_cidade_20"}, pipa=new[]{0,2,4}, centro=new Vector3(4f,13f,-81f), yaw=172f, q=15 },
    new Equipe{ nome="Linha de Frente", ano=2023, cor=new Color(0.12f,0.12f,0.15f), membros=new[]{"morador_da_cidade_21","adolescente_do_campinho","jovem_descolado","malandro_da_praca","adolescente_no_topo_da_escadaria","morador_da_cidade_22"}, pipa=new[]{1,2,3,4}, centro=new Vector3(776f,0.5f,50f), yaw=150f, q=25 },
  };
  static readonly List<GameObject> temp = new List<GameObject>();
  static void Temp(GameObject g) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave; temp.Add(g); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: fora do Play";
    var arg = "0,3"; var quais = arg.Split(',').Select(int.Parse).ToArray();
    var sb = new System.Text.StringBuilder();
    var sol = RenderSettings.sun; sb.Append($"sol fwd={(sol ? sol.transform.forward.ToString("F2") : "-")}\n");
    var dp = JsonUtility.FromJson<DadosPipa>(Resources.Load<TextAsset>("pipa_na_mao").text);
    var idle = Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies").FirstOrDefault(c => c.name == "idle");
    var lateUpd = typeof(PoseCalculadaGenies).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance);
    var camGo = new GameObject("t13_cam_tmp"); camGo.hideFlags = HideFlags.HideAndDontSave; var cam = camGo.AddComponent<Camera>();
    cam.fieldOfView = 32f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f;
    try {
      var eqs = Equipes();
      foreach (var ei in quais) {
        var e = eqs[ei]; int n = e.membros.Length;
        var R = Quaternion.Euler(0f, e.yaw, 0f);                 // para onde a equipe olha (a câmera fica à frente)
        var dir = R * Vector3.right;
        var corpos = new List<GameObject>();
        for (int i = 0; i < n; i++) {
          var ta = Resources.Load<TextAsset>("GeniesNpcs/" + e.membros[i]); if (ta == null) { sb.Append("sem ficha " + e.membros[i] + "\n"); continue; }
          var falt = new List<string>();
          var g = MontadorAvatar.Montar(ta.text, "t13_" + e.membros[i], falt, false); Temp(g); corpos.Add(g);
          var an = g.GetComponentInChildren<Animator>(true);
          // altura da ficha (mesma conta do AvatarJogador.IgualarAltura)
          var vis = Resources.Load<TextAsset>("GeniesNpcs/" + e.membros[i] + "_visual");
          float alt = 0f; if (vis) alt = JsonUtility.FromJson<Vis>(vis.text).altura;
          float cadeia = Cadeia(an); if (alt > 0.5f && cadeia > 0.3f) g.transform.localScale = Vector3.one * Mathf.Clamp(alt / (cadeia * 1.35f), 0.5f, 1.4f);
          // lugar na fila (leve arco, todos de frente para a câmera)
          float off = (i - (n - 1) * 0.5f) * 0.78f;
          var p = e.centro + dir * off + R * Vector3.forward * (-Mathf.Abs(off) * 0.12f);
          float chao = Physics.Raycast(new Vector3(p.x, p.y + 3f, p.z), Vector3.down, out var hh, 8f) ? hh.point.y : p.y; p.y = chao;
          var rotI = R * Quaternion.Euler(0f, -off * 6f, 0f);
          g.transform.SetPositionAndRotation(p, rotI);
          float hTornozelo = Mathf.Min(an.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, an.GetBoneTransform(HumanBodyBones.RightFoot).position.y) - p.y;
          var pA = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position; var pB = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position; var pC = an.GetBoneTransform(HumanBodyBones.LeftFoot).position;
          float esc = Mathf.Clamp((Vector3.Distance(pA, pB) + Vector3.Distance(pB, pC)) / 0.66783f, 0.5f, 1.8f);
          bool comPipa = e.pipa.Contains(i);
          if (idle) { idle.SampleAnimation(an.gameObject, idle.length * ((i * 0.37f) % 1f)); g.transform.SetPositionAndRotation(p, rotI); }
          float qq = (e.q + i * 7) % 60;
          if (comPipa) {
            var pose = g.AddComponent<PoseCalculadaGenies>(); var f = new Fonte { clipe = "pose_segurar_pipa", q = qq, O = p, R = rotI, esc = esc };
            pose.Configurar(f, g.transform); lateUpd.Invoke(pose, null);
            Object.DestroyImmediate(pose);
          }
          // pés no chão: o tornozelo mais baixo volta à altura do repouso
          float hT = Mathf.Min(an.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, an.GetBoneTransform(HumanBodyBones.RightFoot).position.y) - p.y;
          var desl = Vector3.up * (hTornozelo - hT); g.transform.position += desl;
          if (comPipa) {
            int fq = Mathf.FloorToInt(qq) % dp.quadros; var qs = dp.q;
            System.Func<int, Vector3> V = k => new Vector3(qs[9 * fq + k], qs[9 * fq + k + 1], qs[9 * fq + k + 2]);
            var pipa = Pipa.ConstruirMalha(i % 2 == 0 ? e.cor : Color.Lerp(e.cor, Color.white, 0.75f), baixo: e.cor, vitrine: true); Temp(pipa);
            var O2 = p + desl;
            pipa.transform.SetPositionAndRotation(O2 + rotI * (V(0) * esc), Quaternion.LookRotation(rotI * V(6), rotI * V(3)));
            pipa.transform.localScale = Vector3.one * dp.escala * esc;
            float dm = 9f; foreach (var b in new[] { HumanBodyBones.LeftMiddleProximal, HumanBodyBones.RightMiddleProximal }) { var t = an.GetBoneTransform(b); if (t) dm = Mathf.Min(dm, DistMalha(pipa, t.position)); }
            sb.Append($"  {e.membros[i]} pipa: mão mais perto {dm * 100:F1} cm\n");
          }
          sb.Append($"  {e.membros[i]} esc={g.transform.localScale.x:F2} perna={esc:F2} desl={desl.y:F3} faltando={falt.Count}\n");
        }
        // enquadramento
        var b0 = new Bounds(); bool tem = false;
        foreach (var g in temp) foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (!tem) { b0 = r.bounds; tem = true; } else b0.Encapsulate(r.bounds); }
        float aspect = (float)W / H; float meiaL = Mathf.Max(b0.extents.x, b0.extents.z) * 1.18f;
        float tg = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float dist = Mathf.Max(meiaL / (tg * aspect), b0.extents.y * 1.45f / tg);
        var alvo = new Vector3(e.centro.x, b0.center.y + b0.extents.y * 0.12f, e.centro.z);
        camGo.transform.position = alvo + R * Vector3.forward * dist + Vector3.up * 0.25f; camGo.transform.LookAt(alvo);
        var desc = new RenderTextureDescriptor(W, H, RenderTextureFormat.ARGB32, 24) { msaaSamples = 8, sRGB = true };
        // "flash" do fotógrafo: luz temporária só nas pessoas (sol atrás delas deixava os rostos escuros)
        var flGo = new GameObject("t13_flash_tmp"); flGo.hideFlags = HideFlags.HideAndDontSave; var fl = flGo.AddComponent<Light>();
        fl.type = LightType.Spot; fl.spotAngle = 45f; fl.range = dist + 3f; fl.intensity = 1.0f * dist * dist; fl.color = new Color(1f, 0.96f, 0.9f); fl.shadows = LightShadows.None;
        flGo.transform.position = camGo.transform.position + Vector3.up * 0.4f; flGo.transform.LookAt(alvo);
        var rt = RenderTexture.GetTemporary(desc); cam.targetTexture = rt; cam.Render(); Object.DestroyImmediate(flGo);
        RenderTexture.active = rt; var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        // foto antiga: leve desbotado quente proporcional à idade (1998 = 22 %, 2023 = 2 %)
        float idade = Mathf.Clamp01((2026 - e.ano) / 28f) * 0.22f; var px = tx.GetPixels(); var sep = new Color(0.93f, 0.82f, 0.64f);
        for (int k = 0; k < px.Length; k++) { var cc = px[k]; float l = cc.r * 0.3f + cc.g * 0.59f + cc.b * 0.11f; px[k] = Color.Lerp(cc, new Color(l * sep.r + 0.06f, l * sep.g + 0.05f, l * sep.b + 0.03f), idade); }
        tx.SetPixels(px); tx.Apply();
        System.IO.File.WriteAllBytes(SAI + $"foto_equipe_{ei}.png", tx.EncodeToPNG());
        RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx);
        sb.Append($"equipe {ei} {e.nome} {e.ano}: {corpos.Count} pessoas, cam dist {dist:F1} m\n");
        // prova: zoom nas mãos de quem segura a pipa (frente e 3/4)
        if (e.pipa.Length > 0 && e.pipa[0] < corpos.Count) {
          var anZ = corpos[e.pipa[0]].GetComponentInChildren<Animator>(true);
          var mz = (anZ.GetBoneTransform(HumanBodyBones.LeftHand).position + anZ.GetBoneTransform(HumanBodyBones.RightHand).position) * 0.5f;
          foreach (var ang in new[] { 0f, 40f }) {
            var dz = Quaternion.Euler(0f, ang, 0f) * (R * Vector3.forward);
            camGo.transform.position = mz + dz * 0.75f + Vector3.up * 0.1f; camGo.transform.LookAt(mz);
            var rtz = RenderTexture.GetTemporary(new RenderTextureDescriptor(900, 900, RenderTextureFormat.ARGB32, 24) { msaaSamples = 8, sRGB = true });
            var flz = new GameObject("t13_flash_tmp"); flz.hideFlags = HideFlags.HideAndDontSave; var lz = flz.AddComponent<Light>(); lz.type = LightType.Spot; lz.spotAngle = 60f; lz.range = 3f; lz.intensity = 1.5f; lz.shadows = LightShadows.None; flz.transform.position = camGo.transform.position; flz.transform.LookAt(mz);
            cam.targetTexture = rtz; cam.Render(); Object.DestroyImmediate(flz);
            RenderTexture.active = rtz; var tz = new Texture2D(900, 900, TextureFormat.RGB24, false); tz.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); tz.Apply();
            System.IO.File.WriteAllBytes(SAI + $"zoom_maos_{ei}_{(int)ang}.png", tz.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rtz); Object.DestroyImmediate(tz);
          }
        }
        foreach (var g in temp) if (g) Object.DestroyImmediate(g); temp.Clear();
      }
    } catch (System.Exception ex) { sb.Append("ERRO " + ex); }
    finally { foreach (var g in temp) if (g) Object.DestroyImmediate(g); temp.Clear(); Object.DestroyImmediate(camGo); }
    return sb.ToString();
  }
  static float DistMalha(GameObject g, Vector3 p) {
    float d = 9f;
    foreach (var mf in g.GetComponentsInChildren<MeshFilter>()) { if (!mf.sharedMesh || !mf.sharedMesh.isReadable) continue; var m = mf.transform.localToWorldMatrix; foreach (var v in mf.sharedMesh.vertices) d = Mathf.Min(d, (m.MultiplyPoint3x4(v) - p).magnitude); }
    return d;
  }
  static float Cadeia(Animator a) {
    float s = 0f; var cs = new[] { new[] { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head }, new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot } };
    foreach (var ch in cs) { Transform ant = null; foreach (var b in ch) { var t = a.GetBoneTransform(b); if (t == null) continue; if (ant != null) s += Vector3.Distance(ant.position, t.position); ant = t; } }
    return s;
  }
}
