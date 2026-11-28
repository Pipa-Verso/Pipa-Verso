using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.Editor
{
    /// <summary>Builds collision-backed switchback stairs from the street to each tall roof platform.</summary>
    public static class ImportadorEscadasPredios
    {
        const string Manifesto = "Assets/PipaVerse/Mundo/reelo_city.json";
        const string EscadasManifesto = "Assets/PipaVerse/Resources/escadas_novas.json";
        const string PastaMalhas = "Assets/PipaVerse/Cenario/escadas_predios";
        const string GeradoPor = "ImportadorEscadasPredios";
        const float AlturaVoo = 2.16f;
        const float EspelhoMax = 0.165f;
        const float Piso = 0.29f;
        const float Largura = 1.05f;
        const float FaixaLateral = 1.32f;

        struct Telhado
        {
            public Vector3 centro;
            public float y, meiaX, meiaZ;
        }

        struct Acesso
        {
            public Telhado telhado;
            public Vector3 lado;
            public float baseY;
        }

        [MenuItem("Pipa Verse/Colocar escadas nos prédios altos")]
        public static int Colocar()
        {
            var manifest = JObject.Parse(File.ReadAllText(Manifesto));
            var telhados = LerTelhados((JArray)manifest["colisores"]);
            Physics.SyncTransforms();
            var acessos = EscolherAcessos(telhados);

            var antigo = GameObject.Find("EscadasPredios");
            if (antigo != null) Object.DestroyImmediate(antigo);
            var raiz = new GameObject("EscadasPredios");
            var material = MaterialEscadas();
            Directory.CreateDirectory(PastaMalhas);
            var definicoes = new JArray();
            int criadas = 0;
            for (int i = 0; i < acessos.Count; i++)
            {
                var mesh = ConstruirEscada(acessos[i], i, out var colisao);
                if (mesh == null) continue;
                var caminho = $"{PastaMalhas}/escada_predio_{i:000}.asset";
                var caminhoColisao = $"{PastaMalhas}/escada_predio_{i:000}_colisao.asset";
                var existente = AssetDatabase.LoadAssetAtPath<Mesh>(caminho);
                if (existente == null)
                {
                    AssetDatabase.CreateAsset(mesh, caminho);
                    existente = mesh;
                }
                else
                {
                    EditorUtility.CopySerialized(mesh, existente);
                    Object.DestroyImmediate(mesh);
                }
                var colisaoExistente = AssetDatabase.LoadAssetAtPath<Mesh>(caminhoColisao);
                if (colisaoExistente == null)
                {
                    AssetDatabase.CreateAsset(colisao, caminhoColisao);
                    colisaoExistente = colisao;
                }
                else
                {
                    EditorUtility.CopySerialized(colisao, colisaoExistente);
                    Object.DestroyImmediate(colisao);
                }

                var go = new GameObject($"EscadaPredio_{i:000}") { isStatic = true };
                go.transform.SetParent(raiz.transform, false);
                var acesso = acessos[i];
                go.transform.position = new Vector3(acesso.telhado.centro.x, acesso.baseY, acesso.telhado.centro.z);
                go.AddComponent<MeshFilter>().sharedMesh = existente;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                go.AddComponent<MeshCollider>().sharedMesh = colisaoExistente;
                RegistrarDefinicoes(acesso, definicoes);
                criadas++;
            }
            AtualizarManifestoEscadas(definicoes);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(raiz.scene);
            Debug.Log($"Escadas dos prédios: {criadas}/{acessos.Count} acessos gerados.");
            return criadas;
        }

        static void RegistrarDefinicoes(Acesso acesso, JArray destino)
        {
            var t = acesso.telhado;
            bool longoEmX = t.meiaX >= t.meiaZ;
            Vector3 eixo = longoEmX ? Vector3.right : Vector3.forward;
            float meiaLateral = longoEmX ? t.meiaZ : t.meiaX;
            float altura = t.y - acesso.baseY;
            int voos = Mathf.CeilToInt(altura / AlturaVoo);
            float subida = altura / voos;
            int degraus = Mathf.CeilToInt(subida / EspelhoMax);
            float espelho = subida / degraus;
            float corrida = degraus * Piso;
            float trilho = corrida * 0.5f;
            for (int voo = 0; voo < voos; voo++)
            {
                int direcao = voo % 2 == 0 ? 1 : -1;
                int faixa = voo % 2;
                float deslocamento = meiaLateral + 0.62f + faixa * FaixaLateral;
                var inicio = t.centro + acesso.lado * deslocamento + eixo * (-direcao * trilho);
                var direcaoSubida = eixo * direcao;
                destino.Add(new JObject
                {
                    ["ox"] = inicio.x,
                    ["oz"] = inicio.z,
                    ["dx"] = direcaoSubida.x,
                    ["dz"] = direcaoSubida.z,
                    ["meia"] = Largura * 0.5f,
                    ["baseY"] = acesso.baseY + voo * subida,
                    ["sIni"] = 0f,
                    ["sFim"] = corrida,
                    ["degraus"] = degraus,
                    ["espelho"] = espelho,
                    ["piso"] = Piso,
                    ["gerada_por"] = GeradoPor,
                });
            }
        }

        static void AtualizarManifestoEscadas(JArray novas)
        {
            var caminho = EscadasManifesto;
            var manifesto = JObject.Parse(File.ReadAllText(caminho));
            var lista = (JArray)manifesto["escadas"];
            for (int i = lista.Count - 1; i >= 0; i--)
                if ((string)lista[i]["gerada_por"] == GeradoPor)
                    lista.RemoveAt(i);

            int id = 0;
            foreach (JObject item in lista)
                id = Mathf.Max(id, (int)item["id"]);
            foreach (JObject item in novas)
            {
                item["id"] = ++id;
                lista.Add(item);
            }

            var atualizado = manifesto.ToString(Newtonsoft.Json.Formatting.Indented);
            if (File.ReadAllText(caminho) == atualizado) return;
            File.WriteAllText(caminho, atualizado);
            AssetDatabase.ImportAsset(caminho, ImportAssetOptions.ForceUpdate);
        }

        static List<Telhado> LerTelhados(JArray colisoes)
        {
            var telhados = new List<Telhado>();
            foreach (JObject c in colisoes)
            {
                if ((string)c["tipo"] != "Cuboid") continue;
                var h = c["meia"];
                float hx = (float)h[0], hy = (float)h[1], hz = (float)h[2];
                float y = (float)c["pos"][1] + hy;
                if (hy > 0.12f || y < 6f || Mathf.Min(hx, hz) < 2f || Mathf.Max(hx, hz) > 7f) continue;
                telhados.Add(new Telhado
                {
                    centro = new Vector3(-(float)c["pos"][0], y, (float)c["pos"][2]),
                    y = y,
                    meiaX = hx,
                    meiaZ = hz,
                });
            }
            return telhados;
        }

        static List<Acesso> EscolherAcessos(List<Telhado> telhados)
        {
            var acessos = new List<Acesso>();
            foreach (var t in telhados)
            {
                bool longoEmX = t.meiaX >= t.meiaZ;
                float meiaComprimento = longoEmX ? t.meiaX : t.meiaZ;
                float meiaLateral = longoEmX ? t.meiaZ : t.meiaX;
                float nPassos = Mathf.Min(AlturaVoo / EspelhoMax, (2f * meiaComprimento - 0.2f) / Piso);
                if (nPassos < 7f || meiaLateral < 2f) continue;
                Vector3 lateral = longoEmX ? Vector3.forward : Vector3.right;
                var melhor = new Acesso { telhado = t, lado = lateral, baseY = 0f };
                float melhorPontuacao = float.PositiveInfinity;
                foreach (float sinal in new[] { -1f, 1f })
                {
                    var lado = lateral * sinal;
                    var primeiroCentro = t.centro + lado * (meiaLateral + 0.62f);
                    float baseY = ChaoEm(primeiroCentro, t.y);
                    if (baseY >= t.y - 0.5f) continue;
                    float bloqueios = Bloqueios(t, lado, meiaLateral, meiaComprimento, baseY);
                    bool porta = PortaNaFace(t, lado, meiaLateral, baseY);
                    float pontuacao = bloqueios * 100f + (porta ? 10000f : 0f) + Mathf.Max(0f, baseY);
                    if (pontuacao < melhorPontuacao)
                    {
                        melhorPontuacao = pontuacao;
                        melhor = new Acesso { telhado = t, lado = lado, baseY = baseY };
                    }
                }
                if (MelhorPontuacaoValida(melhorPontuacao) && melhorPontuacao < 10000f) acessos.Add(melhor);
            }
            return acessos;
        }

        static bool MelhorPontuacaoValida(float valor) => !float.IsPositiveInfinity(valor);
        // Não coloca um lance na frente de um vão de entrada: a malha visual do prédio
        // usa a camada de consulta da câmera, separada das colisões físicas do jogador.
        static bool PortaNaFace(Telhado t, Vector3 lado, float meiaLateral, float baseY)
        {
            bool longoEmX = t.meiaX >= t.meiaZ;
            var eixo = longoEmX ? Vector3.right : Vector3.forward;
            var face = t.centro + lado * (meiaLateral + 0.03f);
            int amostrasLivres = 0;
            foreach (float x in new[] { -0.22f, 0f, 0.22f })
                foreach (float y in new[] { 0.45f, 0.9f, 1.35f, 1.8f })
                {
                    var origem = face + lado * 0.12f + eixo * x + Vector3.up * y;
                    if (!Physics.Raycast(origem, -lado, 0.42f, Tri.MascaraCamera, QueryTriggerInteraction.Ignore))
                        amostrasLivres++;
                }
            return amostrasLivres >= 5;
        }

        static float ChaoEm(Vector3 ponto, float topo)
        {
            var origem = new Vector3(ponto.x, topo + 0.25f, ponto.z);
            if (!Physics.Raycast(origem, Vector3.down, out var hit, 100f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                return 0f;
            return Mathf.Min(topo - 0.5f, hit.point.y);
        }

        static float Bloqueios(Telhado t, Vector3 lado, float meiaLateral, float meiaComprimento, float baseY)
        {
            bool longoEmX = t.meiaX >= t.meiaZ;
            Vector3 frente = longoEmX ? Vector3.right : Vector3.forward;
            float altura = t.y - baseY;
            float voos = Mathf.Ceil(altura / AlturaVoo);
            float subida = altura / voos;
            int passos = Mathf.CeilToInt(subida / EspelhoMax);
            float corrida = passos * Piso;
            float offsetX = corrida * 0.5f;
            float contagem = 0f;
            for (int voo = 0; voo < Mathf.CeilToInt(voos); voo++)
            {
                float y = baseY + (voo + 0.5f) * subida;
                float x = (voo % 2 == 0 ? -offsetX : offsetX);
                for (int faixa = 0; faixa < 2; faixa++)
                {
                    var centro = t.centro + frente * x + lado * (meiaLateral + 0.62f + faixa * FaixaLateral);
                    centro.y = y;
                    if (Physics.CheckBox(centro, new Vector3(0.36f, 0.25f, Largura * 0.5f), Quaternion.LookRotation(lado, Vector3.up),
                        Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                        contagem++;
                }
            }
            return contagem;
        }

        static Mesh ConstruirEscada(Acesso acesso, int indice, out Mesh colisao)
        {
            colisao = null;
            var t = acesso.telhado;
            var centro = t.centro;
            var raiz = new Vector3(centro.x, acesso.baseY, centro.z);
            bool longoEmX = t.meiaX >= t.meiaZ;
            Vector3 eixo = longoEmX ? Vector3.right : Vector3.forward;
            float meiaComprimento = longoEmX ? t.meiaX : t.meiaZ;
            float meiaLateral = longoEmX ? t.meiaZ : t.meiaX;
            float altura = t.y - acesso.baseY;
            if (altura < 0.5f) return null;
            int voos = Mathf.CeilToInt(altura / AlturaVoo);
            float subida = altura / voos;
            int degraus = Mathf.CeilToInt(subida / EspelhoMax);
            float espelho = subida / degraus;
            float corrida = degraus * Piso;
            if (corrida > meiaComprimento * 2f - 0.1f) return null;

            var vertices = new List<Vector3>(voos * degraus * 40);
            var triangulos = new List<int>(voos * degraus * 60);
            var solidos = new List<Vector3>(voos * degraus * 40);
            var facesSolidas = new List<int>(voos * degraus * 60);
            float trilho = corrida * 0.5f;
            for (int voo = 0; voo < voos; voo++)
            {
                float nivel = voo * subida;
                int direcao = voo % 2 == 0 ? 1 : -1;
                int faixa = voo % 2;
                float deslocamento = meiaLateral + 0.62f + faixa * FaixaLateral;
                var inicio = centro + acesso.lado * deslocamento + eixo * (-direcao * trilho);
                for (int degrau = 0; degrau < degraus; degrau++)
                {
                    float avanco = (degrau + 0.5f) * Piso * direcao;
                    var ponto = inicio + eixo * avanco;
                    ponto.y = acesso.baseY + nivel + (degrau + 1f) * espelho - 0.035f;
                    AdicionarCaixa(vertices, triangulos, ponto - raiz, eixo, Vector3.up, acesso.lado,
                        new Vector3(Piso * 0.51f, 0.035f, Largura * 0.5f));
                    AdicionarCaixa(solidos, facesSolidas, ponto - raiz, eixo, Vector3.up, acesso.lado,
                        new Vector3(Piso * 0.51f, 0.035f, Largura * 0.5f));

                    var espelhoCentro = inicio + eixo * ((degrau + 1f) * Piso * direcao);
                    espelhoCentro.y = acesso.baseY + nivel + (degrau + 0.5f) * espelho;
                    AdicionarCaixa(vertices, triangulos, espelhoCentro - raiz, eixo, Vector3.up, acesso.lado,
                        new Vector3(0.025f, espelho * 0.5f, Largura * 0.5f));
                    AdicionarCaixa(solidos, facesSolidas, espelhoCentro - raiz, eixo, Vector3.up, acesso.lado,
                        new Vector3(0.025f, espelho * 0.5f, Largura * 0.5f));
                }

                float fimX = direcao * trilho;
                var patamar = centro + eixo * fimX + acesso.lado * (meiaLateral + 0.62f + faixa * FaixaLateral + FaixaLateral * 0.5f);
                patamar.y = acesso.baseY + (voo + 1) * subida - 0.06f;
                AdicionarCaixa(vertices, triangulos, patamar - raiz, eixo, Vector3.up, acesso.lado,
                    new Vector3(0.48f, 0.06f, FaixaLateral * 0.5f));
                AdicionarCaixa(solidos, facesSolidas, patamar - raiz, eixo, Vector3.up, acesso.lado,
                    new Vector3(0.48f, 0.06f, FaixaLateral * 0.5f));

                for (int lado = -1; lado <= 1; lado += 2)
                {
                    float deslocamentoTrilho = meiaLateral + 0.62f + faixa * FaixaLateral + lado * (Largura * 0.5f + 0.075f);
                    var trilhoInicio = centro + acesso.lado * deslocamentoTrilho + eixo * (-direcao * trilho);
                    var primeiro = trilhoInicio + eixo * (Piso * 0.25f);
                    primeiro.y = acesso.baseY + nivel + espelho + 0.88f;
                    var ultimo = trilhoInicio + eixo * ((degraus - 0.75f) * Piso * direcao);
                    ultimo.y = acesso.baseY + nivel + degraus * espelho + 0.88f;
                    AdicionarViga(vertices, triangulos, primeiro - raiz, ultimo - raiz, 0.035f, 12);
                    AdicionarViga(solidos, facesSolidas, primeiro - raiz, ultimo - raiz, 0.035f, 12);

                    for (int apoio = 0; apoio < degraus; apoio += 3)
                    {
                        var pe = trilhoInicio + eixo * ((apoio + 0.5f) * Piso * direcao);
                        pe.y = acesso.baseY + nivel + (apoio + 1f) * espelho;
                        var topo = pe + Vector3.up * 0.88f;
                        AdicionarViga(vertices, triangulos, pe - raiz, topo - raiz, 0.024f, 10);
                        AdicionarViga(solidos, facesSolidas, pe - raiz, topo - raiz, 0.024f, 10);
                    }
                }
            }
            var mesh = new Mesh { name = $"EscadaPredio_{indice:000}" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangulos, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            colisao = new Mesh { name = $"EscadaPredio_{indice:000}_colisao" };
            colisao.SetVertices(solidos);
            colisao.SetTriangles(facesSolidas, 0);
            colisao.RecalculateNormals();
            colisao.RecalculateBounds();
            return mesh;
        }

        static void AdicionarViga(List<Vector3> vertices, List<int> triangulos, Vector3 inicio, Vector3 fim, float raio, int lados)
        {
            var eixo = (fim - inicio).normalized;
            var u = Vector3.Cross(eixo, Vector3.up);
            if (u.sqrMagnitude < 0.001f) u = Vector3.Cross(eixo, Vector3.right);
            u.Normalize();
            var v = Vector3.Cross(eixo, u).normalized;
            int baseIndice = vertices.Count;
            for (int ponta = 0; ponta < 2; ponta++)
            {
                var centro = ponta == 0 ? inicio : fim;
                for (int i = 0; i < lados; i++)
                {
                    float a = 2f * Mathf.PI * i / lados;
                    vertices.Add(centro + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * raio);
                }
            }
            for (int i = 0; i < lados; i++)
            {
                int j = (i + 1) % lados;
                triangulos.AddRange(new[] { baseIndice + i, baseIndice + j, baseIndice + lados + j,
                    baseIndice + i, baseIndice + lados + j, baseIndice + lados + i });
            }
            int centroInicio = vertices.Count;
            vertices.Add(inicio);
            int centroFim = vertices.Count;
            vertices.Add(fim);
            for (int i = 0; i < lados; i++)
            {
                int j = (i + 1) % lados;
                triangulos.AddRange(new[] { centroInicio, baseIndice + j, baseIndice + i,
                    centroFim, baseIndice + lados + i, baseIndice + lados + j });
            }
        }

        static void AdicionarCaixa(List<Vector3> vertices, List<int> triangulos, Vector3 centro,
            Vector3 eixoX, Vector3 eixoY, Vector3 eixoZ, Vector3 meia)
        {
            int inicio = vertices.Count;
            Vector3[] sinais =
            {
                new Vector3(-1,-1,-1), new Vector3(1,-1,-1), new Vector3(1,1,-1), new Vector3(-1,1,-1),
                new Vector3(-1,-1,1), new Vector3(1,-1,1), new Vector3(1,1,1), new Vector3(-1,1,1),
            };
            foreach (var s in sinais)
                vertices.Add(centro + eixoX * (s.x * meia.x) + eixoY * (s.y * meia.y) + eixoZ * (s.z * meia.z));
            int[] faces =
            {
                0,2,1, 0,3,2, 4,5,6, 4,6,7, 0,1,5, 0,5,4,
                1,2,6, 1,6,5, 2,3,7, 2,7,6, 3,0,4, 3,4,7,
            };
            for (int i = 0; i < faces.Length; i++) triangulos.Add(inicio + faces[i]);
        }

        static Material MaterialEscadas()
        {
            const string caminho = "Assets/PipaVerse/Materiais/EscadaPredios.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = "EscadaPredios";
            material.SetColor("_BaseColor", new Color(0.55f, 0.49f, 0.40f));
            material.SetFloat("_Smoothness", 0.12f);
            AssetDatabase.CreateAsset(material, caminho);
            return material;
        }
    }
}


