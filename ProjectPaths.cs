using System.IO;

namespace QLearningConsole
{
    /// Centraliza las rutas generadas para que sean estables al ejecutar desde IDE o terminal.
    public static class ProjectPaths
    {
        /// Busca hacia arriba la carpeta que contiene el proyecto .NET.
        public static string FindProjectRoot()
        {
            string? directory = Directory.GetCurrentDirectory();

            while (!string.IsNullOrWhiteSpace(directory))
            {
                if (File.Exists(Path.Combine(directory, "QLearningConsole.csproj")))
                {
                    return directory;
                }

                directory = Directory.GetParent(directory)?.FullName;
            }

            return Directory.GetCurrentDirectory();
        }

        /// Construye una ruta dentro de la carpeta results del proyecto.
        public static string BuildResultsPath(params string[] segments)
        {
            string path = Path.Combine(FindProjectRoot(), "results");

            foreach (string segment in segments)
            {
                path = Path.Combine(path, segment);
            }

            return path;
        }

        /// Resuelve un fichero relativo probando primero el directorio actual y luego la raíz del proyecto.
        public static string ResolveInputFile(string path)
        {
            if (Path.IsPathRooted(path) || File.Exists(path))
            {
                return path;
            }

            return Path.Combine(FindProjectRoot(), path);
        }
    }
}
