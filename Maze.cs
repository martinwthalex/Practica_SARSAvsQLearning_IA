using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace QLearningConsole
{
    public enum Action { Up = 0, Right = 1, Down = 2, Left = 3 }

    public enum CellKind
    {
        Empty,
        Goal,
        Pit,
        Coin
    }

    public class Maze
    {
        public int Rows { get; }
        public int Cols { get; }
        public int NumStates => Rows * Cols;
        public int NumActions => 4;

        public int StartState { get; }
        public int GoalState { get; }

        private readonly bool[,] _wall;
        private readonly CellKind[] _kind;
        private readonly double[] _cellBonus;
        private readonly double[] _cellPitProb;

        public double RewardGoal { get; set; } = 100.0;
        public double RewardStep { get; set; } = -1.0;
        public double RewardPit { get; set; } = -100.0;
        public double RewardCoin { get; set; } = 10.0;

        public Maze(int rows, int cols, int startState, int goalState)
        {
            Rows = rows;
            Cols = cols;
            StartState = startState;
            GoalState = goalState;

            _wall = new bool[NumStates, 4];
            _kind = new CellKind[NumStates];
            _cellBonus = new double[NumStates];
            _cellPitProb = new double[NumStates];

            _kind[goalState] = CellKind.Goal;

            BuildOuterWalls();
        }

        private void BuildOuterWalls()
        {
            for (int s = 0; s < NumStates; s++)
            {
                (int r, int c) = ToRowCol(s);
                if (r == 0) _wall[s, (int)Action.Up] = true;
                if (r == Rows - 1) _wall[s, (int)Action.Down] = true;
                if (c == 0) _wall[s, (int)Action.Left] = true;
                if (c == Cols - 1) _wall[s, (int)Action.Right] = true;
            }
        }

        public (int r, int c) ToRowCol(int state) => (state / Cols, state % Cols);
        public int ToState(int r, int c) => r * Cols + c;

        public void AddWall(int state, Action a)
        {
            _wall[state, (int)a] = true;
            (int nr, int nc) = NeighbourRowCol(state, a);
            if (nr >= 0 && nr < Rows && nc >= 0 && nc < Cols)
            {
                int neighbour = ToState(nr, nc);
                _wall[neighbour, (int)Opposite(a)] = true;
            }
        }

        public void SetPit(int state, double probKill = 1.0)
        {
            _kind[state] = CellKind.Pit;
            _cellPitProb[state] = probKill;
        }

        public void SetCoin(int state, double bonus = 10.0)
        {
            _kind[state] = CellKind.Coin;
            _cellBonus[state] = bonus;
        }

        public CellKind KindOf(int state) => _kind[state];

        /// Devuelve el bonus asociado a una moneda concreta.
        public double CoinBonusOf(int state) => _cellBonus[state] == 0.0 ? RewardCoin : _cellBonus[state];

        public bool IsTerminal(int state) => _kind[state] == CellKind.Goal;
        public bool IsWall(int state, Action a) => _wall[state, (int)a];

        public (int nextState, double reward, bool done) Step(int state, Action a, Random rng)
        {
            if (IsWall(state, a))
                return (state, RewardStep, false);

            (int nr, int nc) = NeighbourRowCol(state, a);
            int next = ToState(nr, nc);

            double r = RewardStep;
            bool done = false;

            switch (_kind[next])
            {
                case CellKind.Goal:
                    r = RewardGoal;
                    done = true;
                    break;
                case CellKind.Pit:
                    if (rng.NextDouble() < _cellPitProb[next])
                    {
                        r = RewardPit;
                        done = true;
                    }
                    break;
                case CellKind.Coin:
                    r = CoinBonusOf(next) + RewardStep;
                    break;
            }

            return (next, r, done);
        }

        private (int r, int c) NeighbourRowCol(int state, Action a)
        {
            (int r, int c) = ToRowCol(state);
            return a switch
            {
                Action.Up => (r - 1, c),
                Action.Right => (r, c + 1),
                Action.Down => (r + 1, c),
                Action.Left => (r, c - 1),
                _ => (r, c)
            };
        }

        private static Action Opposite(Action a) => a switch
        {
            Action.Up => Action.Down,
            Action.Down => Action.Up,
            Action.Left => Action.Right,
            Action.Right => Action.Left,
            _ => a
        };

        public static Maze BuildDefault5x5()
        {
            var m = new Maze(5, 5, startState: 0, goalState: 24);
            m.AddWall(m.ToState(0, 1), Action.Right);
            m.AddWall(m.ToState(1, 0), Action.Right);
            m.AddWall(m.ToState(1, 2), Action.Down);
            m.AddWall(m.ToState(2, 1), Action.Right);
            m.AddWall(m.ToState(2, 3), Action.Down);
            m.AddWall(m.ToState(3, 0), Action.Right);
            m.AddWall(m.ToState(3, 2), Action.Right);
            m.AddWall(m.ToState(4, 1), Action.Up);
            return m;
        }

        public static Maze BuildDefault5x5WithHazards()
        {
            var m = BuildDefault5x5();
            m.SetPit(m.ToState(2, 2), probKill: 0.5);
            m.SetCoin(m.ToState(0, 4), bonus: 15.0);
            m.SetCoin(m.ToState(3, 1), bonus: 5.0);
            return m;
        }

        public static Maze LoadFromFile(string path)
        {
            string[] lines = File.ReadAllLines(path)
                .Where(l => !string.IsNullOrWhiteSpace(l) && !l.TrimStart().StartsWith("#"))
                .ToArray();

            if (lines.Length < 2)
                throw new InvalidDataException("El fichero de mapa debe tener cabecera y al menos una fila.");

            var header = lines[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int rows = int.Parse(header[0]);
            int cols = int.Parse(header[1]);

            int start = 0, goal = rows * cols - 1;
            var pits = new List<(int state, double probability)>();
            var coins = new List<(int state, double bonus)>();

            int gridStart = 1;
            for (int i = 1; i < lines.Length && lines[i].StartsWith("@"); i++)
            {
                ApplyMetadata(lines[i], cols, ref start, ref goal, pits, coins);
                gridStart = i + 1;
            }

            var maze = new Maze(rows, cols, start, goal);
            int rowIndex = 0;
            for (int i = gridStart; i < lines.Length && rowIndex < rows; i++)
            {
                string[] cellTokens = SplitMapRow(lines[i], cols);
                for (int col = 0; col < cols; col++)
                {
                    int state = maze.ToState(rowIndex, col);
                    ApplyWallToken(maze, state, cellTokens[col]);
                }
                rowIndex++;
            }

            if (rowIndex != rows)
            {
                throw new InvalidDataException($"El mapa contiene {rowIndex} filas, pero se esperaban {rows}.");
            }

            foreach (var (state, probability) in pits) maze.SetPit(state, probability);
            foreach (var (state, bonus) in coins) maze.SetCoin(state, bonus);

            return maze;
        }

        /// Interpreta una línea de metadatos y la añade a la configuración del mapa.
        private static void ApplyMetadata(
            string line,
            int cols,
            ref int start,
            ref int goal,
            List<(int state, double probability)> pits,
            List<(int state, double bonus)> coins)
        {
            string[] tokens = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int row = int.Parse(tokens[1], CultureInfo.InvariantCulture);
            int col = int.Parse(tokens[2], CultureInfo.InvariantCulture);
            int state = row * cols + col;

            switch (tokens[0])
            {
                case "@start":
                    start = state;
                    break;
                case "@goal":
                    goal = state;
                    break;
                case "@pit":
                    pits.Add((state, double.Parse(tokens[3], CultureInfo.InvariantCulture)));
                    break;
                case "@coin":
                    coins.Add((state, double.Parse(tokens[3], CultureInfo.InvariantCulture)));
                    break;
                default:
                    throw new InvalidDataException($"Metadato no reconocido: {tokens[0]}");
            }
        }

        /// Divide una fila del mapa aceptando formato compacto o celdas separadas por espacios.
        private static string[] SplitMapRow(string line, int expectedCols)
        {
            string trimmedLine = line.Trim();
            string[] tokens = trimmedLine.Contains(' ')
                ? trimmedLine.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                : trimmedLine.Select(ch => ch.ToString()).ToArray();

            if (tokens.Length != expectedCols)
            {
                throw new InvalidDataException($"La fila '{line}' contiene {tokens.Length} celdas, pero se esperaban {expectedCols}.");
            }

            return tokens;
        }

        /// Añade al laberinto las paredes codificadas en una celda del fichero.
        private static void ApplyWallToken(Maze maze, int state, string token)
        {
            if (token == ".")
            {
                return;
            }

            foreach (char wall in token.ToUpperInvariant())
            {
                maze.AddWall(state, wall switch
                {
                    'U' => Action.Up,
                    'R' => Action.Right,
                    'D' => Action.Down,
                    'L' => Action.Left,
                    _ => throw new InvalidDataException($"Pared no reconocida: {wall}")
                });
            }
        }
    }
}
