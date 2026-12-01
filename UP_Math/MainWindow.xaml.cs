
using ClosedXML.Excel;
using Microsoft.Win32;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace UP_Math
{

    public partial class MainWindow : Window
    {
        TextBox[,] cells;

        int supplierCount;
        int consumerCount;

        int[,] costs;
        int[,] plan;
        int[] supplies;
        int[] demands;

        string lastResult = "";

        public MainWindow()
        {
            InitializeComponent();
            CreateTable(3, 5);
        }

        private void CreateTable_Click(object sender, RoutedEventArgs e)
        {
            int rows, cols;

            if (!int.TryParse(RowsBox.Text, out rows) ||
                !int.TryParse(ColumnsBox.Text, out cols) ||
                rows < 1 || cols < 1)
            {
                MessageBox.Show("Введите корректное количество строк и столбцов.");
                return;
            }

            CreateTable(rows, cols);
        }

        private void CreateTable(int rows, int cols)
        {
            supplierCount = rows;
            consumerCount = cols;

            cells = new TextBox[rows + 1, cols + 1];

            InputGrid.Children.Clear();
            InputGrid.RowDefinitions.Clear();
            InputGrid.ColumnDefinitions.Clear();

            for (int i = 0; i <= rows + 1; i++)
                InputGrid.RowDefinitions.Add(
                    new RowDefinition { Height = GridLength.Auto });

            for (int j = 0; j <= cols + 1; j++)
                InputGrid.ColumnDefinitions.Add(
                    new ColumnDefinition { Width = GridLength.Auto });

            AddLabel("", 0, 0);

            for (int j = 0; j < cols; j++)
                AddLabel("B" + (j + 1), 0, j + 1);

            AddLabel("Запасы", 0, cols + 1);

            for (int i = 0; i < rows; i++)
            {
                AddLabel("A" + (i + 1), i + 1, 0);

                for (int j = 0; j < cols; j++)
                {
                    TextBox box = CreateBox();
                    cells[i, j] = box;
                    AddElement(box, i + 1, j + 1);
                }

                TextBox supplyBox = CreateBox();
                cells[i, cols] = supplyBox;
                AddElement(supplyBox, i + 1, cols + 1);
            }

            AddLabel("Потребности", rows + 1, 0);

            for (int j = 0; j < cols; j++)
            {
                TextBox demandBox = CreateBox();
                cells[rows, j] = demandBox;
                AddElement(demandBox, rows + 1, j + 1);
            }

            AddLabel("", rows + 1, cols + 1);

            ResultGrid.Children.Clear();
            CostText.Text = "";
            lastResult = "";
        }

        private TextBox CreateBox()
        {
            return new TextBox
            {
                Width = 70,
                Height = 32,
                Margin = new Thickness(2),
                Text = "0",
                TextAlignment = TextAlignment.Center,
                FontSize = 14
            };
        }

        private void AddLabel(string text, int row, int col)
        {
            TextBlock label = new TextBlock
            {
                Text = text,
                Width = 75,
                Height = 32,
                Margin = new Thickness(2),
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            AddElement(label, row, col);
        }

        private void AddElement(UIElement element, int row, int col)
        {
            Grid.SetRow(element, row);
            Grid.SetColumn(element, col);
            InputGrid.Children.Add(element);
        }

        private bool ReadData()
        {
            try
            {
                costs = new int[supplierCount, consumerCount];
                supplies = new int[supplierCount];
                demands = new int[consumerCount];

                for (int i = 0; i < supplierCount; i++)
                {
                    for (int j = 0; j < consumerCount; j++)
                    {
                        costs[i, j] = ReadValue(cells[i, j]);
                    }

                    supplies[i] = ReadValue(cells[i, consumerCount]);
                }

                for (int j = 0; j < consumerCount; j++)
                    demands[j] = ReadValue(cells[supplierCount, j]);

                return true;
            }
            catch
            {
                MessageBox.Show("Заполните все ячейки целыми неотрицательными числами.");
                return false;
            }
        }

        private int ReadValue(TextBox box)
        {
            int value;

            if (!int.TryParse(box.Text, out value) || value < 0)
                throw new Exception();

            return value;
        }

        private void Balance()
        {
            int supplySum = 0;
            int demandSum = 0;

            foreach (int value in supplies)
                supplySum += value;

            foreach (int value in demands)
                demandSum += value;

            if (supplySum == demandSum)
                return;

            if (supplySum > demandSum)
            {
                int[,] newCosts = new int[supplierCount, consumerCount + 1];

                for (int i = 0; i < supplierCount; i++)
                    for (int j = 0; j < consumerCount; j++)
                        newCosts[i, j] = costs[i, j];

                costs = newCosts;

                int[] newDemands = new int[consumerCount + 1];

                for (int j = 0; j < consumerCount; j++)
                    newDemands[j] = demands[j];

                newDemands[consumerCount] = supplySum - demandSum;
                demands = newDemands;
                consumerCount++;
            }
            else
            {
                int[,] newCosts = new int[supplierCount + 1, consumerCount];

                for (int i = 0; i < supplierCount; i++)
                    for (int j = 0; j < consumerCount; j++)
                        newCosts[i, j] = costs[i, j];

                costs = newCosts;

                int[] newSupplies = new int[supplierCount + 1];

                for (int i = 0; i < supplierCount; i++)
                    newSupplies[i] = supplies[i];

                newSupplies[supplierCount] = demandSum - supplySum;
                supplies = newSupplies;
                supplierCount++;
            }
        }

        private void NorthWest_Click(object sender, RoutedEventArgs e)
        {
            if (!ReadData())
                return;

            Balance();

            plan = new int[supplierCount, consumerCount];

            int[] a = (int[])supplies.Clone();
            int[] b = (int[])demands.Clone();

            int i = 0;
            int j = 0;

            while (i < supplierCount && j < consumerCount)
            {
                int amount = Math.Min(a[i], b[j]);

                plan[i, j] = amount;

                a[i] -= amount;
                b[j] -= amount;

                if (a[i] == 0)
                    i++;

                if (b[j] == 0)
                    j++;
            }

            ShowResult("Метод северо-западного угла");
        }

        private void Minimum_Click(object sender, RoutedEventArgs e)
        {
            if (!ReadData())
                return;

            Balance();

            plan = new int[supplierCount, consumerCount];

            int[] a = (int[])supplies.Clone();
            int[] b = (int[])demands.Clone();

            bool[] usedRows = new bool[supplierCount];
            bool[] usedColumns = new bool[consumerCount];

            while (true)
            {
                int min = int.MaxValue;
                int minI = -1;
                int minJ = -1;

                for (int i = 0; i < supplierCount; i++)
                {
                    for (int j = 0; j < consumerCount; j++)
                    {
                        if (!usedRows[i] && !usedColumns[j] &&
                            costs[i, j] < min)
                        {
                            min = costs[i, j];
                            minI = i;
                            minJ = j;
                        }
                    }
                }

                if (minI == -1)
                    break;

                int amount = Math.Min(a[minI], b[minJ]);

                plan[minI, minJ] = amount;

                a[minI] -= amount;
                b[minJ] -= amount;

                if (a[minI] == 0)
                    usedRows[minI] = true;

                if (b[minJ] == 0)
                    usedColumns[minJ] = true;
            }

            ShowResult("Метод минимальных элементов");
        }

        private void ShowResult(string methodName)
        {
            ResultGrid.Children.Clear();
            ResultGrid.RowDefinitions.Clear();
            ResultGrid.ColumnDefinitions.Clear();

            int total = 0;

            for (int i = 0; i < supplierCount; i++)
                for (int j = 0; j < consumerCount; j++)
                    total += costs[i, j] * plan[i, j];

            for (int i = 0; i <= supplierCount + 1; i++)
                ResultGrid.RowDefinitions.Add(
                    new RowDefinition { Height = GridLength.Auto });

            for (int j = 0; j <= consumerCount + 1; j++)
                ResultGrid.ColumnDefinitions.Add(
                    new ColumnDefinition { Width = GridLength.Auto });

            AddResultCell(methodName, 0, 0, Brushes.DarkBlue, true);

            for (int j = 0; j < consumerCount; j++)
                AddResultCell("B" + (j + 1), 0, j + 1, Brushes.Black, true);

            AddResultCell("Запасы", 0, consumerCount + 1, Brushes.Black, true);

            for (int i = 0; i < supplierCount; i++)
            {
                AddResultCell("A" + (i + 1), i + 1, 0, Brushes.Black, true);

                for (int j = 0; j < consumerCount; j++)
                {
                    Brush color = plan[i, j] > 0
                        ? Brushes.Green
                        : Brushes.Black;

                    AddResultCell(plan[i, j].ToString(),
                                    i + 1, j + 1, color,
                                    plan[i, j] > 0);
                }

                AddResultCell(supplies[i].ToString(),
                                i + 1, consumerCount + 1,
                                Brushes.Black, false);
            }

            AddResultCell("Потребности", supplierCount + 1, 0,
                            Brushes.Black, true);

            for (int j = 0; j < consumerCount; j++)
                AddResultCell(demands[j].ToString(),
                                supplierCount + 1, j + 1,
                                Brushes.Black, false);

            int sum = 0;
            foreach (int value in supplies)
                sum += value;

            AddResultCell(sum.ToString(),
                            supplierCount + 1, consumerCount + 1,
                            Brushes.Black, false);

            CostText.Text = "Общая стоимость перевозок: " + total;

            lastResult = methodName + Environment.NewLine +
                            "Общая стоимость перевозок: " + total +
                            Environment.NewLine + Environment.NewLine;

            for (int i = 0; i < supplierCount; i++)
            {
                for (int j = 0; j < consumerCount; j++)
                    lastResult += plan[i, j] + ";";

                lastResult += supplies[i] + Environment.NewLine;
            }

            for (int j = 0; j < consumerCount; j++)
                lastResult += demands[j] + ";";

            lastResult += sum;
        }

        private void AddResultCell(string text, int row, int col,
                                    Brush color, bool bold)
        {
            TextBlock block = new TextBlock
            {
                Text = text,
                Width = 75,
                Height = 32,
                Margin = new Thickness(2),
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = color,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal
            };

            Border border = new Border
            {
                BorderBrush = Brushes.Gray,
                BorderThickness = new Thickness(0.5),
                Child = block
            };

            Grid.SetRow(border, row);
            Grid.SetColumn(border, col);
            ResultGrid.Children.Add(border);
        }

        private void Import_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "Excel (*.xlsx)|*.xlsx";

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                using (var workbook = new XLWorkbook(dialog.FileName))
                {
                    var sheet = workbook.Worksheet(1);
                    int rows = sheet.LastRowUsed().RowNumber();
                    int cols = sheet.LastColumnUsed().ColumnNumber();

                    supplierCount = rows - 1;
                    consumerCount = cols - 1;

                    RowsBox.Text = supplierCount.ToString();
                    ColumnsBox.Text = consumerCount.ToString();

                    CreateTable(supplierCount, consumerCount);

                    for (int i = 0; i < rows; i++)
                    {
                        for (int j = 0; j < cols; j++)
                        {
                            cells[i, j].Text =
                                sheet.Cell(i + 1, j + 1).GetValue<int>().ToString();
                        }
                    }
                }
            }
            catch
            {
                //MessageBox.Show("Не удалось импортировать Excel-файл.");
            }
        }

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            if (lastResult == "")
            {
                MessageBox.Show("Сначала выполните расчёт.");
                return;
            }

            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "Excel (*.xlsx)|*.xlsx";

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                using (var workbook = new XLWorkbook())
                {
                    var sheet = workbook.Worksheets.Add("Опорный план");

                    for (int i = 0; i < supplierCount; i++)
                    {
                        for (int j = 0; j < consumerCount; j++)
                        {
                            sheet.Cell(i + 1, j + 1).Value = plan[i, j];
                        }

                        sheet.Cell(i + 1, consumerCount + 1).Value = supplies[i];
                    }

                    for (int j = 0; j < consumerCount; j++)
                        sheet.Cell(supplierCount + 1, j + 1).Value = demands[j];

                    int sum = 0;
                    foreach (int value in supplies)
                        sum += value;

                    sheet.Cell(supplierCount + 1, consumerCount + 1).Value = sum;

                    sheet.Range(1, 1, supplierCount + 1,
                                consumerCount + 1).Style.Border.OutsideBorder =
                                XLBorderStyleValues.Thin;

                    sheet.Columns().AdjustToContents();

                    workbook.SaveAs(dialog.FileName);
                }

                MessageBox.Show("Результат успешно экспортирован.");
            }
            catch
            {
                MessageBox.Show("Ошибка при экспорте результата.");
            }
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            RowsBox.Text = "3";
            ColumnsBox.Text = "5";

            CreateTable(3, 5);

            lastResult = "";
            CostText.Text = "";
            ResultGrid.Children.Clear();
        }
    }
    

}





