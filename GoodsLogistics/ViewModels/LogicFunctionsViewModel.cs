using DomainClassLibrary.LogicFunctions;
using Lab1.Infrastructure;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace SortingAggregator.ViewModels
{
    public sealed class LogicFunctionsViewModel : ObservableObject
    {
        private string _variableCount = "3";
        private string _functionNumber = "150";
        private string _formula = "A -> B";
        private string _leftFormula = "A -> B";
        private string _rightFormula = "!A | B";
        private string _resultText = "Введите параметры и выберите действие.";
        private string _expandedFormula = "";
        private string _dnf = "";
        private string _knf = "";
        private string _complexityWarning = "";
        private string _comparisonText = "";
        private string _literalCounts = "";

        public ObservableCollection<LogicRow> Rows { get; } = new();

        public string VariableCount { get => _variableCount; set => SetProperty(ref _variableCount, value); }
        public string FunctionNumber { get => _functionNumber; set => SetProperty(ref _functionNumber, value); }
        public string Formula { get => _formula; set => SetProperty(ref _formula, value); }
        public string LeftFormula { get => _leftFormula; set => SetProperty(ref _leftFormula, value); }
        public string RightFormula { get => _rightFormula; set => SetProperty(ref _rightFormula, value); }
        public string ResultText { get => _resultText; set => SetProperty(ref _resultText, value); }
        public string ExpandedFormula { get => _expandedFormula; set => SetProperty(ref _expandedFormula, value); }
        public string Dnf { get => _dnf; set => SetProperty(ref _dnf, value); }
        public string Knf { get => _knf; set => SetProperty(ref _knf, value); }
        public string ComplexityWarning { get => _complexityWarning; set => SetProperty(ref _complexityWarning, value); }
        public string ComparisonText { get => _comparisonText; set => SetProperty(ref _comparisonText, value); }
        public string LiteralCounts { get => _literalCounts; set => SetProperty(ref _literalCounts, value); }

        public RelayCommand TruthTableCommand { get; }
        public RelayCommand DnfCommand { get; }
        public RelayCommand KnfCommand { get; }
        public RelayCommand FormulaCommand { get; }
        public RelayCommand CompareCommand { get; }
        public RelayCommand CopyDnfCommand { get; }
        public RelayCommand CopyKnfCommand { get; }
        public RelayCommand PresetNumberCommand { get; }
        public RelayCommand PresetImplicationCommand { get; }
        public RelayCommand PresetCompareCommand { get; }

        private LogicResult? _current;

        public LogicFunctionsViewModel()
        {
            TruthTableCommand = new RelayCommand(_ => RunNumber());
            DnfCommand = new RelayCommand(_ => RunNumber());
            KnfCommand = new RelayCommand(_ => RunNumber());

            FormulaCommand = new RelayCommand(_ => RunFormula());
            CompareCommand = new RelayCommand(_ => Compare());

            CopyDnfCommand = new RelayCommand(_ => Copy(Dnf));
            CopyKnfCommand = new RelayCommand(_ => Copy(Knf));

            // Пресет № 1: три признака, правило № 11.
            PresetNumberCommand = new RelayCommand(_ =>
            {
                VariableCount = "3";
                FunctionNumber = "11";
                RunNumber();
            });

            // Пресет № 2: (A | B) -> C.
            PresetImplicationCommand = new RelayCommand(_ =>
            {
                Formula = "(A | B) -> C";
                RunFormula();
            });

            // Пресет № 3: проверка эквивалентности
            // (A & B) | (A & !B) и A.
            PresetCompareCommand = new RelayCommand(_ =>
            {
                LeftFormula = "(A & B) | (A & !B)";
                RightFormula = "A";
                Compare();
            });
        }

        private void RunNumber()
        {
            try
            {
                if (!int.TryParse(VariableCount, out int n) || !ulong.TryParse(FunctionNumber, out ulong number))
                    throw new FormatException("Введите целое число признаков партии и номер правила.");
                Show(LogicFunctionEngine.ByNumber(n, number), $"Правило № {number}, признаков: {n}.");
            }
            catch (Exception ex) { ResultText = "Ошибка: " + ex.Message; }
        }

        private void RunFormula()
        {
            try
            {
                _current = LogicFunctionEngine.ByFormula(Formula);
                Show(_current, "Условие отгрузки успешно разобрано и вычислено.");
                ExpandedFormula = Formula + " (расширенные связки вычисляются по правилам базиса {!, &, |}: ^ = (A & !B) | (!A & B); -> = !A | B; = = (A & B) | (!A & !B))";
            }
            catch (Exception ex) { ResultText = "Ошибка разбора: " + ex.Message; }
        }

        private void Show(LogicResult result, string message)
        {
            _current = result;
            Rows.Clear();
            foreach (var row in result.Rows) Rows.Add(row);
            Dnf = result.Dnf;
            Knf = result.Knf;
            LiteralCounts = $"ДНФ: {result.DnfTerms} конъюнктов, {result.DnfLiterals} литералов. КНФ: {result.KnfTerms} дизъюнктов, {result.KnfLiterals} литералов.";
            ComplexityWarning = result.Variables.Length >= 5
                ? $"Внимание: {result.Rows.Count} наборов. Число наборов равно 2ⁿ, поэтому сложность быстро растёт."
                : $"Признаки: {string.Join(", ", result.Variables)}. Всего наборов: {result.Rows.Count}.";
            ResultText = message;
        }

        private void Compare()
        {
            try
            {
                var left = ParseFunctionInput(LeftFormula);
                var right = ParseFunctionInput(RightFormula);
                var comparison = LogicFunctionEngine.Compare(left, right);
                ComparisonText = comparison.Equivalent
                    ? "Правила эквивалентны: столбцы истинности совпадают во всех наборах. Контрпример отсутствует."
                    : $"Правила НЕ эквивалентны. Первое расхождение на наборе: {comparison.Counterexample}; первое правило = {(comparison.LeftValue ? 1 : 0)}, второе правило = {(comparison.RightValue ? 1 : 0)}.";
                Show(left, "Таблица истинности первого правила.");
            }
            catch (Exception ex) { ComparisonText = "Ошибка сравнения: " + ex.Message; }
        }

        private static LogicResult ParseFunctionInput(string input)
        {
            string value = input.Trim();
            if (value.StartsWith("#", StringComparison.Ordinal))
            {
                string[] parts = value.Substring(1).Split(':');
                if (parts.Length != 2 || !int.TryParse(parts[0], out int n) || !ulong.TryParse(parts[1], out ulong number))
                    throw new FormatException("Номер правила задаётся в формате #n:номер, например #3:11.");
                return LogicFunctionEngine.ByNumber(n, number);
            }
            return LogicFunctionEngine.ByFormula(value);
        }

        private static void Copy(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            try { Clipboard.SetText(value); }
            catch (Exception ex) { MessageBox.Show("Не удалось скопировать: " + ex.Message); }
        }
    }
}