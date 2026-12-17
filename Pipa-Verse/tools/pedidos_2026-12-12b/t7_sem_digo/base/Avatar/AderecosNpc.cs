using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Adereços das imagens de referência que o catálogo padrão da Genies não
    /// tem: tiara (Dona Lúcia), corrente de ouro e bolsa transversal (Malandro,
    /// rapaz da bolsa, Menino 7), pulseira (Meninos 1 e 2) e relógio (Rapaz).
    ///
    /// Tudo é medido na malha do próprio avatar (depois de pronto e já na
    /// altura final) e preso ao osso certo, para acompanhar a animação. A alça
    /// da bolsa e a corrente são empurradas para fora da superfície do corpo
    /// (roupa incluída) ponto a ponto: nada atravessa a malha.
    /// Especificação: "tipo:#hex" — tiara, corrente, bolsa, pulseira, relogio.
    /// </summary>
    [DefaultExecutionOrder(10006)]
    public class AderecosNpc : MonoBehaviour
    {
        Animator anim;
        string[] itens;
        readonly List<GameObject> criados = new List<GameObject>();
        bool feito;
        int quadros, tentativas;
        float escalaFeita;

        static readonly Dictionary<string, Material> materiais = new Dictionary<string, Material>();

        public void Configurar(Animator a, string[] specs)
        {
            anim = a;
            itens = specs;
            Limpar();
            feito = false;
            quadros = tentativas = 0;
            enabled = true;
        }

        // 06/11/2026 (agente VV): malhas feitas aqui (tiara, corrente, alça, pulseira) são deste avatar; destruir o objeto não solta a
        // malha, então elas saem junto (antes ficavam na memória a cada refação e a cada avatar desmontado)
        readonly List<Mesh> malhas = new List<Mesh>();

        void Limpar()
        {
            foreach (var g in criados) if (g != null) Destroy(g);
            criados.Clear();
            foreach (var m in malhas) if (m != null) Destroy(m);
            malhas.Clear();
        }

        void OnDestroy() => Limpar();

        void LateUpdate()
        {
            if (feito)
            {
                bool perdeu = false;
                foreach (var g in criados) if (g == null) { perdeu = true; break; }
                // esqueleto remontado pelo Genies ou mudança de tamanho: refaz
                if (!perdeu && Mathf.Abs(transform.lossyScale.y - escalaFeita) < 0.01f) return;
                Limpar();
                feito = false;
                quadros = 0;
            }
            if (++quadros < 8) return; // espera a pose e a altura assentarem
            quadros = 0;
            if (++tentativas > 40) { enabled = false; return; }
            feito = Montar();
        }

        // ------------------------------------------------------------ medição do corpo
        Transform Osso(HumanBodyBones b) => anim != null && anim.isHuman ? anim.GetBoneTransform(b) : null;

        Vector3 o, ex, ey, ez; // referencial do corpo: quadril, direita, coluna, frente
        float unidade;         // 1 = avatar adulto de 1,7 m

        struct Ponto { public Vector3 p; public Transform osso; public bool pele; }
        readonly List<Ponto> pontos = new List<Ponto>();
        // superfície do tronco: frente (maior z) e costas (menor z) por célula (x, y) do referencial
        readonly Dictionary<long, Vector2> grade = new Dictionary<long, Vector2>();
        float celula;

        Vector3 Local(Vector3 w) { var d = w - o; return new Vector3(Vector3.Dot(d, ex), Vector3.Dot(d, ey), Vector3.Dot(d, ez)); }
        Vector3 Mundo(Vector3 l) => o + ex * l.x + ey * l.y + ez * l.z;
        long Chave(int i, int j) => ((long)i << 32) ^ (uint)j;

        void Assar(HashSet<Transform> bracos)
        {
            pontos.Clear();
            grade.Clear();
            var m = new Mesh();
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var sm = smr.sharedMesh;
                if (sm == null || !sm.isReadable) continue;
                smr.BakeMesh(m, true);
                var vs = m.vertices;
                var bw = sm.boneWeights;
                var ossos = smr.bones;
                var mat = smr.transform.localToWorldMatrix;
                // submalhas de pele (MegaSkin): servem para achar o crânio sem o cabelo
                var pele = new bool[vs.Length];
                var ms = smr.sharedMaterials;
                for (int s = 0; s < sm.subMeshCount && s < ms.Length; s++)
                {
                    if (ms[s] == null || ms[s].shader == null || !ms[s].shader.name.Contains("MegaSkin")) continue;
                    var tri = sm.GetTriangles(s);
                    foreach (var t in tri) if (t < pele.Length) pele[t] = true;
                }
                for (int i = 0; i < vs.Length; i++)
                {
                    Transform osso = null;
                    if (bw.Length == vs.Length)
                    {
                        int bi = bw[i].boneIndex0;
                        if (bi >= 0 && bi < ossos.Length) osso = ossos[bi];
                    }
                    var p = mat.MultiplyPoint3x4(vs[i]);
                    pontos.Add(new Ponto { p = p, osso = osso, pele = pele[i] });
                    if (osso != null && bracos.Contains(osso)) continue;
                    var l = Local(p);
                    var k = Chave(Mathf.FloorToInt(l.x / celula), Mathf.FloorToInt(l.y / celula));
                    if (grade.TryGetValue(k, out var fz)) grade[k] = new Vector2(Mathf.Max(fz.x, l.z), Mathf.Min(fz.y, l.z));
                    else grade[k] = new Vector2(l.z, l.z);
                }
            }
            Destroy(m);
        }

        /// <summary>Frente (x) e costas (y) do corpo em (x, y), olhando as células vizinhas; false se não há corpo ali.</summary>
        bool Superficie(float x, float y, out Vector2 fz)
        {
            int ci = Mathf.FloorToInt(x / celula), cj = Mathf.FloorToInt(y / celula);
            fz = new Vector2(float.MinValue, float.MaxValue);
            bool achou = false;
            for (int di = -1; di <= 1; di++)
                for (int dj = -1; dj <= 1; dj++)
                    if (grade.TryGetValue(Chave(ci + di, cj + dj), out var v)) { fz = new Vector2(Mathf.Max(fz.x, v.x), Mathf.Min(fz.y, v.y)); achou = true; }
            return achou;
        }

        /// <summary>Meia largura do tronco numa altura (lado esquerdo = negativo).</summary>
        float Lateral(float y, bool esquerda, HashSet<Transform> fora)
        {
            float r = 0f;
            foreach (var pt in pontos)
            {
                if (pt.osso != null && fora.Contains(pt.osso)) continue;
                var l = Local(pt.p);
                if (Mathf.Abs(l.y - y) > celula) continue;
                if (esquerda ? l.x < -r : l.x > r) r = Mathf.Abs(l.x);
            }
            return r;
        }

        bool Montar()
        {
            var quadril = Osso(HumanBodyBones.Hips);
            var peito = Componentes.Ou(Osso(HumanBodyBones.UpperChest), Osso(HumanBodyBones.Chest));
            var cabeca = Osso(HumanBodyBones.Head);
            var coxaE = Osso(HumanBodyBones.LeftUpperLeg);
            var coxaD = Osso(HumanBodyBones.RightUpperLeg);
            var bracoE = Osso(HumanBodyBones.LeftUpperArm);
            var bracoD = Osso(HumanBodyBones.RightUpperArm);
            if (quadril == null || peito == null || cabeca == null || coxaE == null || coxaD == null || bracoE == null || bracoD == null) return false;

            o = quadril.position;
            ex = (coxaD.position - coxaE.position).normalized;
            ey = peito.position - quadril.position;
            ey = (ey - Vector3.Dot(ey, ex) * ex).normalized;
            ez = Vector3.Cross(ex, ey);
            unidade = Mathf.Max(0.3f, transform.lossyScale.y);
            celula = 0.015f * unidade;

            var bracos = new HashSet<Transform>();
            foreach (var b in new[] { bracoE, bracoD }) foreach (var t in b.GetComponentsInChildren<Transform>(true)) bracos.Add(t);
            Assar(bracos);
            if (pontos.Count < 100) return false;

            foreach (var item in itens)
            {
                if (string.IsNullOrEmpty(item)) continue;
                var p = item.Split(':');
                var tipo = p[0].Trim().ToLowerInvariant();
                var cor = NpcsGenies.Cor(p.Length > 1 ? p[1] : "", Color.gray);
                switch (tipo)
                {
                    case "tiara": Tiara(cabeca, cor); break;
                    case "corrente": Corrente(peito, cabeca, bracos, cor); break;
                    case "bolsa": Bolsa(peito, quadril, bracoD, bracos, cor); break;
                    case "pulseira": Pulso(false, cor); break;
                    case "relogio": Pulso(true, cor); break;
                }
            }
            pontos.Clear();
            grade.Clear();
            escalaFeita = transform.lossyScale.y;
            return true;
        }

        // ------------------------------------------------------------ peças
        void Tiara(Transform cabeca, Color cor)
        {
            var dentro = new HashSet<Transform>(cabeca.GetComponentsInChildren<Transform>(true));
            // altura do crânio pela pele (o cabelo cacheado alto não conta)
            float y0 = float.MaxValue, y1 = float.MinValue;
            foreach (var pt in pontos)
            {
                if (!pt.pele || pt.osso == null || !dentro.Contains(pt.osso)) continue;
                float y = Local(pt.p).y;
                y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
            }
            if (y1 <= y0) return;
            float yb = y0 + 0.78f * (y1 - y0);
            // contorno na altura da faixa, com o cabelo (a tiara vai por cima dele)
            float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
            foreach (var pt in pontos)
            {
                if (pt.osso == null || !dentro.Contains(pt.osso)) continue;
                var l = Local(pt.p);
                if (Mathf.Abs(l.y - yb) > 0.012f * unidade) continue;
                x0 = Mathf.Min(x0, l.x); x1 = Mathf.Max(x1, l.x); z0 = Mathf.Min(z0, l.z); z1 = Mathf.Max(z1, l.z);
            }
            if (x1 <= x0) return;
            var c = new Vector3((x0 + x1) * 0.5f, yb, (z0 + z1) * 0.5f);
            float folga = 0.005f * unidade;
            var mesh = Faixa(cabeca, c, (x1 - x0) * 0.5f + folga, (z1 - z0) * 0.5f + folga, 0.045f * unidade, 0.009f * unidade, -0.012f * unidade);
            Criar("tiara", cabeca, mesh, Material(cor, 0f, 0.25f));
        }

        void Corrente(Transform peito, Transform cabeca, HashSet<Transform> bracos, Color cor)
        {
            var pescoco = Componentes.Ou(Osso(HumanBodyBones.Neck), cabeca);
            var fora = new HashSet<Transform>(bracos);
            float yn = Local(pescoco.position).y;
            // raio do pescoço na base
            float r = 0f; Vector3 c = Vector3.zero; int n = 0;
            foreach (var pt in pontos)
            {
                if (pt.osso != null && fora.Contains(pt.osso)) continue;
                var l = Local(pt.p);
                if (Mathf.Abs(l.y - yn) > 0.012f * unidade) continue;
                c += new Vector3(l.x, 0, l.z); n++;
            }
            if (n == 0) return;
            c /= n;
            foreach (var pt in pontos)
            {
                if (pt.osso != null && fora.Contains(pt.osso)) continue;
                var l = Local(pt.p);
                if (Mathf.Abs(l.y - yn) > 0.012f * unidade) continue;
                r = Mathf.Max(r, new Vector2(l.x - c.x, l.z - c.z).magnitude);
            }
            r = Mathf.Min(r, 0.09f * unidade);
            // o laço cai na frente (sobre o peito) e fica no alto atrás
            const int N = 56;
            var pts = new Vector3[N];
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N;
                float fx = Mathf.Sin(a), fz = Mathf.Cos(a); // a = 0 na frente
                float queda = Mathf.Max(0f, fz) * 0.075f * unidade;
                pts[i] = ParaFora(new Vector3(c.x + fx * r * 1.25f, yn - 0.015f * unidade - queda, c.z + fz * r * 1.3f), 0.006f * unidade);
            }
            // corrente cai lisa: suaviza os degraus do empurrão para fora (ombros, clavícula) e confere de novo
            for (int it = 0; it < 6; it++)
            {
                var liso = new Vector3[N];
                for (int i = 0; i < N; i++) liso[i] = (pts[(i + N - 1) % N] + pts[i] * 2f + pts[(i + 1) % N]) * 0.25f;
                for (int i = 0; i < N; i++) pts[i] = ParaFora(liso[i], 0.006f * unidade);
            }
            var caminho = new List<Vector3>();
            for (int i = 0; i <= N; i++) caminho.Add(Mundo(pts[i % N]));
            var mesh = Tubo(peito, caminho, 0.0045f * unidade, true);
            Criar("corrente", peito, mesh, Material(cor, 0.9f, 0.75f));
        }

        /// <summary>Empurra um ponto (referencial do corpo) para fora da frente ou das costas.</summary>
        Vector3 ParaFora(Vector3 l, float folga)
        {
            if (!Superficie(l.x, l.y, out var fz)) return l;
            float meio = (fz.x + fz.y) * 0.5f;
            if (l.z >= meio) l.z = Mathf.Max(l.z, fz.x + folga);
            else l.z = Mathf.Min(l.z, fz.y - folga);
            return l;
        }

        void Bolsa(Transform peito, Transform quadril, Transform bracoD, HashSet<Transform> bracos, Color cor)
        {
            var fora = new HashSet<Transform>(bracos);
            // ombro direito (lado esquerdo de quem olha a imagem) até o quadril esquerdo
            float xo = Local(bracoD.position).x * 0.55f;
            float yTopo = float.MinValue;
            foreach (var pt in pontos)
            {
                if (pt.osso != null && fora.Contains(pt.osso)) continue;
                var l = Local(pt.p);
                if (Mathf.Abs(l.x - xo) < 0.02f * unidade && l.y < Local(Osso(HumanBodyBones.Head).position).y) yTopo = Mathf.Max(yTopo, l.y);
            }
            if (yTopo == float.MinValue) return;
            float yb = 0.06f * unidade; // topo da bolsa na cintura
            float xl = -Lateral(yb, true, fora);
            float xb = xl * 0.62f;
            float esp = 0.006f * unidade, folga = 0.007f * unidade;

            var caminho = new List<Vector3>();
            // costas: lateral esquerda, subindo em diagonal até o ombro direito
            const int N = 18;
            for (int i = 0; i <= N; i++)
            {
                float t = i / (float)N;
                var l = new Vector3(Mathf.Lerp(xl, xo, t), Mathf.Lerp(yb + 0.03f * unidade, yTopo - 0.03f * unidade, t), -1f);
                if (Superficie(l.x, l.y, out var fz)) l.z = fz.y - folga; else if (caminho.Count > 0) l.z = Local(caminho[caminho.Count - 1]).z; else l.z = 0f;
                caminho.Add(Mundo(l));
            }
            // por cima do ombro
            caminho.Add(Mundo(new Vector3(xo, yTopo + folga + esp, 0f)));
            // frente: descendo em diagonal até a bolsa
            for (int i = 0; i <= N; i++)
            {
                float t = i / (float)N;
                var l = new Vector3(Mathf.Lerp(xo, xb, t), Mathf.Lerp(yTopo - 0.03f * unidade, yb, t), 1f);
                if (Superficie(l.x, l.y, out var fz)) l.z = fz.x + folga; else l.z = Local(caminho[caminho.Count - 1]).z;
                caminho.Add(Mundo(l));
            }
            var alca = Fita(peito, caminho, 0.03f * unidade, esp);
            Criar("alca_bolsa", peito, alca, Material(cor, 0f, 0.2f));

            // a bolsa: caixa na frente do quadril esquerdo, encostada na roupa
            float largura = 0.17f * unidade, altura = 0.13f * unidade, fundo = 0.055f * unidade;
            float frente = 0f;
            for (float dx = -largura * 0.5f; dx <= largura * 0.5f; dx += celula)
                for (float dy = -altura; dy <= 0f; dy += celula)
                    if (Superficie(xb + dx, yb + dy, out var fz)) frente = Mathf.Max(frente, fz.x);
            var centro = Mundo(new Vector3(xb, yb - altura * 0.5f, frente + folga + fundo * 0.5f));
            var caixa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(caixa.GetComponent<Collider>());
            caixa.name = "bolsa";
            caixa.transform.SetParent(quadril, false);
            caixa.transform.SetPositionAndRotation(centro, Quaternion.LookRotation(ez, ey));
            caixa.transform.localScale = Vector3.one; // escala em mundo abaixo
            caixa.transform.localScale = Divide(new Vector3(largura, altura, fundo), quadril.lossyScale);
            Preparar(caixa, Material(cor, 0f, 0.3f));
            // zíper: fita escura na frente, perto do topo
            var ziper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(ziper.GetComponent<Collider>());
            ziper.name = "bolsa_ziper";
            ziper.transform.SetParent(caixa.transform, false);
            ziper.transform.localPosition = new Vector3(0f, 0.3f, 0.5f);
            ziper.transform.localScale = new Vector3(0.8f, 0.05f, 0.04f);
            Preparar(ziper, Material(cor * 0.45f + new Color(0.05f, 0.05f, 0.05f), 0.6f, 0.6f));
        }

        void Pulso(bool relogio, Color cor)
        {
            var ante = Osso(HumanBodyBones.LeftLowerArm);
            var mao = Osso(HumanBodyBones.LeftHand);
            if (ante == null || mao == null) return;
            var eixo = (mao.position - ante.position).normalized;
            var ponto = mao.position - eixo * 0.035f * unidade;
            float r = 0f; int n = 0;
            var ok = new HashSet<Transform> { ante, mao };
            foreach (var pt in pontos)
            {
                if (pt.osso == null || !ok.Contains(pt.osso)) continue;
                var d = pt.p - ponto;
                if (Mathf.Abs(Vector3.Dot(d, eixo)) > 0.012f * unidade) continue;
                r = Mathf.Max(r, (d - Vector3.Dot(d, eixo) * eixo).magnitude); n++;
            }
            if (n < 4) r = 0.03f * unidade;
            // faixa cilíndrica em volta do pulso, no espaço do antebraço
            var lado = Vector3.Cross(eixo, Mathf.Abs(Vector3.Dot(eixo, ey)) > 0.9f ? ez : ey).normalized;
            var cima = Vector3.Cross(lado, eixo);
            var mesh = FaixaEixo(ante, ponto, eixo, lado, cima, r + 0.003f * unidade, (relogio ? 0.02f : 0.032f) * unidade, 0.006f * unidade);
            Criar(relogio ? "relogio" : "pulseira", ante, mesh, Material(cor, 0f, relogio ? 0.4f : 0.15f));
            if (!relogio) return;
            // mostrador no lado de fora do pulso esquerdo
            var fora = -ex - Vector3.Dot(-ex, eixo) * eixo;
            if (fora.sqrMagnitude < 1e-4f) fora = lado;
            fora.Normalize();
            var face = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(face.GetComponent<Collider>());
            face.name = "relogio_mostrador";
            face.transform.SetParent(ante, false);
            face.transform.SetPositionAndRotation(ponto + fora * (r + 0.006f * unidade), Quaternion.FromToRotation(Vector3.up, fora));
            face.transform.localScale = Divide(new Vector3(0.028f, 0.004f, 0.028f) * unidade, ante.lossyScale);
            Preparar(face, Material(new Color(0.78f, 0.78f, 0.8f), 0.9f, 0.8f));
        }

        // ------------------------------------------------------------ malhas
        static Vector3 Divide(Vector3 a, Vector3 b) => new Vector3(a.x / Mathf.Max(1e-4f, b.x), a.y / Mathf.Max(1e-4f, b.y), a.z / Mathf.Max(1e-4f, b.z));

        /// <summary>Anel elíptico com espessura (tiara), no referencial do corpo, em volta de c.</summary>
        Mesh Faixa(Transform pai, Vector3 c, float ax, float az, float altura, float esp, float quedaFrente)
        {
            const int N = 48;
            var vs = new List<Vector3>();
            var ts = new List<int>();
            for (int i = 0; i <= N; i++)
            {
                float a = i * Mathf.PI * 2f / N;
                float s = Mathf.Sin(a), co = Mathf.Cos(a);
                float q = Mathf.Max(0f, co) * quedaFrente; // mais baixa na testa
                for (int k = 0; k < 4; k++)
                {
                    float rr = k < 2 ? 0f : -esp;               // 0,1 fora; 2,3 dentro
                    float y = (k == 0 || k == 3 ? altura * 0.5f : -altura * 0.5f) + q;
                    var l = new Vector3(c.x + s * (ax + rr), c.y + y, c.z + co * (az + rr));
                    vs.Add(pai.InverseTransformPoint(Mundo(l)));
                }
            }
            for (int i = 0; i < N; i++)
            {
                int a = i * 4, b = (i + 1) * 4;
                Quad(ts, a + 0, a + 1, b + 1, b + 0);   // fora
                Quad(ts, a + 3, b + 3, b + 2, a + 2);   // dentro
                Quad(ts, a + 3, a + 0, b + 0, b + 3);   // topo
                Quad(ts, a + 1, a + 2, b + 2, b + 1);   // baixo
            }
            return Fechar(vs, ts);
        }

        /// <summary>Anel em volta de um eixo (pulseira, pulseira do relógio).</summary>
        static Mesh FaixaEixo(Transform pai, Vector3 centro, Vector3 eixo, Vector3 lado, Vector3 cima, float r, float largura, float esp)
        {
            const int N = 24;
            var vs = new List<Vector3>();
            var ts = new List<int>();
            for (int i = 0; i <= N; i++)
            {
                float a = i * Mathf.PI * 2f / N;
                var dir = lado * Mathf.Cos(a) + cima * Mathf.Sin(a);
                for (int k = 0; k < 4; k++)
                {
                    float rr = k < 2 ? r + esp : r;
                    float h = (k == 0 || k == 3 ? 0.5f : -0.5f) * largura;
                    vs.Add(pai.InverseTransformPoint(centro + dir * rr + eixo * h));
                }
            }
            for (int i = 0; i < N; i++)
            {
                int a = i * 4, b = (i + 1) * 4;
                Quad(ts, a + 0, b + 0, b + 1, a + 1);
                Quad(ts, a + 3, a + 2, b + 2, b + 3);
                Quad(ts, a + 3, b + 3, b + 0, a + 0);
                Quad(ts, a + 1, b + 1, b + 2, a + 2);
            }
            return Fechar(vs, ts);
        }

        /// <summary>Tubo fino por um caminho em mundo (corrente).</summary>
        static Mesh Tubo(Transform pai, List<Vector3> caminho, float raio, bool fechado)
        {
            const int L = 6;
            var vs = new List<Vector3>();
            var ts = new List<int>();
            int n = caminho.Count;
            for (int i = 0; i < n; i++)
            {
                var t = (caminho[Mathf.Min(i + 1, n - 1)] - caminho[Mathf.Max(i - 1, 0)]).normalized;
                var a = Vector3.Cross(t, Vector3.up);
                if (a.sqrMagnitude < 1e-4f) a = Vector3.Cross(t, Vector3.right);
                a.Normalize();
                var b = Vector3.Cross(t, a);
                for (int k = 0; k < L; k++)
                {
                    float ang = k * Mathf.PI * 2f / L;
                    vs.Add(pai.InverseTransformPoint(caminho[i] + (a * Mathf.Cos(ang) + b * Mathf.Sin(ang)) * raio));
                }
            }
            for (int i = 0; i < n - 1; i++)
                for (int k = 0; k < L; k++)
                {
                    int k2 = (k + 1) % L;
                    Quad(ts, i * L + k, i * L + k2, (i + 1) * L + k2, (i + 1) * L + k);
                }
            return Fechar(vs, ts);
        }

        /// <summary>Fita chata por um caminho em mundo, deitada sobre o corpo (alça).</summary>
        Mesh Fita(Transform pai, List<Vector3> caminho, float largura, float esp)
        {
            var vs = new List<Vector3>();
            var ts = new List<int>();
            int n = caminho.Count;
            for (int i = 0; i < n; i++)
            {
                var t = (caminho[Mathf.Min(i + 1, n - 1)] - caminho[Mathf.Max(i - 1, 0)]).normalized;
                var l = Local(caminho[i]);
                // normal: para fora do eixo do corpo (e para cima no ombro)
                var eixo = Mundo(new Vector3(0f, l.y - 0.1f * unidade, 0f));
                var nrm = (caminho[i] - eixo).normalized;
                var w = Vector3.Cross(t, nrm).normalized * (largura * 0.5f);
                var p = caminho[i];
                vs.Add(pai.InverseTransformPoint(p + w));
                vs.Add(pai.InverseTransformPoint(p - w));
                vs.Add(pai.InverseTransformPoint(p - w - nrm * esp));
                vs.Add(pai.InverseTransformPoint(p + w - nrm * esp));
            }
            for (int i = 0; i < n - 1; i++)
            {
                int a = i * 4, b = (i + 1) * 4;
                // duas faces de cada lado: a ordem dos vértices muda com o lado do corpo
                Quad(ts, a + 0, b + 0, b + 1, a + 1); Quad(ts, a + 1, b + 1, b + 0, a + 0);
                Quad(ts, a + 3, a + 2, b + 2, b + 3); Quad(ts, b + 3, b + 2, a + 2, a + 3);
                Quad(ts, a + 0, a + 3, b + 3, b + 0); Quad(ts, b + 0, b + 3, a + 3, a + 0);
                Quad(ts, a + 1, b + 1, b + 2, a + 2); Quad(ts, a + 2, b + 2, b + 1, a + 1);
            }
            return Fechar(vs, ts);
        }

        static void Quad(List<int> ts, int a, int b, int c, int d) { ts.Add(a); ts.Add(b); ts.Add(c); ts.Add(a); ts.Add(c); ts.Add(d); }

        static Mesh Fechar(List<Vector3> vs, List<int> ts)
        {
            var m = new Mesh();
            m.SetVertices(vs);
            m.SetTriangles(ts, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        void Criar(string nome, Transform pai, Mesh mesh, Material mat)
        {
            var g = new GameObject(nome);
            g.transform.SetParent(pai, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            if (mesh != null && !malhas.Contains(mesh)) malhas.Add(mesh);
            Preparar(g, mat);
        }

        void Preparar(GameObject g, Material mat)
        {
            g.layer = gameObject.layer;
            var r = g.Garantir<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11): só prédio/casa projeta sombra
            r.enabled = RendererVisivel();
            criados.Add(g);
        }

        // segue o liga/desliga do avatar (primeira pessoa esconde o jogador)
        bool RendererVisivel()
        {
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) return r.enabled;
            return true;
        }

        static Material Material(Color cor, float metal, float liso)
        {
            var chave = ColorUtility.ToHtmlStringRGB(cor) + metal.ToString("F1") + liso.ToString("F1");
            if (materiais.TryGetValue(chave, out var m) && m != null) return m;
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            m = new Material(sh) { name = "adereco_" + chave };
            m.SetColor("_BaseColor", cor);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", liso);
            materiais[chave] = m;
            return m;
        }
    }
}
