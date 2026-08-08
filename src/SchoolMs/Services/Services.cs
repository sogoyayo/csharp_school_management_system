namespace SchoolMs.Services;

/// <summary>
/// The service layer, assembled over one store.
/// </summary>
/// <remarks>
/// Hand-wired on purpose. With eight collaborators and one implementation of
/// each, a DI container would add a framework and a lifecycle to learn without
/// removing a line of this constructor. The implementations are
/// <c>internal sealed</c> and not returned by name, so nothing outside this
/// assembly can depend on one.
/// </remarks>
public sealed class SchoolServices(ISchoolStore store)
{
    public ISchoolStore Store { get; } = store;

    public ISchoolService School { get; } = new DefaultSchoolService(store);

    public IRegistrationService Registration { get; } = new DefaultRegistrationService(store);

    public IAssignmentService Assignment { get; } = new DefaultAssignmentService(store);

    public IEnrollmentService Enrollment { get; } = new DefaultEnrollmentService(store);

    public IQuizService Quiz { get; } = new DefaultQuizService(store);

    public IGradingService Grading { get; } = new DefaultGradingService(store);

    public IMarkingService Marking { get; } = new DefaultMarkingService(store);

    public IReportingService Reporting { get; } = new DefaultReportingService(store);
}
