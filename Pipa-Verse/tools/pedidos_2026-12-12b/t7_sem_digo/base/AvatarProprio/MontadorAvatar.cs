using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PipaVerse.AvatarProprio
{
    /// <summary>
    /// Monta um avatar a partir de uma ficha (mesmo JSON das fichas Genies: equippedAssetIds, colors, bodyAttributes) usando só o
    /// catálogo local (13/10/2026). Cria o esqueleto padrão; as peças, o corpo e as cores ficam com o <see cref="AvatarMontado"/>.
    /// </summary>
    public static class MontadorAvatar
    {
        /// <summary>Peça de forma masculina do Genies: presente na ficha = corpo e roupas na versão masculina.</summary>
        public const string IdMasculino = "AvatarBase/recmdZ4c4ENEO817";
        public const string IdBaseFeminina = "AvatarBase/recmDqoKYpEG1TQV";
        public const string IdOlhos = "AvatarEyes/recmDYzqDfy87Fwx";

        /// <summary>Ficha decodificada.</summary>
        public class Ficha
        {
            public List<string> pecas = new List<string>();
            public Dictionary<string, Color> cores = new Dictionary<string, Color>();
            public Dictionary<string, float> atributos = new Dictionary<string, float>();
            public string genero, tamanho;
            /// <summary>Rosto próprio (16/10/2026, personagens da história): ossos do rosto ×realce, inclinação do olho em graus
            /// (+ = canto de fora para cima) e cara de repouso (formas FACS 0…1, usadas pela ExpressaoFacial).</summary>
            public float realce = 1f, olhoInclina;
            public Dictionary<string, float> jeito = new Dictionary<string, float>();
        }

        /// <summary>Lê o JSON de ficha (formato Genies 2-0-0 + bloco "pipaverse" com gênero/tamanho do corpo).</summary>
        public static Ficha Ler(string json)
        {
            var f = new Ficha();
            if (string.IsNullOrEmpty(json)) return f;
            Newtonsoft.Json.Linq.JObject o;
            try { o = Newtonsoft.Json.Linq.JObject.Parse(json); }
            catch (System.Exception e) { Debug.LogWarning("AvatarProprio: ficha inválida: " + e.Message); return f; }
            if (o["equippedAssetIds"] is Newtonsoft.Json.Linq.JArray ids)
                foreach (var i in ids) f.pecas.Add((string)i);
            if (o["colors"] is Newtonsoft.Json.Linq.JObject cs)
                foreach (var kv in cs)
                    f.cores[kv.Key] = new Color((float?)kv.Value["r"] ?? 0f, (float?)kv.Value["g"] ?? 0f, (float?)kv.Value["b"] ?? 0f, (float?)kv.Value["a"] ?? 1f);
            if (o["bodyAttributes"] is Newtonsoft.Json.Linq.JObject at)
                foreach (var kv in at) { try { f.atributos[kv.Key] = (float)kv.Value; } catch { } }
            if (o["pipaverse"] is Newtonsoft.Json.Linq.JObject pv)
            {
                f.genero = (string)pv["genero"]; f.tamanho = (string)pv["tamanho"];
                if (pv["rosto"] is Newtonsoft.Json.Linq.JObject ro)
                {
                    f.realce = (float?)ro["realce"] ?? 1f; f.olhoInclina = (float?)ro["olhoInclina"] ?? 0f;
                    if (ro["jeito"] is Newtonsoft.Json.Linq.JObject je)
                        foreach (var kv in je) { try { f.jeito[kv.Key] = (float)kv.Value; } catch { } }
                }
            }
            return f;
        }

        /// <summary>Escreve a ficha no mesmo formato (as fichas antigas e as novas são intercambiáveis).</summary>
        public static string Escrever(IEnumerable<string> pecas, IDictionary<string, Color> cores, IDictionary<string, float> atributos, string genero, string tamanho,
                                      float realce = 1f, float olhoInclina = 0f, IDictionary<string, float> jeito = null)
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder("{\"JsonVersion\":\"2-0-0\",\"equippedAssetIds\":[");
            sb.Append(string.Join(",", pecas.Select(p => "\"" + p + "\"")));
            sb.Append("],\"colors\":{");
            sb.Append(string.Join(",", cores.Select(kv => $"\"{kv.Key}\":{{\"r\":{kv.Value.r.ToString("R", ci)},\"g\":{kv.Value.g.ToString("R", ci)},\"b\":{kv.Value.b.ToString("R", ci)},\"a\":{kv.Value.a.ToString("R", ci)}}}")));
            sb.Append("},\"bodyAttributes\":{");
            sb.Append(string.Join(",", atributos.Select(kv => $"\"{kv.Key}\":{kv.Value.ToString("R", ci)}")));
            sb.Append("},\"equippedTattooIds\":{},\"pipaverse\":{\"genero\":\"").Append(genero ?? "").Append("\",\"tamanho\":\"").Append(tamanho ?? "").Append("\"");
            if (!Mathf.Approximately(realce, 1f) || !Mathf.Approximately(olhoInclina, 0f) || (jeito != null && jeito.Count > 0))
            {
                sb.Append(",\"rosto\":{\"realce\":").Append(realce.ToString("R", ci)).Append(",\"olhoInclina\":").Append(olhoInclina.ToString("R", ci)).Append(",\"jeito\":{");
                if (jeito != null) sb.Append(string.Join(",", jeito.Select(kv => $"\"{kv.Key}\":{kv.Value.ToString("R", ci)}")));
                sb.Append("}}");
            }
            sb.Append("}}");
            return sb.ToString();
        }

        /// <summary>Ficha mínima (corpo base + olhos) para quem não tem ficha salva.</summary>
        public static string FichaPadrao(bool masculino = true) =>
            Escrever(masculino ? new[] { IdBaseFeminina, IdOlhos, IdMasculino } : new[] { IdBaseFeminina, IdOlhos },
                     new Dictionary<string, Color>(), new Dictionary<string, float>(), masculino ? "Male" : "Female", "");

        /// <summary>Monta o avatar e devolve a raiz (com Animator humanoide). Peças fora do catálogo vão para <paramref name="faltando"/>.</summary>
        public static GameObject Montar(string json, string nome, List<string> faltando = null, bool baixo = false)
        {
            var cat = baixo && CatalogoAvatar.Baixo != null ? CatalogoAvatar.Baixo : CatalogoAvatar.Instancia;
            if (cat == null || cat.esqueleto == null) { Debug.LogError("AvatarProprio: catálogo ausente (Resources/AvatarProprio/Catalogo)"); return null; }
            var ficha = Ler(string.IsNullOrEmpty(json) ? FichaPadrao() : json);
            var raiz = Object.Instantiate(cat.esqueleto);
            raiz.name = nome;
            var estado = raiz.AddComponent<AvatarMontado>();
            estado.baixo = baixo;
            estado.Iniciar();
            estado.pecas.AddRange(ficha.pecas);
            foreach (var kv in ficha.cores) estado.cores[kv.Key] = kv.Value;
            foreach (var kv in ficha.atributos) estado.atributos[kv.Key] = kv.Value;
            estado.genero = !string.IsNullOrEmpty(ficha.genero) ? ficha.genero : ficha.pecas.Contains(IdMasculino) ? "Male" : "Female";
            estado.tamanho = ficha.tamanho ?? "";
            estado.realceRosto = ficha.realce; estado.olhoInclina = ficha.olhoInclina;
            foreach (var kv in ficha.jeito) estado.jeito[kv.Key] = kv.Value;
            estado.Remontar(faltando);
            return raiz;
        }
    }
}
