using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.VisualBasic;

namespace CLAY {
  public partial class Form1 : Form {
    private double[,] source;
    private readonly List<double[]> answers = new List<double[]>();
    private readonly List<string> names = new List<string>();
    private readonly List<string> times = new List<string>();
    private bool filling;

    public Form1() {
      InitializeComponent();
      numN.ValueChanged += (s, e) => { if (!filling) Fill(null); };
      gridData.CellValueChanged += (s, e) => { if (!filling) ResetResults(); };
      chkGauss.CheckedChanged += (s, e) => ResetResults();
      chkJordan.CheckedChanged += (s, e) => ResetResults();
      chkCramer.CheckedChanged += (s, e) => ResetResults();
      Fill(null);
    }

    private void ResetResults() {
      source = null;
      answers.Clear();
      names.Clear();
      times.Clear();
      gridResult.Columns.Clear();
      lblTime.Text = "Выберите методы и выполните расчёт.";
      lblStatus.Text = "Введите числа или выберите «Данные → Загрузить пример». При смене N таблица очищается.";
    }

    private void AddColumn(DataGridView grid, string title, int width) {
      int index = grid.Columns.Add("col" + grid.Columns.Count, title);
      grid.Columns[index].Width = width;
      grid.Columns[index].SortMode = DataGridViewColumnSortMode.NotSortable;
    }

    private void Fill(double[,] data) {
      filling = true;
      gridData.CancelEdit();
      ResetResults();
      if (data != null) numN.Value = data.GetLength(0);
      int n = (int)numN.Value;
      gridData.Columns.Clear();
      for (int j = 0; j < n; j++)
        AddColumn(gridData, "A" + (j + 1), 88);
      AddColumn(gridData, "B", 88);
      gridData.Columns[n].DefaultCellStyle.BackColor = Color.AliceBlue;
      gridData.Rows.Add(n);
      for (int i = 0; i < n; i++) {
        gridData.Rows[i].HeaderCell.Value = (i + 1).ToString();
        if (data != null)
          for (int j = 0; j <= n; j++)
            gridData[j, i].Value = data[i, j].ToString("R");
      }
      filling = false;
      if (data != null) lblStatus.Text = "Данные загружены. Нажмите «Расчёт → Вычислить».";
    }

    private double[,] ReadGrid() {
      gridData.EndEdit();
      int n = (int)numN.Value;
      double[,] data = new double[n, n + 1];
      for (int i = 0; i < n; i++)
        for (int j = 0; j <= n; j++) {
          try {
            string text = Convert.ToString(gridData[j, i].Value);
            data[i, j] = TableData.Number(text, i + 1, j + 1);
          } catch {
            gridData.CurrentCell = gridData[j, i];
            throw;
          }
        }
      return data;
    }

    private void Busy(bool busy) {
      menuStrip1.Enabled = grpMethods.Enabled = grpInput.Enabled = gridData.Enabled = !busy;
      UseWaitCursor = busy;
    }

    private async Task RunMethod(string name, Func<double[,], double[]> method, double[,] data) {
      lblStatus.Text = "Выполняется метод " + name;
      Stopwatch watch = new Stopwatch();
      double[] x = await Task.Run(() =>
      {
        watch.Start();
        double[] result = method(data);
        watch.Stop();
        return result;
      });

      SlauMethods.Check(data, x);
      answers.Add(x);
      names.Add(name);
      times.Add(name + "   " + watch.Elapsed.TotalMilliseconds.ToString("F4") + " мс");
      lblTime.Text = string.Join("          ", times);

      int col = gridResult.Columns.Count;
      AddColumn(gridResult, name, name == "Жордана — Гаусса" ? 146 : 110);
      if (col == 0) gridResult.Rows.Add(x.Length);
      for (int i = 0; i < x.Length; i++) {
        gridResult.Rows[i].HeaderCell.Value = "x" + (i + 1);
        gridResult[col, i].Value = x[i].ToString("G10");
      }
    }

    private async void miCalculate_Click(object sender, EventArgs e) {
      try {
        ResetResults();
        if (!chkGauss.Checked && !chkJordan.Checked && !chkCramer.Checked)
          throw new Exception("Выберите хотя бы один метод.");
        double[,] data = ReadGrid();
        Busy(true);
        source = data;
        if (chkGauss.Checked) await RunMethod("Гаусса", SlauMethods.Gauss, data);
        if (chkJordan.Checked) await RunMethod("Жордана — Гаусса", SlauMethods.JordanGauss, data);
        if (chkCramer.Checked) await RunMethod("Крамера", SlauMethods.Cramer, data);
        lblStatus.Text = "Расчёт завершён. Решение проверено подстановкой в A · X + B = 0.";
      } catch (Exception ex) { Error(ex); } finally { Busy(false); }
    }

    private void Error(Exception ex) {
      lblStatus.Text = "Операция не завершена.";
      MessageBox.Show(this, ex.Message, "Проверьте данные", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void miGenerate_Click(object sender, EventArgs e) {
      Fill(TableData.Generate((int)numN.Value));
    }

    private void miExample_Click(object sender, EventArgs e) {
      Fill(new double[,] { { 2, 1, -5 }, { 1, -1, -1 } });
    }

    private void miClear_Click(object sender, EventArgs e) { Fill(null); }

    private void miExcel_Click(object sender, EventArgs e) {
      using (var dialog = new OpenFileDialog { Filter = "Excel (*.xlsx)|*.xlsx" }) {
        if (dialog.ShowDialog() != DialogResult.OK) return;
        try { Fill(TableData.ReadExcel(dialog.FileName)); } catch (Exception ex) { Error(ex); }
      }
    }

    private async void miGoogle_Click(object sender, EventArgs e) {
      string link = Interaction.InputBox("Ссылка на лист, доступный для чтения без входа в аккаунт", "Google Таблицы");
      if (string.IsNullOrWhiteSpace(link)) return;
      try {
        Busy(true);
        Fill(await TableData.ReadGoogle(link));
      } catch (Exception ex) { Error(ex); } finally { Busy(false); }
    }

    private void miSave_Click(object sender, EventArgs e) {
      gridData.EndEdit();
      if (answers.Count == 0) {
        MessageBox.Show("Сначала выполните расчёт.");
        return;
      }
      using (var dialog = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = "СЛАУ.xlsx" }) {
        if (dialog.ShowDialog() != DialogResult.OK) return;
        try {
          TableData.Save(dialog.FileName, source, answers, names);
          lblStatus.Text = "Файл сохранён. Лист «Решение СЛАУ».";
        } catch (Exception ex) { Error(ex); }
      }
    }

    private async void miSheets_Click(object sender, EventArgs e) {
      gridData.EndEdit();
      if (answers.Count == 0) {
        MessageBox.Show("Сначала выполните расчёт.");
        return;
      }
      using (var dialog = new OpenFileDialog()) {
        dialog.Title = "Выберите JSON клиента OAuth для настольного приложения Google";
        dialog.Filter = "Google OAuth (*.json)|*.json";
        if (dialog.ShowDialog() != DialogResult.OK) return;
        try {
          Busy(true);
          string url = await GoogleExport.Save(dialog.FileName, source, answers, names);
          lblStatus.Text = "Создана Google Таблица с листом «Решение СЛАУ».";
          Interaction.InputBox("Скопируйте ссылку на результат", "Таблица создана", url);
        } catch (Exception ex) { Error(ex); } finally { Busy(false); }
      }
    }
    private void miExit_Click(object sender, EventArgs e) { Close(); }
    private void miAbout_Click(object sender, EventArgs e) {
      MessageBox.Show("Лабораторная работа №6. Решение A · X + B = 0.\n" +
          "Введите от 2 до 50 строк. В последнем столбце укажите B.\n" +
          "Для загрузки используйте первый лист Excel или ссылку на лист Google.\n" +
          "Пример без заголовков\n2    1    -5\n1   -1    -1\nОтвет   x1 = 2, x2 = 1.", "Справка");
    }
  }
}

