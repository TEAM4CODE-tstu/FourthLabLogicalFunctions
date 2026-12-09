using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using DomainClassLibrary.LogicFunctions;

namespace Contracts.Tests
{
    public class FourthLabTest
    {
        // Вспомогательные методы
        // Склеивает значения всех строк таблицы истинности в единую строку нулей и единиц.
        private static string GetTruthColumn(LogicResult result) =>
            string.Concat(result.Rows.Select(r => r.Output));

        // Источники данных 
        // Возвращает наборы входных данных (число переменных, номер функции, ожидаемый столбец) для тестирования ByNumber.
        public static IEnumerable<object[]> GetByNumberData()
        {
            yield return new object[] { 3, 11UL, "11010000" };
            // Константа 0 для 2 переменных
            yield return new object[] { 2, 0UL, "0000" };
            // Константа 1 для 2 переменных 
            yield return new object[] { 2, 15UL, "1111" };
            // Конъюнкция A & B для 2 переменных 
            yield return new object[] { 2, 8UL, "0001" };
            // Дизъюнкция A | B для 2 переменных 
            yield return new object[] { 2, 14UL, "0111" };
            // Отрицание !A для 1 переменной 
            yield return new object[] { 1, 1UL, "10" };
        }

        // Возвращает корректные логические формулы и соответствующие им эталонные столбцы таблицы истинности.
        public static IEnumerable<object[]> GetFormulaTruthTableData()
        {
            // Базовые операции
            yield return new object[] { "!A", "10" };
            yield return new object[] { "not A", "10" };
            yield return new object[] { "A & B", "0001" };
            yield return new object[] { "A and B", "0001" };
            yield return new object[] { "A | B", "0111" };
            yield return new object[] { "A or B", "0111" };
            // Расширенные связки
            yield return new object[] { "A ^ B", "0110" };
            yield return new object[] { "A -> B", "1101" };
            yield return new object[] { "A = B", "1001" };
            // Приоритет операций и скобки
            yield return new object[] { "!A | B", "1101" };
            yield return new object[] { "!(A | B)", "1000" };
            yield return new object[] { "A | B & C", "00011111" };
            yield return new object[] { "(A | B) & C", "00010101" };
            // Правоассоциативность импликации
            yield return new object[] { "A -> B -> C", "11111101" };
        }

        // Возвращает пары логически эквивалентных формул для проверки метода Compare
        public static IEnumerable<object[]> GetEquivalentFormulasData()
        {
            yield return new object[] { "A -> B", "!A | B" };
            // Законы де Моргана
            yield return new object[] { "!(A & B)", "!A | !B" };
            yield return new object[] { "!(A | B)", "!A & !B" };
            // Раскрытие XOR и эквивалентности
            yield return new object[] { "A ^ B", "(A & !B) | (!A & B)" };
            yield return new object[] { "A = B", "(A & B) | (!A & !B)" };
            // Двойное отрицание
            yield return new object[] { "!!A", "A" };
        }

        // Возвращает заведомо некорректные формулы с синтаксическими и логическими ошибками
        public static IEnumerable<object[]> GetInvalidFormulasData()
        {
            yield return new object[] { "" };
            yield return new object[] { "   " };
            yield return new object[] { "1 & 0" }; // Нет переменных
            yield return new object[] { "A @ B" }; // Недопустимый символ
            yield return new object[] { "(A & B" }; // Незакрытая скобка
            yield return new object[] { "A & B)" }; // Лишняя закрывающая скобка
            yield return new object[] { "& B" }; // Нет левого операнда
            yield return new object[] { "A &" }; // Незавершённая операция
            yield return new object[] { "A B" }; // Отсутствует оператор
            yield return new object[] { "A (B)" };// Отсутствует оператор перед скобкой
            yield return new object[] { "A & B & C & D & E & F & G" }; // 7 переменных (максимум 6)
        }

        // 1. Тесты построения таблицы истинности по номеру функции
        // Проверяет корректность построения таблицы истинности по десятичному номеру функции
        [Theory]
        [MemberData(nameof(GetByNumberData))]
        public void ByNumber_BuildsCorrectTruthTable(int varCount, ulong number, string expectedColumn)
        {
            var result = LogicFunctionEngine.ByNumber(varCount, number);

            Assert.Equal(varCount, result.Variables.Length);
            Assert.Equal(1 << varCount, result.Rows.Count);
            Assert.Equal(expectedColumn, GetTruthColumn(result));
        }

        // Проверяет работу метода ByNumber на максимально допустимом числе переменных 
        [Fact]
        public void ByNumber_MaxVariables6_Succeeds()
        {
            var result = LogicFunctionEngine.ByNumber(6, ulong.MaxValue);

            Assert.Equal(6, result.Variables.Length);
            Assert.Equal(64, result.Rows.Count);
            Assert.All(result.Rows, r => Assert.True(r.Result));
        }

        // Проверяет выброс исключения при передаче числа переменных вне диапазона от 1 до 6
        [Theory]
        [InlineData(0, 0UL)]
        [InlineData(7, 0UL)]
        [InlineData(-1, 0UL)]
        public void ByNumber_InvalidVariableCount_ThrowsArgumentOutOfRangeException(int varCount, ulong number)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LogicFunctionEngine.ByNumber(varCount, number));
        }


        // 2. Тесты парсера и вычисления формул
        // Проверяет правильность вычисления таблицы истинности для формул с разными операциями и приоритетами
        [Theory]
        [MemberData(nameof(GetFormulaTruthTableData))]
        public void ByFormula_EvaluatesCorrectly(string formula, string expectedColumn)
        {
            var result = LogicFunctionEngine.ByFormula(formula);

            Assert.Equal(expectedColumn, GetTruthColumn(result));
        }

        // Проверяет приведение переменных к верхнему регистру и их сортировку по алфавиту
        [Fact]
        public void ByFormula_CaseInsensitiveVariablesAndOperators_NormalizesVariables()
        {
            var result = LogicFunctionEngine.ByFormula("b and not a");

            Assert.Equal(new[] { "A", "B" }, result.Variables);
            // !A & B истинно только при A=0, B=1 
            Assert.Equal("0100", GetTruthColumn(result));
        }

        // Проверяет выброс исключения при попытке разобрать синтаксически неверную формулу
        [Theory]
        [MemberData(nameof(GetInvalidFormulasData))]
        public void ByFormula_InvalidInput_ThrowsException(string invalidFormula)
        {
            Assert.ThrowsAny<Exception>(() => LogicFunctionEngine.ByFormula(invalidFormula));
        }

        // 3. Тесты построения СДНФ и СКНФ
        // Проверяет корректность формирования строк СДНФ и СКНФ, а также подсчёт их термов и литералов для конъюнкции
        [Fact]
        public void NormalForms_Conjunction_BuildsCorrectDnfAndKnf()
        {
            var result = LogicFunctionEngine.ByFormula("A & B");

            Assert.Equal("(A & B)", result.Dnf);
            Assert.Equal(1, result.DnfTerms);
            Assert.Equal(2, result.DnfLiterals);

            Assert.Equal("(A | B) & (A | !B) & (!A | B)", result.Knf);
            Assert.Equal(3, result.KnfTerms);
            Assert.Equal(6, result.KnfLiterals);
        }

        // Проверяет граничный случай для тождественно ложной функции, где СДНФ должна выводиться как "0"
        [Fact]
        public void NormalForms_IdenticallyZero_DnfIsZero()
        {
            var result = LogicFunctionEngine.ByFormula("A & !A");

            Assert.Equal("0", result.Dnf);
            Assert.Equal(0, result.DnfTerms);
            Assert.Equal(0, result.DnfLiterals);

            Assert.Equal("(A) & (!A)", result.Knf);
            Assert.Equal(2, result.KnfTerms);
            Assert.Equal(2, result.KnfLiterals);
        }

        // Проверяет граничный случай для тождественно истинной функции, где СКНФ должна выводиться как "1"
        [Fact]
        public void NormalForms_IdenticallyOne_KnfIsOne()
        {
            var result = LogicFunctionEngine.ByFormula("A | !A");

            Assert.Equal("(!A) | (A)", result.Dnf);
            Assert.Equal(2, result.DnfTerms);
            Assert.Equal(2, result.DnfLiterals);

            Assert.Equal("1", result.Knf);
            Assert.Equal(0, result.KnfTerms);
            Assert.Equal(0, result.KnfLiterals);
        }

        // 4. Тесты сравнения функций и поиска контрпримера
        // Проверяет, что метод Compare определяет логически эквивалентные формулы как равные
        [Theory]
        [MemberData(nameof(GetEquivalentFormulasData))]
        public void Compare_EquivalentFormulas_ReturnsTrue(string leftFormula, string rightFormula)
        {
            var left = LogicFunctionEngine.ByFormula(leftFormula);
            var right = LogicFunctionEngine.ByFormula(rightFormula);

            var comparison = LogicFunctionEngine.Compare(left, right);

            Assert.True(comparison.Equivalent);
            Assert.Equal("", comparison.Counterexample);
        }

        // Проверяет эквивалентность функции, заданной по номер, и её аналитической формулы
        [Fact]
        public void Compare_FormulaAndNumber_Equivalent_ReturnsTrue()
        {
            var byNumber = LogicFunctionEngine.ByNumber(3, 11);
            var byFormula = LogicFunctionEngine.ByFormula("!A & (!B | C)");
            var comparison = LogicFunctionEngine.Compare(byNumber, byFormula);
            Assert.True(comparison.Equivalent);
        }
        // Проверяет поиск первого контрпримера при сравнении двух неэквивалентных функций
        [Fact]
        public void Compare_NonEquivalentFormulas_FindsFirstCounterexample()
        {
            var left = LogicFunctionEngine.ByFormula("A & B"); 
            var right = LogicFunctionEngine.ByFormula("A | B");
            var comparison = LogicFunctionEngine.Compare(left, right);
            Assert.False(comparison.Equivalent);
            Assert.Equal("01", comparison.Counterexample);
            Assert.False(comparison.LeftValue);
            Assert.True(comparison.RightValue);
        }
    }
}