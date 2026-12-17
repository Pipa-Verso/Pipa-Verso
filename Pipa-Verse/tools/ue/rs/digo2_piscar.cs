// 30/10/2026 — em Play: piscadas do Digo da cena (visual novo) em 15 s — quantas vezes EYES_CLOSED_L passa de 50 e o fps médio.
using UnityEngine; using System.Collections; using System.Linq;
public static class Script { public static string Run() {
    var orig = GameObject.Find("Moradores/Digo") ?? GameObject.Find("Digo"); if (orig == null) return "sem Digo";
    var dv = orig.GetComponent<PipaVerse.Avatares.DigoNovoVisual>(); if (dv == null || dv.Visual == null) return "sem visual novo";
    var cab = dv.Visual.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r => r.sharedMesh && r.sharedMesh.GetBlendShapeIndex("EYES_CLOSED_L") >= 0);
    if (cab == null) return "sem forma EYES_CLOSED_L";
    var ef = dv.Visual.GetComponent<PipaVerse.Avatares.ExpressaoFacial>();
    string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_digo2/piscar.txt";
    IEnumerator Rot() {
        int bi = cab.sharedMesh.GetBlendShapeIndex("EYES_CLOSED_L"); float max = 0; int n = 0, quadros = 0; bool fechado = false; float t0 = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t0 < 15f) {
            float w = cab.GetBlendShapeWeight(bi); max = Mathf.Max(max, w); quadros++;
            if (w > 50f && !fechado) { fechado = true; n++; } else if (w < 20f) fechado = false;
            yield return null;
        }
        System.IO.File.WriteAllText(F, $"ExpressaoFacial={(ef != null ? ef.enabled.ToString() : "ausente")} piscadas>50: {n} peso máx {max:F0} fps {quadros / 15f:F1}");
    }
    System.IO.File.Delete(F); orig.GetComponent<MonoBehaviour>().StartCoroutine(Rot()); return "medindo 15 s";
} }
