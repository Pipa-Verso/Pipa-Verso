// T13 v2: sonda — monta 1 avatar com a pose aprovada segurar_pipa + pipa (igual ao gerador) e mede malha da mão × malha da pipa. Só leitura.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Reflection; using PipaVerse; using PipaVerse.AvatarProprio;
public static class Script {
  class Fonte : IFontePose { public string clipe; public float q; public Vector3 O; public Quaternion R = Quaternion.identity; public float esc = 1f;
    public bool PoseAtiva => true; public string PoseClipe => clipe; public float PosePeso => 1f; public float PoseQuadro => q; public Vector3 PoseOrigem => O; public Quaternion PoseRot => R;
    public string PoseClipe2 => null; public float PoseMistura => 0f; public bool PoseZerarLateral => false; public bool PoseTransicao => false; public Quaternion PoseGiro => Quaternion.identity;
    public float PoseQuadro2 => 0f; public Vector3 PoseOrigem2 => Vector3.zero; public Quaternion PoseRot2 => Quaternion.identity; public float PoseEscala => esc; }
  [System.Serializable] class DadosPipa { public int quadros; public float escala; public float[] q; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO";
    var sb = new System.Text.StringBuilder(); var temp = new List<GameObject>();
    try {
      var dp = JsonUtility.FromJson<DadosPipa>(Resources.Load<TextAsset>("pipa_na_mao").text);
      var lateUpd = typeof(PoseCalculadaGenies).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance);
      var p = new Vector3(0, -50, 0); var rotI = Quaternion.identity;
      var g = MontadorAvatar.Montar(Resources.Load<TextAsset>("GeniesNpcs/adolescente_do_campinho").text, "t13_sonda", null, false); temp.Add(g);
      foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
      var an = g.GetComponentInChildren<Animator>(true); g.transform.SetPositionAndRotation(p, rotI);
      var pA = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position; var pB = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position; var pC = an.GetBoneTransform(HumanBodyBones.LeftFoot).position;
      float esc = Mathf.Clamp((Vector3.Distance(pA, pB) + Vector3.Distance(pB, pC)) / 0.66783f, 0.5f, 1.8f);
      var pose = g.AddComponent<PoseCalculadaGenies>(); pose.Configurar(new Fonte { clipe = "pose_segurar_pipa", q = 10, O = p, R = rotI, esc = esc }, g.transform); lateUpd.Invoke(pose, null); Object.DestroyImmediate(pose);
      int fq = 10; var qs = dp.q; System.Func<int, Vector3> V = k => new Vector3(qs[9 * fq + k], qs[9 * fq + k + 1], qs[9 * fq + k + 2]);
      var pipa = Pipa.ConstruirMalha(Color.red, baixo: Color.white, vitrine: true); temp.Add(pipa);
      pipa.transform.SetPositionAndRotation(p + rotI * (V(0) * esc), Quaternion.LookRotation(rotI * V(6), rotI * V(3)));
      pipa.transform.localScale = Vector3.one * dp.escala * esc;
      sb.Append($"esc={esc:F3} pipa escala={pipa.transform.localScale.x:F3}\n");
      foreach (var mf in pipa.GetComponentsInChildren<MeshFilter>(true)) {
        var b = mf.sharedMesh ? mf.sharedMesh.bounds : new Bounds();
        sb.Append($"  malha {Caminho(mf.transform, pipa.transform)} ativo={mf.gameObject.activeInHierarchy} v={(mf.sharedMesh ? mf.sharedMesh.vertexCount : 0)} legivel={(mf.sharedMesh ? mf.sharedMesh.isReadable : false)} bounds={b.center.ToString("F3")} ext={b.extents.ToString("F3")} lossy={mf.transform.lossyScale.x:F3}\n");
      }
      // vértices da mão (peso ≥ 0,5 nos ossos da mão e dedos)
      foreach (var lado in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand }) {
        var hs = new HashSet<Transform>(an.GetBoneTransform(lado).GetComponentsInChildren<Transform>(true));
        var pts = new List<Vector3>();
        foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
          var bw = r.sharedMesh.boneWeights; if (bw.Length == 0) continue; var bs = r.bones;
          var m = new Mesh(); r.BakeMesh(m, true); var vs = m.vertices; var M = r.transform.localToWorldMatrix;
          for (int i = 0; i < vs.Length; i++) { var w = bw[i]; float s = 0; if (bs[w.boneIndex0] && hs.Contains(bs[w.boneIndex0])) s += w.weight0; if (bs[w.boneIndex1] && hs.Contains(bs[w.boneIndex1])) s += w.weight1; if (bs[w.boneIndex2] && hs.Contains(bs[w.boneIndex2])) s += w.weight2; if (bs[w.boneIndex3] && hs.Contains(bs[w.boneIndex3])) s += w.weight3; if (s >= 0.5f) pts.Add(M.MultiplyPoint3x4(vs[i])); }
          Object.DestroyImmediate(m);
        }
        // em coordenadas locais da pipa
        var L = pipa.transform.worldToLocalMatrix; var lp = pts.Select(x => L.MultiplyPoint3x4(x)).ToList();
        float dmin = 9; foreach (var mf in pipa.GetComponentsInChildren<MeshFilter>(false)) { var MM = mf.transform.localToWorldMatrix; var tv = mf.sharedMesh.vertices; foreach (var x in pts) foreach (var v in tv) { float d = (MM.MultiplyPoint3x4(v) - x).sqrMagnitude; if (d < dmin) dmin = d; } }
        sb.Append($"{lado}: v={pts.Count} local min={lp.Aggregate(Vector3.positiveInfinity, Vector3.Min).ToString("F3")} max={lp.Aggregate(Vector3.negativeInfinity, Vector3.Max).ToString("F3")} centro={(lp.Aggregate(Vector3.zero, (a, b) => a + b) / Mathf.Max(1, lp.Count)).ToString("F3")} vert-vert min={Mathf.Sqrt(dmin) * 1000:F0} mm\n");
      }
    } catch (System.Exception ex) { sb.Append("ERRO " + ex); }
    finally { foreach (var x in temp) if (x) Object.DestroyImmediate(x); }
    return sb.ToString();
  }
  static string Caminho(Transform t, Transform raiz) { var s = t.name; while (t.parent && t.parent != raiz) { t = t.parent; s = t.name + "/" + s; } return s; }
}
