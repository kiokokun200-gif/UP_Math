using System;
using System.Collections.Generic;

namespace UP_Math
{
    public class SimplexResult
    {
        public string Status { get; set; }
        public string Message { get; set; }
        public double[] Variables { get; set; }
        public double Objective { get; set; }
    }

    public static class SimplexMethod
    {
        private const double EPS = 1e-7;

        private class Constraint
        {
            public double[] A;
            public double B;
            public string Sign;
        }

        // Главный метод: решает задачу в ЦЕЛЫХ числах (метод ветвей и границ)
        public static SimplexResult Solve(
            double[,] inputA,
            double[] inputB,
            string[] inputSigns,
            double[] inputC,
            double constant,
            bool maximize)
        {
            // Сначала проверяем непрерывное решение (релаксацию)
            SimplexResult rootResult = SolveRelaxed(inputA, inputB, inputSigns, inputC, constant, maximize);

            if (rootResult.Status != "Optimal")
                return rootResult;

            double bestObjective = maximize ? double.NegativeInfinity : double.PositiveInfinity;
            double[] bestVariables = null;

            // Очередь подзадач для ветвления
            Queue<(double[,] A, double[] B, string[] Signs)> queue = new Queue<(double[,], double[], string[])>();
            queue.Enqueue((inputA, inputB, inputSigns));

            int maxNodes = 5000; // Защита от зависания на сложных задачах
            int processedNodes = 0;

            while (queue.Count > 0 && processedNodes < maxNodes)
            {
                processedNodes++;
                var current = queue.Dequeue();

                SimplexResult res = SolveRelaxed(current.A, current.B, current.Signs, inputC, constant, maximize);

                // Если ветвь несовместна — отсекаем
                if (res.Status != "Optimal")
                    continue;

                // Отсечение по рекорду (если текущий оптимум не лучше уже найденного целого)
                if (maximize && res.Objective <= bestObjective + EPS)
                    continue;
                if (!maximize && res.Objective >= bestObjective - EPS)
                    continue;

                // Ищем первую дробную переменную
                int fractionalIndex = -1;
                for (int j = 0; j < res.Variables.Length; j++)
                {
                    if (Math.Abs(res.Variables[j] - Math.Round(res.Variables[j])) > EPS)
                    {
                        fractionalIndex = j;
                        break;
                    }
                }

                // Все переменные целые — обновляем рекорд!
                if (fractionalIndex == -1)
                {
                    bestObjective = res.Objective;
                    bestVariables = new double[res.Variables.Length];
                    for (int j = 0; j < res.Variables.Length; j++)
                        bestVariables[j] = Math.Round(res.Variables[j]);
                }
                else
                {
                    // Ветвимся по дробной переменной x_k
                    double val = res.Variables[fractionalIndex];
                    double floorVal = Math.Floor(val);
                    double ceilVal = Math.Ceiling(val);

                    // Ветвь 1: x_k <= floorVal
                    queue.Enqueue(AddConstraint(current.A, current.B, current.Signs, fractionalIndex, "<=", floorVal));

                    // Ветвь 2: x_k >= ceilVal
                    queue.Enqueue(AddConstraint(current.A, current.B, current.Signs, fractionalIndex, ">=", ceilVal));
                }
            }

            if (bestVariables == null)
            {
                return Error("Целочисленное решение не найдено.");
            }

            double finalObjective = constant;
            for (int j = 0; j < inputC.Length; j++)
                finalObjective += inputC[j] * bestVariables[j];

            return new SimplexResult
            {
                Status = "Optimal",
                Message = "Оптимальное целочисленное решение найдено.",
                Variables = bestVariables,
                Objective = Math.Round(finalObjective, 6)
            };
        }

        private static (double[,], double[], string[]) AddConstraint(
            double[,] oldA,
            double[] oldB,
            string[] oldSigns,
            int varIndex,
            string sign,
            double rhs)
        {
            int m = oldB.Length;
            int n = oldA.GetLength(1);

            double[,] newA = new double[m + 1, n];
            double[] newB = new double[m + 1];
            string[] newSigns = new string[m + 1];

            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < n; j++)
                    newA[i, j] = oldA[i, j];

                newB[i] = oldB[i];
                newSigns[i] = oldSigns[i];
            }

            newA[m, varIndex] = 1.0;
            newB[m] = rhs;
            newSigns[m] = sign;

            return (newA, newB, newSigns);
        }

        // Базовый двухфазный симплекс-метод
        private static SimplexResult SolveRelaxed(
            double[,] inputA,
            double[] inputB,
            string[] inputSigns,
            double[] inputC,
            double constant,
            bool maximize)
        {
            int m = inputB.Length;
            int n = inputC.Length;

            List<Constraint> constraints = new List<Constraint>();

            for (int i = 0; i < m; i++)
            {
                Constraint constraint = new Constraint { A = new double[n] };

                for (int j = 0; j < n; j++)
                    constraint.A[j] = inputA[i, j];

                constraint.B = inputB[i];
                constraint.Sign = inputSigns[i];

                if (constraint.B < 0)
                {
                    constraint.B *= -1;
                    for (int j = 0; j < n; j++)
                        constraint.A[j] *= -1;

                    if (constraint.Sign == "<=")
                        constraint.Sign = ">=";
                    else if (constraint.Sign == ">=")
                        constraint.Sign = "<=";
                }

                constraints.Add(constraint);
            }

            int extraCount = 0;
            int artificialCount = 0;

            foreach (Constraint constraint in constraints)
            {
                if (constraint.Sign == "<=")
                    extraCount++;
                else if (constraint.Sign == ">=")
                {
                    extraCount++;
                    artificialCount++;
                }
                else if (constraint.Sign == "=")
                    artificialCount++;
                else
                    throw new Exception("Неизвестный знак ограничения.");
            }

            int totalVariables = n + extraCount + artificialCount;
            double[,] table = new double[m + 1, totalVariables + 1];
            int[] basis = new int[m];
            bool[] artificial = new bool[totalVariables];

            int nextExtra = n;
            int nextArtificial = n + extraCount;

            for (int i = 0; i < m; i++)
            {
                Constraint constraint = constraints[i];

                for (int j = 0; j < n; j++)
                    table[i, j] = constraint.A[j];

                table[i, totalVariables] = constraint.B;

                if (constraint.Sign == "<=")
                {
                    table[i, nextExtra] = 1;
                    basis[i] = nextExtra++;
                }
                else if (constraint.Sign == ">=")
                {
                    table[i, nextExtra] = -1;
                    nextExtra++;

                    table[i, nextArtificial] = 1;
                    basis[i] = nextArtificial;
                    artificial[nextArtificial++] = true;
                }
                else
                {
                    table[i, nextArtificial] = 1;
                    basis[i] = nextArtificial;
                    artificial[nextArtificial++] = true;
                }
            }

            double[] phaseOneC = new double[totalVariables];
            for (int j = 0; j < totalVariables; j++)
            {
                if (artificial[j])
                    phaseOneC[j] = -1;
            }

            SetObjective(table, basis, phaseOneC, m, totalVariables);

            if (!RunSimplex(table, basis, m, totalVariables))
                return Error("Задача не имеет допустимого решения.");

            if (table[m, totalVariables] < -EPS)
                return Error("Система ограничений несовместна.");

            for (int i = 0; i < m; i++)
            {
                if (artificial[basis[i]])
                {
                    int column = -1;
                    for (int j = 0; j < totalVariables; j++)
                    {
                        if (!artificial[j] && Math.Abs(table[i, j]) > EPS)
                        {
                            bool alreadyUsed = false;
                            for (int k = 0; k < m; k++)
                            {
                                if (basis[k] == j) alreadyUsed = true;
                            }
                            if (!alreadyUsed)
                            {
                                column = j;
                                break;
                            }
                        }
                    }

                    if (column != -1)
                    {
                        Pivot(table, basis, i, column, m, totalVariables);
                    }
                    else
                    {
                        if (Math.Abs(table[i, totalVariables]) > EPS)
                            return Error("Задача не имеет допустимого решения.");

                        for (int j = 0; j <= totalVariables; j++)
                            table[i, j] = 0;

                        basis[i] = -1;
                    }
                }
            }

            List<int> activeRows = new List<int>();
            for (int i = 0; i < m; i++)
            {
                if (basis[i] != -1)
                    activeRows.Add(i);
            }

            int activeCount = activeRows.Count;
            double[,] newTable = new double[activeCount + 1, totalVariables + 1];
            int[] newBasis = new int[activeCount];

            for (int i = 0; i < activeCount; i++)
            {
                int oldRow = activeRows[i];
                for (int j = 0; j <= totalVariables; j++)
                    newTable[i, j] = table[oldRow, j];

                newBasis[i] = basis[oldRow];
            }

            table = newTable;
            basis = newBasis;
            m = activeCount;

            double[] phaseTwoC = new double[totalVariables];
            for (int j = 0; j < n; j++)
                phaseTwoC[j] = maximize ? inputC[j] : -inputC[j];

            SetObjective(table, basis, phaseTwoC, m, totalVariables);

            // Передаем artificial, чтобы искусственные переменные не возвращались на 2-й фазе
            if (!RunSimplex(table, basis, m, totalVariables, artificial))
                return Error("Целевая функция не ограничена.");

            double[] answer = new double[n];
            for (int i = 0; i < m; i++)
            {
                int variable = basis[i];
                if (variable >= 0 && variable < n)
                    answer[variable] = table[i, totalVariables];
            }

            double objective = constant;
            for (int j = 0; j < n; j++)
                objective += inputC[j] * answer[j];

            return new SimplexResult
            {
                Status = "Optimal",
                Message = "Оптимальное решение найдено.",
                Variables = answer,
                Objective = objective
            };
        }

        private static void SetObjective(double[,] table, int[] basis, double[] c, int m, int totalVariables)
        {
            for (int j = 0; j < totalVariables; j++)
                table[m, j] = -c[j];

            table[m, totalVariables] = 0;

            for (int i = 0; i < m; i++)
            {
                double cb = c[basis[i]];
                if (Math.Abs(cb) > EPS)
                {
                    for (int j = 0; j <= totalVariables; j++)
                        table[m, j] += cb * table[i, j];
                }
            }
        }

        private static bool RunSimplex(
            double[,] table,
            int[] basis,
            int m,
            int totalVariables,
            bool[] forbiddenColumns = null)
        {
            int iteration = 0;
            int maxIterations = 10000;

            while (iteration < maxIterations)
            {
                iteration++;
                int pivotColumn = -1;

                for (int j = 0; j < totalVariables; j++)
                {
                    if (forbiddenColumns != null && forbiddenColumns[j])
                        continue;

                    if (table[m, j] < -EPS)
                    {
                        pivotColumn = j;
                        break;
                    }
                }

                if (pivotColumn == -1)
                    return true;

                int pivotRow = -1;
                double minRatio = double.MaxValue;

                for (int i = 0; i < m; i++)
                {
                    double coefficient = table[i, pivotColumn];
                    if (coefficient > EPS)
                    {
                        double ratio = table[i, totalVariables] / coefficient;
                        if (ratio < minRatio - EPS)
                        {
                            minRatio = ratio;
                            pivotRow = i;
                        }
                    }
                }

                if (pivotRow == -1)
                    return false;

                Pivot(table, basis, pivotRow, pivotColumn, m, totalVariables);
            }

            throw new Exception("Превышено максимальное количество итераций.");
        }

        private static void Pivot(double[,] table, int[] basis, int pivotRow, int pivotColumn, int m, int totalVariables)
        {
            double pivotElement = table[pivotRow, pivotColumn];

            for (int j = 0; j <= totalVariables; j++)
                table[pivotRow, j] /= pivotElement;

            for (int i = 0; i <= m; i++)
            {
                if (i == pivotRow) continue;

                double coefficient = table[i, pivotColumn];
                for (int j = 0; j <= totalVariables; j++)
                    table[i, j] -= coefficient * table[pivotRow, j];
            }

            basis[pivotRow] = pivotColumn;
        }

        private static SimplexResult Error(string message)
        {
            return new SimplexResult
            {
                Status = "Error",
                Message = message,
                Variables = new double[0],
                Objective = 0
            };
        }
    }
}
