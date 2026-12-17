using System.Collections.Generic;
using System.IO;
using System.Linq;
using PipaVerse.Audio;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.EditorTools
{
    /// <summary>
    /// 13/10/2026: monta Resources/BancoSons.asset com os sons dos pacotes grátis importados (Vehicle_Essentials, Footsteps -
    /// Essentials, Nature - Essentials, Gregor Quendel, Deadly Kombat Free, Animals!, DogBarks, Water Splash, Shapeforms) e acerta a
    /// importação: ambientes longos em streaming (Vorbis), efeitos curtos em mono comprimidos na memória.
    /// </summary>
    public static class BancoSonsGerar
    {
        const string Saida = "Assets/PipaVerse/Resources/BancoSons.asset";

        [MenuItem("PipaVerse/Sons/Gerar banco de sons")]
        public static string Gerar()
        {
            var b = AssetDatabase.LoadAssetAtPath<BancoSons>(Saida);
            bool novo = b == null;
            if (novo) b = ScriptableObject.CreateInstance<BancoSons>();
            var faltou = new List<string>();

            AudioClip Um(string caminho, bool longo)
            {
                var p = "Assets/" + caminho;
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                if (c == null) { faltou.Add(caminho); return null; }
                Importacao(p, longo);
                return c;
            }
            AudioClip[] Varios(string pasta, string filtro = null, bool longo = false, bool normalizar = true)
            {
                var dir = "Assets/" + pasta;
                if (!AssetDatabase.IsValidFolder(dir)) { faltou.Add(pasta); return new AudioClip[0]; }
                var l = AssetDatabase.FindAssets("t:AudioClip", new[] { dir })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => filtro == null || System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(p), filtro))
                    .OrderBy(p => p).ToList();
                foreach (var p in l) Importacao(p, longo, normalizar);
                return l.Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(c => c != null).ToArray();
            }

            const string G = "Gregor Quendel - Free General Ambience Sounds/", N = "Nature - Essentials/", V = "Vehicle_Essentials/",
                K = "Deadly Kombat Free version/", F = "Footsteps - Essentials/", W = "Rocklynn Productions - Water Splash Pack/";
            string Achar(string raiz, string nome)
            {
                var a = AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(nome) + " t:AudioClip", new[] { "Assets/" + raiz.TrimEnd('/') })
                    .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileName(p) == nome);
                return a != null ? a.Substring("Assets/".Length) : raiz + nome;
            }

            // 18/11/2026 (T11, "pássaro estourando"): versões tratadas (agudos −6 dB, picos comprimidos, mesmo RMS) — tools/pedidos_2026-11-18b/t11_sons_cidade/tratar_ambiente.py
            b.ambienteDia = Um("PipaVerse/Audio/Ambiente/cidade_dia_eq.ogg", true);
            b.passarosDia = Um("PipaVerse/Audio/Ambiente/passaros_eq.ogg", true);
            b.ambienteNoite = Um(Achar(N, "Ambiance_Night_Loop_Stereo.wav"), true);
            b.grilosNoite = Um(Achar(N, "Ambiance_Cicadas_Loop_Stereo.wav"), true);
            b.vento = Um(Achar(N, "Ambiance_Wind_Calm_Loop_Stereo.wav"), true);
            b.criancasBrincando = Um("PipaVerse/Audio/Ambiente/criancas_eq.ogg", true);   // T11: gritaria tratada
            b.elevador = Um(Achar(G, "Elevator ride.wav"), true);

            // chuva (18/10/2026, etapa 2): laços longos em streaming; trovões curtos em memória
            b.chuvaFraca = Um(Achar(N, "Ambiance_Rain_Calm_Loop_Stereo.wav"), true);
            b.chuvaForte = Um(Achar(N, "Ambiance_Rain_Strong_Loop_Stereo.wav"), true);
            b.chuvaTelhadoMetal = Um(Achar(G, "Rain - Falling on a metal roof.wav"), true);
            b.trovoada = Um(Achar("Free Pack/", "Thunder strikes 30 second- Loop.wav"), true);
            b.trovoes = new[]
            {
                Um(Achar(G, "Thunder - Lightning - I - Without rain, wind, background noise.wav"), false),
                Um(Achar(G, "Thunder - Lightning - II - Without rain, wind, background noise.wav"), false),
                Um(Achar(G, "Thunder - Lightning - III - Without rain, wind, background noise.wav"), false),
            }.Where(c => c != null).ToArray();

            b.motorParado = Um(Achar(V, "Vehicle_Car_Engine_Idle_Exterior_Loop_01.wav"), false);
            b.motorAndando = Um(Achar(V, "Vehicle_Car_Drive_Exterior_Short_Loop.wav"), false);
            b.onibusAndando = Um(Achar(V, "Vehicle_Van_Drive_Exterior_Loop_01.wav"), false);
            b.buzina = new[] { Um(Achar(V, "Vehicle_Car_Horn_Exterior.wav"), false) }.Where(c => c != null).ToArray();

            b.socoAr = Varios(K.TrimEnd('/'), "^punch_.*whoosh");
            b.chuteAr = Varios(K.TrimEnd('/'), "^kick_.*whoosh");
            b.acertoRosto = Varios(K.TrimEnd('/'), "^face_hit_(small|Large)");
            b.acertoCorpo = Varios(K.TrimEnd('/'), "^body_hit_(small|large)");

            // T11 (18/11): bichos SEM normalizar — o Normalize do Unity (no Force To Mono de clipe estéreo) jogava o pico a 0 dBFS
            // (medido no Play: miado de −19 dBFS saía a −3, galinha de −8 a −3)
            b.cao = Varios("DogBarks 1.0", "_M_", normalizar: false);
            b.gato = Varios("Animals!/Wavs/Cat", "meow|affirmative|interogative", normalizar: false);
            b.galinha = Varios("Animals!/Wavs/Chicken", normalizar: false);
            b.pombo = Varios("Animals!/Wavs/Pidgeon", normalizar: false);

            b.cairNaAgua = Varios(W.TrimEnd('/'), "^WaterSplash_In_Short");
            b.sairDaAgua = Varios(W.TrimEnd('/'), "^WaterEmerge_Out");
            b.mergulhar = Um(Achar(W, "WaterSubmerge_In.wav"), false);
            b.embaixoDagua = Um(Achar(W, "Underwater_Long.wav"), true);

            b.moedas = Varios("Shapeforms Audio Free Sound Effects", "^(Coins In Sack Dropped on Wood|Coin Dropped on Wood|Coins_Bottlecaps|Coin Flung)");

            var chaos = new[] { "Rock", "Grass", "DirtyGround", "Gravel", "Wood", "Metal", "Tile", "Sand", "Water", "Mud", "Leaves" };
            b.passos = chaos.Select(c => new BancoSons.Passos
            {
                chao = c,
                andar = Varios(F + "Footsteps_" + c + "/Footsteps_" + c + "_Walk"),
                correr = Varios(F + "Footsteps_" + c + "/Footsteps_" + c + "_Run"),
                pular = Varios(F + "Footsteps_" + c + "/Footsteps_" + c + (c == "DirtyGround" ? "_Land" : "_Jump")),
            }).ToArray();

            BancoSons.Voz Voz(string s)
            {
                var r = "Voices - Essentials/Voice_" + s + "/Voice_" + s + "_";
                return new BancoSons.Voz
                {
                    ataque = Varios(r + "Attack"),
                    apanhar = Varios(r + "Hit"),
                    dor = Varios(r + "Pain"),
                    pular = Varios(r + "Jump&Land", "_Jump_"),
                    pousar = Varios(r + "Jump&Land", "_Land_"),
                    folego = Varios(r + "Breath", "_Gasp_"),
                    susto = Varios(r + "Breath", "_Shocked_"),
                    risada = Varios(r + "Expressions", "_Laugh_Short_"),
                    suspiro = Varios(r + "Expressions", "_Sigh_"),
                    tosse = Varios(r + "Cough"),
                    pigarro = Varios(r + "Throat_Cleaning"),
                };
            }
            b.vozHomem = Voz("Male");
            b.vozMulher = Voz("Female");

            if (novo) AssetDatabase.CreateAsset(b, Saida);
            EditorUtility.SetDirty(b);
            AssetDatabase.SaveAssets();
            var msg = $"BancoSons: {b.passos.Sum(p => p.andar.Length + p.correr.Length)} passos, {b.cao.Length} cães, {b.gato.Length} gatos, {b.galinha.Length} galinhas, " +
                      $"{b.socoAr.Length + b.chuteAr.Length + b.acertoRosto.Length + b.acertoCorpo.Length} luta, {b.moedas.Length} moedas, " +
                      $"vozes H {b.vozHomem.ataque.Length}/{b.vozHomem.apanhar.Length}/{b.vozHomem.pular.Length}/{b.vozHomem.risada.Length}/{b.vozHomem.tosse.Length} " +
                      $"M {b.vozMulher.ataque.Length}/{b.vozMulher.apanhar.Length}/{b.vozMulher.pular.Length}/{b.vozMulher.risada.Length}/{b.vozMulher.tosse.Length}" +
                      (faltou.Count > 0 ? "\nFALTOU: " + string.Join(" | ", faltou) : "");
            Debug.Log(msg);
            return msg;
        }

        /// <summary>Longos (ambiente) em streaming; curtos em mono, comprimidos na memória.</summary>
        static void Importacao(string caminho, bool longo, bool normalizar = true)
        {
            var imp = AssetImporter.GetAtPath(caminho) as AudioImporter;
            if (imp == null) return;
            var s = imp.defaultSampleSettings;
            var antes = (s.loadType, s.compressionFormat, s.quality, imp.forceToMono, imp.loadInBackground);
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = longo ? 0.45f : 0.6f;
            s.loadType = longo ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
            s.sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate;
            imp.defaultSampleSettings = s;
            imp.forceToMono = !longo;
            imp.loadInBackground = longo;
            // T11 (18/11): Normalize (só age com Force To Mono) = pico a 0 dBFS; desligado nos bichos (nível natural da gravação)
            var so = new SerializedObject(imp); var pn = so.FindProperty("normalize") ?? so.FindProperty("m_Normalize");
            bool mudouNorm = false;
            if (pn != null && pn.boolValue != (normalizar || longo)) { pn.boolValue = normalizar || longo; so.ApplyModifiedPropertiesWithoutUndo(); mudouNorm = true; }
            if (mudouNorm || antes != (s.loadType, s.compressionFormat, s.quality, imp.forceToMono, imp.loadInBackground)) imp.SaveAndReimport();
        }
    }
}
