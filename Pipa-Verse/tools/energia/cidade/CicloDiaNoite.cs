using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using PipaVerse.UI;

namespace PipaVerse
{
    /// <summary>
    /// Passar das horas e ciclo de dia e noite (09/10/2026, Eduardo: "a cada meia hora o jogo precisa mudar do dia para
    /// noite, com amanhecer e entardecer"). Um dia do jogo = 1 hora real: 06h→18h (dia) em 30 min e 18h→06h (noite) em 30 min,
    /// ou seja, 1 hora do jogo = 2,5 min reais. Amanhecer ~05h–07h30 e entardecer ~16h30–19h.
    /// O que muda com a hora (tudo partindo do visual de dia que a cena já tinha, guardado no início):
    /// sol (altura, direção, cor, força) — à noite a mesma luz vira a lua, fraca e azulada; céu (tinta e exposição do
    /// panorama); luz ambiente; névoa; reflexos; pós-processamento (exposição e balanço de branco).
    /// Postes: à noite cada poste ganha uma lâmpada acesa (brilho) e os mais perto da câmera iluminam de verdade (32 luzes,
    /// sem sombra, redistribuídas a cada 0,5 s). Relógio na tela, no visual Pipaverso.
    /// Respeita: dentro de loja (não mexe na luz ambiente, que a loja controla) e embaixo d'água (não mexe na névoa).
    /// </summary>
    public class CicloDiaNoite : MonoBehaviour
    {
        // ------------------------------------------------ ajustes
        public const float MINUTOS_REAIS_POR_DIA = 60f;           // 30 min de dia + 30 min de noite
        const float HORA_INICIAL = 8f;
        const float ELEVACAO_MAX = 62f, ELEVACAO_LUA = 38f;
        const int LUZES_POSTE = 32;
        const float ALCANCE_LUZ = 15f, FORCA_LUZ = 3.2f;
        static readonly Color COR_LAMPADA = new Color(1f, 0.78f, 0.48f);

        /// <summary>Hora do jogo, 0–24.</summary>
        public static float Hora { get; private set; } = HORA_INICIAL;
        /// <summary>0 = dia pleno, 1 = noite plena (transição no amanhecer/entardecer).</summary>
        public static float Noite { get; private set; }
        public static CicloDiaNoite Instancia { get; private set; }

        struct Estado
        {
            public Color sol; public float forcaSol;
            public Color ceu; public float exposicao;
            public Color amb; public float forcaAmb;
            public Color nevoa; public float reflexo, posExpo, temperatura;
        }

        // visual de dia original da cena
        Light sol; Color solCor0; float solForca0, solYaw0;
        Material ceu; Color ceuTinta0; float ceuExpo0;
        Color ambCeu0, ambMeio0, ambChao0, nevoa0; float reflexo0;
        SphericalHarmonicsL2 sondaAmb0;   // luz ambiente que os materiais Lit (árvores, carros, gente) usam: não acompanha as cores — escurece à parte
        ColorAdjustments ajuste; float posExpo0; WhiteBalance balanco; float temperatura0;
        Jogo interiores;

        // postes
        readonly List<Vector3> lampadas = new List<Vector3>();
        readonly List<GameObject> brilhos = new List<GameObject>();
        readonly List<Light> luzes = new List<Light>();
        float proximaTroca; bool brilhosLigados;

        Text relogio; Image relogioIcone;
        // 18/10/2026 (chuva, etapa 2): ícone do clima no relógio (nuvem, chuva, tempestade) por cima da bolinha
        RawImage relogioClima; Texture2D icNublado, icChuva, icTempestade; int climaMostrado = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            if (SceneManager.GetActiveScene().name != "ReeloCity" || Instancia != null) return;
            new GameObject("CicloDiaNoite").AddComponent<CicloDiaNoite>();
        }

        void Awake() { Instancia = this; Hora = HORA_INICIAL; }

        void Start()
        {
            sol = RenderSettings.sun;
            if (sol == null) foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sol = l; break; }
            if (sol != null) { solCor0 = sol.color; solForca0 = sol.intensity; solYaw0 = sol.transform.eulerAngles.y; }
            if (RenderSettings.skybox != null)
            {
                ceu = new Material(RenderSettings.skybox) { name = RenderSettings.skybox.name + "_ciclo" };   // cópia: não altera o asset
                RenderSettings.skybox = ceu;
                ceuTinta0 = ceu.HasProperty("_Tint") ? ceu.GetColor("_Tint") : Color.gray;
                ceuExpo0 = ceu.HasProperty("_Exposure") ? ceu.GetFloat("_Exposure") : 1f;
            }
            ambCeu0 = RenderSettings.ambientSkyColor; ambMeio0 = RenderSettings.ambientEquatorColor; ambChao0 = RenderSettings.ambientGroundColor;
            nevoa0 = RenderSettings.fogColor; reflexo0 = RenderSettings.reflectionIntensity; sondaAmb0 = RenderSettings.ambientProbe;
            foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (!v.isGlobal || v.sharedProfile == null) continue;
                var perfil = v.profile;                                      // instância de execução (o asset fica igual)
                if (ajuste == null && perfil.TryGet(out ColorAdjustments ca)) { ajuste = ca; posExpo0 = ca.postExposure.value; }
                if (balanco == null && perfil.TryGet(out WhiteBalance wb)) { balanco = wb; temperatura0 = wb.temperature.value; }
            }
            interiores = FindFirstObjectByType<Jogo>();
            AcharPostes();
            CriarRelogio();
            Aplicar();
        }

        void Update()
        {
            Hora += 24f / (MINUTOS_REAIS_POR_DIA * 60f) * Time.deltaTime;
            if (Hora >= 24f) Hora -= 24f;
            Aplicar();
        }

        /// <summary>Muda a hora na hora (teste, cenas da missão).</summary>
        public static void DefinirHora(float h) { Hora = Mathf.Repeat(h, 24f); if (Instancia != null) Instancia.Aplicar(); }

        // ------------------------------------------------ hora → visual

        static float Suave(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        Estado Dia() => new Estado { sol = solCor0, forcaSol = solForca0, ceu = ceuTinta0, exposicao = ceuExpo0, amb = Color.white, forcaAmb = 1f, nevoa = nevoa0, reflexo = reflexo0, posExpo = posExpo0, temperatura = temperatura0 };

        Estado Noturno() => new Estado
        {
            sol = new Color(0.55f, 0.66f, 1f), forcaSol = 0.24f,                       // lua
            ceu = new Color(0.16f, 0.2f, 0.42f), exposicao = ceuExpo0 * 0.07f,   // o morro é parte da foto do céu: à noite vira silhueta
            amb = new Color(0.42f, 0.52f, 0.85f), forcaAmb = 0.32f,
            nevoa = new Color(0.06f, 0.08f, 0.15f), reflexo = reflexo0 * 0.25f,
            posExpo = posExpo0 - 0.2f, temperatura = temperatura0 - 18f
        };

        Estado Dourado(bool manha) => new Estado
        {
            sol = manha ? new Color(1f, 0.6f, 0.42f) : new Color(1f, 0.5f, 0.24f), forcaSol = solForca0 * (manha ? 0.55f : 0.7f),
            ceu = manha ? new Color(0.62f, 0.45f, 0.42f) : new Color(0.68f, 0.42f, 0.3f), exposicao = ceuExpo0 * 0.75f,
            amb = manha ? new Color(1f, 0.8f, 0.78f) : new Color(1f, 0.72f, 0.55f), forcaAmb = 0.78f,
            nevoa = manha ? new Color(0.85f, 0.66f, 0.62f) : new Color(0.9f, 0.6f, 0.42f), reflexo = reflexo0 * 0.7f,
            posExpo = posExpo0 - 0.1f, temperatura = temperatura0 + (manha ? 4f : 10f)
        };

        static Estado Misturar(Estado a, Estado b, float t)
        {
            return new Estado
            {
                sol = Color.Lerp(a.sol, b.sol, t), forcaSol = Mathf.Lerp(a.forcaSol, b.forcaSol, t),
                ceu = Color.Lerp(a.ceu, b.ceu, t), exposicao = Mathf.Lerp(a.exposicao, b.exposicao, t),
                amb = Color.Lerp(a.amb, b.amb, t), forcaAmb = Mathf.Lerp(a.forcaAmb, b.forcaAmb, t),
                nevoa = Color.Lerp(a.nevoa, b.nevoa, t), reflexo = Mathf.Lerp(a.reflexo, b.reflexo, t),
                posExpo = Mathf.Lerp(a.posExpo, b.posExpo, t), temperatura = Mathf.Lerp(a.temperatura, b.temperatura, t)
            };
        }

        /// <summary>Noite → amanhecer (05h–06h15) → dia (06h15–07h30) … dia → entardecer (16h30–17h45) → noite (17h45–19h).</summary>
        Estado Agora(float h)
        {
            if (h < 5f || h >= 19f) return Noturno();
            if (h < 6.25f) return Misturar(Noturno(), Dourado(true), Suave(5f, 6.25f, h));
            if (h < 7.5f) return Misturar(Dourado(true), Dia(), Suave(6.25f, 7.5f, h));
            if (h < 16.5f) return Dia();
            if (h < 17.75f) return Misturar(Dia(), Dourado(false), Suave(16.5f, 17.75f, h));
            return Misturar(Dourado(false), Noturno(), Suave(17.75f, 19f, h));
        }

        void Aplicar()
        {
            float h = Hora;
            var e = Agora(h);
            Noite = h < 6f ? 1f - Suave(5.4f, 6.3f, h) : Suave(17.6f, 18.5f, h);

            if (sol != null)
            {
                bool dia = h >= 6f && h < 18f;
                // de dia o sol cruza o céu de leste a oeste; de noite a lua faz o mesmo caminho
                float f = dia ? (h - 6f) / 12f : Mathf.Repeat(h - 18f, 24f) / 12f;
                float elev = Mathf.Sin(f * Mathf.PI) * (dia ? ELEVACAO_MAX : ELEVACAO_LUA);
                float yaw = solYaw0 + (f - 0.5f) * 150f;
                sol.transform.rotation = Quaternion.Euler(Mathf.Max(elev, 2f), yaw, 0f);
                // perto do horizonte a luz some (troca sol ↔ lua sem salto)
                float horizonte = Mathf.Clamp01(elev / 8f);
                sol.color = e.sol;
                sol.intensity = e.forcaSol * horizonte;
                sol.shadowStrength = Mathf.Lerp(0.55f, 1f, 1f - Noite);
            }
            if (ceu != null)
            {
                if (ceu.HasProperty("_Tint")) ceu.SetColor("_Tint", e.ceu);
                if (ceu.HasProperty("_Exposure")) ceu.SetFloat("_Exposure", e.exposicao);
            }
            if (interiores == null || !interiores.DentroDeLoja)
            {
                var k = e.amb * e.forcaAmb;
                RenderSettings.ambientSkyColor = ambCeu0 * k;
                RenderSettings.ambientEquatorColor = ambMeio0 * k;
                RenderSettings.ambientGroundColor = ambChao0 * k;
                RenderSettings.reflectionIntensity = e.reflexo;
                var sh = sondaAmb0;
                for (int c = 0; c < 9; c++) { sh[0, c] *= k.r; sh[1, c] *= k.g; sh[2, c] *= k.b; }
                RenderSettings.ambientProbe = sh;
            }
            if (RenderSettings.fogMode == FogMode.Linear) RenderSettings.fogColor = e.nevoa;   // embaixo d'água a névoa é da água
            if (ajuste != null) ajuste.postExposure.value = e.posExpo;
            if (balanco != null) balanco.temperature.value = e.temperatura;

            AtualizarPostes();
            AtualizarRelogio();
            AtualizarIconeClima();
        }

        // ------------------------------------------------ postes

        void AcharPostes()
        {
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var n = t.name;
                if (!n.StartsWith("Poste") && !n.StartsWith("Praca_redonda_poste")) continue;
                if (t.parent != null && t.parent.name.StartsWith("Poste")) continue;              // peça de um poste já contado
                // 19/10: postes da rede elétrica nova têm o ponto da luminária marcado (LuzLED, um por braço)
                bool temLed = false;
                foreach (Transform f in t) if (f.name == "LuzLED") { lampadas.Add(f.position); temLed = true; }
                if (temLed) continue;
                Bounds b = default; bool tem = false;
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds);
                }
                if (!tem || b.size.y < 2.5f || b.size.y > 16f) continue;
                // lâmpada no alto: no topo, deslocada para o lado do braço (o lado mais comprido do desenho)
                var topo = new Vector3(b.center.x, b.max.y - 0.35f, b.center.z);
                lampadas.Add(topo);
            }
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "lampada_poste", enableInstancing = true };
            mat.SetColor("_BaseColor", COR_LAMPADA * 4.5f);                                      // HDR: o bloom faz o brilho
            var prim = GameObject.CreatePrimitive(PrimitiveType.Sphere); var malha = prim.GetComponent<MeshFilter>().sharedMesh; Destroy(prim);
            var pai = new GameObject("LampadasPostes").transform; pai.SetParent(transform, false);
            foreach (var p in lampadas)
            {
                var go = new GameObject("lampada", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(pai, false); go.transform.position = p; go.transform.localScale = Vector3.one * 0.32f;
                go.GetComponent<MeshFilter>().sharedMesh = malha;
                var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                go.SetActive(false);
                brilhos.Add(go);
            }
            for (int i = 0; i < LUZES_POSTE; i++)
            {
                var l = new GameObject("luz_poste").AddComponent<Light>();
                l.transform.SetParent(pai, false);
                l.type = LightType.Point; l.range = ALCANCE_LUZ; l.color = COR_LAMPADA; l.shadows = LightShadows.None; l.intensity = 0f; l.enabled = false;
                luzes.Add(l);
            }
        }

        readonly List<int> ordem = new List<int>();
        void AtualizarPostes()
        {
            bool ligar = Noite > 0.25f;
            if (ligar != brilhosLigados) { brilhosLigados = ligar; foreach (var g in brilhos) g.SetActive(ligar); }
            var cam = Camera.main;
            if (!ligar || cam == null) { foreach (var l in luzes) if (l.enabled) l.enabled = false; return; }
            float forca = FORCA_LUZ * Mathf.InverseLerp(0.25f, 1f, Noite);
            if (Time.unscaledTime >= proximaTroca)
            {
                proximaTroca = Time.unscaledTime + 0.5f;
                var c = cam.transform.position;
                ordem.Clear(); for (int i = 0; i < lampadas.Count; i++) ordem.Add(i);
                ordem.Sort((a, b) => (lampadas[a] - c).sqrMagnitude.CompareTo((lampadas[b] - c).sqrMagnitude));
                for (int i = 0; i < luzes.Count; i++)
                {
                    bool tem = i < ordem.Count && (lampadas[ordem[i]] - c).sqrMagnitude < 90f * 90f;
                    luzes[i].enabled = tem;
                    if (tem) luzes[i].transform.position = lampadas[ordem[i]] + Vector3.down * 0.25f;
                }
            }
            foreach (var l in luzes) if (l.enabled) l.intensity = forca;
        }

        // ------------------------------------------------ relógio

        void CriarRelogio()
        {
            var go = new GameObject("Relogio", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var cv = go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 11;
            var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
            var cartao = Pv.CartaoEm(go.transform, "relogio", new Vector2(1, 1), new Vector2(-16, -64), new Vector2(112, 34), null, 17f, 4f);
            relogioIcone = Pv.Arredondado(cartao, "icone", Pv.Amarelo, 9f);
            UIUtil.Ancorar(relogioIcone.rectTransform, new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(18, 18));
            relogio = Pv.Texto(cartao, "hora", "08:00", 18, Pv.Tinta, TextAnchor.MiddleCenter, true);
            UIUtil.Esticar(relogio.rectTransform); relogio.rectTransform.offsetMin = new Vector2(30, 0);
            relogio.raycastTarget = false;
            icNublado = Resources.Load<Texture2D>("Icones/clima_nublado");
            icChuva = Resources.Load<Texture2D>("Icones/clima_chuva");
            icTempestade = Resources.Load<Texture2D>("Icones/clima_tempestade");
            relogioClima = new GameObject("clima", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            relogioClima.transform.SetParent(relogioIcone.transform, false);
            UIUtil.Ancorar(relogioClima.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16, 16));
            relogioClima.raycastTarget = false; relogioClima.enabled = false;
        }

        /// <summary>0 limpo, 1 nublado, 2 chuva/garoa, 3 tempestade (ClimaHorario). Fora do limpo a bolinha fica cinza/azul/escura
        /// com o desenho branco da nuvem por cima.</summary>
        void AtualizarIconeClima()
        {
            if (relogioClima == null) return;
            float c = GTA4.ClimaHorario.Chuva;
            int e = GTA4.ClimaHorario.Atual == GTA4.TipoClima.Tempestade ? 3 : c > 0.02f ? 2 : GTA4.ClimaHorario.Nublado > 0.5f ? 1 : 0;
            if (e == climaMostrado) return;
            climaMostrado = e;
            if (e == 0) { relogioClima.enabled = false; minutoMostrado = -1; return; }   // volta o sol/lua no próximo quadro
            relogioClima.texture = e == 3 ? icTempestade : e == 2 ? icChuva : icNublado;
            relogioClima.enabled = relogioClima.texture != null;
            relogioIcone.color = e == 3 ? new Color(0.27f, 0.25f, 0.38f) : e == 2 ? new Color(0.29f, 0.48f, 0.72f) : new Color(0.55f, 0.6f, 0.68f);
        }

        int minutoMostrado = -1;
        void AtualizarRelogio()
        {
            if (relogio == null) return;
            int min = Mathf.FloorToInt(Hora * 60f) % (24 * 60);
            min -= min % 10;                                                                     // de 10 em 10 minutos do jogo
            if (min == minutoMostrado) return;
            minutoMostrado = min;
            relogio.text = $"{min / 60:00}:{min % 60:00}";
            // sol amarelo de dia, laranja no amanhecer/entardecer, lua roxa de noite
            if (climaMostrado <= 0) relogioIcone.color = Noite > 0.6f ? Pv.Roxo : (Noite > 0.05f || Hora < 7.5f || Hora > 16.5f ? Pv.Laranja : Pv.Amarelo);
        }
    }
}
