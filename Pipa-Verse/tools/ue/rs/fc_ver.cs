using UnityEngine.Playables; using System.Collections.Generic;
using UnityEngine; using UnityEditor; using PipaVerse.AvatarProprio;

namespace TesteForma
{
    /// <summary>
    /// Forma física do menino e da menina (29/10/2026, aprovada pelo Eduardo no Blender: Avatar/Corpos_Menino_Menina_APROVADO_2026-10-29.blend,
    /// gerador tools/corpos/formas_APROVADO_2026-10-29.py). As duas bases do Genies diferiam no máximo 8 mm.
    /// <list type="bullet">
    /// <item><description>Menino: peito reto, tronco e rosto quadrados, ombros largos, braços mais grossos, mãos e pés maiores.</description></item>
    /// <item><description>Menina: busto, cintura fina, quadril largo e glúteo; ombros mais estreitos, mãos e pés menores. O rosto fica como estava.</description></item>
    /// </list>
    /// É UM campo de deslocamento suave na pose de ligação, função só da posição. A mesma conta vale para o corpo base e para
    /// toda roupa (catálogo, loja, ArtForge), então nada atravessa. As juntas do esqueleto vão para P + campo(P): o braço gira no
    /// ombro novo, a mão maior no punho e a sola fica no chão. As bindposes não mudam: cada vértice anda campo(P) − (quanto os
    /// ossos dele andaram).
    /// </summary>
    public static class FormaCorpo
    {
        /// <summary>Qual forma o avatar usa.</summary>
        public enum Tipo { Nenhuma, Menino, Menina }

        /// <summary>Corpo masculino = menino; feminino = menina; andrógino fica com a base sem mudança.</summary>
        public static Tipo De(AvatarMontado a)
        {
            if (a == null) return Tipo.Nenhuma;
            if (a.Masculino) return Tipo.Menino;
            return a.genero == "Androgynous" ? Tipo.Nenhuma : Tipo.Menina;
        }

        // ------------------------------------------------------------------ campo (espaço do Blender: x lado, -y frente, z cima)
        static float G(float t) => Mathf.Exp(-0.5f * t * t);

        static float Passo(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        // juntas de ligação do lado esquerdo (x > 0 no Blender): ombro (ArmTwist1Bind), punho (HandBind), tornozelo (FootBind)
        static readonly Vector3 Ombro = new Vector3(0.128f, 0.067f, 1.107f);
        static readonly Vector3 Punho = new Vector3(0.481f, 0.056f, 0.903f);
        static readonly Vector3 Tornozelo = new Vector3(0.061f, 0.036f, 0.077f);

        struct Medidas { public float ombroDx, braco, mao; public Vector3 pe; }
        static readonly Medidas MedMenino = new Medidas { ombroDx = 0.030f, braco = 1.12f, mao = 1.22f, pe = new Vector3(1.14f, 1.20f, 1.05f) };
        static readonly Medidas MedMenina = new Medidas { ombroDx = -0.012f, braco = 0.94f, mao = 0.84f, pe = new Vector3(0.88f, 0.84f, 0.95f) };

        static Vector3 Membros(Vector3 p, Medidas c)
        {
            float sg = p.x < 0f ? -1f : 1f;
            var q = new Vector3(Mathf.Abs(p.x), p.y, p.z);
            var d = Punho - Ombro; float L = d.magnitude; d /= L;
            float t = Vector3.Dot(q - Ombro, d);
            float bracoZona = Passo(0.15f, 0.19f, q.x);
            // mão: escala em volta do punho
            float tp = Vector3.Dot(q - Punho, d);
            float wm = Passo(-0.03f, 0f, tp) * bracoZona;
            var dm = (c.mao - 1f) * wm * (q - Punho);
            // braço: grossura em volta do eixo (sem mudar o comprimento)
            var eixo = Ombro + Mathf.Clamp(t, 0f, L) * d;
            float wb = bracoZona * Passo(0.02f, 0.06f, t) * (1f - wm);
            var db = (c.braco - 1f) * wb * (q - eixo);
            var dq = dm + db; dq.x *= sg;
            // ombro: o braço inteiro desloca; o tronco abre aos poucos até ele (da altura do peito para cima)
            float zona = Mathf.Max(Passo(0.94f, 1.03f, p.z) * (1f - Passo(1.17f, 1.21f, p.z)), bracoZona);
            dq.x += sg * c.ombroDx * Passo(0.03f, 0.16f, q.x) * zona;
            // pé: escala em volta do ponto do chão sob o tornozelo -> a sola fica em z = 0
            var piv = new Vector3(Tornozelo.x, Tornozelo.y, 0f);
            float wp = (1f - Passo(0.07f, 0.12f, p.z)) * Passo(0f, 0.02f, q.x);
            var dp = Vector3.Scale(c.pe - Vector3.one, q - piv) * wp; dp.x *= sg;
            return dq + dp;
        }

        static float Tronco(Vector3 p) => 1f - Passo(0.13f, 0.18f, Mathf.Abs(p.x));

        static Vector3 CampoMenino(Vector3 p)
        {
            float x = p.x, y = p.y, z = p.z;
            var D = Membros(p, MedMenino);
            float t = Tronco(p);
            // tronco quadrado em V: peitoral/costas largos, cintura reta, quadril estreito
            float sx = 1f + 0.10f * G((z - 1.03f) / 0.07f) + 0.10f * G((z - 0.88f) / 0.05f) - 0.06f * G((z - 0.72f) / 0.05f);
            D.x += (sx - 1f) * x * t;
            // peito reto
            float frente = Passo(-0.04f, -0.07f, y) * G((z - 1.0f) / 0.06f) * (1f - Passo(0.09f, 0.13f, Mathf.Abs(x)));
            D.y += 0.004f * frente;
            // pescoço mais grosso (só o cilindro do pescoço)
            float r = Mathf.Sqrt(x * x + (y - 0.045f) * (y - 0.045f));
            float pz = Passo(1.11f, 1.15f, z) * (1f - Passo(1.21f, 1.24f, z)) * (1f - Passo(0.05f, 0.075f, r));
            D.x += 0.12f * x * pz;
            D.y += 0.10f * (y - 0.045f) * pz;
            // rosto quadrado: mandíbula larga com ângulo marcado, queixo largo e reto
            float cab = Passo(1.19f, 1.21f, z);
            float lado = Passo(0.015f, 0.05f, Mathf.Abs(x)) * (1f - Passo(0.03f, 0.08f, y));
            D.x += 0.20f * x * G((z - 1.245f) / 0.025f) * lado * cab;
            D.z -= 0.006f * G((z - 1.245f) / 0.02f) * lado * cab;
            float queixo = G((z - 1.225f) / 0.015f) * Passo(-0.04f, -0.07f, y) * cab;
            D.x += 0.35f * x * queixo;
            D.y -= 0.003f * queixo;
            return D;
        }

        static Vector3 CampoMenina(Vector3 p)
        {
            float x = p.x, y = p.y, z = p.z;
            var D = Membros(p, MedMenina);
            float t = Tronco(p);
            // busto: dois volumes à frente do peito
            for (int s = -1; s <= 1; s += 2)
            {
                float a = (x - s * 0.052f) / 0.036f, b = (z - 1.0f) / 0.034f;
                float v = Mathf.Exp(-0.5f * (a * a + b * b)) * Passo(-0.02f, -0.06f, y);
                D.y -= 0.030f * v;
                D.z += 0.004f * v;
            }
            // cintura fina, quadril largo, glúteo
            float sx = 1f - 0.17f * G((z - 0.88f) / 0.05f) + 0.17f * G((z - 0.73f) / 0.06f);
            D.x += (sx - 1f) * x * t;
            float sy = 1f - 0.07f * G((z - 0.88f) / 0.045f);
            D.y += (sy - 1f) * (y - 0.01f) * t;
            D.y += 0.026f * G((z - 0.71f) / 0.045f) * Passo(0.03f, 0.08f, y) * (1f - Passo(0.12f, 0.16f, Mathf.Abs(x)));
            // rosto: o da menina como está (29/10, o Eduardo reprovou o rosto redondo)
            return D;
        }

        /// <summary>Deslocamento do campo num ponto do espaço da malha do avatar (Unity: x lado, y cima, z frente).</summary>
        public static Vector3 Deslocamento(Tipo tipo, Vector3 u)
        {
            if (tipo == Tipo.Nenhuma) return Vector3.zero;
            var b = new Vector3(-u.x, -u.z, u.y);
            var d = tipo == Tipo.Menino ? CampoMenino(b) : CampoMenina(b);
            return new Vector3(-d.x, d.z, -d.y);
        }

        // ------------------------------------------------------------------ esqueleto
        /// <summary>Pose de ligação (espaço da malha) e deslocamento de cada junta, por esqueleto do catálogo.</summary>
        class Esqueleto
        {
            public readonly Dictionary<string, Matrix4x4> liga = new Dictionary<string, Matrix4x4>();
            public readonly Dictionary<string, string> pai = new Dictionary<string, string>();
            public readonly Dictionary<string, Vector3>[] desloc = new Dictionary<string, Vector3>[3];
            public readonly Dictionary<string, Vector3>[] local = new Dictionary<string, Vector3>[3];
        }

        static readonly Dictionary<CatalogoAvatar, Esqueleto> esqueletos = new Dictionary<CatalogoAvatar, Esqueleto>();

        static Esqueleto DoCatalogo(CatalogoAvatar cat)
        {
            if (cat == null) return null;
            if (esqueletos.TryGetValue(cat, out var e) && e != null) return e;
            e = new Esqueleto();
            // ossos Bind: inverso das bindposes do corpo base
            var bind = new Dictionary<string, Matrix4x4>();
            foreach (var id in new[] { MontadorAvatar.IdBaseFeminina, MontadorAvatar.IdMasculino })
            {
                var p = cat.Peca(id); if (p == null) continue;
                foreach (var lista in new[] { p.partes, p.partesMasculino })
                    foreach (var pa in lista)
                    {
                        if (pa.malha == null || pa.ossos == null) continue;
                        var bp = pa.malha.bindposes;
                        for (int i = 0; i < pa.ossos.Length && i < bp.Length; i++)
                            if (pa.ossos[i] != null && !bind.ContainsKey(pa.ossos[i])) bind[pa.ossos[i]] = bp[i].inverse;
                    }
            }
            // juntas: osso Bind filho × inverso do local dele (conferido 29/10: a cadeia inteira bate a 0,00 mm, fc_sonda.cs)
            var ts = cat.esqueleto != null ? cat.esqueleto.GetComponentsInChildren<Transform>(true) : new Transform[0];
            foreach (var t in ts) e.pai[t.name] = t.parent != null ? t.parent.name : null;
            foreach (var kv in bind) e.liga[kv.Key] = kv.Value;
            foreach (var t in ts)
            {
                if (t.parent == null || !bind.TryGetValue(t.name, out var w) || e.liga.ContainsKey(t.parent.name)) continue;
                e.liga[t.parent.name] = w * Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale).inverse;
            }
            for (int k = 1; k < 3; k++)
            {
                var tipo = (Tipo)k;
                var dw = new Dictionary<string, Vector3>(); var dl = new Dictionary<string, Vector3>();
                foreach (var t in ts)   // em ordem de hierarquia: o pai já foi visto
                {
                    Vector3 dp = t.parent != null && dw.TryGetValue(t.parent.name, out var x) ? x : Vector3.zero;
                    Vector3 d = e.liga.TryGetValue(t.name, out var w) ? Deslocamento(tipo, w.GetColumn(3)) : dp;
                    dw[t.name] = d;
                    if (t.parent == null) continue;
                    var dv = d - dp;
                    if (dv.sqrMagnitude < 1e-12f) continue;
                    dl[t.name] = e.liga.TryGetValue(t.parent.name, out var wp) ? wp.inverse.MultiplyVector(dv) : t.parent.InverseTransformVector(dv);
                }
                e.desloc[k] = dw; e.local[k] = dl;
            }
            esqueletos[cat] = e;
            return e;
        }

        /// <summary>Quanto somar na posição local de cada osso do esqueleto (nome → deslocamento no espaço do pai).</summary>
        public static Dictionary<string, Vector3> DeltasLocais(Tipo tipo, CatalogoAvatar cat)
        {
            if (tipo == Tipo.Nenhuma) return null;
            return DoCatalogo(cat)?.local[(int)tipo];
        }

        // ------------------------------------------------------------------ malhas
        static readonly Dictionary<(int, Tipo), Mesh> prontas = new Dictionary<(int, Tipo), Mesh>();

        /// <summary>
        /// Cópia da malha com a forma do corpo (reaproveitada entre avatares). <paramref name="ossos"/> = os ossos do renderer na
        /// ordem dos índices da malha (osso fora do esqueleto padrão, como mecha ou saia, conta como o ancestral dele).
        /// </summary>
        public static Mesh Malha(Mesh origem, Transform[] ossos, Tipo tipo, CatalogoAvatar cat)
        {
            if (origem == null || tipo == Tipo.Nenhuma) return origem;
            var chave = (origem.GetInstanceID(), tipo);
            if (prontas.TryGetValue(chave, out var m) && m != null) return m;
            m = Object.Instantiate(origem);
            m.name = origem.name + (tipo == Tipo.Menino ? "_menino" : "_menina");
            if (!Deformar(m, ossos, tipo, cat)) { if (Application.isPlaying) Object.Destroy(m); else Object.DestroyImmediate(m); m = origem; }
            prontas[chave] = m;
            return m;
        }

        /// <summary>Aplica a forma na própria malha (cópia já feita por quem chama). Falso = nada a fazer.</summary>
        public static bool Deformar(Mesh m, Transform[] ossos, Tipo tipo, CatalogoAvatar cat)
        {
            var e = DoCatalogo(cat);
            if (m == null || e == null || tipo == Tipo.Nenhuma || !m.isReadable) return false;
            var dw = e.desloc[(int)tipo];
            var bp = m.bindposes;
            int nb = bp.Length;
            // por osso: malha -> espaço do corpo (pose de ligação do esqueleto × bindpose) e quanto o osso andou
            var paraCorpo = new Matrix4x4[nb]; var dOsso = new Vector3[nb];
            for (int i = 0; i < nb; i++)
            {
                string n = ossos != null && i < ossos.Length && ossos[i] != null ? ossos[i].name : null;
                var t = ossos != null && i < ossos.Length ? ossos[i] : null;
                while (t != null && !e.liga.ContainsKey(t.name)) t = t.parent;
                if (t != null && n != null && e.liga.TryGetValue(n, out var w)) paraCorpo[i] = w * bp[i];
                else paraCorpo[i] = Matrix4x4.identity;   // malhas do catálogo já estão no espaço do corpo
                dOsso[i] = t != null && dw.TryGetValue(t.name, out var d) ? d : Vector3.zero;
            }
            var v = m.vertices; var nrm = m.normals; var tan = m.tangents;
            bool temN = nrm != null && nrm.Length == v.Length, temT = tan != null && tan.Length == v.Length;
            var pesos = m.boneWeights;
            bool temP = pesos != null && pesos.Length == v.Length && nb > 0;
            const float h = 0.002f;
            for (int i = 0; i < v.Length; i++)
            {
                Matrix4x4 M = Matrix4x4.identity; Vector3 dos = Vector3.zero;
                if (temP)
                {
                    var bw = pesos[i];
                    M = Somar(paraCorpo, bw); dos = bw.weight0 * dOsso[Idx(bw.boneIndex0, nb)] + bw.weight1 * dOsso[Idx(bw.boneIndex1, nb)]
                                                   + bw.weight2 * dOsso[Idx(bw.boneIndex2, nb)] + bw.weight3 * dOsso[Idx(bw.boneIndex3, nb)];
                }
                var p = M.MultiplyPoint3x4(v[i]);
                var D = Deslocamento(tipo, p);
                var inv = M.inverse;
                v[i] += inv.MultiplyVector(D - dos);
                if (temN || temT)
                {
                    // derivada do campo (diferença central) para girar a normal e a tangente junto com a superfície
                    var jx = (Deslocamento(tipo, p + new Vector3(h, 0, 0)) - Deslocamento(tipo, p - new Vector3(h, 0, 0))) / (2 * h);
                    var jy = (Deslocamento(tipo, p + new Vector3(0, h, 0)) - Deslocamento(tipo, p - new Vector3(0, h, 0))) / (2 * h);
                    var jz = (Deslocamento(tipo, p + new Vector3(0, 0, h)) - Deslocamento(tipo, p - new Vector3(0, 0, h))) / (2 * h);
                    var J = Matrix4x4.identity;
                    J.SetColumn(0, new Vector4(1 + jx.x, jx.y, jx.z, 0)); J.SetColumn(1, new Vector4(jy.x, 1 + jy.y, jy.z, 0)); J.SetColumn(2, new Vector4(jz.x, jz.y, 1 + jz.z, 0));
                    if (temN)
                    {
                        var n = M.MultiplyVector(nrm[i]);
                        n = J.inverse.transpose.MultiplyVector(n);
                        nrm[i] = inv.MultiplyVector(n).normalized;
                    }
                    if (temT)
                    {
                        var tt = J.MultiplyVector(M.MultiplyVector(new Vector3(tan[i].x, tan[i].y, tan[i].z)));
                        tt = inv.MultiplyVector(tt).normalized;
                        tan[i] = new Vector4(tt.x, tt.y, tt.z, tan[i].w);
                    }
                }
            }
            m.vertices = v;
            if (temN) m.normals = nrm;
            if (temT) m.tangents = tan;
            m.RecalculateBounds();
            return true;
        }

        static int Idx(int i, int n) => i >= 0 && i < n ? i : 0;

        static Matrix4x4 Somar(Matrix4x4[] ms, BoneWeight bw)
        {
            int n = ms.Length; var r = new Matrix4x4();
            void Add(int i, float w) { if (w <= 0f) return; var a = ms[Idx(i, n)]; for (int k = 0; k < 16; k++) r[k] += a[k] * w; }
            Add(bw.boneIndex0, bw.weight0); Add(bw.boneIndex1, bw.weight1); Add(bw.boneIndex2, bw.weight2); Add(bw.boneIndex3, bw.weight3);
            float s = bw.weight0 + bw.weight1 + bw.weight2 + bw.weight3;
            if (s < 1e-6f) return Matrix4x4.identity;
            for (int k = 0; k < 16; k++) r[k] /= s;
            return r;
        }
    }
}
public static class Script {
  const int L = 1800, A = 1000;
  static readonly (string clipe, float t)[] Quadros = { ("idle", 0.3f), ("andar", 0.25f), ("correr", 0.4f), ("segurar_alto", 0.5f) };
  public static string Run() {
    if (UnityEditor.EditorApplication.isPlaying) return "RECUSADO: fora do Play";
    var sb = new System.Text.StringBuilder();
    var cat = CatalogoAvatar.Instancia;
    string Primeira(string c) { foreach (var e in cat.Lista(TipoPeca.Roupa, c)) return e.id; return null; }
    string Cabelo() { foreach (var e in cat.Lista(TipoPeca.Cabelo)) return e.id; return null; }
    var clipes = new System.Collections.Generic.Dictionary<string, AnimationClip>();
    foreach (var c in Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies")) clipes[c.name] = c;
    var roupa = new[] { Primeira("Shirt"), Primeira("Pants"), Primeira("Shoes"), Cabelo() };
    sb.Append("roupas do teste: " + string.Join(", ", roupa) + "\n");
    foreach (var vestido in new[] { false, true }) {
      var gs = new System.Collections.Generic.List<GameObject>();
      var fixos = new System.Collections.Generic.Dictionary<GameObject, System.Collections.Generic.List<(Transform, Vector3)>>();
      int i = 0;
      foreach (var (masc, novo) in new[] { (true, false), (true, true), (false, true), (false, false) }) {
        var f = MontadorAvatar.Ler(MontadorAvatar.FichaPadrao(masc));
        var pecas = new System.Collections.Generic.List<string>(f.pecas); if (vestido) foreach (var r in roupa) if (r != null) pecas.Add(r);
        var json = MontadorAvatar.Escrever(pecas, f.cores, f.atributos, masc ? "Male" : "Female", "");
        var g = MontadorAvatar.Montar(json, (masc ? "menino" : "menina") + (novo ? "_novo" : "_antes"));
        if (novo) {
          var tipo = masc ? TesteForma.FormaCorpo.Tipo.Menino : TesteForma.FormaCorpo.Tipo.Menina;
          foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.sharedMesh = TesteForma.FormaCorpo.Malha(s.sharedMesh, s.bones, tipo, cat);
          var d = TesteForma.FormaCorpo.DeltasLocais(tipo, cat);
          var lista = new System.Collections.Generic.List<(Transform, Vector3)>();
          foreach (var t in g.GetComponentsInChildren<Transform>(true)) if (d.TryGetValue(t.name, out var v)) { t.localPosition += v; if (t.name != "Hips" && v.sqrMagnitude > 1e-8f) lista.Add((t, t.localPosition)); }
          fixos[g] = lista;
        }
        g.transform.position = new Vector3((i - 1.5f) * 0.8f, 0, 0); g.transform.rotation = Quaternion.identity; gs.Add(g); i++;
      }
      var pr = new PreviewRenderUtility(); var imgs = new System.Collections.Generic.List<Texture2D>();
      try {
        pr.camera.fieldOfView = 22f; pr.camera.nearClipPlane = 0.05f; pr.camera.farClipPlane = 40f;
        pr.lights[0].intensity = 1.2f; pr.lights[0].transform.rotation = Quaternion.Euler(30f, 160f, 0f); pr.lights[1].intensity = 0.6f; pr.ambientColor = new Color(0.5f, 0.5f, 0.5f);
        foreach (var (nome, t) in Quadros) {
          if (!clipes.TryGetValue(nome, out var c)) { sb.Append("sem clipe " + nome + "\n"); continue; }
          var assados = new System.Collections.Generic.List<GameObject>();
          foreach (var g in gs) {
            var an = g.GetComponentInChildren<Animator>();
            // motor do Play (PlayableGraph) + o que o FormaCorpoOssos faz no LateUpdate
            var grafo = UnityEngine.Playables.PlayableGraph.Create("v"); grafo.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
            var saida = UnityEngine.Animations.AnimationPlayableOutput.Create(grafo, "s", an);
            var cp = UnityEngine.Animations.AnimationClipPlayable.Create(grafo, c); cp.SetTime(c.length * t); saida.SetSourcePlayable(cp);
            grafo.Evaluate(0f); grafo.Destroy();
            if (fixos.TryGetValue(g, out var fx)) foreach (var (tr, p) in fx) tr.localPosition = p;
            assados.Add(Assar(g));
          }
          // ombro: distância entre os braços depois da animação (a junta nova tem que continuar no lugar)
          foreach (var g in gs) { var an = g.GetComponentInChildren<Animator>(); float o = (an.GetBoneTransform(HumanBodyBones.LeftUpperArm).position - an.GetBoneTransform(HumanBodyBones.RightUpperArm).position).magnitude; sb.Append($"{nome} {g.name}: ombro a ombro {o*100:F1} cm; "); }
          sb.Append("\n");
          foreach (var a in assados) pr.AddSingleGO(a);
          foreach (var lado in new[] { 0f, 30f }) {
            var rot = Quaternion.Euler(4f, 180f + lado, 0f);
            pr.camera.transform.position = new Vector3(0, 0.75f, 0) - rot * Vector3.forward * 6.0f; pr.camera.transform.rotation = rot;
            imgs.Add(Render(pr));
          }
          foreach (var a in assados) Object.DestroyImmediate(a);
        }
      } finally { pr.Cleanup(); }
      foreach (var g in gs) Object.DestroyImmediate(g);
      int lin = imgs.Count; var folha = new Texture2D(L, lin * A, TextureFormat.RGB24, false);
      for (int k = 0; k < imgs.Count; k++) { folha.SetPixels(0, (lin - 1 - k) * A, L, A, imgs[k].GetPixels()); Object.DestroyImmediate(imgs[k]); }
      folha.Apply();
      System.IO.File.WriteAllBytes($"D:/Pipa Verse/Pipa-Verse/tools/corpos/fotos/u_{(vestido ? "vestido" : "nu")}.png", folha.EncodeToPNG());
    }
    return sb.ToString();
  }
  static GameObject Assar(GameObject g) {
    var r = new GameObject("assado");
    foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      if (!s.enabled || !s.sharedMesh) continue;
      var m = new Mesh(); s.BakeMesh(m, true);
      var o = new GameObject(s.name); o.transform.SetParent(r.transform, false); o.transform.SetPositionAndRotation(s.transform.position, s.transform.rotation);
      o.AddComponent<MeshFilter>().sharedMesh = m; o.AddComponent<MeshRenderer>().sharedMaterials = s.sharedMaterials;
    }
    return r;
  }
  static Texture2D Render(PreviewRenderUtility pr) {
    pr.BeginStaticPreview(new Rect(0, 0, L, A)); pr.camera.clearFlags = CameraClearFlags.SolidColor; pr.camera.backgroundColor = new Color(0.62f, 0.68f, 0.76f);
    pr.Render(true, true); var t = pr.EndStaticPreview();
    var r = new Texture2D(L, A, TextureFormat.RGB24, false); var c = new Color[L * A];
    for (int y = 0; y < A; y++) for (int x = 0; x < L; x++) c[y * L + x] = t.GetPixelBilinear((x + .5f) / L, (y + .5f) / A);
    r.SetPixels(c); r.Apply(); Object.DestroyImmediate(t); return r;
  }
}
