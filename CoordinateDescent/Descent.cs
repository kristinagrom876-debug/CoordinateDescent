using System;
using System.Collections.Generic;

namespace CoordinateDescent {
  public class Iteration {
    public int K { get; set; }
    public double Step { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double F { get; set; }
  }

  public class Descent {
    public List<Iteration> Rows = new List<Iteration>();
    public string Status;
    public double Left, Right, Bottom, Top;

    private ExpressionParser function;
    private bool maximum;

    private bool Better(double a, double b) {
      return maximum ? a > b : a < b;
    }

    private double Move(double v, double a, double b, double h, Func<double, double> f) {
      double minus = Math.Max(a, v - h);
      double plus = Math.Min(b, v + h);
      double best = v;
      if (Better(f(minus), f(best))) best = minus;
      if (Better(f(plus), f(best))) best = plus;
      return best;
    }

    private bool Diagonal(double x, double y, double h) {
      double current = function.Evaluate(x, y);
      foreach (int i in new int[] { -1, 1 })
        foreach (int j in new int[] { -1, 1 }) {
          double u = Math.Max(Left, Math.Min(Right, x + i * h));
          double v = Math.Max(Bottom, Math.Min(Top, y + j * h));
          if (Better(function.Evaluate(u, v), current)) return true;
        }
      return false;
    }

    public void Solve(string formula, bool findMax, double x, double y,
                      double a, double b, double c, double d, double h, double eps) {
      Rows.Clear();
      if (a >= b || c >= d)
        throw new ArgumentException("Левая граница каждого интервала должна быть меньше правой.");
      if (double.IsInfinity(b - a) || double.IsInfinity(d - c))
        throw new ArgumentException("Слишком большие интервалы. Уменьшите границы.");
      if (x < a || x > b || y < c || y > d)
        throw new ArgumentException("Начальная точка должна лежать внутри заданных границ или на них.");
      if (eps <= 0 || h <= eps)
        throw new ArgumentException("Должно выполняться 0 < ε < начального шага.");
      if (h > Math.Max(b - a, d - c))
        throw new ArgumentException("Уменьшите шаг до длины большего интервала или меньше.");
      if (a + eps == a || b - eps == b || c + eps == c || d - eps == d)
        throw new ArgumentException("Для таких координат нужно увеличить ε.");

      Left = a; Right = b; Bottom = c; Top = d;
      maximum = findMax;
      function = new ExpressionParser(formula);
      Rows.Add(new Iteration { K = 0, Step = h, X = x, Y = y, F = function.Evaluate(x, y) });

      for (int k = 1; k <= 10000; k++) {
        double oldX = x, oldY = y;
        x = Move(x, a, b, h, t => function.Evaluate(t, y));
        y = Move(y, c, d, h, t => function.Evaluate(x, t));
        Rows.Add(new Iteration { K = k, Step = h, X = x, Y = y, F = function.Evaluate(x, y) });

        if (oldX == x && oldY == y) {
          if (h <= eps) {
            Status = maximum ? "Кандидат на локальный максимум" : "Кандидат на локальный минимум";
            if (Diagonal(x, y, h) || Diagonal(x, y, Math.Min(8 * h, Math.Max(b - a, d - c))))
              Status = "Есть улучшение по диагонали. Экстремум не подтверждён";
            else if (x == a || x == b || y == c || y == d)
              Status += " на границе";
            return;
          }
          h = Math.Max(eps, h / 2);
        }
      }
      Status = "Достигнут предел 10 000 итераций. Сходимость не подтверждена";
    }
  }
}

