using System;
using System.Globalization;
using System.Text;

namespace QLearningConsole
{
    /// Utilidades de impresión. Se proporcionan PrintMaze y PrintPolicy
    /// para facilitar el análisis por consola y en ficheros de resultados.
    public static class Visualizer
    {
        public static void PrintMaze(Maze m)
        {
            var sb = new StringBuilder();
            sb.Append("+");
            for (int c = 0; c < m.Cols; c++) sb.Append("---+");
            sb.AppendLine();

            for (int r = 0; r < m.Rows; r++)
            {
                sb.Append("|");
                for (int c = 0; c < m.Cols; c++)
                {
                    int s = m.ToState(r, c);
                    string label = " . ";
                    if (s == m.StartState) label = " S ";
                    else if (m.KindOf(s) == CellKind.Goal) label = " G ";
                    else if (m.KindOf(s) == CellKind.Pit) label = " X ";
                    else if (m.KindOf(s) == CellKind.Coin) label = " $ ";
                    sb.Append(label);
                    sb.Append(m.IsWall(s, Action.Right) ? "|" : " ");
                }
                sb.AppendLine();

                sb.Append("+");
                for (int c = 0; c < m.Cols; c++)
                {
                    int s = m.ToState(r, c);
                    sb.Append(m.IsWall(s, Action.Down) ? "---+" : "   +");
                }
                sb.AppendLine();
            }

            Console.WriteLine(sb.ToString());
        }

        public static void PrintPolicy(LearningAgent agent, Maze m)
        {
            Console.WriteLine(BuildPolicyText(agent, m));
        }

        /// Construye el texto de la política final para consola o exportación.
        public static string BuildPolicyText(LearningAgent agent, Maze m)
        {
            var arrows = new[] { "^", ">", "v", "<" };

            var sb = new StringBuilder();
            sb.AppendLine("--- Política derivada de Q (flecha = argmax_a Q[s,a]) ---");
            sb.Append("+");
            for (int c = 0; c < m.Cols; c++) sb.Append("---+");
            sb.AppendLine();

            for (int r = 0; r < m.Rows; r++)
            {
                sb.Append("|");
                for (int c = 0; c < m.Cols; c++)
                {
                    int s = m.ToState(r, c);
                    string cellStr;
                    if (s == m.GoalState) cellStr = " G ";
                    else if (m.KindOf(s) == CellKind.Pit) cellStr = " X ";
                    else
                    {
                        int bestA = agent.ArgMaxAction(s);
                        bool allZero = agent.Q[s, 0] == 0 && agent.Q[s, 1] == 0 &&
                                       agent.Q[s, 2] == 0 && agent.Q[s, 3] == 0;
                        cellStr = allZero ? " . " : $" {arrows[bestA]} ";
                    }
                    sb.Append(cellStr);
                    sb.Append(m.IsWall(s, Action.Right) ? "|" : " ");
                }
                sb.AppendLine();

                sb.Append("+");
                for (int c = 0; c < m.Cols; c++)
                {
                    int s = m.ToState(r, c);
                    sb.Append(m.IsWall(s, Action.Down) ? "---+" : "   +");
                }
                sb.AppendLine();
            }

            return sb.ToString();
        }

        public static void PrintQTable(LearningAgent agent, Maze m)
        {
            Console.WriteLine(BuildQTableText(agent, m));
        }

        /// Construye el texto de la tabla Q completa para consola o exportación.
        public static string BuildQTableText(LearningAgent agent, Maze m)
        {
            var sb = new StringBuilder();
            sb.AppendLine("--- Tabla Q ---");
            sb.AppendLine("Estado  |      Up |   Right |    Down |    Left");
            sb.AppendLine("--------+---------+---------+---------+---------");

            for (int state = 0; state < m.NumStates; state++)
            {
                (int row, int col) = m.ToRowCol(state);
                string stateLabel = $"({row},{col})";
                string up = FormatValue(agent.Q[state, (int)Action.Up]);
                string right = FormatValue(agent.Q[state, (int)Action.Right]);
                string down = FormatValue(agent.Q[state, (int)Action.Down]);
                string left = FormatValue(agent.Q[state, (int)Action.Left]);

                sb.AppendLine($"{stateLabel,-7} | {up,7} | {right,7} | {down,7} | {left,7}");
            }

            return sb.ToString();
        }

        public static void PrintHeatmap(LearningAgent agent, Maze m)
        {
            Console.WriteLine(BuildHeatmapText(agent, m));
        }

        /// Construye el texto del mapa de calor V(s) para consola o exportación.
        public static string BuildHeatmapText(LearningAgent agent, Maze m)
        {
            var sb = new StringBuilder();
            sb.AppendLine("--- Mapa de calor V(s) = max_a Q[s,a] ---");

            for (int row = 0; row < m.Rows; row++)
            {
                var line = new StringBuilder();

                for (int col = 0; col < m.Cols; col++)
                {
                    int state = m.ToState(row, col);
                    double value = state == m.GoalState ? m.RewardGoal : agent.MaxQ(state);
                    line.Append($"{FormatValue(value),8}");
                }

                sb.AppendLine(line.ToString());
            }

            return sb.ToString();
        }

        /// Convierte un valor numérico a texto con formato estable para consola y memoria.
        private static string FormatValue(double value)
        {
            return value.ToString("F1", CultureInfo.InvariantCulture);
        }
    }
}
