using System;
using System.Globalization;

namespace QLearningConsole
{
    public class Program
    {
        public static void Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            Console.InputEncoding = System.Text.Encoding.UTF8;
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            Console.WriteLine("======================================================");
            Console.WriteLine("  Práctica 3 - Aprendizaje Reforzado (SARSA/Q-Learning)");
            Console.WriteLine("======================================================");
            Console.WriteLine();

            if (HasBenchmarkArgument(args))
            {
                BenchmarkRunner.RunDefault();
                return;
            }

            Maze env = ReadMaze();
            ExperimentConfig config = ReadConfig();

            env.RewardGoal = ReadDouble("Recompensa meta", 100.0);
            env.RewardStep = ReadDouble("Recompensa por movimiento", -1.0);
            env.RewardPit = ReadDouble("Recompensa por pozo", -100.0);
            env.RewardCoin = ReadDouble("Recompensa base por moneda", 10.0);

            Console.WriteLine("Mapa:");
            Visualizer.PrintMaze(env);

            ExperimentResult result = Experiment.Run(env, config);
            Experiment.PrintSummary(result);

            if (result.Agent is not null)
            {
                Console.WriteLine();
                Visualizer.PrintQTable(result.Agent, env);
                Console.WriteLine();
                Visualizer.PrintHeatmap(result.Agent, env);
                Console.WriteLine();
                Visualizer.PrintPolicy(result.Agent, env);
            }

            string csvPath = ReadString("Ruta CSV de salida", BuildDefaultCsvPath(config));
            Experiment.ExportCsv(result, csvPath);
            Console.WriteLine($"CSV exportado en: {csvPath}");
        }

        /// Lee la configuración de entrenamiento desde consola.
        private static ExperimentConfig ReadConfig()
        {
            return new ExperimentConfig
            {
                Algo = ReadAlgorithm("Algoritmo (Q-Learning | SARSA)", Algorithm.QLearning),
                Alpha = ReadDouble("Learning rate alpha", 0.1),
                Gamma = ReadDouble("Discount rate gamma", 0.95),
                EpsilonStart = ReadDouble("Epsilon inicial", 1.0),
                EpsilonEnd = ReadDouble("Epsilon final", 0.05),
                Episodes = ReadInt("Número de episodios", 500),
                MaxStepsPerEpisode = ReadInt("Máximo de pasos por episodio", 500),
                Seed = ReadInt("Semilla aleatoria", 42)
            };
        }

        /// Lee el mapa que se usará como entorno de entrenamiento.
        private static Maze ReadMaze()
        {
            string option = ReadString("Mapa (base | hazards | file)", "base").Trim().ToLowerInvariant();

            return option switch
            {
                "hazards" => Maze.BuildDefault5x5WithHazards(),
                "file" => Maze.LoadFromFile(ProjectPaths.ResolveInputFile(ReadString("Ruta del fichero de mapa", "mapa_ejemplo.txt"))),
                _ => Maze.BuildDefault5x5()
            };
        }

        /// Lee el algoritmo elegido y acepta variantes habituales de escritura.
        private static Algorithm ReadAlgorithm(string prompt, Algorithm defaultValue)
        {
            while (true)
            {
                string value = ReadString(prompt, defaultValue.ToString()).Trim().ToLowerInvariant();

                if (value is "q" or "qlearning" or "q-learning")
                {
                    return Algorithm.QLearning;
                }

                if (value is "s" or "sarsa")
                {
                    return Algorithm.Sarsa;
                }

                Console.WriteLine("Valor no válido. Escribe Q-Learning o SARSA.");
            }
        }

        /// Lee un número decimal y usa el valor por defecto si la entrada está vacía.
        private static double ReadDouble(string prompt, double defaultValue)
        {
            while (true)
            {
                string value = ReadString(prompt, defaultValue.ToString(CultureInfo.InvariantCulture));

                if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double result))
                {
                    return result;
                }

                Console.WriteLine("Valor no válido. Usa formato decimal con punto, por ejemplo 0.95.");
            }
        }

        /// Lee un número entero y usa el valor por defecto si la entrada está vacía.
        private static int ReadInt(string prompt, int defaultValue)
        {
            while (true)
            {
                string value = ReadString(prompt, defaultValue.ToString(CultureInfo.InvariantCulture));

                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result))
                {
                    return result;
                }

                Console.WriteLine("Valor no válido. Introduce un número entero.");
            }
        }

        /// Lee texto desde consola y aplica el valor por defecto si la entrada está vacía.
        private static string ReadString(string prompt, string defaultValue)
        {
            Console.Write($"{prompt} [{defaultValue}]: ");
            string? value = Console.ReadLine();
            return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
        }

        /// Construye una ruta CSV reproducible para los datos de entrenamiento.
        private static string BuildDefaultCsvPath(ExperimentConfig config)
        {
            string algorithmName = config.Algo.ToString().ToLowerInvariant();
            return ProjectPaths.BuildResultsPath($"{algorithmName}_seed{config.Seed}.csv");
        }

        /// Detecta si el usuario quiere ejecutar la batería completa de experimentos.
        private static bool HasBenchmarkArgument(string[] args)
        {
            foreach (string arg in args)
            {
                if (arg.Equals("--benchmark", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("benchmark", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
