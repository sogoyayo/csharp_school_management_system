using SchoolMs.Domain;

namespace SchoolMs.Tests;

public sealed class SeedTests
{
    private static readonly IReadOnlyList<Course> Courses = Seed.Catalogue();

    [Fact]
    public void ShipTheFiveAdvertisedCourses() => Assert.Equal(
        ["RUST", "SOLIDITY", "WEB3", "PROMPT", "WEB2"],
        Courses.Select(c => c.Code.ToString()));

    [Fact]
    public void OpenEveryCourseWithAFullQuestionSet()
    {
        foreach (var course in Courses)
        {
            Assert.Equal(Course.QuestionsPerCourse, course.Questions.Count);
            Assert.True(course.IsOpen, course.Code.ToString());
        }
    }

    [Fact]
    public void StartEveryCourseUnassignedAndOnTheDefaultScale()
    {
        foreach (var course in Courses)
        {
            Assert.Null(course.Teacher);
            Assert.Equal(50, course.Grading.PassMark);
        }
    }

    [Fact]
    public void WriteEveryTitleAndQuestionTheWayTheValidatorDemands()
    {
        foreach (var course in Courses)
        {
            Assert.Null(Validate.CourseTitle(course.Title));
            foreach (var question in course.Questions)
            {
                Assert.Null(Validate.QuestionText(question.Prompt));
            }
        }
    }

    [Fact]
    public void HaveAReachableAnswerForEveryQuestion()
    {
        foreach (var question in Courses.SelectMany(c => c.Questions))
        {
            Assert.NotEqual("(none)", question.ExpectedAnswer());
        }
    }

    [Fact]
    public void KeepEveryMultipleChoiceQuestionHonest()
    {
        foreach (var question in Courses.SelectMany(c => c.Questions))
        {
            if (question.Kind is not QuestionKind.MultipleChoice mcq)
            {
                continue;
            }

            Assert.True(mcq.Options.Count >= 2, question.Prompt);
            Assert.True(mcq.Correct < mcq.Options.Count, question.Prompt);
            Assert.Equal(mcq.Options.Count, mcq.Options.Distinct(StringComparer.Ordinal).Count());
        }
    }

    [Fact]
    public void GiveEveryGapQuestionAtLeastOneAcceptedSpelling()
    {
        foreach (var question in Courses.SelectMany(c => c.Questions))
        {
            if (question.Kind is not QuestionKind.FillInGap gap)
            {
                continue;
            }

            Assert.NotEmpty(gap.Accepted);
            foreach (var accepted in gap.Accepted)
            {
                Assert.NotEqual(string.Empty, Questions.Normalise(accepted));
                Assert.True(question.IsCorrect(new Answer.Text(accepted)), question.Prompt);
            }
        }
    }

    [Fact]
    public void MixAllThreeQuestionKindsInEveryCourse()
    {
        foreach (var course in Courses)
        {
            var kinds = course.Questions.Select(q => q.Kind.GetType().Name).Distinct().Order();
            Assert.Equal(["FillInGap", "MultipleChoice", "TrueFalse"], kinds);
        }
    }

    [Fact]
    public void ScoreAFullyCorrectPaperAt100InEveryCourse()
    {
        foreach (var course in Courses)
        {
            var answers = course.Questions
                .Select(q => (Answer)(q.Kind switch
                {
                    QuestionKind.MultipleChoice mcq => new Answer.Choice(mcq.Correct),
                    QuestionKind.TrueFalse trueFalse => new Answer.Bool(trueFalse.Correct),
                    QuestionKind.FillInGap gap => new Answer.Text(gap.Accepted[0]),
                    _ => throw new InvalidOperationException("unhandled kind"),
                }))
                .ToList();

            Assert.Equal(100, course.Score(answers));
        }
    }

    [Fact]
    public void DoNotAnswerTrueToEverything()
    {
        var trueFalse = Courses
            .SelectMany(c => c.Questions)
            .Select(q => q.Kind)
            .OfType<QuestionKind.TrueFalse>()
            .ToList();

        var yes = trueFalse.Count(k => k.Correct);
        Assert.InRange(yes, 1, trueFalse.Count - 1);
    }

    [Fact]
    public void HandEverySchoolItsOwnCopy()
    {
        var first = Seed.Catalogue();
        var second = Seed.Catalogue();

        first[0].Grading = new GradingTemplate([], 99);

        Assert.Equal(50, second[0].Grading.PassMark);
    }
}
