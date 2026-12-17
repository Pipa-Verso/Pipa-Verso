# Guarda-chuva v2: mede pela MALHA (pontos do cabelo/cabeça guardados no espaço do osso Head, por BakeMesh, uma vez) a folga
# entre a parte de baixo da cúpula (perfil do domo do modelo) e o cabelo, e a distância da haste ao cabelo/rosto; escolhe a
# menor inclinação/escala que dá folga ≥ 9 cm e haste ≥ 3 cm fora da cabeça.
import os, re
os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/chuva/espera14/Scripts/GTA4/Chuva")
p = 'ChuvaNoNpc.cs'
s = open(p, encoding='utf-8').read()
a = s.index('        void MedirCabelo(Animator an, Transform cab)')
b = s.index('        /// <summary>Encaixe no quadro fracionário q (laço)')
novo = r'''        // pontos da malha da cabeça/cabelo (topo e volta), no espaço do osso Head
        Vector3[] pontosCabeca;
        void MedirCabelo(Animator an, Transform cab)
        {
            topoCabelo = 0.14f;
            var assado = new Mesh(); var lista = new List<Vector3>(); float melhor = float.MinValue;
            foreach (var smr in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr == null || !smr.enabled) continue;
                smr.BakeMesh(assado, true);
                var v = assado.vertices; var M = smr.transform.localToWorldMatrix;
                for (int i = 0; i < v.Length; i += 2)
                {
                    var w = M.MultiplyPoint3x4(v[i]);
                    var d = w - cab.position;
                    if (d.y < -0.02f || new Vector2(d.x, d.z).sqrMagnitude > 0.30f * 0.30f) continue;   // da altura do osso da cabeça para cima
                    if (w.y > melhor) melhor = w.y;
                    lista.Add(cab.InverseTransformPoint(w));
                }
            }
            Destroy(assado);
            if (melhor > cab.position.y) topoCabelo = melhor - cab.position.y;
            // fica com no máx. ~300 pontos (os mais altos e os da volta), para o teste por quadro ser barato
            lista.Sort((x, y) => y.y.CompareTo(x.y));
            if (lista.Count > 300) { var r = new List<Vector3>(); for (int i = 0; i < 300; i++) r.Add(lista[i * lista.Count / 300]); lista = r; }
            pontosCabeca = lista.ToArray();
        }

        // altura (no eixo do modelo) da parte de baixo do pano a uma distância r do eixo — mesmo perfil do gerador do Blender
        static float Perfil(float r) => (0.065f + 0.62f) - 0.22f * Mathf.Pow(Mathf.Clamp01(r / R_MOD), 1.8f) - 0.012f;

        // menor folga (m) entre o pano e os pontos do cabelo que ficam embaixo da cúpula; e menor distância (m) haste×cabelo
        void Medir(Transform t, Transform cab, out float folga, out float haste)
        {
            folga = 9f; haste = 9f; if (pontosCabeca == null) return;
            float esc = t.lossyScale.x; var inv = t.worldToLocalMatrix;
            foreach (var pl in pontosCabeca)
            {
                var w = cab.TransformPoint(pl); var l = inv.MultiplyPoint3x4(w);   // espaço do modelo (haste = +Y)
                float r = Mathf.Sqrt(l.x * l.x + l.z * l.z);
                if (r < R_MOD * 0.92f && l.y > 0f) folga = Mathf.Min(folga, (Perfil(r) - l.y) * esc);
                if (l.y > -0.05f && l.y < Perfil(r)) haste = Mathf.Min(haste, r * esc - 0.0055f * esc);
            }
        }

        void Ajustar(Animator an, float pai)
        {
            var cab = an.GetBoneTransform(HumanBodyBones.Head); if (cab == null) return;
            if (topoCabelo < 0f) MedirCabelo(an, cab);
            var t = guarda.transform;
            float esc0 = t.lossyScale.x;
            float topo = cab.position.y + topoCabelo;
            float alt = Mathf.Max(0.8f, topo - transform.position.y);
            float diam = Mathf.Clamp(alt * 0.68f, 0.85f, 1.05f);
            float k0 = Mathf.Clamp(diam / (2f * R_MOD * esc0), 0.7f, 1.8f);
            var rot0 = t.rotation; var esc0v = t.localScale; var fr = transform.forward;
            // procura: inclinação para fora 0–22° e escala até +12 %: a primeira que dá folga ≥ 9 cm e haste ≥ 3 cm fora do cabelo
            float melhorNota = float.MinValue; float melhorTh = 0f, melhorK = k0, mf = 0f, mh = 0f;
            float[] incl = { 0f, 6f, 12f, 17f, 22f }; float[] kk = { 1f, 1.06f, 1.12f };
            foreach (var km in kk)
                foreach (var th in incl)
                {
                    t.localScale = esc0v * (k0 * km); t.rotation = Quaternion.AngleAxis(-th, fr) * rot0;
                    Medir(t, cab, out var f, out var h);
                    bool ok = f >= 0.09f && h >= 0.03f;
                    float nota = (ok ? 100f : 0f) + Mathf.Min(f, 0.15f) * 10f + Mathf.Min(h, 0.08f) * 10f - th * 0.01f - km;
                    if (nota > melhorNota) { melhorNota = nota; melhorTh = th; melhorK = k0 * km; mf = f; mh = h; }
                    if (ok && km == 1f && th == 0f) break;
                }
            t.localScale = esc0v * melhorK; t.rotation = Quaternion.AngleAxis(-melhorTh, fr) * rot0;
            FolgaCabeloCm = mf * 100f; HasteLadoCm = mh * 100f; InclinacaoGraus = melhorTh; DiametroCm = 2f * R_MOD * t.lossyScale.x * 100f;
        }

'''
s = s[:a] + novo + s[b:]
open(p, 'w', encoding='utf-8', newline='').write(s)
print('ok')
