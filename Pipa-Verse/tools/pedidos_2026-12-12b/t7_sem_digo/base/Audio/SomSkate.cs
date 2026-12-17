using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Audio
{
    /// <summary>
    /// 19/11/2026 (T20 — Eduardo: "O skate não faz barulho dele andando, quando eu pulo ele não faz barulho do pulo"). O skate
    /// nunca teve som (Skate.cs de 14/10 em diante só tinha a física e as animações; o SonsCidade cala os passos quando o
    /// jogador está no skate). Este componente lê o estado público do <see cref="Skate"/> do jogador e toca:
    ///  • <b>rolagem</b>: laço de rodas no asfalto, volume e tom pela velocidade, mudo parado, no ar e no grind;
    ///  • <b>remada</b>: arrasto do tênis no chão a cada empurrão (<see cref="Skate.Remando"/> sobe), mais forte no Shift;
    ///  • <b>pop</b>: estalo do tail quando o skate sai do chão SUBINDO (ollie, manobras do ar, saída do grind); cair de uma
    ///    beirada não estala;
    ///  • <b>aterrissagem</b>: as quatro rodas batendo, volume pela velocidade vertical da queda (ollie no plano ≈ 3,9 m/s com a
    ///    gravidade do jogo; acima de <see cref="Ajustes.pousoForteVy"/> entra o impacto pesado);
    ///  • <b>grind</b>: batida dos trucks no corrimão ao encaixar + laço de metal raspando pela velocidade.
    /// Fontes 3D no grupo Efeitos do mixer (<see cref="MixSom.Por"/>) com o rolloff do MixSom (cheio até <see cref="Ajustes.min"/> m,
    /// some em <see cref="Ajustes.max"/> m). Abafa dentro de loja. Ajustes em Resources/SomSkate/ajustes_som_skate.json.
    /// Sons (Resources/SomSkate, todos CC0 do Freesound; preparados por tools/pedidos_2026-11-19/t20_som_skate/preparar_sons.py):
    /// rolar = freesound.org/s/836284 (bruno.auzet), remada = /s/170499 (SpliceSound), pop/pouso = /s/515229 (nolimitkid),
    /// /s/348321 (BlackNeon1234), /s/568406 (Sheyvan), pouso forte = /s/740121 (FOSSarts), grind = /s/655371 (21100495).
    /// </summary>
    public class SomSkate : MonoBehaviour
    {
        /// <summary>Valores ajustáveis (JSON em Resources/SomSkate/ajustes_som_skate.json). Volumes 0–1 do AudioSource.</summary>
        [System.Serializable]
        public class Ajustes
        {
            /// <summary>Rolloff (m): cheio até min, −6 dB por dobro depois, zero em max.</summary>
            public float min = 5f, max = 35f;
            [Header("Rolagem")]
            public float rolarVol = 0.5f;
            /// <summary>Abaixo de vMin (m/s) = mudo; em vCheio o volume é o cheio; expoente da subida.</summary>
            public float rolarVMin = 0.2f, rolarVCheio = 9f, rolarCurva = 0.7f;
            /// <summary>Tom devagar → rápido (em rolarVTomMax m/s).</summary>
            public float rolarTomDevagar = 0.72f, rolarTomRapido = 1.18f, rolarVTomMax = 11f;
            /// <summary>Velocidade de subida/descida do volume (por s).</summary>
            public float rolarSobe = 5f, rolarDesce = 9f;
            [Header("Remada")]
            public float remadaVol = 0.18f, remadaForte = 1.2f;
            [Header("Pop (ollie)")]
            public float popVol = 0.4f;
            /// <summary>Velocidade vertical mínima (m/s) na saída do chão para contar como pop (beirada = sem pop).</summary>
            public float popVyMin = 0.8f;
            [Header("Aterrissagem")]
            public float pousoVolMin = 0.15f, pousoVolMax = 0.65f;
            /// <summary>Velocidade vertical da queda (m/s): pousoVyMin = volume mínimo, pousoVyCheio = máximo; acima de pousoForteVy
            /// entra o impacto pesado; abaixo de pousoVySom não toca nada (tranco de 1–2 cm).</summary>
            public float pousoVySom = 0.6f, pousoVyMin = 1f, pousoVyCheio = 7f, pousoForteVy = 5.5f;
            /// <summary>Tempo mínimo no ar (s) para contar pouso (o skate pisca "no ar" em buraco pequeno).</summary>
            public float pousoArMin = 0.08f;
            [Header("Grind")]
            public float grindVol = 0.5f, grindEntraVol = 0.45f, grindVCheio = 6f, grindTomMin = 0.85f, grindTomMax = 1.15f;
            [Header("Lugar")]
            public float dentroDeLoja = 0.3f;
        }

        public static SomSkate Instancia;
        /// <summary>Contadores para a prova no Play.</summary>
        public static int Pops, Pousos, Remadas, Grinds;
        /// <summary>Última velocidade de queda medida num pouso (m/s) e o volume usado.</summary>
        public static float UltimoPousoVy, UltimoPousoVol;

        readonly Ajustes aj = new Ajustes();
        AudioClip cRolar, cGrind, cGrindEntra, cPousoForte;
        AudioClip[] cRemada, cPop, cPouso;
        AudioSource rolar, grind;
        readonly AudioSource[] soltos = new AudioSource[4]; int proxSolto;
        Jogador jog; Skate sk; Jogo jogo; float tAchar;
        bool noArAnt, remandoAnt, grindAnt, ativoAnt;
        float yAnt, vyAnt, vyMed, tAr, tUltPouso = -9f, gRolar, gGrind, tMontou = -9f;
        Vector3 posAnt; float vHoriz;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Subir() => CargaCidade.Sempre("SomSkate.Subir", SubirNaCarga);
        static void SubirNaCarga()
        {
            if (SceneManager.GetActiveScene().name != "ReeloCity" || Instancia != null) return;
            new GameObject("SomSkate").AddComponent<SomSkate>();
        }

        void Awake()
        {
            Instancia = this;
            var txt = Resources.Load<TextAsset>("SomSkate/ajustes_som_skate");
            if (txt != null) { try { JsonUtility.FromJsonOverwrite(txt.text, aj); } catch (System.Exception e) { Debug.LogWarning("[SomSkate] " + e.Message); } }
            cRolar = Resources.Load<AudioClip>("SomSkate/skate_rolar");
            cGrind = Resources.Load<AudioClip>("SomSkate/skate_grind");
            cGrindEntra = Resources.Load<AudioClip>("SomSkate/skate_grind_entra");
            cPousoForte = Resources.Load<AudioClip>("SomSkate/skate_pouso_forte");
            cRemada = Varios("skate_remada_"); cPop = Varios("skate_pop_"); cPouso = Varios("skate_pouso_");
            rolar = Fonte("skate_rolar", cRolar, true);
            grind = Fonte("skate_grind", cGrind, true);
            for (int i = 0; i < soltos.Length; i++) soltos[i] = Fonte("skate_solto_" + i, null, false);
        }

        void OnDestroy() { if (Instancia == this) Instancia = null; }

        static AudioClip[] Varios(string prefixo)
        {
            var l = new System.Collections.Generic.List<AudioClip>();
            for (int i = 1; i <= 9; i++) { var c = Resources.Load<AudioClip>("SomSkate/" + prefixo + i); if (c == null) break; l.Add(c); }
            return l.ToArray();
        }

        AudioSource Fonte(string nome, AudioClip c, bool laco)
        {
            var go = new GameObject(nome); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = laco; s.clip = c; s.volume = 0f;
            s.spatialBlend = 1f; s.dopplerLevel = 0f; s.spread = 40f; s.priority = 90;
            MixSom.Rolloff(s, aj.min, aj.max); MixSom.Por(s, MixSom.Grupo.Efeitos);
            return s;
        }

        void Tocar(AudioClip c, float vol, float tom)
        {
            if (c == null || vol <= 0.001f) return;
            var s = soltos[proxSolto]; proxSolto = (proxSolto + 1) % soltos.Length;
            s.transform.position = transform.position;
            s.clip = c; s.volume = Mathf.Clamp01(vol); s.pitch = tom;
            s.Play();
        }

        static AudioClip Um(AudioClip[] l) => l == null || l.Length == 0 ? null : l[Random.Range(0, l.Length)];

        void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            if (jog == null || sk == null)
            {
                if ((tAchar -= dt) > 0f) { Calar(dt); return; }
                tAchar = 0.5f;
                jog = Jogador.Atual; sk = jog != null ? jog.GetComponent<Skate>() : null;
                if (jogo == null) jogo = FindFirstObjectByType<Jogo>();
                if (jog == null || sk == null) { Calar(dt); return; }
                posAnt = jog.transform.position; yAnt = posAnt.y;
            }
            var p = jog.transform.position;
            transform.position = p + Vector3.up * 0.1f;
            rolar.transform.position = transform.position; grind.transform.position = transform.position;
            float vy = (p.y - yAnt) / dt; yAnt = p.y;
            var dh = p - posAnt; dh.y = 0f; posAnt = p;
            vHoriz = Mathf.Lerp(vHoriz, Mathf.Min(dh.magnitude / dt, 30f), 1f - Mathf.Exp(-dt * 10f));

            bool ativo = sk.Ativo;
            if (!ativo)
            {
                if (ativoAnt) { noArAnt = remandoAnt = grindAnt = false; }
                ativoAnt = false; vyAnt = vy; Calar(dt); return;
            }
            if (!ativoAnt) { noArAnt = sk.NoAr; grindAnt = sk.Grindando; remandoAnt = sk.Remando; tAr = 0f; vyMed = 0f; tMontou = Time.time; }
            // subir no skate põe o corpo em cima do shape num quadro (sobe ~10 cm): nada de pop/pouso falso nos primeiros 0,4 s
            bool assentando = Time.time - tMontou < 0.4f;
            ativoAnt = true;
            float abafa = jogo != null && jogo.DentroDeLoja ? aj.dentroDeLoja : 1f;
            bool noAr = sk.NoAr, grindando = sk.Grindando, remando = sk.Remando;

            // ---- pop: saiu do chão (ou do trilho) subindo
            if (noAr && !noArAnt && vy > aj.popVyMin && !assentando)
            {
                Tocar(Um(cPop), aj.popVol * abafa, Random.Range(0.96f, 1.05f)); Pops++;
            }
            if (noAr) { tAr += dt; vyMed = Mathf.Min(vyMed, Mathf.Min(vy, vyAnt)); } else if (!noArAnt) vyMed = 0f;
            // ---- aterrissagem: tocou o chão depois de um tempo no ar (no trilho = só a batida do grind)
            if (!noAr && noArAnt)
            {
                float queda = -Mathf.Min(vyMed, vyAnt);
                if (!grindando && !assentando && tAr >= aj.pousoArMin && queda >= aj.pousoVySom && Time.time - tUltPouso > 0.15f)
                {
                    float k = Mathf.Clamp01((queda - aj.pousoVyMin) / Mathf.Max(aj.pousoVyCheio - aj.pousoVyMin, 0.1f));
                    float vol = Mathf.Lerp(aj.pousoVolMin, aj.pousoVolMax, Mathf.Sqrt(k)) * abafa;
                    Tocar(Um(cPouso), vol, Random.Range(0.95f, 1.04f));
                    if (queda >= aj.pousoForteVy) Tocar(cPousoForte, vol * Mathf.Clamp01((queda - aj.pousoForteVy) / 2f + 0.5f), Random.Range(0.96f, 1.03f));
                    UltimoPousoVy = queda; UltimoPousoVol = vol; tUltPouso = Time.time; Pousos++;
                }
                tAr = 0f; vyMed = 0f;
            }
            // ---- remada: o pé tocou o chão
            if (remando && !remandoAnt)
            {
                Tocar(Um(cRemada), aj.remadaVol * Mathf.Lerp(1f, aj.remadaForte, sk.RemadaForte) * abafa, Random.Range(0.93f, 1.07f)); Remadas++;
            }
            // ---- grind: batida dos trucks ao encaixar
            if (grindando && !grindAnt) { Tocar(cGrindEntra, aj.grindEntraVol * abafa, Random.Range(0.95f, 1.05f)); Grinds++; }

            // ---- laço das rodas
            float v = Mathf.Abs(sk.Velocidade);
            float alvoR = 0f;
            if (!noAr && !grindando)
            {
                float k = Mathf.Clamp01((v - aj.rolarVMin) / Mathf.Max(aj.rolarVCheio - aj.rolarVMin, 0.1f));
                alvoR = Mathf.Pow(k, aj.rolarCurva) * aj.rolarVol * abafa;
            }
            gRolar = Mathf.MoveTowards(gRolar, alvoR, (alvoR > gRolar ? aj.rolarSobe : aj.rolarDesce) * dt);
            Laco(rolar, gRolar, Mathf.Lerp(aj.rolarTomDevagar, aj.rolarTomRapido, Mathf.Clamp01(v / aj.rolarVTomMax)));
            // ---- laço do grind
            float alvoG = grindando ? aj.grindVol * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(vHoriz / aj.grindVCheio)) * abafa : 0f;
            gGrind = Mathf.MoveTowards(gGrind, alvoG, (alvoG > gGrind ? 12f : 10f) * dt);
            Laco(grind, gGrind, Mathf.Lerp(aj.grindTomMin, aj.grindTomMax, Mathf.Clamp01(vHoriz / aj.grindVCheio)));

            noArAnt = noAr; remandoAnt = remando; grindAnt = grindando; vyAnt = vy;
        }

        static void Laco(AudioSource s, float g, float tom)
        {
            if (s.clip == null) return;
            s.volume = g; s.pitch = tom;
            if (g > 0.0005f) { if (!s.isPlaying) { s.time = Random.Range(0f, s.clip.length * 0.9f); s.Play(); } }
            else if (s.isPlaying) s.Stop();   // fonte parada não custa nada na mistura
        }

        void Calar(float dt)
        {
            gRolar = Mathf.MoveTowards(gRolar, 0f, aj.rolarDesce * dt); gGrind = Mathf.MoveTowards(gGrind, 0f, 10f * dt);
            if (rolar != null) Laco(rolar, gRolar, rolar.pitch);
            if (grind != null) Laco(grind, gGrind, grind.pitch);
        }

        /// <summary>Estado para o teste no Play.</summary>
        public static string Estado()
        {
            var i = Instancia; if (i == null) return "SomSkate: não existe";
            return $"SomSkate: ativo={(i.sk != null && i.sk.Ativo)} rolar vol={i.rolar.volume:F3} tom={i.rolar.pitch:F2} tocando={i.rolar.isPlaying} grind vol={i.grind.volume:F3} " +
                   $"pops={Pops} pousos={Pousos} (último {UltimoPousoVy:F1} m/s vol {UltimoPousoVol:F2}) remadas={Remadas} grinds={Grinds} grupo={(i.rolar.outputAudioMixerGroup != null ? i.rolar.outputAudioMixerGroup.name : "-")}";
        }
    }
}
