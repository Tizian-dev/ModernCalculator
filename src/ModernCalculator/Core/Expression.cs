using System.Collections.Generic;
using System.Text;

namespace ModernCalculator.Core
{
    internal enum BinaryOperator { Add, Subtract, Multiply, Divide, Power }

    /// <summary>Baustein eines Ausdrucks: Operand, Operator oder öffnende Klammer.</summary>
    internal sealed class Token
    {
        public static readonly Token OpenParenthesis = new Token();

        private Token() { }
        public Token(Operand operand) { Operand = operand; }
        public Token(BinaryOperator op) { Operator = op; }

        public Operand Operand { get; private set; }
        public BinaryOperator? Operator { get; private set; }
        public bool IsOpenParenthesis { get { return ReferenceEquals(this, OpenParenthesis); } }
    }

    /// <summary>Darstellung und Auswertung von Token-Folgen mit Punkt-vor-Strich-Regel.</summary>
    internal static class Expression
    {
        private static readonly string[] Symbols = { "+", "−", "×", "÷", "^" };
        private static readonly int[] Precedences = { 1, 1, 2, 2, 3 };

        public static string Render(IList<Token> tokens, int start)
        {
            var text = new StringBuilder();
            bool isFirst = true; // am Anfang oder direkt nach einer Klammer
            for (int i = start; i < tokens.Count; i++)
            {
                Token token = tokens[i];
                if (token.IsOpenParenthesis) { text.Append('('); isFirst = true; continue; }
                if (token.Operator != null)
                {
                    text.Append(' ').Append(Symbols[(int)token.Operator.Value]);
                    if (i + 1 < tokens.Count) text.Append(' ');
                }
                else
                {
                    bool isBase = i + 1 < tokens.Count && tokens[i + 1].Operator == BinaryOperator.Power;
                    text.Append(token.Operand.TextInside(isFirst && !isBase));
                }
                isFirst = false;
            }
            return text.ToString();
        }

        /// <summary>Wertet eine klammerfreie Folge Operand (Operator Operand)* ab start aus.</summary>
        public static Number Evaluate(IList<Token> tokens, int start, int end)
        {
            var values = new Stack<Number>();
            var operators = new Stack<BinaryOperator>();
            for (int i = start; i < end; i++)
            {
                if (tokens[i].Operator == null) { values.Push(tokens[i].Operand.Value); continue; }
                BinaryOperator op = tokens[i].Operator.Value;
                while (operators.Count > 0 && BindsTighter(operators.Peek(), op)) Reduce(values, operators.Pop());
                operators.Push(op);
            }
            while (operators.Count > 0) Reduce(values, operators.Pop());
            return values.Pop();
        }

        private static bool BindsTighter(BinaryOperator left, BinaryOperator right)
        {
            int l = Precedences[(int)left], r = Precedences[(int)right];
            return l > r || (l == r && right != BinaryOperator.Power); // Potenzen sind rechtsassoziativ
        }

        private static void Reduce(Stack<Number> values, BinaryOperator op)
        {
            Number b = values.Pop(), a = values.Pop();
            switch (op)
            {
                case BinaryOperator.Add: values.Push(a + b); break;
                case BinaryOperator.Subtract: values.Push(a - b); break;
                case BinaryOperator.Multiply: values.Push(a * b); break;
                case BinaryOperator.Divide: values.Push(a / b); break;
                default: values.Push(Number.Pow(a, b)); break;
            }
        }
    }
}
