using DomainClassLibrary.LogicFunctions;
using Xunit;

namespace Contracts.Tests
{
    public class LogicFunctionsTests
    {
        [Fact]
        public void NumberFunction_UsesBitIndexAsTruthTableRow()
        {
            var result = LogicFunctionEngine.ByNumber(3, 11);
            Assert.Equal(new[] { true, true, false, true, false, false, false, false },
                result.Rows.Select(row => row.Result));
        }

        [Fact]
        public void Implication_EqualsNotAOrB()
        {
            var left = LogicFunctionEngine.ByFormula("A -> B");
            var right = LogicFunctionEngine.ByFormula("!A | B");
            Assert.True(LogicFunctionEngine.Compare(left, right).Equivalent);
        }

        [Fact]
        public void Xor_IsExpandedAndEvaluatedCorrectly()
        {
            var result = LogicFunctionEngine.ByFormula("A ^ B");
            Assert.Equal(new[] { false, true, true, false }, result.Rows.Select(row => row.Result));
        }

        [Fact]
        public void Implication_IsRightAssociative()
        {
            var result = LogicFunctionEngine.ByFormula("A -> B -> C");
            Assert.True(result.Rows[0].Result); // 0 -> (0 -> 0) = 1
        }

        [Fact]
        public void Equivalence_IsTrueWhenOperandsMatch()
        {
            var result = LogicFunctionEngine.ByFormula("A = B");
            Assert.Equal(new[] { true, false, false, true }, result.Rows.Select(row => row.Result));
        }

        [Fact]
        public void DifferentFunctions_ReturnFirstCounterexample()
        {
            var left = LogicFunctionEngine.ByFormula("A & B");
            var right = LogicFunctionEngine.ByFormula("A | B");
            var comparison = LogicFunctionEngine.Compare(left, right);
            Assert.False(comparison.Equivalent);
            Assert.Equal("01", comparison.Counterexample);
        }

        [Fact]
        public void DnfAndKnf_ContainCanonicalTerms()
        {
            var result = LogicFunctionEngine.ByFormula("A");
            Assert.Equal(1, result.DnfTerms);
            Assert.Equal(1, result.KnfTerms);
            Assert.Contains("A", result.Dnf);
            Assert.Contains("A", result.Knf);
        }

        [Theory]
        [InlineData("(A & B", "Не закрыта открывающая скобка.")]
        [InlineData("A &", "Формула заканчивается незавершённой операцией.")]
        public void InvalidFormula_ThrowsDiagnostic(string formula, string expectedMessage)
        {
            var exception = Assert.Throws<FormatException>(() => LogicFunctionEngine.ByFormula(formula));
            Assert.Equal(expectedMessage, exception.Message);
        }
    }
}
