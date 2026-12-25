using System.IO;
using System.Text;

namespace FrontierParser.Core
{
    internal static class AtomicFile
    {
        /// <summary>Grava em um arquivo temporário e troca no fim, para nunca deixar o destino pela metade.</summary>
        public static void Write(string path, string content)
        {
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, content, new UTF8Encoding(false));

            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
    }
}
