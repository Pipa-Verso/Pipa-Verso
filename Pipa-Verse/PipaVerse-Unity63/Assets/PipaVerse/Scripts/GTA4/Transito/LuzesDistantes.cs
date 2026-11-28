using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// TRA-13: luzes distantes dos carros (distantlights.dat do GTA IV: 11.680 pontos em 1.004 cadeias de rua; à noite o jogo
    /// desenha faróis e lanternas como sprites correndo pelas linhas, além do raio dos carros reais).
    /// Aqui: as faixas de avenida/coletora do TrafegoCidade viram as cadeias; pares de luz andam a ~10 m/s (um a cada
    /// <see cref="espaco"/> m), branco para quem vem na direção da câmera e vermelho para quem vai. Só além de
    /// <see cref="distMin"/> m (onde os carros reais "dormem") e só com <see cref="CicloDiaNoite.Noite"/> &gt; 0,2.
    /// Desenho: 2 RenderMeshInstanced (um branco, um vermelho) de quads virados para a câmera — ~2 draw calls.
    /// </summary>
    public class LuzesDistantes : MonoBehaviour
    {
        public float distMin = 200f, distMax = 1400f;
        public float espaco = 45f, velocidade = 10f;
        public float tamanhoPorMetro = 0.0035f, tamanhoMin = 0.4f;
        public float alturaFarol = 0.75f, meioEntreFarois = 0.7f;
        public Color branco = new Color(1f, 0.92f, 0.75f) * 6f, vermelho = new Color(1f, 0.08f, 0.04f) * 5f;

        class Cadeia { public TrafegoCidade.Trecho f; public float fase; }
        readonly List<Cadeia> cadeias = new List<Cadeia>();
        Mesh quad; Material mBranco, mVermelho;
        readonly List<Matrix4x4> lB = new List<Matrix4x4>(1024), lV = new List<Matrix4x4>(1024);
        bool pronto;

        System.Collections.IEnumerator Start()
        {
            float t = 0f;
            while ((TrafegoCidade.Instancia == null || TrafegoCidade.Instancia.Motoristas.Count == 0) && t < 120f) { t += Time.deltaTime; yield return null; }
            var tr = TrafegoCidade.Instancia; if (tr == null) yield break;
            int k = 0;
            foreach (var f in tr.faixas)
                if ((f.classe == "avenida" || f.classe == "coletora" || f.classe == "coletora2") && f.L > 20f)
                    cadeias.Add(new Cadeia { f = f, fase = (k++ * 17.3f) % espaco });
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) { Debug.LogWarning("[GTA4/Luzes] sem shader Unlit"); yield break; }
            mBranco = new Material(sh) { name = "luz_distante_branca", enableInstancing = true }; mBranco.SetColor("_BaseColor", branco);
            mVermelho = new Material(sh) { name = "luz_distante_vermelha", enableInstancing = true }; mVermelho.SetColor("_BaseColor", vermelho);
            var prim = GameObject.CreatePrimitive(PrimitiveType.Quad); quad = prim.GetComponent<MeshFilter>().sharedMesh; Destroy(prim);
            pronto = true;
            Debug.Log($"[GTA4/Luzes] {cadeias.Count} cadeias de rua com luzes distantes");
        }

        void LateUpdate()
        {
            if (!pronto || CicloDiaNoite.Noite < 0.2f) return;
            var cam = Camera.main; if (cam == null) return;
            var olho = cam.transform.position;
            float d0 = distMin * distMin, d1 = distMax * distMax, tempo = Time.time * velocidade;
            lB.Clear(); lV.Clear();
            foreach (var c in cadeias)
            {
                var f = c.f;
                for (float s = Mathf.Repeat(tempo + c.fase, espaco); s < f.L; s += espaco)
                {
                    var p = f.Ponto(s);
                    float d2 = (p - olho).sqrMagnitude; if (d2 < d0 || d2 > d1) continue;
                    var dir = f.Ponto(Mathf.Min(f.L, s + 1f)) - f.Ponto(Mathf.Max(0f, s - 1f)); dir.y = 0f;
                    if (dir.sqrMagnitude < 1e-6f) continue; dir.Normalize();
                    var lado = new Vector3(dir.z, 0f, -dir.x) * meioEntreFarois;
                    bool vindo = Vector3.Dot(dir, olho - p) > 0f;                       // vem na direção da câmera: faróis
                    var centro = p + Vector3.up * alturaFarol + (vindo ? dir : -dir) * 2f;
                    float esc = Mathf.Max(tamanhoMin, Mathf.Sqrt(d2) * tamanhoPorMetro);
                    var rot = Quaternion.LookRotation(centro - olho);
                    var lista = vindo ? lB : lV;
                    lista.Add(Matrix4x4.TRS(centro + lado, rot, Vector3.one * esc));
                    lista.Add(Matrix4x4.TRS(centro - lado, rot, Vector3.one * esc));
                    if (lB.Count >= 1022 && lV.Count >= 1022) break;
                }
            }
            Desenhar(lB, mBranco); Desenhar(lV, mVermelho);
        }

        void Desenhar(List<Matrix4x4> l, Material m)
        {
            if (l.Count == 0) return;
            var rp = new RenderParams(m) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, layer = gameObject.layer };
            for (int i = 0; i < l.Count; i += 1023)
                Graphics.RenderMeshInstanced(rp, quad, 0, l, Mathf.Min(1023, l.Count - i), i);
        }
    }
}
