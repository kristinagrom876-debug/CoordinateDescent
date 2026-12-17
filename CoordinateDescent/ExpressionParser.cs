using System;
using System.Globalization;

namespace CoordinateDescent {
  public class ExpressionParser {
    private string text;
    private int position;
    private Node root;

    public ExpressionParser(string expression) {
      text = "";
      position = 0;
      root = null;

      if (expression == null || expression.Trim().Length == 0) {
        throw new FormatException("Пустое выражение");
      }

      if (expression.Length > 250) throw new FormatException("Максимум 250 символов.");
      text = expression.Replace(',', '.');
      root = ParseExpression();
      SkipSpaces();

      if (position < text.Length) {
        if (text[position] == ')') {
          throw new FormatException("Лишняя закрывающая скобка");
        }
        throw new FormatException("Неожиданный символ: " + text[position]);
      }
    }

    public double Evaluate(double x, double y) {
      double result = root.Evaluate(x, y);
      if (double.IsNaN(result) || double.IsInfinity(result))
        throw new ArithmeticException($"Функция не определена или слишком велика при x = {x:G6}, y = {y:G6}.");
      return result;
    }

    private void SkipSpaces() {
      while (position < text.Length && char.IsWhiteSpace(text[position])) {
        ++position;
      }
    }

    private char Current() {
      if (position >= text.Length) {
        return '\0';
      }
      return text[position];
    }

    private Node ParseExpression() {
      Node left;
      char op;
      SkipSpaces();
      left = ParseTerm();
      while (true) {
        SkipSpaces();
        op = Current();
        if (op != '+' && op != '-') {
          break;
        }
        ++position;
        left = new BinaryNode(op, left, ParseTerm());
      }
      return left;
    }

    private Node ParseTerm() {
      Node left;
      char op;
      SkipSpaces();
      left = ParseUnary();
      while (true) {
        SkipSpaces();
        op = Current();
        if (op != '*' && op != '/') {
          break;
        }
        ++position;
        left = new BinaryNode(op, left, ParseUnary());
      }
      return left;
    }

    private Node ParseUnary() {
      char op;
      SkipSpaces();
      op = Current();
      if (op == '+' || op == '-') {
        ++position;
        return new UnaryNode(op, ParseUnary());
      }
      return ParsePower();
    }

    private Node ParsePower() {
      Node left;
      SkipSpaces();
      left = ParsePrimary();
      SkipSpaces();
      if (Current() == '^') {
        ++position;
        return new BinaryNode('^', left, ParseUnary());
      }
      return left;
    }

    private Node ParsePrimary() {
      char ch;
      Node inner;
      SkipSpaces();
      if (position >= text.Length) {
        throw new FormatException("Ожидалось число, x, y или (");
      }
      ch = Current();
      if (ch == '(') {
        ++position;
        inner = ParseExpression();
        SkipSpaces();
        if (Current() != ')') {
          throw new FormatException("Ожидалась закрывающая скобка");
        }
        ++position;
        return inner;
      }
      if ((ch >= '0' && ch <= '9') || ch == '.') {
        return ParseNumber();
      }
      if (ch == 'x' || ch == 'X' || ch == 'y' || ch == 'Y') {
        ++position;
        return new VariableNode(char.ToLowerInvariant(ch));
      }
      if (char.IsLetter(ch)) {
        return ParseName();
      }
      throw new FormatException("Ожидалось число, x, y или (");
    }

    private Node ParseNumber() {
      int start;
      string s;
      double value;
      start = position;
      while (IsDigitOrDot(Current())) {
        ++position;
      }
      if ((Current() == 'e' || Current() == 'E') && IsExponentStart(position + 1)) {
        ++position;
        if (Current() == '+' || Current() == '-') {
          ++position;
        }
        while (IsDigitOrDot(Current())) {
          ++position;
        }
      }
      s = text.Substring(start, position - start);
      try {
        value = double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
      } catch (FormatException) {
        throw new FormatException("Неверное число: " + s);
      }
      return new NumberNode(value);
    }

    private Node ParseName() {
      int start;
      string name;
      Node argument;
      start = position;
      while (position < text.Length && (char.IsLetter(text[position])
          || (text[position] >= '0' && text[position] <= '9'))) {
        ++position;
      }
      name = text.Substring(start, position - start).ToLowerInvariant();
      if (name == "pi") {
        return new NumberNode(Math.PI);
      }
      if (name == "e") {
        return new NumberNode(Math.E);
      }
      if (!IsFunction(name)) {
        throw new FormatException("Неизвестная функция: " + name);
      }
      SkipSpaces();
      if (Current() != '(') {
        throw new FormatException("После функции ожидалась открывающая скобка");
      }
      ++position;
      argument = ParseExpression();
      SkipSpaces();
      if (Current() != ')') {
        throw new FormatException("Ожидалась закрывающая скобка");
      }
      ++position;
      return new FunctionNode(name, argument);
    }

    private bool IsFunction(string name) {
      if (name == "sin" || name == "cos" || name == "tan") { return true; }
      if (name == "asin" || name == "acos" || name == "atan") { return true; }
      if (name == "exp" || name == "ln" || name == "lg") { return true; }
      if (name == "log" || name == "log10") { return true; }
      if (name == "sqrt" || name == "abs") { return true; }
      return false;
    }

    private bool IsDigitOrDot(char ch) {
      if (ch == '.') { return true; }
      return ch >= '0' && ch <= '9';
    }

    private bool IsExponentStart(int index) {
      char c;
      if (index >= text.Length) { return false; }
      c = text[index];
      if (c >= '0' && c <= '9') { return true; }
      if (c == '+' || c == '-') {
        if (index + 1 >= text.Length) { return false; }
        c = text[index + 1];
        return c >= '0' && c <= '9';
      }
      return false;
    }

    private abstract class Node {
      public abstract double Evaluate(double x, double y);
    }

    private class NumberNode : Node {
      private double value;

      public NumberNode(double value) {
        this.value = value;
      }

      public override double Evaluate(double x, double y) {
        return value;
      }
    }

    private class VariableNode : Node {
      private readonly char name;
      public VariableNode(char name) { this.name = name; }

      public override double Evaluate(double x, double y) {
        return name == 'x' ? x : y;
      }
    }

    private class UnaryNode : Node {
      private char op;
      private Node inner;

      public UnaryNode(char op, Node inner) {
        this.op = op;
        this.inner = inner;
      }

      public override double Evaluate(double x, double y) {
        double value;
        value = inner.Evaluate(x, y);
        if (op == '-') { return -value; }
        return value;
      }
    }

    private class BinaryNode : Node {
      private char op;
      private Node left;
      private Node right;

      public BinaryNode(char op, Node left, Node right) {
        this.op = op;
        this.left = left;
        this.right = right;
      }

      public override double Evaluate(double x, double y) {
        double first;
        double second;
        first = left.Evaluate(x, y);
        second = right.Evaluate(x, y);
        if (op == '+') { return first + second; }
        if (op == '-') { return first - second; }
        if (op == '*') { return first * second; }
        if (op == '/') {
          if (second == 0) throw new ArithmeticException("Деление на ноль. Проверьте область поиска.");
          return first / second;
        }
        return Math.Pow(first, second);
      }
    }

    private class FunctionNode : Node {
      private string name;
      private Node argument;

      public FunctionNode(string name, Node argument) {
        this.name = name;
        this.argument = argument;
      }

      public override double Evaluate(double x, double y) {
        double value;
        value = argument.Evaluate(x, y);
        switch (name) {
          case "sin": return Math.Sin(value);
          case "cos": return Math.Cos(value);
          case "tan": return Math.Tan(value);
          case "asin": return Math.Asin(value);
          case "acos": return Math.Acos(value);
          case "atan": return Math.Atan(value);
          case "exp": return Math.Exp(value);
          case "ln": return Math.Log(value);
          case "log": return Math.Log(value);
          case "lg": return Math.Log10(value);
          case "log10": return Math.Log10(value);
          case "sqrt": return Math.Sqrt(value);
          case "abs": return Math.Abs(value);
          default: throw new FormatException("Неизвестная функция: " + name);
        }
      }
    }
  }
}

