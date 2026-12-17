using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json.Linq;
using PipaVerse.Avatares;
using PipaVerse.Online;
using UnityEngine;

namespace PipaVerse
{
    public partial class Jogo
    {
        GrupoCidade grupoCidade;

        void AtualizarGrupoCidade()
        {
            var sala = GrupoOnline.SalaAtual;
            if (!ModoJogo.Online || sala == null || NoQuarto || jogador == null ||
                !GrupoOnline.SalaDaConta || (string)sala["modo"] == "treino" ||
                gameObject.scene.name != "ReeloCity" || (tela != TelaDemo.Jogo && tela != TelaDemo.Pausa))
            {
                grupoCidade?.Limpar();
                grupoCidade = null;
                return;
            }
            if (grupoCidade == null || grupoCidade.Sala != sala)
            {
                grupoCidade?.Limpar();
                grupoCidade = new GrupoCidade(sala);
            }
            if (grupoCidade.ReservaPerdida && !emTransicao && !voltandoAoMenu &&
                Application.CanStreamedLevelBeLoaded(Demo.TelaAbertura.CENA) && GrupoOnline.EsquecerReserva(sala))
            {
                voltandoAoMenu = true;
                grupoCidade.Limpar();
                grupoCidade = null;
                Demo.TelaAbertura.RetomarLobby();
                return;
            }
            grupoCidade.Passo(jogador.Posicao, jogador.transform.eulerAngles.y);
        }
    }

    // Presença visual. Nunca participa do combate, física ou inventário.
    internal sealed class GrupoCidade
    {
        sealed class Colega
        {
            public GameObject objeto;
            public Vector3 pos;
            public Quaternion rot;
            public long versao;
            public bool pronto;
            public float tentarEm = float.PositiveInfinity;
            public float visto;
        }

        readonly Dictionary<string, Colega> outros = new Dictionary<string, Colega>();
        readonly List<string> remover = new List<string>();
        public readonly JObject Sala;
        public bool ReservaPerdida { get; private set; }
        bool encerrado, consultando;
        float proxima;
        int falhasSeguidas, amostras, erros;
        double somaMs, maiorMs;

        public readonly VooCidade voo;
        public GrupoCidade(JObject sala)
        {
            Sala = sala;
            if ((string)sala["protocoloVoo"] == "comandos-v1")
                voo = new VooCidade(OnlineJogo.Conta.Cliente, (string)sala["id"]);
        }

        public void Limpar()
        {
            encerrado = true;
            voo?.Limpar();
            foreach (var o in outros.Values) Object.Destroy(o.objeto);
            outros.Clear();
        }

        public void Passo(Vector3 pos, float yaw)
        {
            voo?.Apresentar();
            float t = Time.unscaledTime;
            remover.Clear();
            float peso = 1f - Mathf.Exp(-Time.unscaledDeltaTime / 0.2f);
            foreach (var par in outros)
            {
                var o = par.Value;
                if (t - o.visto > 3f || o.objeto == null) { remover.Add(par.Key); continue; }
                var tr = o.objeto.transform;
                tr.SetPositionAndRotation(Vector3.Lerp(tr.position, o.pos, peso), Quaternion.Slerp(tr.rotation, o.rot, peso));
            }
            foreach (var id in remover) { Object.Destroy(outros[id].objeto); outros.Remove(id); }
            if (!consultando && t >= proxima)
            {
                proxima = t + 0.25f;
                Consultar(pos, yaw).Forget();
            }
        }

        async UniTaskVoid Consultar(Vector3 pos, float yaw)
        {
            consultando = true;
            double inicio = Time.realtimeSinceStartupAsDouble;
            try
            {
                var versoes = new JObject();
                foreach (var par in outros)
                    if (par.Value.pronto) versoes[par.Key] = par.Value.versao;
                var r = await GrupoOnline.Chamar("lobby_presenca", new JObject {
                    ["onde"]="mundo", ["salaId"]=(string)Sala["id"],
                    ["posicao"]=new JArray(pos.x,pos.y,pos.z,yaw), ["versoes"]=versoes
                }, false);
                if (encerrado || GrupoOnline.SalaAtual != Sala || !GrupoOnline.SalaDaConta) return;
                double ms = (Time.realtimeSinceStartupAsDouble - inicio) * 1000;
                somaMs += ms;
                maiorMs = System.Math.Max(maiorMs, ms);
                if (!r.Ok) erros++;
                if (++amostras >= 40)
                {
                    Debug.Log($"[RedeCidade] consultas={amostras} mediaMs={somaMs/amostras:F0} maxMs={maiorMs:F0} erros={erros}");
                    amostras = erros = 0;
                    somaMs = maiorMs = 0;
                }
                if (!r.Ok && r.transitorio)
                {
                    // Uma consulta por vez. Recuperar antes da expiração visual (3 s) em falhas breves.
                    falhasSeguidas = Mathf.Min(4, falhasSeguidas + 1);
                    proxima = Time.unscaledTime + 0.25f * (1 << (falhasSeguidas - 1));
                    return;
                }
                falhasSeguidas = 0;
                if (r.reservaPerdida)
                {
                    ReservaPerdida = true;
                    proxima = float.PositiveInfinity;
                    return;
                }
                if (!r.Ok || !(r.dados is JObject dados) || (string)dados["salaId"] != (string)Sala["id"] ||
                    !(dados["outros"] is JArray lista))
                {
                    // Versão antiga do serviço responde só com "visto".
                    proxima = Time.unscaledTime + 30f;
                    return;
                }
                Aplicar(lista);
            }
            finally { consultando = false; }
        }

        void Aplicar(JArray lista)
        {
            float agora = Time.unscaledTime;
            foreach (var item in lista)
            {
                if (!(item is JObject d) || !(d["pos"] is JArray v) || v.Count != 4) continue;
                var id = (string)d["id"];
                if (string.IsNullOrEmpty(id)) continue;
                var pos = new Vector3((float)v[0], (float)v[1], (float)v[2]);
                var rot = Quaternion.Euler(0, (float)v[3], 0);
                var ficha = (string)d["ficha"];
                long versao = (long?)d["versao"] ?? 0;
                if (!outros.TryGetValue(id, out var o) || o.versao != versao ||
                    (!o.pronto && agora >= o.tentarEm))
                {
                    if (string.IsNullOrEmpty(ficha)) continue;
                    if (o != null) Object.Destroy(o.objeto);
                    else if (outros.Count >= 3) continue;
                    o = new Colega { objeto = new GameObject("ColegaDaSala"), versao = versao };
                    o.objeto.transform.SetPositionAndRotation(pos, rot);
                    outros[id] = o;
                    Montar(o, ficha).Forget();
                }
                o.pos = pos;
                o.rot = rot;
                o.visto = agora;
            }
            foreach (var o in outros.Values)
                if (o.objeto != null) o.objeto.SetActive(o.visto == agora);
        }

        async UniTaskVoid Montar(Colega o, string ficha)
        {
            var go = o.objeto;
            go.layer = Tri.CamadaJogador;
            var p = go.AddComponent<Personagem>();
            p.aguardarHumanoide = true;
            p.enabled = false;
            var av = go.AddComponent<AvatarJogador>();
            av.Configurar(Tri.CamadaJogador);
            try
            {
                await av.Carregar(ficha);
                if (encerrado || go == null || av == null) return;
                if (av.Raiz != null && !av.Pronto) av.UsarRigProprioNpc(p, 0f);
                o.pronto = av.Pronto;
            }
            finally
            {
                if (!o.pronto && !encerrado && go != null)
                {
                    o.tentarEm = Time.unscaledTime + 2f;
                    if (av != null) av.Descartar();
                }
            }
        }
    }

    // A cidade recebe comandos. Somente o estado confirmado pode cortar a pipa.
    internal sealed class VooCidade
    {
        readonly ClienteServidor cliente;
        readonly string usuario, sala;
        int sequencia, tick, lancamento = -1;
        int lancamentoPendente, lancamentoCortado = -1;
        JObject pendente;
        bool ocupado, fechado, puxou;
        float proxima;
        Pipa remota;
        Vector3 mao, ponta;
        string colega;
        public VooCidade(ClienteServidor cliente, string sala)
        {
            this.cliente = cliente;
            this.sala = sala;
            usuario = cliente.Sessao.userId;
        }

        public void Limpar()
        {
            fechado = true;
            remota?.Destruir();
            remota = null;
        }

        public void Apresentar()
        {
            if (!fechado && remota != null && cliente.Sessao?.userId == usuario)
                remota.MostrarReplica(mao, ponta, Time.unscaledDeltaTime);
        }

        public void Passo(Pipa local, ControlesPipa comando, Vento vento)
        {
            if (fechado || local == null || cliente.Sessao?.userId != usuario) return;
            if (!local.Active && local.state != EstadoPipa.Cortada) return;
            if (local.Lancamento != lancamento)
            {
                // A sequência pertence ao jogador na cidade. Repetir o comando pendente sem alterações.
                lancamento = local.Lancamento;
                puxou = false;
            }
            puxou |= comando.puxoes > 0 || comando.baixar;
            if (ocupado || Time.unscaledTime < proxima) return;
            proxima = Time.unscaledTime + 0.1f;
            Enviar(local, comando, vento).Forget();
        }

        static Vector3 Vetor(JToken v)
        {
            if (!(v is JArray a) || a.Count != 3) throw new System.FormatException();
            var p = new Vector3((float)a[0], (float)a[1], (float)a[2]);
            if (!(p.sqrMagnitude < 1e10f)) throw new System.FormatException();
            return p;
        }

        async UniTaskVoid Enviar(Pipa local, ControlesPipa comando, Vento vento)
        {
            ocupado = true;
            try
            {
                if (pendente == null)
                {
                    lancamentoPendente = lancamento;
                    pendente = new JObject { ["salaId"]=sala, ["seq"]=sequencia+1,
                        ["puxar"]=puxou, ["recolher"]=comando.pull, ["direcao"]=Mathf.Clamp(comando.steer,-1f,1f) };
                    puxou = false;
                }
                var r = await cliente.ChamarRpc("cidade_passo", pendente, true);
                if (fechado || cliente.Sessao?.userId != usuario) return;
                if ((string)r["salaId"] != sala || !(r["pipas"] is JArray lista) || lista.Count != 2 ||
                    (int)r["tick"] <= tick) throw new System.FormatException();
                var eu = lista[(string)lista[0]["id"] == usuario ? 0 : 1];
                var outro = lista[eu == lista[0] ? 1 : 0];
                string id = (string)outro["id"];
                if ((string)eu["id"] != usuario || string.IsNullOrEmpty(id) || id == usuario ||
                    (colega != null && colega != id)) throw new System.FormatException();
                var m = Vetor(outro["mao"]); var p = Vetor(outro["ponta"]);
                int mm = (int)eu["linhaMm"];
                if (mm < 0 || mm > 10000000 || Mathf.Abs(Vector3.Distance(m,p)*1000-(int)outro["linhaMm"]) > 2 ||
                    Mathf.Abs(Vector3.Distance(Vetor(eu["mao"]),Vetor(eu["ponta"]))*1000-mm) > 2)
                    throw new System.FormatException();
                tick = (int)r["tick"];
                sequencia++;
                pendente = null;
                colega = id;
                mao = m; ponta = p;
                if (remota == null)
                {
                    remota = new Pipa(vento, Color.cyan);
                    remota.MostrarReplica(mao, ponta, 0);
                }
                // comandos-v1 mantém a fase solta nos passos seguintes, inclusive nos recortes.
                if ((string)eu["fase"] == "solta")
                {
                    if (lancamentoCortado < 0) lancamentoCortado = lancamentoPendente;
                    if (local.Lancamento == lancamentoCortado && lancamento == lancamentoCortado)
                        local.AplicarCorteCidade(mm*0.001f);
                }
                else if ((string)eu["fase"] == "controlada") lancamentoCortado = -1;
            }
            catch (ErroOnline e)
            {
                proxima = Time.unscaledTime + 1f;
                if (!e.Transitorio) Limpar();
            }
            catch (System.Exception) { Limpar(); }
            finally { ocupado = false; }
        }
    }

}
