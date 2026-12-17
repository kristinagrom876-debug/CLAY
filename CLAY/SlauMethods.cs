using System;

namespace CLAY {
  // В последнем столбце исходной таблицы хранится B.
  public static class SlauMethods {
    // Делим каждое уравнение на наибольший модуль коэффициента.
    // Переносим B вправо, получаем A * X = -B.
    private static double[,] Prepare(double[,] data) {
      int n = data.GetLength(0);
      double[,] m = new double[n, n + 1];
      for (int i = 0; i < n; i++) {
        double scale = 0;
        for (int j = 0; j < n; j++)
          scale = Math.Max(scale, Math.Abs(data[i, j]));
        if (scale == 0)
          throw new Exception("В матрице A есть нулевая строка. Единственного решения нет.");

        for (int j = 0; j < n; j++)
          m[i, j] = data[i, j] / scale;
        m[i, n] = -data[i, n] / scale;
      }
      return m;
    }

    // Выбираем главный элемент. При обмене строк определитель меняет знак.
    private static int Pivot(double[,] m, int k) {
      int row = k;
      for (int i = k + 1; i < m.GetLength(0); i++)
        if (Math.Abs(m[i, k]) > Math.Abs(m[row, k]))
          row = i;

      if (row == k) return 1;
      for (int j = 0; j < m.GetLength(1); j++) {
        double temp = m[k, j];
        m[k, j] = m[row, j];
        m[row, j] = temp;
      }
      return -1;
    }

    private static void CheckPivot(double value) {
      if (Math.Abs(value) < 1e-12)
        throw new Exception("Матрица вырождена или близка к вырожденной. " +
                            "Получить единственное решение с нужной точностью не удалось.");
    }

    // Вычитаем из строки i строку k, умноженную на коэффициент.
    private static void Eliminate(double[,] m, int i, int k) {
      double factor = m[i, k] / m[k, k];
      m[i, k] = 0;
      for (int j = k + 1; j < m.GetLength(1); j++)
        m[i, j] -= factor * m[k, j];
    }

    public static double[] Gauss(double[,] data) {
      double[,] m = Prepare(data);
      int n = m.GetLength(0);
      double[] x = new double[n];

      // Прямой ход
      for (int k = 0; k < n; k++) {
        Pivot(m, k);
        CheckPivot(m[k, k]);
        for (int i = k + 1; i < n; i++)
          Eliminate(m, i, k);
      }

      // Обратный ход
      for (int i = n - 1; i >= 0; i--) {
        double sum = m[i, n];
        for (int j = i + 1; j < n; j++)
          sum -= m[i, j] * x[j];
        x[i] = sum / m[i, i];
      }
      return x;
    }

    public static double[] JordanGauss(double[,] data) {
      double[,] m = Prepare(data);
      int n = m.GetLength(0);
      for (int k = 0; k < n; k++) {
        Pivot(m, k);
        double pivot = m[k, k];
        CheckPivot(pivot);
        for (int j = k; j <= n; j++)
          m[k, j] /= pivot;

        // Обнуляем элементы и выше, и ниже диагонали.
        for (int i = 0; i < n; i++)
          if (i != k) Eliminate(m, i, k);
      }

      double[] x = new double[n];
      for (int i = 0; i < n; i++)
        x[i] = m[i, n];
      return x;
    }

    // Определитель треугольной матрицы равен произведению диагональных элементов.
    private static double Determinant(double[,] a, bool main) {
      double[,] m = (double[,])a.Clone();
      int n = m.GetLength(0);
      double det = 1;
      for (int k = 0; k < n; k++) {
        det *= Pivot(m, k);
        if (main) CheckPivot(m[k, k]);
        if (m[k, k] == 0) return 0;
        det *= m[k, k];
        for (int i = k + 1; i < n; i++)
          Eliminate(m, i, k);
      }
      return det;
    }

    public static double[] Cramer(double[,] data) {
      double[,] m = Prepare(data);
      int n = m.GetLength(0);
      double[,] a = new double[n, n];
      for (int i = 0; i < n; i++)
        for (int j = 0; j < n; j++)
          a[i, j] = m[i, j];

      double det = Determinant(a, true);
      double[] x = new double[n];
      for (int j = 0; j < n; j++) {
        double[,] copy = (double[,])a.Clone();
        for (int i = 0; i < n; i++)
          copy[i, j] = m[i, n];
        x[j] = Determinant(copy, false) / det;
      }
      return x;
    }

    // Проверка подстановкой в исходные уравнения.
    public static void Check(double[,] data, double[] x) {
      int n = x.Length;
      for (int i = 0; i < n; i++) {
        double sum = data[i, n];
        double scale = Math.Abs(sum);
        for (int j = 0; j < n; j++) {
          double term = data[i, j] * x[j];
          sum += term;
          scale += Math.Abs(term);
        }
        if (double.IsNaN(sum) || double.IsInfinity(scale) || Math.Abs(sum) > 1e-8 * scale)
          throw new Exception("Не удалось подтвердить точность решения. Проверьте коэффициенты.");
      }
    }
  }
}
