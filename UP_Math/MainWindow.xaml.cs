using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace UP_Math
{
    public partial class MainWindow : Window
    {
        int[,] costs =
        {
            { 22, 14, 16, 28, 30 },
            { 19, 17, 26, 36, 36 },
            { 37, 30, 31, 39, 41 }
        };
        int[] supplies = { 350, 200, 300 };

        int[] demands = { 170, 140, 200, 195, 145 };

        int[,] plan = new int[3, 5];

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Calculate_Click(object sender, RoutedEventArgs e)
        {
            int[] a = (int[])supplies.Clone();
            int[] b = (int[])demands.Clone();

            plan = new int[3, 5];

            bool[] usedRows = new bool[3];
            bool[] usedColumns = new bool[5];

            while (true)
            {
                int min = int.MaxValue;
                int minI = -1;
                int minJ = -1;

                for (int i = 0; i < 3; i++)
                {
                    for (int j = 0; j < 5; j++)
                    {
                        if (!usedRows[i] && !usedColumns[j])
                        {
                            if (costs[i, j] < min)
                            {
                                min = costs[i, j];
                                minI = i;
                                minJ = j;
                            }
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

            ShowResult();
        }

        private void ShowResult()
        {
            DataTable table = new DataTable();

            table.Columns.Add("Поставщик");

            for (int j = 0; j < 5; j++)
                table.Columns.Add("B" + (j + 1));

            table.Columns.Add("Запас");

            for (int i = 0; i < 3; i++)
            {
                DataRow row = table.NewRow();

                row[0] = "A" + (i + 1);

                for (int j = 0; j < 5; j++)
                {
                    if (plan[i, j] > 0)
                        row[j + 1] = costs[i, j] + " (" + plan[i, j] + ")";
                    else
                        row[j + 1] = costs[i, j].ToString();
                }

                row[6] = supplies[i];
                table.Rows.Add(row);
            }

            DataRow lastRow = table.NewRow();
            lastRow[0] = "Потребность";

            for (int j = 0; j < 5; j++)
                lastRow[j + 1] = demands[j];

            lastRow[6] = supplies[0] + supplies[1] + supplies[2];

            table.Rows.Add(lastRow);

            ResultGrid.ItemsSource = table.DefaultView;

            int total = 0;

            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 5; j++)
                {
                    total += costs[i, j] * plan[i, j];
                }
            }

            ResultText.Text = "Общая стоимость перевозок: " + total;
        }
    }
}




