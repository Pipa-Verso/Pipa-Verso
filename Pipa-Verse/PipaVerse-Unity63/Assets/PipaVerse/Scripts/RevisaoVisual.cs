using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse
{
    /// <summary>
    /// Correções visuais aplicadas uma vez ao abrir a cena:
    /// grama quase plana, folhagem sentada no vaso e textura das escadas de alvenaria.
    /// As escadas até a laje são as malhas EscadasLaje (alvenaria colada na parede curta).
    /// O gerador de caixas EscadasLaterais enfiava lance em muro baixo e fica desligado.
    /// </summary>
    public static class RevisaoVisual
    {
        static bool feito;
        static Material pedra;

        public static void Aplicar()
        {
            if (feito) return;
            feito = true;
            int grama = 0, plantas = 0, laterais = 0;
            try { grama = AplainarGrama(); }
            catch (System.Exception e) { Debug.LogWarning("RevisaoVisual grama: " + e.Message); }
            try { plantas = PlantasNoVaso(); }
            catch (System.Exception e) { Debug.LogWarning("RevisaoVisual plantas: " + e.Message); }
            int texEscada = 0;
            try { texEscada = TexturaDasEscadas(); }
            catch (System.Exception e) { Debug.LogWarning("RevisaoVisual textura escada: " + e.Message); }
            int campo = 0;
            try { campo = CampoSemListra() + CampoLimpo(); }
            catch (System.Exception e) { Debug.LogWarning("RevisaoVisual campo: " + e.Message); }
            // Escadas de acesso já estão na cena (EscadasLaje). Não gerar lances de caixa.
            var spam = GameObject.Find("EscadasLaterais");
            if (spam != null) Object.Destroy(spam);
            laterais = 0;
            int altas = 0;
            // (01/10/2026) todas as escadas de concreto ficam no jogo: a pipa pode cair em qualquer laje. O antigo
            // SoEscadasAltas deixava só 3 das 13 e desligava o resto no Play.
            altas = GameObject.Find("EscadasLaje") != null ? GameObject.Find("EscadasLaje").transform.childCount : 0;
            if (false) try { altas = SoEscadasAltas(); }
            catch (System.Exception e) { Debug.LogWarning("RevisaoVisual escadas altas: " + e.Message); }
            Physics.SyncTransforms();
            var olhos = new GameObject("RevisaoOlhos");
            olhos.AddComponent<OlhosSemPonto>();
            Debug.Log($"RevisaoVisual: grama={grama} plantas={plantas} escadasLaterais={laterais} texturaEscada={texEscada} escadasAltas={altas} campo={campo}");
        }

        // ------------------------------------------------ grama e campo
        struct Celula { public float piso, teto; public bool tem; }

        /// <summary>Achata a grade de altura (coordenadas do manifesto, x ainda sem espelho) para o editor gravar a malha já plana.</summary>
        public static void ClampGrade(float[] H, int nx, int nz, float x0, float z0, float cel, float yBase)
        {
            var predios = new List<Bounds>(256);
            var grade = new Dictionary<long, List<int>>(512);
            ColetarPredios(predios, grade);
            var celulas = new Dictionary<long, Celula>(1024);
            for (int iz = 0; iz < nz; iz++)
                for (int ix = 0; ix < nx; ix++)
                {
                    float h = H[iz * nx + ix];
                    if (float.IsNaN(h)) continue;
                    float ux = -(x0 + ix * cel);
                    float uz = z0 + iz * cel;
                    float uy = yBase + h;
                    long k = Chave(ux, uz, 6f);
                    celulas.TryGetValue(k, out var c);
                    if (!c.tem) { c.piso = 999f; c.teto = -999f; c.tem = true; }
                    if (uy > -0.08f && uy < c.piso) c.piso = uy;
                    if (uy > c.teto) c.teto = uy;
                    celulas[k] = c;
                }
            for (int iz = 0; iz < nz; iz++)
                for (int ix = 0; ix < nx; ix++)
                {
                    int id = iz * nx + ix;
                    float h = H[id];
                    if (float.IsNaN(h)) continue;
                    float ux = -(x0 + ix * cel);
                    float uz = z0 + iz * cel;
                    float uy = yBase + h;
                    if (!celulas.TryGetValue(Chave(ux, uz, 6f), out var c) || !c.tem || c.piso > 100f) continue;
                    float y = uy;
                    if (c.piso < 1.5f && c.teto < 5.5f && y > c.piso + 0.045f && y < c.piso + 5f)
                    {
                        float onda = Mathf.Sin(ux * 1.7f + uz * 0.4f) * Mathf.Cos(uz * 1.35f) * 0.012f;
                        y = c.piso + 0.018f + onda;
                    }
                    if (DentroDePredio(ux, y, uz, predios, grade, out float chao))
                    {
                        float alvo = Mathf.Max(chao, c.piso < 100f ? c.piso : chao) - 0.02f;
                        if (y > alvo) y = alvo;
                    }
                    if (Mathf.Abs(y - uy) > 0.0001f) H[id] = y - yBase;
                }
        }

        static int AplainarGrama()
        {
            var raiz = GameObject.Find("ChaoIrregular");
            if (raiz == null) return 0;
            var predios = new List<Bounds>(256);
            var grade = new Dictionary<long, List<int>>(512);
            ColetarPredios(predios, grade);
            int n = 0;
            foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || !SobGrama(mf.transform)) continue;
                if (!mf.sharedMesh.isReadable)
                {
                    if (mf.sharedMesh.name.Contains("Combined"))
                    {
                        Debug.LogWarning("RevisaoVisual: grama em batch " + mf.name);
                        continue;
                    }
                    Mesh copia = null;
                    try { copia = CopiarSomenteLeitura(mf.sharedMesh); }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning("RevisaoVisual: grama sem cpu " + mf.name + " " + e.GetType().Name);
                        continue;
                    }
                    if (copia == null)
                    {
                        Debug.LogWarning("RevisaoVisual: grama sem cpu " + mf.name);
                        continue;
                    }
                    Debug.Log("RevisaoVisual: grama cpu " + mf.name + " verts=" + copia.vertexCount);
                    mf.sharedMesh = copia;
                }
                if (AplainarMalha(mf, predios, grade)) n++;
            }
            return n;
        }

        /// <summary>Copia vértice de malha que o player marcou como não legível, se a CPU ainda tiver o buffer.</summary>
        static Mesh CopiarSomenteLeitura(Mesh src)
        {
            var dados = Mesh.AcquireReadOnlyMeshData(src);
            try
            {
                if (dados.Length == 0) return null;
                var md = dados[0];
                int vc = md.vertexCount;
                if (vc < 3) return null;
                var mesh = new Mesh { name = src.name + "_cpu" };
                mesh.indexFormat = vc > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                var verts = new NativeArray<Vector3>(vc, Allocator.Temp);
                try { md.GetVertices(verts); mesh.SetVertices(verts); }
                finally { verts.Dispose(); }
                if (md.HasVertexAttribute(VertexAttribute.Normal))
                {
                    var normas = new NativeArray<Vector3>(vc, Allocator.Temp);
                    try { md.GetNormals(normas); mesh.SetNormals(normas); }
                    finally { normas.Dispose(); }
                }
                if (md.HasVertexAttribute(VertexAttribute.TexCoord0))
                {
                    var uv = new NativeArray<Vector2>(vc, Allocator.Temp);
                    try { md.GetUVs(0, uv); mesh.SetUVs(0, uv); }
                    finally { uv.Dispose(); }
                }
                mesh.subMeshCount = md.subMeshCount;
                for (int s = 0; s < md.subMeshCount; s++)
                {
                    var sub = md.GetSubMesh(s);
                    var idx = new NativeArray<int>(sub.indexCount, Allocator.Temp);
                    try
                    {
                        md.GetIndices(idx, s);
                        mesh.SetIndices(idx, sub.topology, s, false);
                    }
                    finally { idx.Dispose(); }
                }
                mesh.RecalculateBounds();
                return mesh;
            }
            finally { dados.Dispose(); }
        }

        static bool SobGrama(Transform t)
        {
            bool grama = false;
            for (var p = t; p != null; p = p.parent)
            {
                if (p.name.Contains("moldura") || p.name.StartsWith("terreno_anel")) return false;
                if (p.name.StartsWith("grama")) grama = true;
                if (p.name == "ChaoIrregular") break;
            }
            return grama;
        }

        static bool AplainarMalha(MeshFilter mf, List<Bounds> predios, Dictionary<long, List<int>> grade)
        {
            var src = mf.sharedMesh;
            var mesh = Object.Instantiate(src);
            mesh.name = src.name + "_plano";
            var verts = mesh.vertices;
            var tr = mf.transform;
            var mundo = new Vector3[verts.Length];
            var celulas = new Dictionary<long, Celula>(256);
            for (int i = 0; i < verts.Length; i++)
            {
                var w = tr.TransformPoint(verts[i]);
                mundo[i] = w;
                long k = Chave(w.x, w.z, 6f);
                celulas.TryGetValue(k, out var c);
                if (!c.tem) { c.piso = 999f; c.teto = -999f; c.tem = true; }
                if (w.y > -0.08f && w.y < c.piso) c.piso = w.y;
                if (w.y > c.teto) c.teto = w.y;
                celulas[k] = c;
            }
            bool mudou = false;
            for (int i = 0; i < mundo.Length; i++)
            {
                var w = mundo[i];
                if (!celulas.TryGetValue(Chave(w.x, w.z, 6f), out var c) || !c.tem || c.piso > 100f) continue;
                float y = w.y;
                bool tufo = c.piso < 1.6f && y > c.piso + 0.04f && y < c.piso + 6f
                    && (c.teto < 5.5f || PertoDeMuro(w.x, y, w.z, 1.1f));
                if (tufo)
                {
                    float onda = Mathf.Sin(w.x * 1.7f + w.z * 0.4f) * Mathf.Cos(w.z * 1.35f) * 0.004f;
                    y = c.piso + 0.012f + onda;
                    mudou = true;
                }
                if (DentroDePredio(w.x, y, w.z, predios, grade, out float chao))
                {
                    float alvo = Mathf.Max(chao, c.piso < 100f ? c.piso : chao) - 0.02f;
                    if (y > alvo) { y = alvo; mudou = true; }
                }
                if (Mathf.Abs(y - w.y) > 0.0001f) mundo[i].y = y;
            }
            if (!mudou) { Object.Destroy(mesh); return false; }
            for (int i = 0; i < verts.Length; i++) verts[i] = tr.InverseTransformPoint(mundo[i]);
            mesh.vertices = verts;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
            var col = mf.GetComponent<MeshCollider>();
            if (col != null)
            {
                col.sharedMesh = null;
                col.sharedMesh = mesh;
            }
            return true;
        }

        static void ColetarPredios(List<Bounds> predios, Dictionary<long, List<int>> grade)
        {
            foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (c == null || c.isTrigger) continue;
                int layer = c.gameObject.layer;
                if (layer == Tri.CamadaJogador || layer == Tri.CamadaMoradores || layer == Tri.CamadaPipa || layer == Tri.CamadaPanorama) continue;
                if (SobGrama(c.transform) || NomeChao(c.name)) continue;
                var b = c.bounds;
                if (b.size.y < 1.3f || b.max.y < 1.1f) continue;
                if (Mathf.Max(b.size.x, b.size.z) > 48f) continue;
                if (Mathf.Min(b.size.x, b.size.z) < 0.12f) continue;
                int id = predios.Count;
                predios.Add(b);
                int x0 = Mathf.FloorToInt((b.min.x - 0.5f) / 8f);
                int x1 = Mathf.FloorToInt((b.max.x + 0.5f) / 8f);
                int z0 = Mathf.FloorToInt((b.min.z - 0.5f) / 8f);
                int z1 = Mathf.FloorToInt((b.max.z + 0.5f) / 8f);
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        long k = ((long)x << 32) ^ (uint)z;
                        if (!grade.TryGetValue(k, out var lista)) { lista = new List<int>(4); grade[k] = lista; }
                        lista.Add(id);
                    }
            }
            ColetarMuros();
            if (murosVisuais == null) return;
            foreach (var b in murosVisuais)
            {
                if (b.size.y < 1.6f || Mathf.Min(b.size.x, b.size.z) < 1.2f || Mathf.Max(b.size.x, b.size.z) > 36f) continue;
                int id = predios.Count;
                predios.Add(b);
                int x0 = Mathf.FloorToInt((b.min.x - 0.5f) / 8f);
                int x1 = Mathf.FloorToInt((b.max.x + 0.5f) / 8f);
                int z0 = Mathf.FloorToInt((b.min.z - 0.5f) / 8f);
                int z1 = Mathf.FloorToInt((b.max.z + 0.5f) / 8f);
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        long k = ((long)x << 32) ^ (uint)z;
                        if (!grade.TryGetValue(k, out var lista)) { lista = new List<int>(4); grade[k] = lista; }
                        lista.Add(id);
                    }
            }
        }

        static bool NomeChao(string nome)
        {
            return nome.StartsWith("asfalto") || nome.StartsWith("calcada") || nome.StartsWith("terra") || nome.Contains("Cuboid_0");
        }

        static bool DentroDePredio(float x, float y, float z, List<Bounds> predios, Dictionary<long, List<int>> grade, out float chao)
        {
            chao = 0f;
            long k = ((long)Mathf.FloorToInt(x / 8f) << 32) ^ (uint)Mathf.FloorToInt(z / 8f);
            if (!grade.TryGetValue(k, out var lista)) return false;
            const float m = 0.4f;
            for (int i = 0; i < lista.Count; i++)
            {
                var b = predios[lista[i]];
                if (x <= b.min.x - m || x >= b.max.x + m || z <= b.min.z - m || z >= b.max.z + m) continue;
                if (y <= b.min.y - 0.05f || y >= b.max.y - 0.3f) continue;
                chao = b.min.y;
                return true;
            }
            return false;
        }

        static long Chave(float x, float z, float cel)
        {
            return ((long)Mathf.FloorToInt(x / cel) << 32) ^ (uint)Mathf.FloorToInt(z / cel);
        }

        // ------------------------------------------------ vasos
        static int PlantasNoVaso()
        {
            var raiz = GameObject.Find("Vasos");
            if (raiz == null) return 0;
            int n = 0;
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
            {
                string nm = t.name.ToLowerInvariant();
                bool folha = nm.Contains("folha") || nm.Contains("palmeira");
                if (t.name != "planta" && !folha) continue;
                if (folha)
                {
                    bool sobPlanta = false;
                    for (var p = t.parent; p != null && p != raiz.transform; p = p.parent)
                        if (p.name == "planta") { sobPlanta = true; break; }
                    if (sobPlanta) continue;
                }
                Renderer rend = null;
                Transform folhaTr = t;
                float maiorFolha = -1f;
                foreach (var candidato in t.GetComponentsInChildren<Renderer>(true))
                {
                    float tam = candidato.bounds.size.sqrMagnitude;
                    if (tam <= maiorFolha) continue;
                    maiorFolha = tam;
                    rend = candidato;
                    folhaTr = candidato.transform;
                }
                if (rend == null) continue;
                var mf = folhaTr.GetComponent<MeshFilter>();
                EndireitarMalha(folhaTr, mf);
                if (!AcharVaso(folhaTr, rend, out var centro, out float bocaR, out float bocaY))
                {
                    n++;
                    continue;
                }
                var b = CaixaDaMalha(folhaTr, mf, rend);
                float h = Mathf.Max(0.05f, b.size.y);
                const float alturaAlvo = 0.75f;
                float f = alturaAlvo / h;
                float diam = Mathf.Max(b.size.x, b.size.z) * f;
                float limite = Mathf.Max(0.55f, bocaR * 3.2f);
                if (diam > limite) f *= limite / diam;
                if (h * f < 0.48f) f = 0.48f / h;
                folhaTr.localScale *= f;
                SentarPlanta(folhaTr, mf, rend, centro, bocaY);
                // Encostar na fachada não é folha dentro do muro. Só gira se o miolo da planta está na parede.
                if (CentroNoMuro(CaixaDaMalha(folhaTr, mf, rend), bocaY))
                {
                    var rot0 = folhaTr.rotation;
                    int menos = int.MaxValue;
                    float yaw = 0f;
                    for (int a = 0; a < 8; a++)
                    {
                        folhaTr.rotation = rot0 * Quaternion.Euler(0f, a * 45f, 0f);
                        SentarPlanta(folhaTr, mf, rend, centro, bocaY);
                        int hits = ContarParede(CaixaDaMalha(folhaTr, mf, rend), bocaY);
                        if (hits < menos) { menos = hits; yaw = a * 45f; }
                        if (hits == 0) break;
                    }
                    folhaTr.rotation = rot0 * Quaternion.Euler(0f, yaw, 0f);
                    SentarPlanta(folhaTr, mf, rend, centro, bocaY);
                }
                if (plantasSentadasLog < 8)
                {
                    plantasSentadasLog++;
                    b = CaixaDaMalha(folhaTr, mf, rend);
                    Debug.Log($"Planta sentada {folhaTr.name} h={b.size.y:0.00} diam={Mathf.Max(b.size.x, b.size.z):0.00}");
                }
                n++;
            }
            return n;
        }

        static int plantasDeitadasLog;
        static int plantasSentadasLog;

        /// <summary>O miolo da folha, acima da boca, está dentro de um muro. Encostar na fachada não conta.</summary>
        static bool CentroNoMuro(Bounds b, float boca)
        {
            ColetarMuros();
            if (gradeMuros == null) return false;
            var c = new Vector3(b.center.x, boca + 0.2f, b.center.z);
            const float cel = 4f;
            long k = ((long)Mathf.FloorToInt(c.x / cel) << 32) ^ (uint)Mathf.FloorToInt(c.z / cel);
            if (!gradeMuros.TryGetValue(k, out var lista)) return false;
            for (int i = 0; i < lista.Count; i++)
            {
                var w = murosVisuais[lista[i]];
                if (c.y <= w.min.y + 0.05f || c.y >= w.max.y - 0.05f) continue;
                if (c.x <= w.min.x + 0.1f || c.x >= w.max.x - 0.1f) continue;
                if (c.z <= w.min.z + 0.1f || c.z >= w.max.z - 0.1f) continue;
                return true;
            }
            return false;
        }

        /// <summary>O vaso tem de estar ao lado da folha. Um pai distante (dezenas de metros) não serve de pivô.</summary>
        static bool AcharVaso(Transform folhaTr, Renderer folha, out Vector3 centro, out float bocaR, out float bocaY)
        {
            centro = folha.bounds.center;
            bocaR = 0.2f;
            bocaY = folha.bounds.min.y;
            Transform raiz = folhaTr;
            while (raiz.parent != null && raiz.parent.name != "Vasos") raiz = raiz.parent;
            Renderer melhor = null;
            float melhorD = 2.2f;
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
            {
                if (r == folha) continue;
                if (!r.name.ToLowerInvariant().Contains("vaso")) continue;
                var d = r.bounds.center - folha.bounds.center;
                d.y = 0f;
                float h = d.magnitude;
                if (h >= melhorD) continue;
                melhorD = h;
                melhor = r;
            }
            if (melhor == null) return false;
            bocaR = Mathf.Clamp(Mathf.Min(melhor.bounds.size.x, melhor.bounds.size.z) * 0.42f, 0.14f, 0.36f);
            bocaY = melhor.bounds.max.y - 0.02f;
            centro = melhor.bounds.center;
            return true;
        }

        /// <summary>A malha da folhagem vem deitada. O eixo mais longo sobe, com a ponta baixa virada para o vaso.</summary>
        static void EndireitarMalha(Transform t, MeshFilter mf)
        {
            if (mf == null || mf.sharedMesh == null) return;
            var e = mf.sharedMesh.bounds.extents;
            int eixo = 1;
            float maior = e.y;
            if (e.x > maior) { maior = e.x; eixo = 0; }
            if (e.z > maior) { maior = e.z; eixo = 2; }
            var local = eixo == 0 ? Vector3.right : eixo == 2 ? Vector3.forward : Vector3.up;
            var mundo = t.TransformDirection(local);
            if (mundo.y < 0f) mundo = -mundo;
            if (mundo.sqrMagnitude < 1e-8f) return;
            if (eixo == 1 && mundo.y > 0.9f) return;
            if (plantasDeitadasLog < 8)
            {
                plantasDeitadasLog++;
                Debug.Log($"Planta deitada {t.name} eixo={eixo} y={mundo.y:0.00}");
            }
            t.rotation = Quaternion.FromToRotation(mundo.normalized, Vector3.up) * t.rotation;
        }

        static float NotaEmPe(Bounds b)
        {
            float horiz = Mathf.Max(b.size.x, b.size.z);
            return horiz < 1e-4f ? 0f : b.size.y / horiz;
        }

        /// <summary>Caixa no mundo a partir da malha local. O bounds do renderer atrasa um quadro depois do giro.</summary>
        static Bounds CaixaDaMalha(Transform t, MeshFilter mf, Renderer rend)
        {
            if (mf != null && mf.sharedMesh != null)
            {
                var lb = mf.sharedMesh.bounds;
                var c = lb.center;
                var e = lb.extents;
                var b = new Bounds(t.TransformPoint(c), Vector3.zero);
                for (int ix = -1; ix <= 1; ix += 2)
                    for (int iy = -1; iy <= 1; iy += 2)
                        for (int iz = -1; iz <= 1; iz += 2)
                            b.Encapsulate(t.TransformPoint(c + Vector3.Scale(e, new Vector3(ix, iy, iz))));
                return b;
            }
            return rend.bounds;
        }

        static void SentarPlanta(Transform t, MeshFilter mf, Renderer rend, Vector3 centro, float bocaY)
        {
            var b = CaixaDaMalha(t, mf, rend);
            t.position += new Vector3(centro.x - b.center.x, bocaY - b.min.y, centro.z - b.center.z);
        }

        /// <summary>A folha atravessa muro ou mureta (também a malha só de câmera). O piso embaixo da boca não conta.</summary>
        static bool PlantaNaParede(Bounds b, float boca) => ContarParede(b, boca) > 0;

        static int ContarParede(Bounds b, float boca)
        {
            ColetarMuros();
            if (murosVisuais == null || murosVisuais.Count == 0) return 0;
            var qmin = new Vector3(b.min.x + b.size.x * 0.12f, boca + 0.05f, b.min.z + b.size.z * 0.12f);
            var qmax = new Vector3(b.max.x - b.size.x * 0.12f, Mathf.Max(boca + 0.12f, b.max.y - 0.02f), b.max.z - b.size.z * 0.12f);
            if (qmax.x <= qmin.x || qmax.z <= qmin.z || qmax.y <= qmin.y) return 0;
            const float cel = 4f;
            int x0 = Mathf.FloorToInt(qmin.x / cel);
            int x1 = Mathf.FloorToInt(qmax.x / cel);
            int z0 = Mathf.FloorToInt(qmin.z / cel);
            int z1 = Mathf.FloorToInt(qmax.z / cel);
            int n = 0;
            var vistos = new HashSet<int>();
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    long k = ((long)x << 32) ^ (uint)z;
                    if (!gradeMuros.TryGetValue(k, out var lista)) continue;
                    for (int i = 0; i < lista.Count; i++)
                    {
                        int id = lista[i];
                        if (!vistos.Add(id)) continue;
                        var w = murosVisuais[id];
                        if (w.max.y < boca + 0.08f) continue;
                        float ix = Mathf.Min(qmax.x, w.max.x) - Mathf.Max(qmin.x, w.min.x);
                        float iy = Mathf.Min(qmax.y, w.max.y) - Mathf.Max(qmin.y, w.min.y);
                        float iz = Mathf.Min(qmax.z, w.max.z) - Mathf.Max(qmin.z, w.min.z);
                        if (ix < 0.04f || iy < 0.04f || iz < 0.04f) continue;
                        n++;
                        if (n > 8) return n;
                    }
                }
            return n;
        }

        static List<Bounds> murosVisuais;
        static Dictionary<long, List<int>> gradeMuros;

        static void ColetarMuros()
        {
            if (murosVisuais != null) return;
            murosVisuais = new List<Bounds>(1024);
            gradeMuros = new Dictionary<long, List<int>>(2048);
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (SobVasos(r.transform) || SobGrama(r.transform)) continue;
                string nome = r.name.ToLowerInvariant();
                if (nome.Contains("planta") || nome.Contains("vaso") || nome.Contains("folha") || nome.Contains("terra")
                    || nome.Contains("grama") || nome.Contains("pipa") || nome.Contains("avatar") || nome.Contains("capa")) continue;
                var b = r.bounds;
                if (b.size.y < 0.45f || b.size.y > 45f) continue;
                if (Mathf.Max(b.size.x, b.size.z) > 28f && b.size.y < 3.2f) continue;
                int id = murosVisuais.Count;
                murosVisuais.Add(b);
                const float cel = 4f;
                int x0 = Mathf.FloorToInt(b.min.x / cel);
                int x1 = Mathf.FloorToInt(b.max.x / cel);
                int z0 = Mathf.FloorToInt(b.min.z / cel);
                int z1 = Mathf.FloorToInt(b.max.z / cel);
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        long k = ((long)x << 32) ^ (uint)z;
                        if (!gradeMuros.TryGetValue(k, out var lista)) { lista = new List<int>(4); gradeMuros[k] = lista; }
                        lista.Add(id);
                    }
            }
            Debug.Log("RevisaoVisual muros=" + murosVisuais.Count);
        }

        static bool SobVasos(Transform t)
        {
            for (var p = t; p != null; p = p.parent)
                if (p.name == "Vasos") return true;
            return false;
        }

        static bool PertoDeMuro(float x, float y, float z, float margem)
        {
            ColetarMuros();
            if (gradeMuros == null) return false;
            const float cel = 4f;
            int cx = Mathf.FloorToInt(x / cel);
            int cz = Mathf.FloorToInt(z / cel);
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    long k = ((long)(cx + dx) << 32) ^ (uint)(cz + dz);
                    if (!gradeMuros.TryGetValue(k, out var lista)) continue;
                    for (int i = 0; i < lista.Count; i++)
                    {
                        var b = murosVisuais[lista[i]];
                        if (b.size.y < 0.8f) continue;
                        if (y < b.min.y - 0.2f || y > b.max.y + 0.2f) continue;
                        if (x < b.min.x - margem || x > b.max.x + margem || z < b.min.z - margem || z > b.max.z + margem) continue;
                        return true;
                    }
                }
            return false;
        }

        /// <summary>
        /// A escadaria da praça zunia: o normal triplanar, visto de raspão, vira
        /// listra, e o piso cola na alvenaria. Tira o relevo, aumenta a repetição
        /// e separa o piso 12 mm. Sem segunda malha por cima.
        /// </summary>
        static int TexturaDasEscadas()
        {
            var velho = GameObject.Find("DegrausPedra");
            if (velho != null) Object.Destroy(velho);
            int n = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (r == null) continue;
                bool escada = false;
                for (var p = r.transform; p != null; p = p.parent)
                {
                    // As laterais usam outro material. Não entram nesta correção.
                    if (p.name == "EscadasLaterais" || p.name.StartsWith("EscadaLateral_")) break;
                    if (p.name.StartsWith("Escada") || p.name.Contains("escada")) { escada = true; break; }
                }
                if (!escada) continue;
                var m = r.sharedMaterial;
                if (m != null && m.HasProperty("_EscalaNormal"))
                {
                    var inst = new Material(m);
                    inst.SetFloat("_EscalaNormal", 0f);
                    if (inst.HasProperty("_Potencia")) inst.SetFloat("_Potencia", 48f);
                    if (m.HasProperty("_Metros"))
                    {
                        float metros = m.GetFloat("_Metros");
                        if (metros < 2.4f) inst.SetFloat("_Metros", 2.8f);
                    }
                    var albedo = inst.HasProperty("_MapaCor") ? inst.GetTexture("_MapaCor") : null;
                    if (albedo != null) albedo.anisoLevel = 8;
                    r.sharedMaterial = inst;
                    n++;
                }
                if (r.name == "piso")
                {
                    var lp = r.transform.localPosition;
                    lp.y += 0.012f;
                    r.transform.localPosition = lp;
                }
            }
            return n;
        }

        /// <summary>Some com o lance curto. Fica o da lateral dos prédios altos (mais de 4 m de subida).</summary>
        static int SoEscadasAltas()
        {
            var raiz = GameObject.Find("EscadasLaje");
            if (raiz == null) return 0;
            var itens = new List<Transform>();
            var alturas = new List<float>();
            foreach (Transform c in raiz.transform)
            {
                var rs = c.GetComponentsInChildren<Renderer>(true);
                float h = 0f;
                if (rs.Length > 0)
                {
                    var b = rs[0].bounds;
                    for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                    h = b.size.y;
                }
                itens.Add(c);
                alturas.Add(h);
            }
            var ordem = new List<int>();
            for (int i = 0; i < itens.Count; i++) ordem.Add(i);
            ordem.Sort((a, b) => alturas[b].CompareTo(alturas[a]));
            int ficou = 0;
            for (int n = 0; n < ordem.Count; n++)
            {
                int i = ordem[n];
                bool fica = n < 3 && alturas[i] >= 4f;
                itens[i].gameObject.SetActive(fica);
                if (fica) ficou++;
                Debug.Log($"EscadaLaje {itens[i].name} h={alturas[i]:0.00} {(fica ? "fica" : "sai")}");
            }
            Debug.Log($"EscadasLaje altas={ficou} baixas={itens.Count - ficou}");
            return ficou;
        }

        /// <summary>O campo e a grama usam a mesma projeção. No plano, uma projeção de lado vira mancha.</summary>
        static int CampoSemListra()
        {
            int n = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (r == null) continue;
                bool chao = false;
                for (var p = r.transform; p != null; p = p.parent)
                {
                    string nome = p.name.ToLowerInvariant();
                    if (nome.Contains("campo") || nome.Contains("campinho") || nome.Contains("futebol") || nome.Contains("quadra"))
                    { chao = true; break; }
                }
                if (!chao) continue;
                var m = r.sharedMaterial;
                if (m == null || !m.HasProperty("_Potencia")) continue;
                var inst = new Material(m);
                inst.SetFloat("_Potencia", 40f);
                if (inst.HasProperty("_EscalaNormal")) inst.SetFloat("_EscalaNormal", 0f);
                r.sharedMaterial = inst;
                n++;
            }
            return n;
        }

        /// <summary>
        /// O miolo do campinho é paralelepípedo com a linha do círculo em cima.
        /// Um gramado opaco, do tamanho do campo, cobre essa faixa.
        /// </summary>
        static int CampoLimpo()
        {
            const float x0 = 22.15f, x1 = 51.85f, z0 = -7.75f, z1 = 23.75f;
            float y = 3.12f;
            var origem = new Vector3((x0 + x1) * 0.5f, 14f, (z0 + z1) * 0.5f);
            if (Physics.Raycast(origem, Vector3.down, out var hit, 24f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                y = hit.point.y + 0.07f;
            int escondidos = EsconderPisoDoCampo(x0, x1, z0, z1, y);
            float hx = (x1 - x0) * 0.5f;
            float hz = (z1 - z0) * 0.5f;
            var mesh = new Mesh { name = "CampoLimpo" };
            mesh.vertices = new[]
            {
                new Vector3(-hx, 0f, -hz), new Vector3(-hx, 0f, hz),
                new Vector3(hx, 0f, hz), new Vector3(hx, 0f, -hz),
            };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(shader != null ? shader : Shader.Find("Standard"));
            var texCampo = TexturaCampo(1024);
            mat.SetTexture("_BaseMap", texCampo);
            mat.SetTexture("_MainTex", texCampo);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_Color", Color.white);
            mat.SetFloat("_Smoothness", 0.12f);
            var go = new GameObject("CampoLimpo");
            go.transform.position = new Vector3(origem.x, y, origem.z);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = true;
            Debug.Log($"CampoLimpo y={y:0.00} esconde={escondidos}");
            return 1;
        }

        /// <summary>Piso do campinho que ainda aparece por cima do gramado novo. Não apaga rua nem prédio.</summary>
        static int EsconderPisoDoCampo(float x0, float x1, float z0, float z1, float y)
        {
            int n = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (r == null || !r.enabled || r.gameObject.name == "CampoLimpo") continue;
                var b = r.bounds;
                if (b.size.y > 0.9f) continue;
                float ox = Mathf.Min(b.max.x, x1) - Mathf.Max(b.min.x, x0);
                float oz = Mathf.Min(b.max.z, z1) - Mathf.Max(b.min.z, z0);
                if (ox <= 0.5f || oz <= 0.5f) continue;
                float area = Mathf.Max(0.01f, b.size.x * b.size.z);
                if (ox * oz / area < 0.62f) continue;
                float largo = Mathf.Max(b.size.x, b.size.z);
                if (largo < 3f || largo > 42f) continue;
                if (b.max.y < y - 1.2f || b.min.y > y + 0.35f) continue;
                r.enabled = false;
                n++;
                if (n <= 16) Debug.Log($"Campo esconde {r.name} {b.size.x:0.0}x{b.size.y:0.0}x{b.size.z:0.0}");
            }
            return n;
        }

        static Texture2D TexturaCampo(int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "campo_limpo" };
            var pix = new Color[n * n];
            var a = new Color(0.17f, 0.43f, 0.15f);
            var b = new Color(0.14f, 0.37f, 0.13f);
            var branco = new Color(0.92f, 0.92f, 0.88f);
            for (int y = 0; y < n; y++)
            {
                bool faixa = (y * 12 / n) % 2 == 0;
                for (int x = 0; x < n; x++) pix[y * n + x] = faixa ? a : b;
            }
            int m = Mathf.Max(3, n / 160);
            void H(int y, int x0, int x1)
            {
                for (int yy = y - m; yy <= y + m; yy++)
                    for (int x = x0; x <= x1; x++)
                        if (x >= 0 && yy >= 0 && x < n && yy < n) pix[yy * n + x] = branco;
            }
            void V(int x, int y0, int y1)
            {
                for (int xx = x - m; xx <= x + m; xx++)
                    for (int y = y0; y <= y1; y++)
                        if (xx >= 0 && y >= 0 && xx < n && y < n) pix[y * n + xx] = branco;
            }
            int e = n / 18;
            H(e, e, n - e); H(n - e, e, n - e); V(e, e, n - e); V(n - e, e, n - e);
            H(n / 2, e, n - e);
            int r = n / 9;
            int r2 = r * r;
            int anel = (r - m) * (r - m);
            for (int y = n / 2 - r - m; y <= n / 2 + r + m; y++)
                for (int x = n / 2 - r - m; x <= n / 2 + r + m; x++)
                {
                    if (x < 0 || y < 0 || x >= n || y >= n) continue;
                    int d = (x - n / 2) * (x - n / 2) + (y - n / 2) * (y - n / 2);
                    if (d <= r2 && d >= anel) pix[y * n + x] = branco;
                }
            int bx0 = n / 2 - n / 5, bx1 = n / 2 + n / 5;
            H(e + n / 7, bx0, bx1); V(bx0, e, e + n / 7); V(bx1, e, e + n / 7);
            H(n - e - n / 7, bx0, bx1); V(bx0, n - e - n / 7, n - e); V(bx1, n - e - n / 7, n - e);
            tex.SetPixels(pix);
            tex.Apply(false, true);
            return tex;
        }

        // ------------------------------------------------ degraus sobre a rampa
        static int DegrausDePedra()
        {
            var todas = Escadas.Todas;
            if (todas == null || todas.Length == 0) return 0;
            var verts = new List<Vector3>(todas.Length * 16 * 24);
            var uvs = new List<Vector2>(verts.Capacity);
            var tris = new List<int>(verts.Capacity / 2);
            int degraus = 0;
            foreach (var e in todas)
            {
                if (e == null || e.degraus < 2 || e.piso < 0.05f || e.espelho < 0.05f) continue;
                var eixo = e.Dir;
                if (eixo.sqrMagnitude < 0.5f) continue;
                eixo.Normalize();
                var lado = new Vector3(-e.dz, 0f, e.dx);
                float meia = Mathf.Max(0.4f, e.meia);
                for (int i = 0; i < e.degraus; i++)
                {
                    float s = e.sIni + (i + 0.5f) * e.piso;
                    float topo = e.baseY + (i + 1f) * e.espelho + 0.018f;
                    var centro = e.Ponto(s, 0f, topo - e.espelho * 0.5f);
                    Caixa(verts, uvs, tris, centro, eixo, Vector3.up, lado, new Vector3(e.piso * 0.5f, e.espelho * 0.5f, meia));
                    degraus++;
                }
            }
            if (degraus == 0) return 0;
            var mesh = Malha("DegrausPedra", verts, uvs, tris);
            var go = new GameObject("DegrausPedra");
            go.layer = Tri.CamadaSoCamera;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = MaterialPedra();
            r.shadowCastingMode = ShadowCastingMode.Off;   // T04 (26/11)
            r.receiveShadows = true;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return degraus;
        }

        // ------------------------------------------------ escadas até a laje
        static int EscadasLaterais()
        {
            var telhados = AgruparTelhados();
            // Altura do volume, não a cota do mundo: um muro no morro não é um prédio alto.
            telhados.Sort((a, b) => b.size.y.CompareTo(a.size.y));
            // Só as torres de verdade: pelo menos 9 m e perto da mais alta. Muro e platô nem entram na lista.
            float corte = telhados.Count == 0 ? 99f : Mathf.Max(9f, telhados[0].size.y * 0.75f);
            Debug.Log("RevisaoVisual torres=" + telhados.Count + " topo=" + (telhados.Count == 0 ? 0f : telhados[0].size.y).ToString("0.0") + " corte=" + corte.ToString("0.0"));
            var existentes = GameObject.Find("EscadasPredios");
            var raiz = new GameObject("EscadasLaterais");
            int criadas = 0;
            for (int i = 0; i < telhados.Count && criadas < 3; i++)
            {
                var t = telhados[i];
                if (t.size.y < corte || t.size.y < 9f) continue;
                if (Mathf.Min(t.size.x, t.size.z) < 4f || Mathf.Max(t.size.x, t.size.z) > 16f) continue;
                bool longoX = t.size.x >= t.size.z;
                var lateral = longoX ? Vector3.right : Vector3.forward;
                Vector3 melhorLado = lateral;
                float melhorBase = 0f, melhorMeia = 0f, melhorComp = 0f;
                float melhorNota = float.PositiveInfinity;
                foreach (float sinal in new[] { -1f, 1f })
                {
                    var lado = lateral * sinal;
                    float meiaLateral = (Mathf.Abs(lado.x) * t.size.x + Mathf.Abs(lado.z) * t.size.z) * 0.5f;
                    var eixo = Vector3.Cross(Vector3.up, lado);
                    float meiaComp = (Mathf.Abs(eixo.x) * t.size.x + Mathf.Abs(eixo.z) * t.size.z) * 0.5f;
                    if (meiaComp < 2.2f || meiaLateral < 1.6f) continue;
                    var fora = new Vector3(t.center.x, t.max.y + 2f, t.center.z) + lado * (meiaLateral + 0.95f);
                    float baseY = 0f;
                    if (Physics.Raycast(fora, Vector3.down, out var chao, t.max.y + 8f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                        baseY = chao.point.y;
                    if (t.max.y - baseY < 2.1f) continue;
                    var probe = fora; probe.y = baseY + 1.2f;
                    // Vizinho alto na frente da face: a escada nasceria dentro dele. Poste, carro e beiral não vetam.
                    bool bloqueada = false;
                    if (Physics.Raycast(probe, lado, out var vizinho, 2.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                    {
                        var hb = vizinho.collider.bounds;
                        bloqueada = hb.size.y > 2.5f && Mathf.Min(hb.size.x, hb.size.z) > 1.5f;
                    }
                    bool porta = PortaNaFace(t, lado, meiaLateral, baseY);
                    var pe = new Vector3(t.center.x, baseY, t.center.z) + lado * (meiaLateral + 0.8f);
                    if (EscadaPerto(existentes != null ? existentes.transform : null, pe) || EscadaPerto(raiz.transform, pe)) continue;
                    float nota = (porta ? 1000f : 0f) + (bloqueada ? 800f : 0f) + Mathf.Max(0f, baseY);
                    if (nota < melhorNota)
                    {
                        melhorNota = nota;
                        melhorLado = lado;
                        melhorBase = baseY;
                        melhorMeia = meiaLateral;
                        melhorComp = meiaComp;
                    }
                }
                if (melhorNota >= 800f) continue;
                if (ConstruirEscadaLateral(raiz.transform, t, melhorLado, melhorBase, melhorMeia, melhorComp, criadas))
                    criadas++;
            }
            if (criadas == 0) Object.Destroy(raiz);
            return criadas;
        }

        static bool EscadaPerto(Transform raizEscadas, Vector3 ponto)
        {
            if (raizEscadas == null) return false;
            for (int i = 0; i < raizEscadas.childCount; i++)
            {
                var p = raizEscadas.GetChild(i).position;
                var d = p - ponto; d.y = 0f;
                if (d.sqrMagnitude < 16f) return true;
            }
            return false;
        }

        /// <summary>Abertura no rés-do-chão. Janela não conta: o raio passa no peito, onde a parede da janela continua.</summary>
        static bool PortaNaFace(Bounds t, Vector3 lado, float meiaLateral, float baseY)
        {
            var eixo = Vector3.Cross(Vector3.up, lado).normalized;
            var face = new Vector3(t.center.x, 0f, t.center.z) + lado * (meiaLateral + 0.08f);
            int livres = 0;
            foreach (float x in new[] { -0.28f, 0f, 0.28f })
            {
                var origem = face + eixo * x + Vector3.up * (baseY + 0.55f) + lado * 0.3f;
                if (!Physics.Raycast(origem, -lado, 0.75f, Tri.MascaraCamera, QueryTriggerInteraction.Ignore))
                    livres++;
            }
            return livres >= 2;
        }

        struct Lance
        {
            public Vector3 inicio, dir;
            public float comp, y0, sobe, piso, espelho;
            public int n;
        }

        /// <summary>
        /// Alvenaria encostada na face curta: degrau maciço, no máximo três lances
        /// lado a lado (o seguinte cola no anterior, não flutua). A cápsula sobe uma
        /// rampa sob o degrau; o pé apoia na malha visível.
        /// </summary>
        static bool ConstruirEscadaLateral(Transform pai, Bounds telhado, Vector3 lado, float baseY, float meiaLateral, float meiaComp, int indice)
        {
            float altura = telhado.max.y - baseY;
            if (altura < 8f || altura > 26f) return false;
            lado.y = 0f;
            if (lado.sqrMagnitude < 0.5f) return false;
            lado.Normalize();
            var eixo = Vector3.Cross(Vector3.up, lado).normalized;
            const float largura = 0.88f;
            const float espMax = 0.17f;
            float face = meiaComp * 2f - 0.7f;
            if (face < 2.6f) return false;
            int degraus = Mathf.Max(4, Mathf.CeilToInt(altura / espMax));
            float espelho = altura / degraus;
            float piso = 0.28f;
            int porVoo = Mathf.FloorToInt(face / piso);
            int voos = Mathf.CeilToInt(degraus / (float)Mathf.Max(1, porVoo));
            while (voos > 3 && piso > 0.18f)
            {
                piso -= 0.015f;
                porVoo = Mathf.FloorToInt(face / piso);
                voos = Mathf.CeilToInt(degraus / (float)Mathf.Max(1, porVoo));
            }
            // Dois ou três lances colados na parede. Mais que isso vira escada solta no meio da rua.
            if (porVoo < 4 || voos > 3) return false;

            var verts = new List<Vector3>(voos * porVoo * 24);
            var uvs = new List<Vector2>(verts.Capacity);
            var tris = new List<int>(verts.Capacity);
            var lances = new List<Lance>(voos);
            var patamares = new List<Vector4>(voos);
            var centro = new Vector3(telhado.center.x, 0f, telhado.center.z);
            float y = baseY;
            int feitos = 0;
            int direcao = 1;
            for (int voo = 0; voo < voos; voo++)
            {
                int n = voo == voos - 1 ? degraus - feitos : Mathf.Min(porVoo, degraus - feitos);
                if (n < 3) return false;
                float comp = n * piso;
                float sobe = n * espelho;
                if (comp > face) return false;
                float afast = meiaLateral + 0.07f + largura * 0.5f + voo * (largura + 0.05f);
                var inicio = centro + lado * afast + eixo * (-direcao * comp * 0.5f);
                inicio.y = y;
                for (int d = 0; d < n; d++)
                {
                    float yTopo = y + (d + 1f) * espelho;
                    var passo = inicio + eixo * ((d + 0.5f) * piso * direcao);
                    passo.y = yTopo - espelho * 0.5f;
                    Caixa(verts, uvs, tris, passo, eixo, Vector3.up, lado, new Vector3(piso * 0.48f, espelho * 0.5f, largura * 0.5f));
                }
                var peCorrimao = inicio + lado * (largura * 0.46f);
                peCorrimao.y = y + 0.9f;
                var topoCorrimao = inicio + eixo * (direcao * comp) + lado * (largura * 0.46f);
                topoCorrimao.y = y + sobe + 0.9f;
                Viga(verts, uvs, tris, peCorrimao, topoCorrimao, 0.022f);
                lances.Add(new Lance { inicio = inicio, dir = eixo * direcao, comp = comp, y0 = y, sobe = sobe, piso = piso, espelho = espelho, n = n });
                y += sobe;
                feitos += n;
                if (voo < voos - 1)
                {
                    float afast2 = meiaLateral + 0.07f + largura * 0.5f + (voo + 1) * (largura + 0.05f);
                    var fim = inicio + eixo * (direcao * comp);
                    var meio = centro + lado * ((afast + afast2) * 0.5f);
                    meio += eixo * Vector3.Dot(fim - centro, eixo);
                    meio.y = y - espelho * 0.5f;
                    float prof = Mathf.Abs(afast2 - afast) + largura;
                    Caixa(verts, uvs, tris, meio, eixo, Vector3.up, lado, new Vector3(0.4f, espelho * 0.5f, prof * 0.5f));
                    patamares.Add(new Vector4(meio.x, meio.y, meio.z, prof));
                }
                direcao = -direcao;
            }
            if (lances.Count == 0) return false;

            var origem = lances[0].inicio;
            origem.y = baseY;
            for (int i = 0; i < verts.Count; i++) verts[i] -= origem;
            var mesh = Malha("EscadaLateral_" + indice.ToString("000"), verts, uvs, tris);
            var go = new GameObject("EscadaLateral_" + indice.ToString("000"));
            go.transform.SetParent(pai, false);
            go.transform.position = origem;

            var vis = new GameObject("visivel");
            vis.layer = Tri.CamadaSoCamera;
            vis.transform.SetParent(go.transform, false);
            vis.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rend = vis.AddComponent<MeshRenderer>();
            rend.sharedMaterial = MaterialPedra();
            rend.shadowCastingMode = ShadowCastingMode.Off;   // T04 (26/11)
            rend.receiveShadows = true;
            vis.AddComponent<MeshCollider>().sharedMesh = mesh;

            for (int i = 0; i < lances.Count; i++)
            {
                var lp = lances[i];
                var sobeDir = (lp.dir * lp.comp + Vector3.up * lp.sobe).normalized;
                var meio = lp.inicio + lp.dir * (lp.comp * 0.5f) + Vector3.up * (lp.sobe * 0.5f);
                var rampa = new GameObject("rampa");
                rampa.transform.SetPositionAndRotation(meio, Quaternion.LookRotation(sobeDir, Vector3.up));
                rampa.transform.SetParent(go.transform, true);
                var box = rampa.AddComponent<BoxCollider>();
                float diag = Mathf.Sqrt(lp.comp * lp.comp + lp.sobe * lp.sobe);
                box.size = new Vector3(largura * 0.9f, 0.06f, diag);
                box.center = new Vector3(0f, -0.03f, 0f);
                Escadas.Registrar(new EscadaDef
                {
                    id = 9000 + indice * 4 + i,
                    ox = lp.inicio.x,
                    oz = lp.inicio.z,
                    dx = lp.dir.x,
                    dz = lp.dir.z,
                    meia = largura * 0.42f,
                    baseY = lp.y0,
                    sIni = 0f,
                    sFim = lp.comp,
                    espelho = lp.espelho,
                    piso = lp.piso,
                    degraus = lp.n,
                });
            }
            foreach (var pt in patamares)
            {
                var pat = new GameObject("patamar");
                var c = new Vector3(pt.x, pt.y, pt.z);
                pat.transform.SetPositionAndRotation(c, Quaternion.LookRotation(lado, Vector3.up));
                pat.transform.SetParent(go.transform, true);
                var bc = pat.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.8f, Mathf.Max(0.08f, espelho), pt.w);
            }
            return true;
        }

        static List<Bounds> AgruparTelhados()
        {
            var brutos = new List<Bounds>(256);
            foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (c == null || c.isTrigger) continue;
                int layer = c.gameObject.layer;
                if (layer == Tri.CamadaJogador || layer == Tri.CamadaMoradores || layer == Tri.CamadaPipa || layer == Tri.CamadaSoCamera) continue;
                if (SobGrama(c.transform) || NomeChao(c.name)) continue;
                string n = c.name.ToLowerInvariant();
                if (n.Contains("escada") || n.Contains("carro") || n.Contains("vaso") || n.Contains("planta")
                    || n.Contains("pipa") || n.Contains("grade") || n.Contains("corrimao") || n.Contains("poste")) continue;
                var b = c.bounds;
                // Laje de andar ou bloco do prédio. Muro baixo e meio-fio ficam de fora.
                if (b.size.y < 0.7f || b.max.y < 2.2f || b.max.y > 48f) continue;
                if (Mathf.Max(b.size.x, b.size.z) > 20f || Mathf.Min(b.size.x, b.size.z) < 2.2f) continue;
                brutos.Add(b);
            }
            var usado = new bool[brutos.Count];
            var saida = new List<Bounds>();
            for (int i = 0; i < brutos.Count; i++)
            {
                if (usado[i]) continue;
                var b = brutos[i];
                float maiorMembro = Mathf.Max(b.size.x, b.size.z);
                usado[i] = true;
                bool cresceu = true;
                while (cresceu)
                {
                    cresceu = false;
                    for (int j = 0; j < brutos.Count; j++)
                    {
                        if (usado[j]) continue;
                        // Só andares do MESMO prédio: a planta baixa se sobrepõe. Vizinho ao lado não entra.
                        if (!PlantasSobrepostas(b, brutos[j], 0.55f)) continue;
                        float folgaY = Mathf.Max(b.min.y, brutos[j].min.y) - Mathf.Min(b.max.y, brutos[j].max.y);
                        if (folgaY > 2.2f) continue;
                        var juntos = b;
                        juntos.Encapsulate(brutos[j]);
                        if (Mathf.Max(juntos.size.x, juntos.size.z) > Mathf.Max(maiorMembro, Mathf.Max(brutos[j].size.x, brutos[j].size.z)) + 1.2f) continue;
                        if (Mathf.Max(juntos.size.x, juntos.size.z) > 16f) continue;
                        maiorMembro = Mathf.Max(maiorMembro, Mathf.Max(brutos[j].size.x, brutos[j].size.z));
                        b = juntos;
                        usado[j] = true;
                        cresceu = true;
                    }
                }
                float menor = Mathf.Min(b.size.x, b.size.z);
                float maior = Mathf.Max(b.size.x, b.size.z);
                // Torre: nasce no chão e passa de 8 m. Muro, loja e platô não entram.
                if (b.min.y > 2.5f) continue;
                if (menor >= 3.6f && maior <= 16f && b.size.y >= 8f && b.max.y <= 48f)
                    saida.Add(b);
            }
            return saida;
        }

        static bool PlantasSobrepostas(Bounds a, Bounds b, float fracao)
        {
            float x0 = Mathf.Max(a.min.x, b.min.x), x1 = Mathf.Min(a.max.x, b.max.x);
            float z0 = Mathf.Max(a.min.z, b.min.z), z1 = Mathf.Min(a.max.z, b.max.z);
            if (x1 <= x0 || z1 <= z0) return false;
            float inter = (x1 - x0) * (z1 - z0);
            float aa = Mathf.Max(0.01f, a.size.x * a.size.z);
            float bb = Mathf.Max(0.01f, b.size.x * b.size.z);
            return inter >= fracao * Mathf.Min(aa, bb);
        }

        static void Viga(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3 a, Vector3 b, float raio)
        {
            var dir = b - a;
            float comp = dir.magnitude;
            if (comp < 0.05f) return;
            var eixo = dir / comp;
            var lado = Vector3.Cross(eixo, Vector3.up);
            if (lado.sqrMagnitude < 0.001f) lado = Vector3.Cross(eixo, Vector3.right);
            lado.Normalize();
            var cima = Vector3.Cross(lado, eixo).normalized;
            Caixa(v, uv, t, (a + b) * 0.5f, eixo, cima, lado, new Vector3(comp * 0.5f, raio, raio));
        }

        static void Caixa(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3 centro, Vector3 eixoX, Vector3 eixoY, Vector3 eixoZ, Vector3 meia)
        {
            Vector3 P(float x, float y, float z) => centro + eixoX * (x * meia.x) + eixoY * (y * meia.y) + eixoZ * (z * meia.z);
            Quad(v, uv, t, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1));
            Quad(v, uv, t, P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1));
            Quad(v, uv, t, P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1));
            Quad(v, uv, t, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1));
            Quad(v, uv, t, P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1));
            Quad(v, uv, t, P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1));
        }

        static void Quad(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            // Metro no mundo, não 0–1 por face: a borda escura esticada em cada
            // degrau lia como listra e, por cima da escada real, como z-fighting.
            Vector2 UV(Vector3 p) => new Vector2(p.x * 1.6f + p.z * 0.25f, p.y * 1.6f);
            uv.Add(UV(a)); uv.Add(UV(b)); uv.Add(UV(c)); uv.Add(UV(d));
            t.Add(i); t.Add(i + 2); t.Add(i + 1);
            t.Add(i); t.Add(i + 3); t.Add(i + 2);
        }

        static Mesh Malha(string nome, List<Vector3> v, List<Vector2> uv, List<int> t)
        {
            var mesh = new Mesh { name = nome, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Material MaterialPedra()
        {
            if (pedra != null) return pedra;
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "pedra_degrau" };
            var rng = new System.Random(29);
            var pix = new Color[64 * 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float ruido = (float)rng.NextDouble() * 0.05f;
                    var c = new Color(0.62f, 0.56f, 0.47f);
                    c.r = Mathf.Clamp01(c.r - ruido);
                    c.g = Mathf.Clamp01(c.g - ruido);
                    c.b = Mathf.Clamp01(c.b - ruido * 0.6f);
                    pix[y * 64 + x] = c;
                }
            tex.SetPixels(pix);
            tex.Apply(true, false);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            pedra = new Material(shader != null ? shader : Shader.Find("Standard"));
            pedra.name = "PedraDegrau";
            pedra.SetTexture("_BaseMap", tex);
            pedra.SetColor("_BaseColor", Color.white);
            pedra.SetFloat("_Smoothness", 0.16f);
            pedra.SetFloat("_Cull", 0f);
            return pedra;
        }
    }

    /// <summary>
    /// A esclera branca do Genies ocupa o disco do olho. Pinta íris e pupila
    /// do tamanho desse disco. Sem esfera por cima da malha.
    /// </summary>
    public class OlhosSemPonto : MonoBehaviour
    {
        readonly HashSet<int> feitos = new HashSet<int>();
        readonly Dictionary<int, Texture2D> pintadas = new Dictionary<int, Texture2D>();
        float fim;
        float prox;

        void Awake() { fim = Time.unscaledTime + 90f; }

        void LateUpdate()
        {
            if (Time.unscaledTime < prox) return;
            prox = Time.unscaledTime + 0.7f;
            if (Time.unscaledTime > fim) { Destroy(gameObject); return; }
            foreach (var smr in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                if (smr == null || smr.sharedMesh == null) continue;
                int vc = smr.sharedMesh.vertexCount;
                string nome = smr.name.ToLowerInvariant();
                bool talvezOlho = nome.Contains("eye") || nome.Contains("olho") || nome.Contains("iris");
                if (vc < 20) continue;
                if (vc < 400 && !talvezOlho) continue;
                if (!feitos.Add(smr.GetInstanceID())) continue;
                try { Pintar(smr); }
                catch (System.Exception e) { Debug.LogWarning("OlhosSemPonto: " + e.Message); }
            }
        }

        void Pintar(SkinnedMeshRenderer smr)
        {
            var anim = smr.GetComponentInParent<Animator>();
            if (anim == null || !anim.isHuman) return;
            var cabeca = anim.GetBoneTransform(HumanBodyBones.Head);
            if (cabeca == null || smr.sharedMesh.uv == null || smr.sharedMesh.uv.Length == 0) return;
            var mats = smr.sharedMaterials;
            int idx = -1;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string nome = mats[i].name.ToLowerInvariant();
                if (nome.Contains("hair") || nome.Contains("cabelo") || nome.Contains("cloth") || nome.Contains("outfit")) continue;
                if (mats[i].HasProperty("_BaseMap") && mats[i].GetTexture("_BaseMap") != null) { idx = i; break; }
                if (mats[i].HasProperty("_MainTex") && mats[i].GetTexture("_MainTex") != null) { idx = i; break; }
            }
            if (idx < 0) return;
            var mat = mats[idx];
            Texture tex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
            string prop = "_BaseMap";
            if (tex == null) { tex = mat.GetTexture("_MainTex"); prop = "_MainTex"; }
            if (tex == null || tex.width < 8 || tex.height < 8) return;
            if (pintadas.TryGetValue(tex.GetInstanceID(), out var ja))
            {
                var reuso = new Material(mat);
                reuso.SetTexture(prop, ja);
                mats[idx] = reuso;
                smr.sharedMaterials = mats;
                Debug.Log("OlhosSemPonto reuso " + smr.name);
                return;
            }

            var copia = CopiarTextura(tex);
            var baked = new Mesh();
            Vector3[] vs;
            try { smr.BakeMesh(baked, true); vs = baked.vertices; }
            finally { Destroy(baked); }
            var uvs = smr.sharedMesh.uv;
            if (vs == null || uvs.Length != vs.Length)
            {
                Destroy(copia);
                return;
            }
            var mundo = smr.transform.localToWorldMatrix;
            var frente = cabeca.forward; frente.y = 0f;
            if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
            frente.Normalize();
            var direita = Vector3.Cross(Vector3.up, frente);
            var h = cabeca.position;
            Vector2 somaE = Vector2.zero, somaD = Vector2.zero;
            int nE = 0, nD = 0;
            int tw = copia.width, th = copia.height;
            for (int i = 0; i < vs.Length; i++)
            {
                var v = mundo.MultiplyPoint3x4(vs[i]);
                var d = v - h;
                float f = Vector3.Dot(d, frente);
                float lateral = Vector3.Dot(d, direita);
                float u = Vector3.Dot(d, Vector3.up);
                if (f < 0.03f || f > 0.14f || u < 0.01f || u > 0.11f) continue;
                if (Mathf.Abs(lateral) < 0.018f || Mathf.Abs(lateral) > 0.075f) continue;
                int tx = Mathf.Clamp(Mathf.RoundToInt(uvs[i].x * (tw - 1)), 0, tw - 1);
                int ty = Mathf.Clamp(Mathf.RoundToInt(uvs[i].y * (th - 1)), 0, th - 1);
                if (!Branco(copia.GetPixel(tx, ty))) continue;
                if (lateral < 0f) { somaE += uvs[i]; nE++; }
                else { somaD += uvs[i]; nD++; }
            }
            if (nE < 4 && nD < 4)
            {
                Destroy(copia);
                Debug.Log("OlhosSemPonto sem uv " + smr.name);
                return;
            }
            int pixels = 0;
            int raioE = 0, raioD = 0;
            if (nE >= 4) pixels += PintarDisco(copia, somaE / nE, out raioE);
            if (nD >= 4) pixels += PintarDisco(copia, somaD / nD, out raioD);
            if (pixels == 0) { Destroy(copia); Debug.Log("OlhosSemPonto sem miolo " + smr.name); return; }
            copia.Apply(false, false);
            copia.name = tex.name + "_iris";
            pintadas[tex.GetInstanceID()] = copia;
            var inst = new Material(mat);
            inst.SetTexture(prop, copia);
            mats[idx] = inst;
            smr.sharedMaterials = mats;
            Debug.Log($"OlhosSemPonto: {smr.name} pixels={pixels} uvE={nE} uvD={nD} raio={raioE}/{raioD}");
        }

        /// <summary>Mede o disco branco a partir do UV e pinta íris (~70%) com pupila. A borda branca fica.</summary>
        static int PintarDisco(Texture2D tex, Vector2 uv, out int raioDisco)
        {
            raioDisco = 0;
            int w = tex.width, h = tex.height;
            int cx = Mathf.Clamp(Mathf.RoundToInt(uv.x * (w - 1)), 0, w - 1);
            int cy = Mathf.Clamp(Mathf.RoundToInt(uv.y * (h - 1)), 0, h - 1);
            if (!Branco(tex.GetPixel(cx, cy)))
            {
                bool achou = false;
                for (int r = 1; r <= 40 && !achou; r++)
                    for (int y = cy - r; y <= cy + r && !achou; y++)
                        for (int x = cx - r; x <= cx + r; x++)
                        {
                            if (x < 0 || y < 0 || x >= w || y >= h) continue;
                            if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > r * r) continue;
                            if (!Branco(tex.GetPixel(x, y))) continue;
                            cx = x; cy = y; achou = true; break;
                        }
                if (!achou) return 0;
            }
            int maxR = Mathf.Clamp(w / 12, 28, 120);
            int raio = 4;
            for (int r = 6; r <= maxR; r += 2)
            {
                int anel = 0, brancos = 0;
                int passos = Mathf.Max(18, r * 2);
                for (int i = 0; i < passos; i++)
                {
                    float a = i * Mathf.PI * 2f / passos;
                    int x = cx + Mathf.RoundToInt(Mathf.Cos(a) * r);
                    int y = cy + Mathf.RoundToInt(Mathf.Sin(a) * r);
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    anel++;
                    if (Branco(tex.GetPixel(x, y))) brancos++;
                }
                if (anel == 0 || brancos < anel * 0.42f) break;
                raio = r;
            }
            float mx = 0f, my = 0f;
            int n = 0;
            int r2 = raio * raio;
            for (int y = cy - raio; y <= cy + raio; y++)
                for (int x = cx - raio; x <= cx + raio; x++)
                {
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > r2) continue;
                    if (!Branco(tex.GetPixel(x, y))) continue;
                    mx += x; my += y; n++;
                }
            if (n < 12) return 0;
            cx = Mathf.RoundToInt(mx / n);
            cy = Mathf.RoundToInt(my / n);
            raioDisco = raio;
            int irisR = Mathf.Max(5, Mathf.RoundToInt(raio * 0.72f));
            int pupila = Mathf.Max(2, Mathf.RoundToInt(irisR * 0.40f));
            int brilho = Mathf.Max(1, pupila / 3);
            int bx = cx - Mathf.Max(1, pupila / 2);
            int by = cy + Mathf.Max(1, pupila / 2);
            var miolo = new Color(0.46f, 0.25f, 0.13f, 1f);
            var limbo = new Color(0.16f, 0.08f, 0.04f, 1f);
            var preto = new Color(0.04f, 0.03f, 0.025f, 1f);
            var luz = new Color(0.9f, 0.88f, 0.82f, 1f);
            int pintados = 0;
            int ir2 = irisR * irisR;
            int pu2 = pupila * pupila;
            int br2 = brilho * brilho;
            for (int y = cy - raio; y <= cy + raio; y++)
                for (int x = cx - raio; x <= cx + raio; x++)
                {
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    int d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                    if (d2 > ir2 || !Branco(tex.GetPixel(x, y))) continue;
                    Color c;
                    if (d2 <= pu2) c = preto;
                    else
                    {
                        float t = Mathf.Sqrt(d2) / irisR;
                        c = Color.Lerp(miolo, limbo, t * t);
                    }
                    int bd = (x - bx) * (x - bx) + (y - by) * (y - by);
                    if (bd <= br2 && d2 > pu2) c = luz;
                    tex.SetPixel(x, y, c);
                    pintados++;
                }
            return pintados;
        }

        static bool Branco(Color c)
        {
            float mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            float mn = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            return c.r > 0.82f && c.g > 0.82f && c.b > 0.82f && mx - mn < 0.1f;
        }

        static Texture2D CopiarTextura(Texture src)
        {
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            tex.Apply(false, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }
    }
}
