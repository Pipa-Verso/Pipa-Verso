using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Teste automático da água (cena Agua/TesteLago): solta caixas de madeira (600 kg/m³), uma bola leve (60 kg/m³)
    /// e uma pedra (2600 kg/m³) no lago, faz um boneco atravessar andando, mede flutuação, velocidade na água e
    /// energia das ondas, tira fotos e grava o relatório. Sai do Play sozinho no editor.
    /// </summary>
    public class TesteLago : MonoBehaviour
    {
        public string pastaSaida = "D:/Pipa Verse/Pipa-Verse/tools/parque/fotos/";
        public float duracao = 14f;
        public bool sairAoTerminar = true;

        AguaLago agua;
        readonly List<(string nome, Rigidbody rb, float dens)> corpos = new List<(string, Rigidbody, float)>();
        CharacterController boneco; InteracaoAgua interacao;
        Camera cam;
        readonly StringBuilder log = new StringBuilder();
        readonly List<float> fracCaixa = new List<float>(), fracBola = new List<float>();
        float velSeco, velAgua; int nSeco, nAgua; float profMax;
        Vector3 alvoBoneco, iniBoneco, fimBoneco; float velBase = 2.0f;

        IEnumerator Start()
        {
            yield return null;
            agua = FindFirstObjectByType<AguaLago>();
            if (agua == null) { Debug.LogError("[TesteLago] sem AguaLago"); yield break; }
            var b = agua.GetComponent<Renderer>().bounds; var c = b.center;
            log.AppendLine($"lago: centro {c}, tamanho {b.size}, nível {agua.Nivel:F3}");

            cam = new GameObject("CamTeste").AddComponent<Camera>();
            cam.fieldOfView = 50; cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500;
            cam.targetTexture = new RenderTexture(1600, 900, 24);
            var urp = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            urp.renderShadows = true; urp.requiresDepthTexture = true;

            // corpos de teste
            Vector3 P(float fx, float fz) => new Vector3(Mathf.Lerp(b.min.x, b.max.x, fx), agua.Nivel + 2.0f, Mathf.Lerp(b.min.z, b.max.z, fz));
            Corpo("Caixa_madeira_1", PrimitiveType.Cube, P(0.30f, 0.45f), new Vector3(0.6f, 0.6f, 0.6f), 600, new Color(0.55f, 0.38f, 0.2f));
            Corpo("Caixa_madeira_2", PrimitiveType.Cube, P(0.38f, 0.62f) + Vector3.up * 1.5f, new Vector3(0.8f, 0.4f, 0.5f), 600, new Color(0.6f, 0.42f, 0.22f));
            Corpo("Tora", PrimitiveType.Capsule, P(0.25f, 0.6f) + Vector3.up, new Vector3(0.35f, 1.0f, 0.35f), 700, new Color(0.45f, 0.3f, 0.18f), true);
            Corpo("Bola", PrimitiveType.Sphere, P(0.45f, 0.35f) + Vector3.up * 2.5f, Vector3.one * 0.6f, 60, new Color(0.95f, 0.3f, 0.2f));
            Corpo("Pedra", PrimitiveType.Sphere, P(0.33f, 0.3f) + Vector3.up * 1f, Vector3.one * 0.45f, 2600, new Color(0.5f, 0.5f, 0.48f));

            // boneco: cápsula do jogador (r 0,32, h 1,84), anda do raso da margem oeste até o leste passando pelo meio
            var bo = GameObject.CreatePrimitive(PrimitiveType.Capsule); bo.name = "Boneco";
            Destroy(bo.GetComponent<Collider>());
            bo.transform.localScale = new Vector3(0.64f, 0.92f, 0.64f);
            bo.GetComponent<Renderer>().material.color = new Color(0.2f, 0.4f, 0.9f);
            var raiz = new GameObject("Boneco_raiz"); bo.transform.SetParent(raiz.transform, false); bo.transform.localPosition = Vector3.up * 0.92f;
            boneco = raiz.AddComponent<CharacterController>(); boneco.radius = 0.32f; boneco.height = 1.84f; boneco.center = Vector3.up * 0.92f; boneco.stepOffset = 0.2f; boneco.slopeLimit = 50;
            interacao = raiz.AddComponent<InteracaoAgua>();
            Vector3 ini = AcharDentro(c, new Vector3(-1, 0, 0)), fim = AcharDentro(c, new Vector3(1, 0, 0));
            raiz.transform.position = ini + Vector3.up * 0.5f; alvoBoneco = fim; iniBoneco = ini; fimBoneco = fim;
            // trecho seco para medir a velocidade normal: começa 3 m fora da borda andando para dentro
            log.AppendLine($"boneco: de {ini} até {fim}");

            float t0 = Time.time; int foto = 0;
            float[] tempos = { 1.2f, 2.6f, 4.5f, 8f, 12f };
            var energias = new List<string>();
            while (Time.time - t0 < duracao)
            {
                float t = Time.time - t0;
                Andar();
                if (t > 8f) foreach (var (n, rb, d) in corpos) { var f = rb.GetComponent<Flutuador>(); if (n.StartsWith("Caixa_madeira_1")) fracCaixa.Add(f.FracaoSubmersa); if (n == "Bola") fracBola.Add(f.FracaoSubmersa); }
                if (Mathf.Repeat(t, 1f) < Time.deltaTime) energias.Add($"{t:F0}s:{agua.Energia():F3}");
                if (foto < tempos.Length && t >= tempos[foto])
                {
                    Foto($"unity_lago_{foto + 1}_alto", c + new Vector3(-14, 9, -16), c + new Vector3(-3, 0, 0));
                    Foto($"unity_lago_{foto + 1}_perto", boneco.transform.position + new Vector3(-3.5f, 2.2f, -4.5f), boneco.transform.position + Vector3.up * 0.6f);
                    foto++;
                }
                yield return null;
            }
            Foto("unity_lago_rasante", c + new Vector3(-20, 1.2f, -2), c + new Vector3(5, 0, 2));
            Relatorio(energias);
#if UNITY_EDITOR
            if (sairAoTerminar) UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        Vector3 AcharDentro(Vector3 c, Vector3 dir)
        {
            Vector3 ult = c;
            for (float d = 0; d < 80; d += 0.25f) { var p = c + dir * d; if (!agua.Contem(p) || agua.ProfundidadeEm(p) < 0.36f) break; ult = p; }
            ult.y = agua.Nivel - agua.ProfundidadeEm(ult) + 0.05f;
            return ult;
        }

        void Corpo(string nome, PrimitiveType tipo, Vector3 pos, Vector3 esc, float dens, Color cor, bool deitado = false)
        {
            var go = GameObject.CreatePrimitive(tipo); go.name = nome;
            go.transform.position = pos; go.transform.localScale = esc;
            if (deitado) go.transform.rotation = Quaternion.Euler(0, 30, 90);
            go.GetComponent<Renderer>().material.color = cor;
            var rb = go.AddComponent<Rigidbody>();
            float vol = tipo == PrimitiveType.Cube ? esc.x * esc.y * esc.z : tipo == PrimitiveType.Sphere ? Mathf.PI / 6f * esc.x * esc.y * esc.z
                      : Mathf.PI * Mathf.Pow(esc.x * 0.5f, 2) * (esc.y * 2f - esc.x) + 4f / 3f * Mathf.PI * Mathf.Pow(esc.x * 0.5f, 3);
            rb.mass = vol * dens; rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.angularVelocity = Random.insideUnitSphere * 2f;
            var f = go.AddComponent<Flutuador>(); f.volume = vol; f.divisoes = tipo == PrimitiveType.Sphere ? 3 : 2;
            corpos.Add((nome, rb, dens));
            log.AppendLine($"{nome}: {dens} kg/m³, volume {vol:F3} m³, massa {rb.mass:F1} kg");
        }

        void Andar()
        {
            var p = boneco.transform.position;
            var d = alvoBoneco - p; d.y = 0;
            if (d.magnitude < 0.4f) { alvoBoneco = alvoBoneco == fimBoneco ? iniBoneco : fimBoneco; return; }   // vai e volta
            float v = velBase * interacao.FatorVelocidade;
            boneco.Move(d.normalized * v * Time.deltaTime + Vector3.down * 3f * Time.deltaTime);
            if (interacao.NaAgua) { velAgua += v; nAgua++; profMax = Mathf.Max(profMax, interacao.Profundidade); } else { velSeco += v; nSeco++; }
        }

        void Foto(string nome, Vector3 pos, Vector3 alvo)
        {
            cam.transform.position = pos; cam.transform.LookAt(alvo);
            cam.Render();
            var rt = cam.targetTexture; var ant = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
            RenderTexture.active = ant;
            System.IO.File.WriteAllBytes(pastaSaida + nome + ".png", t.EncodeToPNG()); Destroy(t);
        }

        void Relatorio(List<string> energias)
        {
            float media(List<float> l) { float s = 0; foreach (var x in l) s += x; return l.Count > 0 ? s / l.Count : -1; }
            log.AppendLine($"caixa 600 kg/m³: fração submersa média (8–14 s) {media(fracCaixa):F3} (teoria 0,600)");
            log.AppendLine($"bola 60 kg/m³: fração submersa média {media(fracBola):F3} (teoria 0,060)");
            foreach (var (n, rb, d) in corpos)
            {
                float sup = agua.AlturaEm(rb.position), fundo = agua.Nivel - agua.ProfundidadeEm(rb.position);
                log.AppendLine($"{n}: y {rb.position.y:F3}, superfície {sup:F3}, fundo {fundo:F3}, vel {rb.linearVelocity.magnitude:F2} m/s");
            }
            log.AppendLine($"boneco: velocidade fora {velBase:F2} m/s, na água {(nAgua > 0 ? velAgua / nAgua : -1):F2} m/s, lâmina máx {profMax:F2} m");
            log.AppendLine("energia das ondas: " + string.Join("  ", energias));
            System.IO.File.WriteAllText(pastaSaida + "unity_lago_relatorio.txt", log.ToString());
            Debug.Log("[TesteLago]\n" + log);
        }
    }
}
