using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// TRA-11: gravação de rota no formato do carrec*.rrr do GTA IV — quadros de 32 bytes a ~4,2 Hz (236 ms):
    /// uint32 tempo_ms · int16 vel[3] (m/s × 16383,5 / 60) · int8 direita[3] · int8 topo[3] (× 127) · int8 volante ·
    /// uint8 acelerador · uint8 freio · uint8 freio-de-mão · float pos[3].
    /// Pôr num carro, BMX, skate ou no jogador e apertar a tecla (F9) para gravar/parar; salva em
    /// persistentDataPath/rotas/&lt;nome&gt;.rrr. Serve para fuga/perseguição de missão e o ônibus "de linha" passando sempre igual.
    /// Pedais: quem dirige pode preencher <see cref="volante"/>, <see cref="acelerador"/>, <see cref="freio"/>; senão saem da velocidade.
    /// </summary>
    public class GravadorRota : MonoBehaviour
    {
        public const float PASSO = 0.236f;           // ~4,2 Hz
        public const float ESCALA_VEL = 16383.5f / 60f;
        public string nome = "rota";
        public bool usarTecla = true;                 // F9 grava/para
        [Range(-1f, 1f)] public float volante; [Range(0f, 1f)] public float acelerador, freio; public bool freioDeMao;

        public bool Gravando { get; private set; }
        readonly List<byte[]> quadros = new List<byte[]>();
        float t0, proximo; Vector3 posAnt; float vAnt;

        void Update()
        {
            if (usarTecla && Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame) { if (Gravando) Parar(); else Iniciar(); }
            if (!Gravando || Time.time < proximo) return;
            proximo += PASSO;
            Gravar();
        }

        public void Iniciar() { quadros.Clear(); t0 = Time.time; proximo = Time.time; posAnt = transform.position; Gravando = true; Debug.Log($"[GTA4/Rota] gravando '{nome}'"); }

        public string Parar()
        {
            Gravando = false;
            var dir = Path.Combine(Application.persistentDataPath, "rotas"); Directory.CreateDirectory(dir);
            var arq = Path.Combine(dir, nome + ".rrr");
            using (var fs = File.Create(arq)) foreach (var q in quadros) fs.Write(q, 0, q.Length);
            Debug.Log($"[GTA4/Rota] '{nome}': {quadros.Count} quadros ({quadros.Count * 32} bytes) em {arq}");
            return arq;
        }

        void Gravar()
        {
            var rb = GetComponent<Rigidbody>();
            var p = transform.position;
            var vel = rb != null && !rb.isKinematic ? rb.linearVelocity : (p - posAnt) / PASSO;
            posAnt = p;
            float v = vel.magnitude;
            float ac = acelerador, fr = freio;
            if (ac == 0f && fr == 0f) { float dv = (v - vAnt) / PASSO; ac = Mathf.Clamp01(dv / 2f); fr = Mathf.Clamp01(-dv / 3f); }
            vAnt = v;
            var b = new byte[32];
            using (var w = new BinaryWriter(new MemoryStream(b)))
            {
                w.Write((uint)Mathf.RoundToInt((Time.time - t0) * 1000f));
                w.Write(Q16(vel.x)); w.Write(Q16(vel.y)); w.Write(Q16(vel.z));
                var dx = transform.right; var up = transform.up;
                w.Write(Q8(dx.x)); w.Write(Q8(dx.y)); w.Write(Q8(dx.z));
                w.Write(Q8(up.x)); w.Write(Q8(up.y)); w.Write(Q8(up.z));
                w.Write(Q8(volante)); w.Write((byte)Mathf.RoundToInt(ac * 255f)); w.Write((byte)Mathf.RoundToInt(fr * 255f)); w.Write((byte)(freioDeMao ? 255 : 0));
                w.Write(p.x); w.Write(p.y); w.Write(p.z);
            }
            quadros.Add(b);
        }

        static short Q16(float v) => (short)Mathf.Clamp(Mathf.RoundToInt(v * ESCALA_VEL), short.MinValue, short.MaxValue);
        static sbyte Q8(float v) => (sbyte)Mathf.Clamp(Mathf.RoundToInt(v * 127f), -127, 127);

        // ------------------------------------------------------------ leitura (também para o reprodutor)
        public struct Quadro { public float t; public Vector3 vel, direita, topo, pos; public float volante, acelerador, freio; public bool freioDeMao; }

        public static List<Quadro> Ler(byte[] dados)
        {
            var l = new List<Quadro>(dados.Length / 32);
            using (var r = new BinaryReader(new MemoryStream(dados)))
                while (r.BaseStream.Position + 32 <= dados.Length)
                {
                    var q = new Quadro { t = r.ReadUInt32() / 1000f };
                    q.vel = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / ESCALA_VEL;
                    q.direita = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()) / 127f;
                    q.topo = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()) / 127f;
                    q.volante = r.ReadSByte() / 127f; q.acelerador = r.ReadByte() / 255f; q.freio = r.ReadByte() / 255f; q.freioDeMao = r.ReadByte() > 127;
                    q.pos = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    l.Add(q);
                }
            return l;
        }
    }
}
