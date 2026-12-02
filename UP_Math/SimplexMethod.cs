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
        public double[,] Tableau { get; set; }
    }

    public static class SimplexMethod
    {
        private const double EPS = 0.00000001;

        private class Constraint
        {
            public double[] A;
            public double B;
            public string Sign;
        }

        public static SimplexResult Solve(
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

            // Подготовка ограничений
            for (int i = 0; i < m; i++)
            {
                Constraint constraint = new Constraint();

                constraint.A = new double[n];

                for (int j = 0; j < n; j++)
                    constraint.A[j] = inputA[i, j];

                constraint.B = inputB[i];
                constraint.Sign = inputSigns[i];

                // Если правая часть отрицательная,
                // умножаем всё ограничение на -1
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
                {
                    artificialCount++;
                }
                else
                {
                    throw new Exception("Неизвестный знак ограничения.");
                }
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

                    basis[i] = nextExtra;
                    nextExtra++;
                }
                else if (constraint.Sign == ">=")
                {
                    table[i, nextExtra] = -1;
                    nextExtra++;

                    table[i, nextArtificial] = 1;

                    basis[i] = nextArtificial;
                    artificial[nextArtificial] = true;

                    nextArtificial++;
                }
                else
                {
                    table[i, nextArtificial] = 1;

                    basis[i] = nextArtificial;
                    artificial[nextArtificial] = true;

                    nextArtificial++;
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
            {
                return Error("Задача не имеет допустимого решения.");
            }

            double phaseOneValue = table[m, totalVariables];

            if (phaseOneValue < -EPS)
            {
                return Error("Система ограничений несовместна. Допустимого решения нет.");
            }

            for (int i = 0; i < m; i++)
            {
                if (artificial[basis[i]])
                {
                    int column = -1;

                    for (int j = 0; j < totalVariables; j++)
                    {
                        if (!artificial[j] &&
                            Math.Abs(table[i, j]) > EPS)
                        {
                            bool alreadyUsed = false;

                            for (int k = 0; k < m; k++)
                            {
                                if (basis[k] == j)
                                    alreadyUsed = true;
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
                        // Нулевая избыточная строка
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

            double[,] newTable =
                new double[activeCount + 1, totalVariables + 1];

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

            // Формируем целевую функцию второй фазы
            double[] phaseTwoC = new double[totalVariables];

            for (int j = 0; j < n; j++)
            {
                phaseTwoC[j] = maximize ? inputC[j] : -inputC[j];
            }

            SetObjective(table, basis, phaseTwoC, m, totalVariables);

            if (!RunSimplex(table, basis, m, totalVariables))
            {
                return Error("Целевая функция не ограничена.");
            }

            // Получение значений переменных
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
                Objective = objective,
                Tableau = table
            };
        }

        // Формирование строки целевой функции
        private static void SetObjective(
            double[,] table,
            int[] basis,
            double[] c,
            int m,
            int totalVariables)
        {
            for (int j = 0; j < totalVariables; j++)
                table[m, j] = -c[j];

            table[m, totalVariables] = 0;

            // Приведение строки цели к текущему базису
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

        // Выполнение симплекс-итераций
        private static bool RunSimplex(
            double[,] table,
            int[] basis,
            int m,
            int totalVariables)
        {
            int iteration = 0;
            int maxIterations = 10000;

            while (iteration < maxIterations)
            {
                iteration++;

                // Выбор разрешающего столбца
                int pivotColumn = -1;

                for (int j = 0; j < totalVariables; j++)
                {
                    if (table[m, j] < -EPS)
                    {
                        pivotColumn = j;
                        break;
                    }
                }

                // Оптимум найден
                if (pivotColumn == -1)
                    return true;

                // Выбор разрешающей строки
                int pivotRow = -1;
                double minRatio = double.MaxValue;

                for (int i = 0; i < m; i++)
                {
                    double coefficient = table[i, pivotColumn];

                    if (coefficient > EPS)
                    {
                        double ratio =
                            table[i, totalVariables] / coefficient;

                        if (ratio < minRatio - EPS)
                        {
                            minRatio = ratio;
                            pivotRow = i;
                        }
                    }
                }

                // Нет разрешающей строки — функция не ограничена
                if (pivotRow == -1)
                    return false;

                Pivot(table, basis, pivotRow, pivotColumn,
                      m, totalVariables);
            }

            throw new Exception("Превышено максимальное количество итераций.");
        }

        // Пересчет симплекс-таблицы
        private static void Pivot(
            double[,] table,
            int[] basis,
            int pivotRow,
            int pivotColumn,
            int m,
            int totalVariables)
        {
            double pivotElement = table[pivotRow, pivotColumn];

            // Делим разрешающую строку
            for (int j = 0; j <= totalVariables; j++)
                table[pivotRow, j] /= pivotElement;

            // Обнуляем разрешающий столбец
            for (int i = 0; i <= m; i++)
            {
                if (i == pivotRow)
                    continue;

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