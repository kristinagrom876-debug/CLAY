using ClosedXML.Excel;
using Microsoft.VisualBasic.FileIO;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CLAY {
  public static class TableData {
    private static readonly Random random = new Random();

    public static double[,] Generate(int n) {
      double[,] data = new double[n, n + 1];
      for (int i = 0; i < n; i++) {
        int sum = 0;
        for (int j = 0; j < n; j++) {
          if (i == j) continue;
          data[i, j] = random.Next(-5, 6);
          sum += Math.Abs((int)data[i, j]);
        }
        // Строгое диагональное преобладание гарантирует единственность решения.
        data[i, i] = sum + random.Next(1, 6);
        data[i, n] = random.Next(-20, 21);
      }
      return data;
    }

    public static double Number(string text, int row, int column) {
      double value;
      string s = text.Trim().Replace(',', '.');
      if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
          || double.IsNaN(value) || double.IsInfinity(value))
        throw new Exception($"Строка {row}, столбец {column}. Введите конечное число.");
      return value;
    }

    // При повторной загрузке своего файла берём только A и B.
    private static double[,] Parse(List<string[]> rows) {
      if (rows.Count == 0) throw new Exception("Лист пуст.");
      bool header = rows[0][0].Trim().TrimStart('\uFEFF') == "A1";
      int start = header ? 1 : 0;
      int n = rows.Count - start;
      if (n < 2 || n > 50) throw new Exception("Нужно от 2 до 50 уравнений.");
      int width = rows[0].Length;
      if (width < n + 1 || (!header && width != n + 1))
        throw new Exception($"Для {n} строк нужно {n + 1} столбцов с числами (A и B).");
      if (header) {
        for (int j = 0; j < n; j++)
          if (rows[0][j].Trim().TrimStart('\uFEFF') != "A" + (j + 1))
            throw new Exception("Проверьте заголовки A1, A2, …, AN.");
        if (rows[0][n].Trim() != "B") throw new Exception("После матрицы нужен столбец B.");
      }
      double[,] data = new double[n, n + 1];
      for (int i = 0; i < n; i++) {
        string[] row = rows[i + start];
        if (row.Length < n + 1 || (!header && row.Length != width))
          throw new Exception($"Проверьте число столбцов в строке {i + start + 1}.");
        for (int j = 0; j <= n; j++)
          data[i, j] = Number(row[j], i + start + 1, j + 1);
      }
      return data;
    }

    public static double[,] ReadExcel(string path) {
      var rows = new List<string[]>();
      using (var book = new XLWorkbook(path)) {
        var sheet = book.Worksheet(1);
        var last = sheet.LastCellUsed();
        if (last == null) throw new Exception("Первый лист пуст.");
        int height = sheet.LastRowUsed().RowNumber();
        int width = sheet.LastColumnUsed().ColumnNumber();
        if (height > 51 || width > 54) throw new Exception("На первом листе слишком много данных.");
        for (int i = 1; i <= height; i++) {
          string[] row = new string[width];
          for (int j = 1; j <= width; j++)
            row[j - 1] = sheet.Cell(i, j).GetString();
          rows.Add(row);
        }
      }
      return Parse(rows);
    }

    public static double[,] ReadCsv(string csv) {
      var rows = new List<string[]>();
      using (var reader = new TextFieldParser(new StringReader(csv))) {
        reader.SetDelimiters(",");
        while (!reader.EndOfData) {
          rows.Add(reader.ReadFields());
          if (rows.Count > 51) throw new Exception("В таблице слишком много строк.");
        }
      }
      return Parse(rows);
    }

    public static async Task<double[,]> ReadGoogle(string link) {
      var id = Regex.Match(link.Trim(), @"^https://docs\.google\.com/spreadsheets/d/([a-zA-Z0-9_-]+)(?:/|$)");
      if (!id.Success) throw new Exception("Вставьте обычную ссылку на документ Google Таблиц.");
      var gid = Regex.Match(link, @"[?#&]gid=(\d+)");
      string url = "https://docs.google.com/spreadsheets/d/" + id.Groups[1].Value + "/export?format=csv";
      if (gid.Success) url += "&gid=" + gid.Groups[1].Value;
      using (var client = new HttpClient()) {
        client.Timeout = TimeSpan.FromSeconds(25);
        client.MaxResponseContentBufferSize = 1024 * 1024;
        byte[] bytes = await client.GetByteArrayAsync(url);
        string csv = Encoding.UTF8.GetString(bytes);
        if (csv.TrimStart().StartsWith("<"))
          throw new Exception("Нет доступа к листу. Для закрытой таблицы загрузите файл .xlsx.");
        return ReadCsv(csv);
      }
    }

    public static void Save(string path, double[,] data, List<double[]> answers, List<string> names) {
      int n = data.GetLength(0);
      using (var book = new XLWorkbook()) {
        var sheet = book.AddWorksheet("Решение СЛАУ");
        for (int j = 0; j <= n; j++) {
          sheet.Cell(1, j + 1).Value = j == n ? "B" : "A" + (j + 1);
          for (int i = 0; i < n; i++)
            sheet.Cell(i + 2, j + 1).Value = data[i, j];
        }
        for (int k = 0; k < answers.Count; k++) {
          sheet.Cell(1, n + 2 + k).Value = "X — " + names[k];
          for (int i = 0; i < n; i++)
            sheet.Cell(i + 2, n + 2 + k).Value = answers[k][i];
        }
        sheet.Columns(1, n + 1).Width = 15;
        sheet.Columns(n + 2, n + 1 + answers.Count).Width = 25;
        var title = sheet.Range(1, 1, 1, n + 1 + answers.Count);
        title.Style.Font.Bold = true;
        title.Style.Fill.BackgroundColor = XLColor.LightSteelBlue;
        sheet.SheetView.FreezeRows(1);
        book.SaveAs(path);
      }
    }
  }
}
