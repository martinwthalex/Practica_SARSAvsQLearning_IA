using System;
using System.Collections.Generic;

namespace QLearningConsole
{
    public enum Algorithm { QLearning, Sarsa }

    /// Agente de aprendizaje por refuerzo tabular.
    /// Mantiene la tabla Q y aplica las reglas de SARSA o Q-Learning.
    public class LearningAgent
    {
        public double[,] Q { get; }
        public Algorithm Algo { get; }
        public double Alpha { get; set; }
        public double Gamma { get; set; }
        public double Epsilon { get; set; }

        private readonly int _numStates;
        private readonly int _numActions;
        private readonly Random _rng;

        public LearningAgent(int numStates, int numActions, Algorithm algo,
                             double alpha, double gamma, double epsilon, int seed = 0)
        {
            _numStates = numStates;
            _numActions = numActions;
            Algo = algo;
            Alpha = alpha;
            Gamma = gamma;
            Epsilon = epsilon;
            _rng = new Random(seed);
            Q = new double[numStates, numActions];
        }

        /// Selección ε-greedy: con probabilidad ε elige acción aleatoria,
        /// en caso contrario la de mayor valor Q.
        public int SelectAction(int state)
        {
            if (_rng.NextDouble() < Epsilon)
            {
                return _rng.Next(_numActions);
            }

            return SelectGreedyAction(state);
        }

        public int ArgMaxAction(int state)
        {
            int bestAction = 0;
            double bestValue = Q[state, bestAction];

            for (int action = 1; action < _numActions; action++)
            {
                if (Q[state, action] > bestValue)
                {
                    bestAction = action;
                    bestValue = Q[state, action];
                }
            }

            return bestAction;
        }

        public double MaxQ(int state)
        {
            double bestValue = Q[state, 0];

            for (int action = 1; action < _numActions; action++)
            {
                bestValue = Math.Max(bestValue, Q[state, action]);
            }

            return bestValue;
        }

        /// Regla Q-Learning (off-policy):
        ///   Q(s,a) ← Q(s,a) + α · [ r + γ · max_a' Q(s',a') − Q(s,a) ]
        public void UpdateQLearning(int s, int a, double r, int sNext, bool done)
        {
            double futureValue = done ? 0.0 : Gamma * MaxQ(sNext);
            double target = r + futureValue;
            Q[s, a] += Alpha * (target - Q[s, a]);
        }

        /// Regla SARSA (on-policy):
        ///   Q(s,a) ← Q(s,a) + α · [ r + γ · Q(s',a') − Q(s,a) ]
        /// donde a' es la acción realmente elegida en s' por la política ε-greedy.
        public void UpdateSarsa(int s, int a, double r, int sNext, int aNext, bool done)
        {
            double futureValue = done ? 0.0 : Gamma * Q[sNext, aNext];
            double target = r + futureValue;
            Q[s, a] += Alpha * (target - Q[s, a]);
        }

        /// Ejecuta un episodio completo desde env.StartState hasta el final (terminal o maxSteps).
        /// Devuelve pasos, recompensa total y si se alcanzó la meta.
        public EpisodeResult RunEpisode(Maze env, int maxSteps = 500)
        {
            int state = env.StartState;
            int action = SelectAction(state);
            double totalReward = 0.0;
            // Guarda las monedas ya recogidas para evitar recompensas infinitas en bucles.
            var collectedCoins = new HashSet<int>();

            for (int step = 1; step <= maxSteps; step++)
            {
                (int nextState, double reward, bool done) = env.Step(state, (Action)action, _rng);
                reward = ApplyCoinCollection(env, nextState, reward, collectedCoins);
                totalReward += reward;

                int nextAction = done ? 0 : SelectAction(nextState);

                if (Algo == Algorithm.QLearning)
                {
                    UpdateQLearning(state, action, reward, nextState, done);
                }
                else
                {
                    UpdateSarsa(state, action, reward, nextState, nextAction, done);
                }

                if (done)
                {
                    bool reachedGoal = nextState == env.GoalState;
                    return new EpisodeResult(step, totalReward, reachedGoal);
                }

                state = nextState;
                action = nextAction;
            }

            return new EpisodeResult(maxSteps, totalReward, false);
        }

        /// Mantiene cada moneda como recompensa única dentro de un episodio.
        private static double ApplyCoinCollection(Maze env, int state, double reward, HashSet<int> collectedCoins)
        {
            if (env.KindOf(state) == CellKind.Coin && !collectedCoins.Add(state))
            {
                return reward - env.CoinBonusOf(state);
            }

            return reward;
        }

        /// Elige una acción óptima al azar si hay empate entre valores Q.
        private int SelectGreedyAction(int state)
        {
            double bestValue = MaxQ(state);
            var bestActions = new List<int>();

            for (int action = 0; action < _numActions; action++)
            {
                if (Q[state, action] == bestValue)
                {
                    bestActions.Add(action);
                }
            }

            return bestActions[_rng.Next(bestActions.Count)];
        }
    }

    public readonly record struct EpisodeResult(int Steps, double Reward, bool Reached);
}
