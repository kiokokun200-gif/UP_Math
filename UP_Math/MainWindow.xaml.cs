using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using ClosedXML.Excel;

namespace UP_Math
{
    public partial class MainWindow : Window
    {
        private int variableCount;
        private int restrictionCount;

        private TextBox[,] restrictionInputs;
        private TextBox[] rightSideInputs;
        private ComboBox[] signInputs;

        private TextBox[] objectiveInputs;
        private TextBox constantInput;
        private ComboBox optimizationInput;

        private SimplexResult lastResult;

        public MainWindow()
        {
            InitializeComponent();

            for (int i = 1; i <= 10; i++)
            {
                VariablesComboBox.Items.Add(i);
                RestrictionsComboBox.Items.Add(i);
            }

            VariablesComboBox.SelectedItem = 3;
            RestrictionsComboBox.SelectedItem = 4;
        }

        // Переход к заполнению ограничений
        private void NextButton_Click(object sender, RoutedEventArgs e)
        {
            variableCount = Convert.ToInt32(VariablesComboBox.SelectedItem);
            restrictionCount = Convert.ToInt32(RestrictionsComboBox.SelectedItem);

            CreateRestrictionsTable();

            StartPanel.Visibility = Visibility.Collapsed;
            RestrictionsPanel.Visibility = Visibility.Visible;
        }

        // Создание таблицы ограничений
        private void CreateRestrictionsTable()
        {
            RestrictionsGrid.Children.Clear();
            RestrictionsGrid.RowDefinitions.Clear();
            RestrictionsGrid.ColumnDefinitions.Clear();

            restrictionInputs = new TextBox[restrictionCount, variableCount];
            rightSideInputs = new TextBox[restrictionCount];
            signInputs = new ComboBox[restrictionCount];

            int columns = variableCount + 2;

            for (int i = 0; i < columns; i++)
            {
                RestrictionsGrid.ColumnDefinitions.Add(
                    new ColumnDefinition { Width = new GridLength(100) });
            }

            for (int i = 0; i <= restrictionCount; i++)
            {
                RestrictionsGrid.RowDefinitions.Add(
                    new RowDefinition { Height = new GridLength(45) });
            }

            // Заголовки
            for (int j = 0; j < variableCount; j++)
            {
                AddTextBlock(RestrictionsGrid,
                    "x" + (j + 1), 0, j);
            }

            AddTextBlock(RestrictionsGrid, "Знак", 0, variableCount);
            AddTextBlock(RestrictionsGrid, "B", 0, variableCount + 1);

            // Строки ограничений
            for (int i = 0; i < restrictionCount; i++)
            {
                for (int j = 0; j < variableCount; j++)
                {
                    TextBox box = CreateTextBox();

                    restrictionInputs[i, j] = box;

                    Grid.SetRow(box, i + 1);
                    Grid.SetColumn(box, j);

                    RestrictionsGrid.Children.Add(box);
                }

                ComboBox sign = new ComboBox
                {
                    FontSize = 16,
                    Margin = new Thickness(3),
                    VerticalContentAlignment = VerticalAlignment.Center
                };

                sign.Items.Add("<=");
                sign.Items.Add(">=");
                sign.Items.Add("=");

                sign.SelectedIndex = 0;

                signInputs[i] = sign;

                Grid.SetRow(sign, i + 1);
                Grid.SetColumn(sign, variableCount);

                RestrictionsGrid.Children.Add(sign);

                TextBox right = CreateTextBox();

                rightSideInputs[i] = right;

                Grid.SetRow(right, i + 1);
                Grid.SetColumn(right, variableCount + 1);

                RestrictionsGrid.Children.Add(right);
            }
        }

        // Создание таблицы целевой функции
        private void CreateObjectiveTable()
        {
            ObjectiveGrid.Children.Clear();
            ObjectiveGrid.RowDefinitions.Clear();
            ObjectiveGrid.ColumnDefinitions.Clear();

            objectiveInputs = new TextBox[variableCount];

            for (int i = 0; i < variableCount + 2; i++)
            {
                ObjectiveGrid.ColumnDefinitions.Add(
                    new ColumnDefinition { Width = new GridLength(100) });
            }

            ObjectiveGrid.RowDefinitions.Add(
                new RowDefinition { Height = new GridLength(45) });

            for (int j = 0; j < variableCount; j++)
            {
                AddTextBlock(ObjectiveGrid,
                    "x" + (j + 1), 0, j);

                TextBox box = CreateTextBox();

                objectiveInputs[j] = box;

                Grid.SetRow(box, 1);
                Grid.SetColumn(box, j);

                ObjectiveGrid.Children.Add(box);
            }

            ObjectiveGrid.RowDefinitions.Add(
                new RowDefinition { Height = new GridLength(45) });

            AddTextBlock(ObjectiveGrid, "C", 0, variableCount);
            AddTextBlock(ObjectiveGrid, "Тип", 0, variableCount + 1);

            constantInput = CreateTextBox();
            constantInput.Text = "0";

            Grid.SetRow(constantInput, 1);
            Grid.SetColumn(constantInput, variableCount);

            ObjectiveGrid.Children.Add(constantInput);

            optimizationInput = new ComboBox
            {
                FontSize = 16,
                Margin = new Thickness(3),
                VerticalContentAlignment = VerticalAlignment.Center
            };

            optimizationInput.Items.Add("max");
            optimizationInput.Items.Add("min");
            optimizationInput.SelectedIndex = 0;

            Grid.SetRow(optimizationInput, 1);
            Grid.SetColumn(optimizationInput, variableCount + 1);

            ObjectiveGrid.Children.Add(optimizationInput);
        }

        private TextBox CreateTextBox()
        {
            return new TextBox
            {
                FontSize = 16,
                Margin = new Thickness(3),
                VerticalContentAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center
            };
        }

        private void AddTextBlock(Grid grid, string text, int row, int column)
        {
            TextBlock block = new TextBlock
            {
                Text = text,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            Grid.SetRow(block, row);
            Grid.SetColumn(block, column);

            grid.Children.Add(block);
        }

        // Переход к целевой функции
        private void ObjectiveButton_Click(object sender, RoutedEventArgs e)
        {
            CreateObjectiveTable();

            RestrictionsPanel.Visibility = Visibility.Collapsed;
            ObjectivePanel.Visibility = Visibility.Visible;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            RestrictionsPanel.Visibility = Visibility.Collapsed;
            StartPanel.Visibility = Visibility.Visible;
        }

        private void ObjectiveBackButton_Click(object sender, RoutedEventArgs e)
        {
            ObjectivePanel.Visibility = Visibility.Collapsed;
            RestrictionsPanel.Visibility = Visibility.Visible;
        }

        // Очистка полей
        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            foreach (TextBox box in restrictionInputs)
                box.Clear();

            foreach (TextBox box in rightSideInputs)
                box.Clear();

            foreach (TextBox box in objectiveInputs)
                box.Clear();

            constantInput.Clear();

            foreach (ComboBox combo in signInputs)
                combo.SelectedIndex = 0;

            optimizationInput.SelectedIndex = 0;
        }

        // Получение числового значения из TextBox
        private double ReadNumber(TextBox box)
        {
            double value;

            string text = box.Text.Trim().Replace(',', '.');

            if (!double.TryParse(
                text,
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out value))
            {
                throw new Exception("Проверьте правильность заполнения всех числовых полей.");
            }

            return value;
        }

        // Расчет
        private void CalculateButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                double[,] a = new double[restrictionCount, variableCount];
                double[] b = new double[restrictionCount];
                string[] signs = new string[restrictionCount];

                double[] c = new double[variableCount];

                for (int i = 0; i < restrictionCount; i++)
                {
                    for (int j = 0; j < variableCount; j++)
                        a[i, j] = ReadNumber(restrictionInputs[i, j]);

                    b[i] = ReadNumber(rightSideInputs[i]);
                    signs[i] = signInputs[i].SelectedItem.ToString();
                }

                for (int j = 0; j < variableCount; j++)
                    c[j] = ReadNumber(objectiveInputs[j]);

                double constant = ReadNumber(constantInput);

                bool maximize = optimizationInput.SelectedItem.ToString() == "max";

                lastResult = SimplexMethod.Solve(
    a, b, signs, c, constant, maximize);

                // Показываем экран результата
                ObjectivePanel.Visibility = Visibility.Collapsed;
                ResultPanel.Visibility = Visibility.Visible;

                ShowResult();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Вывод результата
        private void ShowResult()
        {
            ResultStackPanel.Children.Clear();

            TextBlock status = new TextBlock
            {
                Text = lastResult.Message,
                FontSize = 19,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 15),
                Foreground = lastResult.Status == "Optimal"
                    ? Brushes.Green
                    : Brushes.DarkRed
            };

            ResultStackPanel.Children.Add(status);

            if (lastResult.Status != "Optimal")
                return;

            TextBlock answer = new TextBlock
            {
                Text = "Значение целевой функции: " +
                       lastResult.Objective.ToString("0.####"),
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.DarkGreen,
                Margin = new Thickness(0, 0, 0, 15)
            };

            ResultStackPanel.Children.Add(answer);

            // Значения переменных
            for (int i = 0; i < lastResult.Variables.Length; i++)
            {
                TextBlock variable = new TextBlock
                {
                    Text = "x" + (i + 1) + " = " +
                           lastResult.Variables[i].ToString("0.####"),
                    FontSize = 18,
                    Margin = new Thickness(5)
                };

                ResultStackPanel.Children.Add(variable);
            }

            // Заголовок таблицы
            TextBlock tableTitle = new TextBlock
            {
                Text = "Итоговая симплекс-таблица",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 20, 0, 10)
            };

            ResultStackPanel.Children.Add(tableTitle);

            if (lastResult.Tableau == null)
                return;

            int rows = lastResult.Tableau.GetLength(0);
            int columns = lastResult.Tableau.GetLength(1);

            Grid table = new Grid
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 5, 0, 15)
            };

            // Ширина каждого столбца
            for (int j = 0; j < columns; j++)
            {
                table.ColumnDefinitions.Add(
                    new ColumnDefinition
                    {
                        Width = new GridLength(90)
                    });
            }

            // Высота каждой строки
            for (int i = 0; i < rows; i++)
            {
                table.RowDefinitions.Add(
                    new RowDefinition
                    {
                        Height = new GridLength(35)
                    });
            }

            // Заполнение таблицы
            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < columns; j++)
                {
                    TextBlock cell = new TextBlock
                    {
                        Text = lastResult.Tableau[i, j].ToString("0.####"),
                        FontSize = 14,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };

                    Border border = new Border
                    {
                        BorderBrush = Brushes.Gray,
                        BorderThickness = new Thickness(0.5),
                        Child = cell,
                        Background = i == rows - 1
                            ? Brushes.LightBlue
                            : Brushes.White
                    };

                    Grid.SetRow(border, i);
                    Grid.SetColumn(border, j);

                    table.Children.Add(border);
                }
            }

            ResultStackPanel.Children.Add(table);
        }

        private void ResultBackButton_Click(object sender, RoutedEventArgs e)
        {
            ResultPanel.Visibility = Visibility.Collapsed;
            ObjectivePanel.Visibility = Visibility.Visible;
        }

        private void HomeButton_Click(object sender, RoutedEventArgs e)
        {
            ResultPanel.Visibility = Visibility.Collapsed;
            StartPanel.Visibility = Visibility.Visible;
        }

        // Импорт из Excel
        private void ImportButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "Excel файлы (*.xlsx)|*.xlsx"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                using (XLWorkbook workbook = new XLWorkbook(dialog.FileName))
                {
                    var sheet = workbook.Worksheet("Задача");

                    int n = sheet.Cell(1, 1).GetValue<int>();
                    int m = sheet.Cell(1, 2).GetValue<int>();

                    variableCount = n;
                    restrictionCount = m;

                    VariablesComboBox.SelectedItem = n;
                    RestrictionsComboBox.SelectedItem = m;

                    CreateRestrictionsTable();

                    for (int i = 0; i < m; i++)
                    {
                        for (int j = 0; j < n; j++)
                            restrictionInputs[i, j].Text =
                                sheet.Cell(i + 3, j + 1).GetValue<string>();

                        signInputs[i].SelectedItem =
                            sheet.Cell(i + 3, n + 1).GetValue<string>();

                        rightSideInputs[i].Text =
                            sheet.Cell(i + 3, n + 2).GetValue<string>();
                    }

                    CreateObjectiveTable();

                    for (int j = 0; j < n; j++)
                        objectiveInputs[j].Text =
                            sheet.Cell(m + 4, j + 1).GetValue<string>();

                    optimizationInput.SelectedItem =
                        sheet.Cell(m + 4, n + 1).GetValue<string>();

                    constantInput.Text =
                        sheet.Cell(m + 4, n + 2).GetValue<string>();
                }

                StartPanel.Visibility = Visibility.Collapsed;
                RestrictionsPanel.Visibility = Visibility.Collapsed;
                ObjectivePanel.Visibility = Visibility.Visible;

                MessageBox.Show("Данные успешно загружены.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка импорта: " + ex.Message);
            }
        }

        // Экспорт в Excel
        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dialog = new SaveFileDialog
            {
                Filter = "Excel файлы (*.xlsx)|*.xlsx",
                FileName = "Решение.xlsx"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                using (XLWorkbook workbook = new XLWorkbook())
                {
                    var sheet = workbook.Worksheets.Add("Задача");

                    sheet.Cell(1, 1).Value = variableCount;
                    sheet.Cell(1, 2).Value = restrictionCount;

                    for (int i = 0; i < restrictionCount; i++)
                    {
                        for (int j = 0; j < variableCount; j++)
                            sheet.Cell(i + 3, j + 1).Value =
                                restrictionInputs[i, j].Text;

                        sheet.Cell(i + 3, variableCount + 1).Value =
                            signInputs[i].SelectedItem.ToString();

                        sheet.Cell(i + 3, variableCount + 2).Value =
                            rightSideInputs[i].Text;
                    }

                    for (int j = 0; j < variableCount; j++)
                        sheet.Cell(restrictionCount + 4, j + 1).Value =
                            objectiveInputs[j].Text;

                    sheet.Cell(restrictionCount + 4, variableCount + 1).Value =
                        optimizationInput.SelectedItem.ToString();

                    sheet.Cell(restrictionCount + 4, variableCount + 2).Value =
                        constantInput.Text;

                    sheet.Columns().AdjustToContents();

                    var resultSheet = workbook.Worksheets.Add("Результат");

                    resultSheet.Cell(1, 1).Value = "Статус";
                    resultSheet.Cell(1, 2).Value = lastResult.Message;

                    resultSheet.Cell(2, 1).Value = "Целевая функция";
                    resultSheet.Cell(2, 2).Value = lastResult.Objective;

                    for (int i = 0; i < lastResult.Variables.Length; i++)
                    {
                        resultSheet.Cell(i + 4, 1).Value = "x" + (i + 1);
                        resultSheet.Cell(i + 4, 2).Value =
                            lastResult.Variables[i];
                    }

                    resultSheet.Columns().AdjustToContents();

                    workbook.SaveAs(dialog.FileName);
                }

                MessageBox.Show("Файл успешно сохранен.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка экспорта: " + ex.Message);
            }
        }
    }
}