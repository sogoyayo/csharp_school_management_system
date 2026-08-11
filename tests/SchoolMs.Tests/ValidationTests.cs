using SchoolMs.Domain;

namespace SchoolMs.Tests;

public sealed class ValidationTests
{
    public static TheoryData<Validator, string, bool> Cases
    {
        get
        {
            var data = new TheoryData<Validator, string, bool>();

            void Add(Validator rule, string[] good, string[] bad)
            {
                foreach (var value in good)
                {
                    data.Add(rule, value, true);
                }

                foreach (var value in bad)
                {
                    data.Add(rule, value, false);
                }
            }

            Add(
                Validate.PersonName,
                ["Ada Obi", "O'Neill-Smith", "Ng", new string('a', 50)],
                ["A", new string('a', 51), "Ada2", "Ada@Obi", string.Empty]);
            Add(
                Validate.SchoolName,
                ["Web3 Academy", "abc", new string('a', 80)],
                ["ab", new string('a', 81)]);
            Add(
                Validate.Address,
                ["12 Admiralty Way, Lekki", "abcde", new string('a', 120)],
                ["abcd", new string('a', 121)]);
            Add(
                Validate.Email,
                ["ada@web3academy.ng", "a.b@sub.domain.co.uk"],
                ["ada", "@example.com", "ada@", "ada@example", "ada@@example.com", "ada@.com", "ada@example.c"]);
            Add(
                Validate.Phone,
                ["08031234567", "+234 803 123 4567", "(080) 312-3456", "1234567"],
                ["123456", "1234567890123456", "0803abc4567", "+++", string.Empty, "   "]);
            Add(Validate.QuestionText, ["What is a borrow?"], ["hi", new string('a', 201)]);
            Add(Validate.AnswerText, ["mut"], [string.Empty, new string('a', 101)]);
            Add(Validate.CourseTitle, ["Rust Programming"], ["ab", new string('a', 61)]);
            Add(Validate.GradeLabel, ["Distinction"], [string.Empty, new string('a', 31)]);

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ApplyEachFieldShapeRule(Validator rule, string value, bool acceptable) =>
        Assert.Equal(acceptable, rule(value) is null);
}
