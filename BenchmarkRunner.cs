using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace QLearningConsole
{
    /// Ejecuta la batería de experimentos necesaria para comparar SARSA y Q-Learning.
    public static class BenchmarkRunner
    {
        /// Lanza el benchmark completo y exporta datos crudos, políticas y resúmenes.
        public static void RunDefault()
        {
            string outputRoot = ProjectPaths.BuildResultsPath("benchmark");
            Directory.CreateDirectory(outputRoot);

            int[] seeds = { 42, 101, 202, 303, 404 };
            Algorithm[] algorithms = { Algorithm.QLearning, Algorithm.Sarsa };

            var maps = new[]
            {
                new BenchmarkMap("base", Maze.BuildDefault5x5),
                new BenchmarkMap("hazards", Maze.BuildDefault5x5WithHazards)
            };

            var settings = new[]
            {
                new BenchmarkSetting("config_a", alpha: 0.10, gamma: 0.95, epsilonStart: 1.00, epsilonEnd: 0.05, episodes: 500),
                new BenchmarkSetting("config_b", alpha: 0.20, gamma: 0.95, epsilonStart: 1.00, epsilonEnd: 0.01, episodes: 500),
                new BenchmarkSetting("config_c", alpha: 0.10, gamma: 0.80, epsilonStart: 1.00, epsilonEnd: 0.05, episodes: 500)
            };

            var rows = new List<BenchmarkRow>();

            foreach (BenchmarkMap map in maps)
            foreach (BenchmarkSetting setting in settings)
            foreach (Algorithm algorithm in algorithms)
            foreach (int seed in seeds)
            {
                Maze env = map.Build();
                ExperimentConfig config = setting.CreateConfig(algorithm, seed);
                ExperimentResult result = Experiment.Run(env, config);

                string runDirectory = Path.Combine(outputRoot, map.Name, setting.Name);
                Directory.CreateDirectory(runDirectory);

                string algorithmName = algorithm.ToString().ToLowerInvariant();
                string runName = $"{algorithmName}_seed{seed}";
                string episodeCsvPath = Path.Combine(runDirectory, $"{runName}.csv");
                Experiment.ExportCsv(result, episodeCsvPath);

                if (result.Agent is not null)
                {
                    ExportTextArtifacts(env, result.Agent, runDirectory, runName);
                }

                rows.Add(BenchmarkRow.From(map.Name, setting.Name, algorithm, seed, config, result));
                Console.WriteLine($"{map.Name} | {setting.Name} | {algorithm} | seed {seed} completado");
            }

            ExportSeedSummary(rows, Path.Combine(outputRoot, "summary_by_seed.csv"));
            ExportAverageSummary(rows, Path.Combine(outputRoot, "summary_averages.csv"));

            Console.WriteLine();
            Console.WriteLine($"Benchmark completado en: {outputRoot}");
        }

        /// Exporta la política, el heatmap y la tabla Q finales de una ejecución.
        private static void ExportTextArtifacts(Maze env, LearningAgent agent, string runDirectory, string runName)
        {
            File.WriteAllText(Path.Combine(runDirectory, $"{runName}_policy.txt"), Visualizer.BuildPolicyText(agent, env), Encoding.UTF8);
            File.WriteAllText(Path.Combine(runDirectory, $"{runName}_heatmap.txt"), Visualizer.BuildHeatmapText(agent, env), Encoding.UTF8);
            File.WriteAllText(Path.Combine(runDirectory, $"{runName}_qtable.txt"), Visualizer.BuildQTableText(agent, env), Encoding.UTF8);
        }

        /// Exporta una fila por cada combinación de mapa, configuración, algoritmo y semilla.
        private static void ExportSeedSummary(IEnumerable<BenchmarkRow> rows, string path)
        {
            using var writer = new StreamWriter(path, false, Encoding.UTF8);
            writer.WriteLine("map,config,algorithm,seed,alpha,gamma,epsilon_start,epsilon_end,episodes,max_steps,success_rate_last,average_steps_last,average_reward_last,elapsed_ms,total_updates");

            foreach (BenchmarkRow row in rows)
            {
                writer.WriteLine(string.Join(",", new[]
                {
                    row.MapName,
                    row.ConfigName,
                    row.Algorithm,
                    row.Seed.ToString(CultureInfo.InvariantCulture),
                    Format(row.Alpha),
                    Format(row.Gamma),
                    Format(row.EpsilonStart),
                    Format(row.EpsilonEnd),
                    row.Episodes.ToString(CultureInfo.InvariantCulture),
                    row.MaxSteps.ToString(CultureInfo.InvariantCulture),
                    Format(row.SuccessRateLast),
                    Format(row.AverageStepsLast),
                    Format(row.AverageRewardLast),
                    row.ElapsedMs.ToString(CultureInfo.InvariantCulture),
                    row.TotalUpdates.ToString(CultureInfo.InvariantCulture)
                }));
            }
        }

        /// Exporta medias por combinación, ya agregadas sobre las cinco semillas.
        private static void ExportAverageSummary(IEnumerable<BenchmarkRow> rows, string path)
        {
            using var writer = new StreamWriter(path, false, Encoding.UTF8);
            writer.WriteLine("map,config,algorithm,runs,success_rate_last_avg,average_steps_last_avg,average_reward_last_avg,elapsed_ms_avg,total_updates_avg");

            var groups = rows.GroupBy(row => new { row.MapName, row.ConfigName, row.Algorithm });
            foreach (var group in groups)
            {
                writer.WriteLine(string.Join(",", new[]
                {
                    group.Key.MapName,
                    group.Key.ConfigName,
                    group.Key.Algorithm,
                    group.Count().ToString(CultureInfo.InvariantCulture),
                    Format(group.Average(row => row.SuccessRateLast)),
                    Format(group.Average(row => row.AverageStepsLast)),
                    Format(group.Average(row => row.AverageRewardLast)),
                    Format(group.Average(row => row.ElapsedMs)),
                    Format(group.Average(row => row.TotalUpdates))
                }));
            }
        }

        /// Convierte números a texto CSV usando cultura invariante.
        private static string Format(double value)
        {
            return value.ToString("0.####", CultureInfo.InvariantCulture);
        }

        /// Define un mapa disponible para la batería de experimentos.
        private sealed class BenchmarkMap
        {
            /// Nombre usado en carpetas y columnas CSV.
            public string Name { get; }

            /// Función que crea una instancia nueva del mapa para cada ejecución.
            public Func<Maze> Build { get; }

            public BenchmarkMap(string name, Func<Maze> build)
            {
                Name = name;
                Build = build;
            }
        }

        /// Define una configuración de hiperparámetros reutilizable.
        private sealed class BenchmarkSetting
        {
            /// Identificador corto de la configuración.
            public string Name { get; }

            public double Alpha { get; }
            public double Gamma { get; }
            public double EpsilonStart { get; }
            public double EpsilonEnd { get; }
            public int Episodes { get; }

            public BenchmarkSetting(string name, double alpha, double gamma, double epsilonStart, double epsilonEnd, int episodes)
            {
                Name = name;
                Alpha = alpha;
                Gamma = gamma;
                EpsilonStart = epsilonStart;
                EpsilonEnd = epsilonEnd;
                Episodes = episodes;
            }

            /// Crea la configuración concreta para un algoritmo y una semilla.
            public ExperimentConfig CreateConfig(Algorithm algorithm, int seed)
            {
                return new ExperimentConfig
                {
                    Algo = algorithm,
                    Alpha = Alpha,
                    Gamma = Gamma,
                    EpsilonStart = EpsilonStart,
                    EpsilonEnd = EpsilonEnd,
                    Episodes = Episodes,
                    MaxStepsPerEpisode = 500,
                    Seed = seed
                };
            }
        }

        /// Guarda las métricas finales de una ejecución individual.
        private readonly record struct BenchmarkRow(
            string MapName,
            string ConfigName,
            string Algorithm,
            int Seed,
            double Alpha,
            double Gamma,
            double EpsilonStart,
            double EpsilonEnd,
            int Episodes,
            int MaxSteps,
            double SuccessRateLast,
            double AverageStepsLast,
            double AverageRewardLast,
            long ElapsedMs,
            int TotalUpdates)
        {
            /// Construye una fila de resumen a partir de la configuración y el resultado.
            public static BenchmarkRow From(
                string mapName,
                string configName,
                Algorithm algorithm,
                int seed,
                ExperimentConfig config,
                ExperimentResult result)
            {
                return new BenchmarkRow(
                    mapName,
                    configName,
                    algorithm.ToString(),
                    seed,
                    config.Alpha,
                    config.Gamma,
                    config.EpsilonStart,
                    config.EpsilonEnd,
                    config.Episodes,
                    config.MaxStepsPerEpisode,
                    result.SuccessRateLast,
                    result.AverageStepsLast,
                    result.AverageRewardLast,
                    result.ElapsedMs,
                    result.TotalUpdates);
            }
        }
    }
}
