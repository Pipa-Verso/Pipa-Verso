// Destino na vaga: Assets/PipaVerse/Scripts/Mundo/PistaPreenchimento.cs (P02_V4, 25/11/2026). Classe estática, sem MonoBehaviour e sem objeto na cena.
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// P02 (25/11/2026): preenchimento da sombra do concreto das pistas de skate. As faces verticais viradas para longe do sol recebem
    /// só a luz ambiente da cidade (equador 0,29) e ficavam em 20–35% da luminância do piso ao sol, um cinza-chumbo. No concreto real
    /// a face na sombra fica em 45–60% da face ao sol. A luz da cidade NÃO é mexida. Cada material de concreto de pista ganha uma emissão
    /// baixa: a própria textura × <see cref="Cor"/> × <see cref="K"/>, acompanhando a luz ambiente do momento (cai no amanhecer e no entardecer)
    /// e zerando à noite (1 − <see cref="CicloDiaNoite.Noite"/>), para não brilhar no escuro.
    /// V4 (25/11 04:44) usava a cor do albedo (tingido de azul, t = 0,4) e a lateral saiu azulada (R−B −4 a −22). V5: cor de preenchimento
    /// PRÓPRIA, quente, calculada pela medida da V3/V4 para a lateral na sombra sair com R−B 0…+14 e lum 0,45–0,60 do piso ao sol.
    /// </summary>
    public static class PistaPreenchimento
    {
        /// <summary>Multiplicador do preenchimento de dia (0 = desligado; 1 = a <see cref="Cor"/> calculada). Ajustado na vaga pela medida lateral ÷ piso.</summary>
        public static float K = 1f;   // V7: a Cor já está na intensidade certa (conta com os números da V6)

        /// <summary>Cor linear do preenchimento (× textura do concreto). Conta (V3 sem preenchimento × V4 com albedo × 0,16, funbox 12h):
        /// lateral sem preenchimento linear 0,036/0,038/0,051; alvo sRGB 92/88/85 (R−B +7, lum ~88 = 0,52 do piso 170) = linear
        /// 0,107/0,098/0,091; resposta medida da tela à emissão 0,81/0,92/1,12 por canal; textura média 0,505/0,482/0,447.</summary>
        public static Color Cor = new Color(0.113f, 0.092f, 0.038f, 1f);   // V7: calculada pelas fotos da V6 para a lateral na sombra ficar com o matiz da calçada na sombra (R−G ~+2, G−B ~+7), sem malva

        /// <summary>V6: fração do preenchimento nas peças Skate_quarter* (MaterialPropertyBlock só na vaga do concreto, índice 0). A face de trás do
        /// quarter dá para a grama e não tem piso perto: com o preenchimento cheio ficava a 0,60–0,66 do piso da foto.</summary>
        public static float KQuarter = 0.70f;   // V9: aplicado por CÓPIA do material em execução nos Skate_quarter* (o bloco de propriedades da V6 apagava a emissão)

        /// <summary>Materiais de concreto das pistas (nomes dos assets carregados).</summary>
        public static readonly string[] Materiais = { "Concreto_skate", "Concreto_skate_obst", "MAT_Pista_Piso", "MAT_Pista_ConcretoLiso", "MAT_Pista_ConcretoLateral", "MAT_Pista_Piso_Laje", "MAT_Pista_ConcretoLiso_Laje", "MAT_Pista_ConcretoLateral_Laje", "Metal_cinza_pista" };   // V6: + coping/cantoneira (face do quarter sem preenchimento, R−B −5/−6)

        static Material[] mats, copiasQ; static readonly System.Collections.Generic.Dictionary<Renderer, Material> originaisQ = new System.Collections.Generic.Dictionary<Renderer, Material>(); static Color[] base0; static float amb0 = -1f, ultimo = -1f; static Color corUltima; static double proximaBusca;
        static readonly int idEmi = Shader.PropertyToID("_EmissionColor"), idMapa = Shader.PropertyToID("_EmissionMap"), idBase = Shader.PropertyToID("_BaseMap"), idCor = Shader.PropertyToID("_BaseColor");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            RenderPipelineManager.beginContextRendering -= Antes;
            RenderPipelineManager.beginContextRendering += Antes;
            Application.quitting -= Desligar; Application.quitting += Desligar;
        }

        /// <summary>Fator de preenchimento agora: K × (ambiente agora ÷ ambiente de dia) × (1 − noite). Puro, testável.</summary>
        public static float Fator(float k, float ambienteAgora, float ambienteDia, float noite)
            => ambienteDia <= 1e-4f ? 0f : k * Mathf.Clamp01(ambienteAgora / ambienteDia) * Mathf.Clamp01(1f - noite);

        static float Lum(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        static void Antes(ScriptableRenderContext ctx, System.Collections.Generic.List<Camera> cams)
        {
            if (mats == null || Time.realtimeSinceStartupAsDouble > proximaBusca) Buscar();
            if (mats.Length == 0) return;
            float amb = Lum(RenderSettings.ambientEquatorColor);
            // ambiente de dia pleno (CicloDiaNoite: estado Dia entre 07h30 e 16h30 = ambiente original da cena)
            if (CicloDiaNoite.Noite <= 0f && CicloDiaNoite.Hora >= 7.5f && CicloDiaNoite.Hora <= 16.5f) amb0 = amb;
            float f = amb0 > 0f ? Fator(K, amb, amb0, CicloDiaNoite.Noite) : K * Mathf.Clamp01(1f - CicloDiaNoite.Noite);
            if (Mathf.Abs(f - ultimo) < 0.002f && Cor == corUltima) return; ultimo = f; corUltima = Cor;
            for (int i = 0; i < mats.Length; i++) if (mats[i] != null) mats[i].SetColor(idEmi, Cor * f);
            // V9: quarter com cópia própria do material (só em execução, nada gravado): mesma cor, preenchimento × KQuarter
            if (copiasQ != null) foreach (var c in copiasQ) if (c != null) c.SetColor(idEmi, Cor * f * KQuarter);
        }

        static void Buscar()
        {
            proximaBusca = Time.realtimeSinceStartupAsDouble + 10.0;   // setores carregam materiais aos poucos
            var lista = new System.Collections.Generic.List<Material>(); var cores = new System.Collections.Generic.List<Color>();
            foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (m == null || System.Array.IndexOf(Materiais, m.name) < 0 || !m.HasProperty(idEmi)) continue;
                if (mats != null && System.Array.IndexOf(mats, m) >= 0) { lista.Add(m); cores.Add(base0[System.Array.IndexOf(mats, m)]); continue; }
                var c = Cor;
                if (m.HasProperty(idBase) && m.HasProperty(idMapa)) m.SetTexture(idMapa, m.GetTexture(idBase));
                m.EnableKeyword("_EMISSION");   // (URP Lit usa o _BaseMap_ST para todos os mapas; não muda escala nem flags de GI do asset)
                lista.Add(m); cores.Add(c);
            }
            mats = lista.ToArray(); base0 = cores.ToArray(); ultimo = -1f;
            // V9: cópia do concreto (vaga 0) para cada Skate_quarter* ainda sem cópia; a original volta no Desligar
            var cq = copiasQ != null ? new System.Collections.Generic.List<Material>(copiasQ) : new System.Collections.Generic.List<Material>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!r.name.StartsWith("Skate_quarter") || originaisQ.ContainsKey(r)) continue;
                var sm = r.sharedMaterials; if (sm.Length == 0 || sm[0] == null || System.Array.IndexOf(mats, sm[0]) < 0) continue;
                originaisQ[r] = sm[0]; var copia = new Material(sm[0]) { name = sm[0].name + "_quarter" }; sm[0] = copia; r.sharedMaterials = sm; cq.Add(copia);
            }
            copiasQ = cq.ToArray();

        }

        /// <summary>Ao sair do Play (editor) a emissão volta a zero: o asset não fica com o valor do último quadro.</summary>
        static void Desligar()
        {
            RenderPipelineManager.beginContextRendering -= Antes;
            if (mats != null) foreach (var m in mats) if (m != null) { m.SetColor(idEmi, Color.black); m.SetTexture(idMapa, null); m.DisableKeyword("_EMISSION"); }
            foreach (var kv in originaisQ) if (kv.Key != null) { var sm = kv.Key.sharedMaterials; if (sm.Length > 0) { sm[0] = kv.Value; kv.Key.sharedMaterials = sm; } }
            originaisQ.Clear(); if (copiasQ != null) foreach (var c in copiasQ) if (c != null) Object.Destroy(c); copiasQ = null;
            mats = null; amb0 = -1f;
        }
    }
}
