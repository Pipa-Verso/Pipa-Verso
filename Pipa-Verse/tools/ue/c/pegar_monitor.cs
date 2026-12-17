using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using PipaVerse;
using PipaVerse.Demo;

// Play (exploração livre, evento da praça em andamento): vigia por até 120 s as crianças da praça; quando uma entra em
// "pegar do chão" (pegandoDur > 0), fotografa de lado a cada 0,3 s e registra a distância mão→pipa na pega.
public static class Script
{
    public static string Run()
    {
        var go = new GameObject("MonitorPegar");
        go.AddComponent<MonitorPegar>().missao = Object.FindFirstObjectByType<Missao>();
        return "monitor iniciado";
    }
}

public class MonitorPegar : MonoBehaviour
{
    public Missao missao;
    readonly StringBuilder sb = new StringBuilder();
    float t, prox; int fotos; string dir;
    void Start() { dir = Path.GetFullPath("../production/qa/evidence/cena-2026-09-30/pegar"); Directory.CreateDirectory(dir); }
    void LateUpdate()
    {
        t += Time.deltaTime;
        if (t > 120f) { Fim(); return; }
        var lista = typeof(Missao).GetField("praca_", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(missao) as IList;
        if (lista == null) return;
        foreach (var e in lista)
        {
            var tipo = e.GetType();
            float dur = (float)tipo.GetField("pegandoDur").GetValue(e);
            if (dur <= 0f) continue;
            var g = (GameObject)tipo.GetField("go").GetValue(e);
            var p = (Personagem)tipo.GetField("p").GetValue(e);
            if (t < prox) return;
            prox = t + 0.3f;
            var ik = g.GetComponent<MaoAlcanca>();
            sb.AppendLine($"t={t:F1} {g.name} anim={p.Animacao} tempo={p.Tempo:F2} dur={dur:F2} pesoIK={(ik != null ? ik.peso : -1f):F2} distPega={MaoAlcanca.distanciaNaPega * 100:F1}cm descida={(ik != null ? ik.descidaAlvo : 0f):F3}");
            if (fotos < 14)
            {
                var c = g.transform.position + Vector3.up * 0.7f;
                var lado = Vector3.Cross(Vector3.up, g.transform.forward);
                Foto(Path.Combine(dir, $"pegar_{fotos:00}.png"), c + lado * 2.6f + Vector3.up * 0.3f, c);
                fotos++;
            }
            return;
        }
        if (fotos > 0 && t > prox + 3f) Fim();
    }
    void Fim()
    {
        File.WriteAllText(Path.Combine(dir, "pegar.txt"), sb.Length > 0 ? sb.ToString() : "nenhuma pega observada em 120 s");
        Destroy(gameObject);
    }
    static void Foto(string arq, Vector3 pos, Vector3 alvo)
    {
        var go = new GameObject("CamTeste"); var cam = go.AddComponent<Camera>();
        cam.transform.position = pos; cam.transform.LookAt(alvo); cam.fieldOfView = 40; cam.nearClipPlane = 0.05f; cam.farClipPlane = 100;
        go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().SetRenderer(0);
        var rt = new RenderTexture(900, 700, 24); cam.targetTexture = rt; var prev = RenderTexture.active;
        try
        {
            cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(900, 700, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 900, 700), 0, 0); tex.Apply();
            File.WriteAllBytes(arq, tex.EncodeToPNG()); Object.Destroy(tex);
        }
        finally { RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); Object.Destroy(rt); Object.Destroy(go); }
    }
}
