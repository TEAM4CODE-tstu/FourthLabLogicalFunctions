using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace DomainClassLibrary.LogicFunctions
{
    public sealed class LogicRow
    {
        public int Index { get; init; }
        public string Input { get; init; } = "";
        public bool[] Values { get; init; } = Array.Empty<bool>();
        public bool Result { get; init; }
        public string Output => Result ? "1" : "0";
    }

    public sealed class LogicResult
    {
        public string[] Variables { get; init; } = Array.Empty<string>();
        public List<LogicRow> Rows { get; init; } = new();
        public string Dnf { get; init; } = "";
        public string Knf { get; init; } = "";
        public int DnfLiterals { get; init; }
        public int DnfTerms { get; init; }
        public int KnfLiterals { get; init; }
        public int KnfTerms { get; init; }
    }

    public static class LogicFunctionEngine
    {
        public static LogicResult ByNumber(int variableCount, ulong number)
        {
            ValidateVariableCount(variableCount);
            int count = 1 << variableCount;
            ulong max = count == 64 ? ulong.MaxValue : (1UL << count);
            if (count < 64 && number >= max)
                throw new ArgumentOutOfRangeException(nameof(number), $"Для {variableCount} переменных номер функции должен быть от 0 до {max - 1}.");

            var vars = Enumerable.Range(0, variableCount).Select(i => ((char)('A' + i)).ToString()).ToArray();
            return Build(vars, index => ((number >> index) & 1UL) != 0);
        }

        public static LogicResult ByFormula(string formula)
        {
            if (string.IsNullOrWhiteSpace(formula))
                throw new FormatException("Введите логическую формулу.");

            var tokens = LogicParser.Tokenize(formula);
            var rpn = LogicParser.ToPostfix(tokens);
            var vars = tokens
                .Where(t => t.Kind == TokenKind.Variable)
                .Select(t => t.Text)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(v => v, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (vars.Length == 0)
                throw new FormatException("В формуле должна присутствовать хотя бы одна переменная (A, B, C...).");

            ValidateVariableCount(vars.Length);
            var expandedRpn = LogicParser.ExpandPostfix(rpn);
            var values = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

            return Build(vars, index =>
            {
                for (int i = 0; i < vars.Length; i++)
                    values[vars[i]] = ((index >> (vars.Length - 1 - i)) & 1) != 0;

                return LogicParser.Evaluate(expandedRpn, values);
            });
        }

        public static (bool Equivalent, string Counterexample, bool LeftValue, bool RightValue) Compare(LogicResult left, LogicResult right)
        {
            if (left is null) throw new ArgumentNullException(nameof(left));
            if (right is null) throw new ArgumentNullException(nameof(right));

            var allVars = left.Variables
                .Concat(right.Variables)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(v => v, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            ValidateVariableCount(allVars.Length);

            var allVarIndexMap = allVars
                .Select((v, idx) => (v, idx))
                .ToDictionary(x => x.v, x => x.idx, StringComparer.OrdinalIgnoreCase);

            int totalRows = 1 << allVars.Length;
            for (int mask = 0; mask < totalRows; mask++)
            {
                var values = new bool[allVars.Length];
                for (int j = 0; j < allVars.Length; j++)
                    values[j] = ((mask >> (allVars.Length - 1 - j)) & 1) != 0;

                int leftIndex = 0;
                for (int j = 0; j < left.Variables.Length; j++)
                {
                    int posInAll = allVarIndexMap[left.Variables[j]];
                    if (values[posInAll])
                        leftIndex |= 1 << (left.Variables.Length - 1 - j);
                }

                int rightIndex = 0;
                for (int j = 0; j < right.Variables.Length; j++)
                {
                    int posInAll = allVarIndexMap[right.Variables[j]];
                    if (values[posInAll])
                        rightIndex |= 1 << (right.Variables.Length - 1 - j);
                }

                bool leftRes = left.Rows[leftIndex].Result;
                bool rightRes = right.Rows[rightIndex].Result;

                if (leftRes != rightRes)
                    return (false, string.Concat(values.Select(v => v ? "1" : "0")), leftRes, rightRes);
            }

            return (true, "", false, false);
        }

        private static LogicResult Build(string[] vars, Func<int, bool> evaluate)
        {
            int count = 1 << vars.Length;
            var rows = new List<LogicRow>();
            var ones = new List<int>();
            var zeros = new List<int>();

            for (int index = 0; index < count; index++)
            {
                var values = new bool[vars.Length];
                for (int j = 0; j < vars.Length; j++)
                    values[j] = ((index >> (vars.Length - 1 - j)) & 1) != 0;

                bool result = evaluate(index);
                rows.Add(new LogicRow
                {
                    Index = index,
                    Input = string.Concat(values.Select(v => v ? "1" : "0")),
                    Values = values,
                    Result = result
                });
                (result ? ones : zeros).Add(index);
            }

            string dnf = ones.Count == 0
                ? "0"
                : string.Join(" | ", ones.Select(i => "(" + string.Join(" & ", rows[i].Values.Select((v, j) => v ? vars[j] : "!" + vars[j])) + ")"));

            string knf = zeros.Count == 0
                ? "1"
                : string.Join(" & ", zeros.Select(i => "(" + string.Join(" | ", rows[i].Values.Select((v, j) => v ? "!" + vars[j] : vars[j])) + ")"));

            return new LogicResult
            {
                Variables = vars,
                Rows = rows,
                Dnf = dnf,
                Knf = knf,
                DnfTerms = ones.Count,
                KnfTerms = zeros.Count,
                DnfLiterals = ones.Count * vars.Length,
                KnfLiterals = zeros.Count * vars.Length
            };
        }

        private static void ValidateVariableCount(int n)
        {
            if (n < 1 || n > 6)
                throw new ArgumentOutOfRangeException(nameof(n), "Поддерживается от 1 до 6 переменных. Число строк растёт экспоненциально.");
        }
    }

    internal enum TokenKind { Variable, Not, And, Or, Xor, Implies, Equal, LeftParen, RightParen }
    internal sealed record LogicToken(TokenKind Kind, string Text);

    internal static class LogicParser
    {
        public static List<LogicToken> Tokenize(string input)
        {
            var result = new List<LogicToken>();
            for (int i = 0; i < input.Length;)
            {
                char c = input[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }
                if (char.IsLetter(c))
                {
                    int start = i++;
                    while (i < input.Length && char.IsLetterOrDigit(input[i])) i++;
                    string word = input[start..i];
                    if (word.Equals("not", StringComparison.OrdinalIgnoreCase)) result.Add(new(TokenKind.Not, "!"));
                    else if (word.Equals("and", StringComparison.OrdinalIgnoreCase)) result.Add(new(TokenKind.And, "&"));
                    else if (word.Equals("or", StringComparison.OrdinalIgnoreCase)) result.Add(new(TokenKind.Or, "|"));
                    else result.Add(new(TokenKind.Variable, word.ToUpperInvariant()));
                    continue;
                }
                if (c == '-' && i + 1 < input.Length && input[i + 1] == '>') { result.Add(new(TokenKind.Implies, "->")); i += 2; continue; }
                TokenKind kind = c switch
                {
                    '!' => TokenKind.Not,
                    '&' => TokenKind.And,
                    '|' => TokenKind.Or,
                    '^' => TokenKind.Xor,
                    '=' => TokenKind.Equal,
                    '(' => TokenKind.LeftParen,
                    ')' => TokenKind.RightParen,
                    _ => throw new FormatException($"Недопустимый символ '{c}' в позиции {i + 1}.")
                };
                result.Add(new(kind, c.ToString()));
                i++;
            }
            if (result.Count == 0) throw new FormatException("Формула пуста.");
            return result;
        }

        public static List<LogicToken> ExpandPostfix(List<LogicToken> rpn)
        {
            // Раскрываем ^, -> и = только через базис {!, &, |}.
            var parts = new Stack<List<LogicToken>>();
            foreach (var token in rpn)
            {
                if (token.Kind == TokenKind.Variable) { parts.Push(new List<LogicToken> { token }); continue; }
                if (token.Kind == TokenKind.Not)
                {
                    var operand = parts.Pop();
                    operand.Add(new(TokenKind.Not, "!"));
                    parts.Push(operand);
                    continue;
                }
                var right = parts.Pop();
                var left = parts.Pop();
                var expanded = new List<LogicToken>();
                void AddRange(List<LogicToken> source) => expanded.AddRange(source);
                void Add(TokenKind kind, string text) => expanded.Add(new LogicToken(kind, text));

                if (token.Kind == TokenKind.And || token.Kind == TokenKind.Or)
                {
                    AddRange(left); AddRange(right); Add(token.Kind, token.Text);
                }
                else if (token.Kind == TokenKind.Implies)
                {
                    AddRange(left); Add(TokenKind.Not, "!"); AddRange(right); Add(TokenKind.Or, "|");
                }
                else if (token.Kind == TokenKind.Xor)
                {
                    AddRange(left); AddRange(right); Add(TokenKind.Not, "!"); Add(TokenKind.And, "&");
                    AddRange(left); Add(TokenKind.Not, "!"); AddRange(right); Add(TokenKind.And, "&"); Add(TokenKind.Or, "|");
                }
                else if (token.Kind == TokenKind.Equal)
                {
                    AddRange(left); AddRange(right); Add(TokenKind.And, "&");
                    AddRange(left); Add(TokenKind.Not, "!"); AddRange(right); Add(TokenKind.Not, "!"); Add(TokenKind.And, "&"); Add(TokenKind.Or, "|");
                }
                parts.Push(expanded);
            }
            if (parts.Count != 1) throw new FormatException("Не удалось раскрыть логическую формулу.");
            return parts.Pop();
        }

        public static List<LogicToken> ToPostfix(List<LogicToken> tokens)
        {
            var output = new List<LogicToken>();
            var stack = new Stack<LogicToken>();
            int previous = -1;
            foreach (var t in tokens)
            {
                bool operand = t.Kind == TokenKind.Variable;
                if (operand)
                {
                    if (previous == 0) throw new FormatException("Между операциями отсутствует оператор.");
                    output.Add(t);
                    previous = 0;
                }
                else if (t.Kind == TokenKind.LeftParen)
                {
                    if (previous == 0 || previous == 2) throw new FormatException("Перед скобкой отсутствует оператор.");
                    stack.Push(t);
                    previous = 2;
                }
                else if (t.Kind == TokenKind.RightParen)
                {
                    while (stack.Count > 0 && stack.Peek().Kind != TokenKind.LeftParen) output.Add(stack.Pop());
                    if (stack.Count == 0) throw new FormatException("Лишняя закрывающая скобка.");
                    stack.Pop();
                    previous = 0;
                }
                else
                {
                    if (t.Kind != TokenKind.Not && previous != 0) throw new FormatException($"Оператор '{t.Text}' не имеет левого операнда.");
                    while (stack.Count > 0 && stack.Peek().Kind != TokenKind.LeftParen &&
                           (Precedence(stack.Peek().Kind) > Precedence(t.Kind) || (Precedence(stack.Peek().Kind) == Precedence(t.Kind) && t.Kind != TokenKind.Not && t.Kind != TokenKind.Implies)))
                        output.Add(stack.Pop());
                    stack.Push(t);
                    previous = 1;
                }
            }
            if (previous == 1 || previous == 2) throw new FormatException("Формула заканчивается незавершённой операцией.");
            while (stack.Count > 0)
            {
                var t = stack.Pop();
                if (t.Kind == TokenKind.LeftParen) throw new FormatException("Не закрыта открывающая скобка.");
                output.Add(t);
            }
            int depth = 0;
            foreach (var t in output)
            {
                if (t.Kind == TokenKind.Variable) depth++;
                else if (t.Kind == TokenKind.Not) { if (depth < 1) throw new FormatException("У отрицания отсутствует операнд."); }
                else { if (depth < 2) throw new FormatException($"У операции '{t.Text}' недостаточно операндов."); depth--; }
            }
            if (depth != 1) throw new FormatException("Некорректная структура формулы.");
            return output;
        }

        public static bool Evaluate(List<LogicToken> rpn, Dictionary<string, bool> vars)
        {
            var stack = new Stack<bool>();
            foreach (var t in rpn)
            {
                if (t.Kind == TokenKind.Variable) stack.Push(vars[t.Text]);
                else if (t.Kind == TokenKind.Not) stack.Push(!stack.Pop());
                else
                {
                    bool b = stack.Pop(), a = stack.Pop();
                    stack.Push(t.Kind switch
                    {
                        TokenKind.And => a && b,
                        TokenKind.Or => a || b,
                        _ => throw new FormatException("Неизвестная операция.")
                    });
                }
            }
            return stack.Pop();
        }

        private static int Precedence(TokenKind kind) => kind switch
        {
            TokenKind.Not => 5,
            TokenKind.And => 4,
            TokenKind.Xor => 3,
            TokenKind.Or => 2,
            TokenKind.Implies => 1,
            TokenKind.Equal => 0,
            _ => -1
        };
    }
}
