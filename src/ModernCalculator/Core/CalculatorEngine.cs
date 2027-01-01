using System;
using System.Collections.Generic;
using System.Linq;

namespace ModernCalculator.Core
{
    /// <summary>
    /// Zustandsautomat des Rechners: nimmt Tasten entgegen und liefert die Anzeigetexte.
    /// Kennt keine Oberfläche und wirft bei Benutzereingaben keine Ausnahmen.
    /// </summary>
    public sealed class CalculatorEngine
    {
        private const int MaxDigits = NumberFormatter.DisplayDigits;
        private const int MaxEntryLength = 32;
        private const int MaxTokens = 400;
        private const int MaxOperandTextLength = 4000;
        private const int MaxUndoSteps = 500;

        private enum Phase { Input, Result, Error }

        /// <summary>Momentaufnahme des Rechners. Listen werden nie verändert, sondern immer ersetzt.</summary>
        private sealed class State
        {
            public Phase Phase;
            public Token[] Tokens = new Token[0];
            /// <summary>Gerade getippte Zahl oder null.</summary>
            public string Entry;
            /// <summary>Berechneter aktueller Operand (z. B. √(9)) oder null.</summary>
            public Operand Operand;
            /// <summary>Angezeigter Wert, solange kein Operand vorliegt.</summary>
            public Number Shown = Number.Zero;
            /// <summary>Fertige Ausdruckszeile nach "=" oder einem Fehler.</summary>
            public string FinishedExpression;
            public string ErrorMessage;
            public BinaryOperator? RepeatOperator;
            public Operand RepeatOperand;

            public bool HasOperand { get { return Entry != null || Operand != null; } }
            public Token LastToken { get { return Tokens.Length == 0 ? null : Tokens[Tokens.Length - 1]; } }
        }

        private readonly List<State> _undo = new List<State>();
        private State _state = new State();

        public CalculatorEngine() { Notice = ""; }

        /// <summary>Wird nach jeder erfolgreichen Berechnung ausgelöst.</summary>
        public event Action<CalculationRecord> Calculated;

        public bool HasError { get { return _state.Phase == Phase.Error; } }

        /// <summary>Hinweis zur letzten Eingabe, sonst leer.</summary>
        public string Notice { get; private set; }

        public string DisplayText
        {
            get
            {
                if (HasError) return _state.ErrorMessage;
                if (_state.Entry != null) return NumberFormatter.Group(_state.Entry);
                return NumberFormatter.FormatGrouped(DisplayedValue);
            }
        }

        /// <summary>Angezeigter Zahlenwert ohne Tausendertrennzeichen oder null bei einem Fehler.</summary>
        public string PlainDisplayText { get { return HasError ? null : NumberFormatter.Format(DisplayedValue); } }

        public string ExpressionText
        {
            get
            {
                if (_state.FinishedExpression != null) return _state.FinishedExpression;
                bool showOperand = _state.Operand != null && !_state.Operand.IsPlainNumber;
                return Expression.Render(showOperand ? Append(_state.Tokens, new Token(_state.Operand)) : _state.Tokens, 0);
            }
        }

        private Number DisplayedValue { get { return _state.HasOperand ? CurrentOperand.Value : _state.Shown; } }

        private Operand CurrentOperand
        {
            get { return _state.Entry != null ? Operand.FromNumber(Number.Parse(_state.Entry)) : _state.Operand; }
        }

        #region Öffentliche Eingaben

        public void Press(CalculatorKey key)
        {
            Notice = "";
            if (HasError && !StartsNewInput(key)) return;

            if (key <= CalculatorKey.Digit9) { AppendDigit((char)('0' + (key - CalculatorKey.Digit0))); return; }
            switch (key)
            {
                case CalculatorKey.DecimalPoint: AppendDecimalPoint(); break;
                case CalculatorKey.ToggleSign: ToggleSign(); break;
                case CalculatorKey.Add: PressOperator(BinaryOperator.Add); break;
                case CalculatorKey.Subtract: PressOperator(BinaryOperator.Subtract); break;
                case CalculatorKey.Multiply: PressOperator(BinaryOperator.Multiply); break;
                case CalculatorKey.Divide: PressOperator(BinaryOperator.Divide); break;
                case CalculatorKey.Power: PressOperator(BinaryOperator.Power); break;
                case CalculatorKey.Percent: ApplyFunction(o => o.Percent(GetPercentBase()), o => o.PercentText); break;
                case CalculatorKey.Square: ApplyFunction(o => o.Square(), o => o.SquareText); break;
                case CalculatorKey.SquareRoot: ApplyFunction(o => o.SquareRoot(), o => o.SquareRootText); break;
                case CalculatorKey.Reciprocal: ApplyFunction(o => o.Reciprocal(), o => o.ReciprocalText); break;
                case CalculatorKey.Pi: InsertOperand(Operand.Pi()); break;
                case CalculatorKey.OpenParenthesis: OpenParenthesis(); break;
                case CalculatorKey.CloseParenthesis: CloseParenthesis(); break;
                case CalculatorKey.Clear: Reset(); break;
                case CalculatorKey.ClearEntry: ClearEntry(); break;
                case CalculatorKey.Backspace: Backspace(); break;
                case CalculatorKey.Equals: Calculate(); break;
            }
        }

        /// <summary>
        /// Verwendet eine frühere Berechnung erneut: In einem offenen Ausdruck wird das Ergebnis
        /// eingesetzt, sonst die gesamte Berechnung wieder angezeigt.
        /// </summary>
        public void Recall(CalculationRecord record)
        {
            Notice = "";
            if (_state.Phase == Phase.Input && _state.Tokens.Length > 0) { InsertNumber(record.Result); return; }
            Reset();
            _state = new State
            {
                Phase = Phase.Result,
                Operand = Operand.FromNumber(record.Result),
                FinishedExpression = record.Expression + " ="
            };
        }

        /// <summary>Ersetzt die aktuelle Eingabe durch eine fertige Zahl (z. B. aus der Zwischenablage).</summary>
        public void InsertNumber(Number value)
        {
            Notice = "";
            if (_state.Phase != Phase.Input) Reset();
            SetInput(_state.Tokens, null, Operand.FromNumber(value));
        }

        #endregion

        #region Zahleneingabe

        private static bool StartsNewInput(CalculatorKey key)
        {
            return key <= CalculatorKey.DecimalPoint || key == CalculatorKey.Pi || key == CalculatorKey.OpenParenthesis
                || key == CalculatorKey.Clear || key == CalculatorKey.ClearEntry || key == CalculatorKey.Backspace;
        }

        private void AppendDigit(char digit)
        {
            if (!PrepareEntry()) return;
            string entry = _state.Entry ?? "0";
            if (entry == "0") entry = "";
            else if (entry == "-0") entry = "-";

            int significantDigits = entry.Replace("-", "").Replace(".", "").TrimStart('0').Length;
            if (significantDigits >= MaxDigits || entry.Length >= MaxEntryLength) { Notice = ErrorMessages.TooManyDigits; return; }
            SetInput(_state.Tokens, entry + digit, null);
        }

        private void AppendDecimalPoint()
        {
            if (!PrepareEntry()) return;
            string entry = _state.Entry ?? "0";
            if (entry.Contains(".")) { Notice = ErrorMessages.DecimalPointExists; return; }
            SetInput(_state.Tokens, entry + ".", null);
        }

        /// <summary>Beginnt bei Bedarf eine neue Rechnung oder ergänzt ein "×" nach einem fertigen Operanden.</summary>
        private bool PrepareEntry()
        {
            if (_state.Phase != Phase.Input) Reset();
            return _state.Operand == null || InsertImplicitMultiplication();
        }

        private bool InsertImplicitMultiplication()
        {
            if (!HasRoomForTokens()) return false;
            SaveUndo();
            SetInput(Append(_state.Tokens, new Token(CurrentOperand), new Token(BinaryOperator.Multiply)), null, null);
            return true;
        }

        private void InsertOperand(Operand operand)
        {
            if (_state.Phase != Phase.Input) Reset();
            if (_state.HasOperand) { if (!InsertImplicitMultiplication()) return; }
            else SaveUndo();
            SetInput(_state.Tokens, null, operand);
        }

        private void ToggleSign()
        {
            if (!RequireOperand()) return;
            if (_state.Entry != null)
            {
                string entry = _state.Entry;
                SetInput(_state.Tokens, entry[0] == '-' ? entry.Substring(1) : "-" + entry, null);
                return;
            }
            SaveUndo();
            SetInput(_state.Tokens, null, _state.Operand.Negate());
        }

        #endregion

        #region Operatoren, Funktionen und Klammern

        private void PressOperator(BinaryOperator op)
        {
            Token[] tokens = _state.Tokens;
            Number shown = DisplayedValue;
            if (_state.HasOperand)
            {
                if (!HasRoomForTokens()) return;
                tokens = Append(tokens, new Token(CurrentOperand));
            }
            else if (_state.LastToken != null && _state.LastToken.Operator != null)
            {
                // Zwei Operatoren nacheinander: der letzte gilt.
                tokens = tokens.Take(tokens.Length - 1).ToArray();
            }
            else if (_state.LastToken == null || op == BinaryOperator.Add || op == BinaryOperator.Subtract)
            {
                // "-5" am Anfang oder nach einer Klammer wird als "0 - 5" gerechnet.
                tokens = Append(tokens, new Token(Operand.FromNumber(Number.Zero)));
                shown = Number.Zero;
            }
            else { Notice = ErrorMessages.NumberRequired; return; }

            SaveUndo();
            SetInput(Append(tokens, new Token(op)), null, null, shown);
        }

        private void ApplyFunction(Func<Operand, Operand> function, Func<Operand, string> describe)
        {
            if (!RequireOperand()) return;
            Operand operand = CurrentOperand;
            string text = describe(operand);
            if (text.Length > MaxOperandTextLength) { Notice = ErrorMessages.ExpressionTooLong; return; }

            string prefix = _state.Phase == Phase.Input ? Expression.Render(_state.Tokens, 0) : "";
            if (prefix.Length > 0 && !prefix.EndsWith("(")) prefix += " ";
            SaveUndo();
            Guard(prefix + text, () => SetInput(_state.Tokens, null, function(operand)));
        }

        /// <summary>Bei "200 + 10%" bezieht sich der Prozentsatz auf die linke Seite, sonst auf 1.</summary>
        private Number GetPercentBase()
        {
            Token last = _state.LastToken;
            if (last == null || (last.Operator != BinaryOperator.Add && last.Operator != BinaryOperator.Subtract)) return Number.One;
            return Expression.Evaluate(_state.Tokens, FindGroupStart(_state.Tokens), _state.Tokens.Length - 1);
        }

        private void OpenParenthesis()
        {
            if (_state.Phase != Phase.Input) Reset();
            if (!HasRoomForTokens()) return;
            if (_state.HasOperand) { if (!InsertImplicitMultiplication()) return; }
            else SaveUndo();
            SetInput(Append(_state.Tokens, Token.OpenParenthesis), null, null);
        }

        private void CloseParenthesis()
        {
            if (!_state.Tokens.Contains(Token.OpenParenthesis)) { Notice = ErrorMessages.NoOpenParenthesis; return; }
            if (!RequireCompleteExpression()) return;
            SaveUndo();
            string attempted = Expression.Render(Append(_state.Tokens, new Token(CurrentOperand)), 0) + ")";
            Guard(attempted, () => CloseGroup());
        }

        /// <summary>Fasst alles ab der letzten offenen Klammer zu einem Operanden zusammen.</summary>
        private void CloseGroup()
        {
            Token[] tokens = Append(_state.Tokens, new Token(CurrentOperand));
            int start = FindGroupStart(tokens);
            Number value = Expression.Evaluate(tokens, start, tokens.Length);
            SetInput(tokens.Take(start - 1).ToArray(), null, Operand.Group(Expression.Render(tokens, start), value));
        }

        private static int FindGroupStart(Token[] tokens) { return Array.LastIndexOf(tokens, Token.OpenParenthesis) + 1; }

        #endregion

        #region Ergebnis

        private void Calculate()
        {
            if (_state.Phase == Phase.Result)
            {
                if (_state.RepeatOperator == null) return;
                // Wiederholtes "=" führt die letzte Operation mit dem Ergebnis erneut aus.
                SaveUndo();
                Token[] repeated = { new Token(_state.Operand), new Token(_state.RepeatOperator.Value) };
                SetInput(repeated, null, _state.RepeatOperand);
            }
            else
            {
                if (!RequireCompleteExpression()) return;
                SaveUndo();
            }

            int openCount = _state.Tokens.Count(t => t.IsOpenParenthesis);
            string attempted = Expression.Render(Append(_state.Tokens, new Token(CurrentOperand)), 0) + new string(')', openCount);
            CalculationRecord record = null;
            Guard(attempted + " =", () =>
            {
                while (_state.Tokens.Contains(Token.OpenParenthesis)) CloseGroup();

                Operand operand = CurrentOperand;
                Token[] tokens = Append(_state.Tokens, new Token(operand));
                Number value = Expression.Evaluate(tokens, 0, tokens.Length);
                string expression = Expression.Render(tokens, 0);
                _state = new State
                {
                    Phase = Phase.Result,
                    Operand = Operand.FromNumber(value),
                    FinishedExpression = expression + " =",
                    RepeatOperator = tokens.Length > 1 ? tokens[tokens.Length - 2].Operator : null,
                    RepeatOperand = operand
                };
                if (tokens.Length > 1 || !operand.IsPlainNumber) record = new CalculationRecord(expression, value, DateTime.UtcNow);
            });
            if (record != null && Calculated != null) Calculated(record);
        }

        /// <summary>Führt eine Berechnung aus und wechselt bei Rechenfehlern in den Fehlerzustand.</summary>
        private void Guard(string attemptedExpression, Action calculation)
        {
            try { calculation(); }
            catch (CalculationException ex)
            {
                _state = new State { Phase = Phase.Error, ErrorMessage = ex.Message, FinishedExpression = attemptedExpression };
            }
        }

        #endregion

        #region Löschen und Rückgängig

        private void Reset()
        {
            _undo.Clear();
            _state = new State();
        }

        private void ClearEntry()
        {
            if (_state.Phase != Phase.Input) Reset();
            else SetInput(_state.Tokens, null, null);
        }

        /// <summary>Löscht beim Tippen die letzte Ziffer, sonst wird der letzte Schritt zurückgenommen.</summary>
        private void Backspace()
        {
            if (_state.Entry != null)
            {
                string entry = _state.Entry.Substring(0, _state.Entry.Length - 1);
                SetInput(_state.Tokens, entry.Length == 0 || entry == "-" ? null : entry, null);
                return;
            }
            if (_state.HasOperand || HasError)
            {
                if (_undo.Count > 0) _state = PopUndo();
                else Reset();
                return;
            }
            // Nur ein Operator oder eine Klammer steht am Ende: zum Stand davor zurück.
            int count = _state.Tokens.Length;
            while (_undo.Count > 0 && _state.Tokens.Length >= count && count > 0) _state = PopUndo();
        }

        private void SaveUndo()
        {
            _undo.Add(_state);
            if (_undo.Count > MaxUndoSteps) _undo.RemoveAt(0);
        }

        private State PopUndo()
        {
            State state = _undo[_undo.Count - 1];
            _undo.RemoveAt(_undo.Count - 1);
            return state;
        }

        #endregion

        #region Hilfsmethoden

        private void SetInput(Token[] tokens, string entry, Operand operand, Number shown = null)
        {
            _state = new State { Tokens = tokens, Entry = entry, Operand = operand, Shown = shown ?? Number.Zero };
        }

        private bool RequireOperand()
        {
            if (_state.HasOperand) return true;
            Notice = ErrorMessages.NumberRequired;
            return false;
        }

        private bool RequireCompleteExpression()
        {
            if (_state.HasOperand) return true;
            bool afterOperator = _state.LastToken != null && _state.LastToken.Operator != null;
            Notice = afterOperator ? ErrorMessages.Incomplete : ErrorMessages.NumberRequired;
            return false;
        }

        private bool HasRoomForTokens()
        {
            if (_state.Tokens.Length < MaxTokens) return true;
            Notice = ErrorMessages.ExpressionTooLong;
            return false;
        }

        private static Token[] Append(Token[] tokens, params Token[] added) { return tokens.Concat(added).ToArray(); }

        #endregion
    }
}
