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
            this.pasta = pasta ?? PastaTeste() ?? Path.Combine(Application.persistentDataPath, "save");
            Directory.CreateDirectory(this.pasta);
        }

        /// <summary>
        /// 06/11/2026 (agente RR, o Novo Jogo do teste de memória gravou por cima do save real): SÓ PARA TESTE, <c>-save-pasta &lt;dir&gt;</c>
        /// na linha de comando troca a pasta do save (o jogo lê e grava lá; o save do jogador não é tocado). Sem o argumento, nada muda.
        /// </summary>
        static string PastaTeste()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-save-pasta");
            if (i < 0 || i + 1 >= a.Length || string.IsNullOrWhiteSpace(a[i + 1])) return null;
            Debug.Log("[Save] TESTE: pasta do save trocada para " + a[i + 1]);
            return a[i + 1];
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
