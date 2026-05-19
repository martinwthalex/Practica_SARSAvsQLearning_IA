using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;

namespace QLearningConsole
{
    /// Configuración de un experimento de entrenamiento.
    public class ExperimentConfig
    {
        public Algorithm Algo { get; set; } = Algorithm.QLearning;
        public double Alpha { get; set; } = 0.1;
        public double Gamma { get; set; } = 0.95;
        public double EpsilonStart { get; set; } = 1.0;
        public double EpsilonEnd { get; set; } = 0.05;
        public int Episodes { get; set; } = 500;
        public int MaxStepsPerEpisode { get; set; } = 500;
        public int Seed { get; set; } = 42;
    }

    /// Resultados agregados de un experimento.
    public class ExperimentResult
    {
        public ExperimentConfig Config { get; set; } = new();
        public List<EpisodeResult> Episodes { get; } = new();
        public long ElapsedMs { get; set; }
        public int TotalUpdates { get; set; }
        public LearningAgent? Agent { get; set; }

        /// Porcentaje de episodios con meta alcanzada en la ventana final.
        public double SuccessRateLast { get; set; }

        /// Media de pasos por episodio en la ventana final.
        public double AverageStepsLast { get; set; }

        /// Media de recompensa por episodio en la ventana final.
        public double AverageRewardLast { get; set; }
    }

    public static class Experiment
    {
        /// Entrena un agente durante N episodios. Opcional: decaer ε linealmente de EpsilonStart a EpsilonEnd.
        public static ExperimentResult Run(Maze env, ExperimentConfig cfg)
        {
            if (cfg.Episodes <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cfg.Episodes), "El número de episodios debe ser positivo.");
            }

            if (cfg.MaxStepsPerEpisode <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cfg.MaxStepsPerEpisode), "El máximo de pasos debe ser positivo.");
            }

            var result = new ExperimentResult { Config = cfg };
            var agent = new LearningAgent(
                env.NumStates,
                env.NumActions,
                cfg.Algo,
                cfg.Alpha,
                cfg.Gamma,
                cfg.EpsilonStart,
                cfg.Seed);

            var stopwatch = Stopwatch.StartNew();

            for (int episode = 0; episode < cfg.Episodes; episode++)
            {
                double progress = cfg.Episodes == 1 ? 1.0 : (double)episode / (cfg.Episodes - 1);
                agent.Epsilon = cfg.EpsilonStart + (cfg.EpsilonEnd - cfg.EpsilonStart) * progress;

                EpisodeResult episodeResult = agent.RunEpisode(env, cfg.MaxStepsPerEpisode);
                result.Episodes.Add(episodeResult);
                result.TotalUpdates += episodeResult.Steps;
            }

            stopwatch.Stop();

            result.Agent = agent;
            result.ElapsedMs = stopwatch.ElapsedMilliseconds;
            ComputeFinalWindowMetrics(result);

            return result;
        }

        /// Volcar curva de aprendizaje a CSV (episode,steps,reward,reached) para graficar en Excel.
        public static void ExportCsv(ExperimentResult r, string path)
        {
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            using var writer = new StreamWriter(path, false, System.Text.Encoding.UTF8);
            writer.WriteLine("episode,steps,reward,reached");

            for (int index = 0; index < r.Episodes.Count; index++)
            {
                EpisodeResult episode = r.Episodes[index];
                string reward = episode.Reward.ToString(CultureInfo.InvariantCulture);
                int reached = episode.Reached ? 1 : 0;
                writer.WriteLine($"{index + 1},{episode.Steps},{reward},{reached}");
            }
        }

        /// Resumen por consola: algoritmo, episodios, tiempo, pasos/reward/éxito en ventana final.
        public static void PrintSummary(ExperimentResult r)
        {
            Console.WriteLine("--- Resumen del entrenamiento ---");
            Console.WriteLine($"Algoritmo: {r.Config.Algo}");
            Console.WriteLine($"Episodios: {r.Config.Episodes}");
            Console.WriteLine($"Actualizaciones Q: {r.TotalUpdates}");
            Console.WriteLine($"Tiempo: {r.ElapsedMs} ms");
            Console.WriteLine($"Ventana final: {Math.Min(50, r.Episodes.Count)} episodios");
            Console.WriteLine($"Éxito: {r.SuccessRateLast:F1}%");
            Console.WriteLine($"Pasos medios: {r.AverageStepsLast:F2}");
            Console.WriteLine($"Recompensa media: {r.AverageRewardLast:F2}");
        }

        /// Calcula las métricas agregadas sobre los últimos episodios del entrenamiento.
        private static void ComputeFinalWindowMetrics(ExperimentResult result)
        {
            int windowSize = Math.Min(50, result.Episodes.Count);
            List<EpisodeResult> finalEpisodes = result.Episodes
                .Skip(result.Episodes.Count - windowSize)
                .Take(windowSize)
                .ToList();

            result.SuccessRateLast = finalEpisodes.Count(e => e.Reached) * 100.0 / windowSize;
            result.AverageStepsLast = finalEpisodes.Average(e => e.Steps);
            result.AverageRewardLast = finalEpisodes.Average(e => e.Reward);
        }
    }
}
