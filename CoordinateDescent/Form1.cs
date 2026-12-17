using System;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CoordinateDescent {
  public partial class Form1 : Form {
    private readonly TextBox[] fields;
    private readonly string[] titles = { "x₀", "y₀", "x от", "x до", "y от", "y до", "Шаг h", "Точность ε" };
    private Descent result;

    public Form1() {
      InitializeComponent();
      fields = new[] { txtX0, txtY0, txtLeft, txtRight, txtBottom, txtTop, txtStep, txtEps };
      table.AutoGenerateColumns = false;
      mode.SelectedIndex = 0;
    }

    private void InputChanged(object sender, EventArgs e) {
      if (fields != null) ClearResult();
    }

    private void ResizePlot(object sender, EventArgs e) {
      plot.Invalidate();
    }

    private void ShowMin(object sender, EventArgs e) {
      Example(false);
    }

    private void ShowMax(object sender, EventArgs e) {
      Example(true);
    }

    private void ClearInputs(object sender, EventArgs e) {
      formula.Clear();
      foreach (TextBox t in fields) t.Clear();
      ClearResult();
    }

    private void ExitForm(object sender, EventArgs e) {
      Close();
    }

    private void ShowHelp(object sender, EventArgs e) {
      MessageBox.Show(
          "Введите выражение без f(x,y) =. Используйте x, y, +, -, *, /, ^ и скобки.\n" +
          "Примеры функций: sin(x), cos(y), exp(x), ln(x), sqrt(y), abs(x).\n" +
          "Углы задаются в радианах. Дроби можно вводить с точкой или запятой.\n\n" +
          "Каждая строка — один проход по x и y. Без улучшения шаг делится пополам.\n" +
          "При шаге ε и отсутствии улучшения поиск завершается.\n" +
          "Результат зависит от старта и шага. Проверьте несколько начальных точек.",
          "Покоординатный спуск");
    }

    private void Example(bool max) {
      formula.Text = max ? "10-(x+2)^2-(y-1)^2" : "(x-2)^2+(y+1)^2";
      mode.SelectedIndex = max ? 1 : 0;
      string[] values = { "0", "0", "-5", "5", "-5", "5", "1", "0,0001" };
      for (int i = 0; i < 8; i++) fields[i].Text = values[i];
      ClearResult();
    }

    private void ClearResult() {
      result = null;
      table.DataSource = null;
      plot.Invalidate();
      answer.Text = "";
      status.Text = "Задайте исходные данные и нажмите «Вычислить» (F5).";
    }

    private double ReadNumber(int i) {
      double value;
      if (!double.TryParse(fields[i].Text.Trim().Replace(',', '.'), NumberStyles.Float,
          CultureInfo.InvariantCulture, out value) || double.IsNaN(value) || double.IsInfinity(value))
        throw new FormatException("Введите число в поле «" + titles[i] + "».");
      return value;
    }

    private async void Calculate(object sender, EventArgs e) {
      ClearResult();
      try {
        string text = formula.Text;
        bool max = mode.SelectedIndex == 1;
        double[] p = new double[8];
        for (int i = 0; i < 8; i++) p[i] = ReadNumber(i);
        menu.Enabled = input.Enabled = false;
        status.Text = "Идёт расчёт…";
        var search = new Descent();
        await Task.Run(() => search.Solve(text, max, p[0], p[1], p[2], p[3], p[4], p[5], p[6], p[7]));
        if (IsDisposed) return;
        result = search;
        table.DataSource = result.Rows;
        var last = result.Rows[result.Rows.Count - 1];
        table.CurrentCell = table[0, 0];
        status.Text = result.Status;
        answer.Text = $"x = {last.X:G10}      y = {last.Y:G10}      f(x, y) = {last.F:G10}      Итераций — {last.K}";
        plot.Invalidate();
      } catch (Exception ex) {
        if (!IsDisposed) status.Text = "Ошибка. " + ex.Message;
      } finally {
        if (!IsDisposed) menu.Enabled = input.Enabled = true;
      }
    }

    private void DrawPath(object sender, PaintEventArgs e) {
      if (result == null) return;
      Graphics g = e.Graphics;
      int w = plot.ClientSize.Width - 120, h = plot.ClientSize.Height - 86;
      if (w < 40 || h < 40) return;
      double a = result.Left, b = result.Right, c = result.Bottom, d = result.Top;
      Func<double, float> X = x => 64 + (float)((x - a) / (b - a) * w);
      Func<double, float> Y = y => 18 + (float)((d - y) / (d - c) * h);
      g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
      for (int i = 0; i <= 4; i++) {
        float u = 64 + i * w / 4f, v = 18 + i * h / 4f;
        g.DrawLine(Pens.Gainsboro, u, 18, u, 18 + h);
        g.DrawLine(Pens.Gainsboro, 64, v, 64 + w, v);
        string xTick = (a + (b - a) * (i / 4.0)).ToString("G4");
        string yTick = (d - (d - c) * (i / 4.0)).ToString("G4");
        g.DrawString(xTick, Font, Brushes.DimGray, u - g.MeasureString(xTick, Font).Width / 2, h + 24);
        g.DrawString(yTick, Font, Brushes.DimGray, 60 - g.MeasureString(yTick, Font).Width, v - 8);
      }
      if (a <= 0 && b >= 0) g.DrawLine(Pens.Gray, X(0), 18, X(0), 18 + h);
      if (c <= 0 && d >= 0) g.DrawLine(Pens.Gray, 64, Y(0), 64 + w, Y(0));
      g.DrawString("x", Font, Brushes.Black, w + 78, h + 10);
      g.DrawString("y", Font, Brushes.Black, 66, 0);
      var rows = result.Rows;
      using (var pen = new Pen(Color.SteelBlue, 2)) {
        for (int i = 1; i < rows.Count; i++) {
          var r = rows[i - 1];
          var t = rows[i];
          g.DrawLine(pen, X(r.X), Y(r.Y), X(t.X), Y(r.Y));
          g.DrawLine(pen, X(t.X), Y(r.Y), X(t.X), Y(t.Y));
        }
      }
      var start = rows[0];
      var end = rows[rows.Count - 1];
      g.FillEllipse(Brushes.MidnightBlue, X(start.X) - 6, Y(start.Y) - 6, 12, 12);
      g.FillEllipse(Brushes.OrangeRed, X(end.X) - 4, Y(end.Y) - 4, 8, 8);
      g.DrawString("●  Начало", Font, Brushes.MidnightBlue, 60, h + 52);
      g.DrawString("●  Конец поиска", Font, Brushes.OrangeRed, 180, h + 52);
    }
  }
}


