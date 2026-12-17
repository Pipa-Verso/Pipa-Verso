using System.IO;
using UnityEngine;

namespace PipaVerse.Historia
{
    /// <summary>
    /// Onde o progresso do jogador fica guardado. Hoje é local (arquivo JSON); quando o servidor online for
    /// escolhido (decisão do devops, 15/10/2026), basta outra implementação desta interface — o resto do jogo
    /// não muda.
    /// </summary>
    public interface IArmazenamento
    {
        /// <summary>Texto guardado na chave, ou "" se não existir.</summary>
        string Ler(string chave);
        /// <summary>Grava o texto inteiro da chave (substitui o anterior).</summary>
        void Gravar(string chave, string texto);
        void Apagar(string chave);
    }

    /// <summary>
    /// Arquivo por chave em persistentDataPath/save. Grava num .tmp e troca de uma vez (com .bak), para que
    /// fechar o jogo no meio da gravação nunca deixe um save pela metade.
    /// </summary>
    public class ArmazenamentoLocal : IArmazenamento
    {
        readonly string pasta;

        public ArmazenamentoLocal(string pasta = null)
        {
            this.pasta = pasta ?? Path.Combine(Application.persistentDataPath, "save");
            Directory.CreateDirectory(this.pasta);
        }

        string Arquivo(string chave) => Path.Combine(pasta, chave + ".json");

        public string Ler(string chave)
        {
            var a = Arquivo(chave);
            try
            {
                if (File.Exists(a)) return File.ReadAllText(a);
                if (File.Exists(a + ".bak")) return File.ReadAllText(a + ".bak");
            }
            catch (IOException e) { Debug.LogWarning($"[Save] falha ao ler {chave}: {e.Message}"); }
            return "";
        }

        public void Gravar(string chave, string texto)
        {
            var a = Arquivo(chave);
            var tmp = a + ".tmp";
            File.WriteAllText(tmp, texto);
            if (File.Exists(a)) File.Replace(tmp, a, a + ".bak");
            else File.Move(tmp, a);
        }

        public void Apagar(string chave)
        {
            var a = Arquivo(chave);
            foreach (var f in new[] { a, a + ".bak", a + ".tmp" })
                if (File.Exists(f)) File.Delete(f);
        }
    }

    /// <summary>Armazenamento em uso pelo jogo (trocar aqui quando o servidor existir).</summary>
    public static class Persistencia
    {
        static IArmazenamento atual;
        public static IArmazenamento Atual
        {
            get => atual ??= new ArmazenamentoLocal();
            set => atual = value;
        }
    }
}
