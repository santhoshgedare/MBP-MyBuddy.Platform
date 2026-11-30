using MyBuddy.Domain.Employees;

namespace MyBuddy.UnitTests;

public class EmployeeTests
{
    [Fact]
    public void Employee_NormalizesEmailAndStartsWithStatusHistory()
    {
        var employee = CreateEmployee();

        Assert.Equal("alex@example.test", employee.Email);
        Assert.Equal("ALEX@EXAMPLE.TEST", employee.NormalizedEmail);
        Assert.Equal(EmployeeStatus.Active, employee.Status);
        var initialStatus = Assert.Single(employee.StatusHistory);
        Assert.Null(initialStatus.PreviousStatus);
        Assert.Equal(EmployeeStatus.Active, initialStatus.NewStatus);
        Assert.Equal(TimeSpan.Zero, initialStatus.ChangedAtUtc.Offset);
    }

    [Fact]
    public void ChangeStatus_RecordsReasonAndAudit()
    {
        var employee = CreateEmployee();

        var history = employee.ChangeStatus(EmployeeStatus.OnLeave, "Approved leave", "manager-id");

        Assert.Equal(EmployeeStatus.Active, history.PreviousStatus);
        Assert.Equal(EmployeeStatus.OnLeave, employee.Status);
        Assert.Equal("Approved leave", history.Reason);
        Assert.Equal("manager-id", employee.UpdatedBy);
        Assert.Equal(2, employee.StatusHistory.Count);
    }

    [Fact]
    public void Update_RejectsSelfReportingAndDoesNotMutateEmployee()
    {
        var employee = CreateEmployee();

        Assert.Throws<ArgumentException>(() => employee.Update(
            "Alex",
            "Employee",
            "alex@example.test",
            null,
            "Engineering",
            "Developer",
            employee.Id,
            EmploymentType.FullTime,
            new DateOnly(2024, 1, 1),
            "manager-id"));

        Assert.Null(employee.ManagerId);
        Assert.Null(employee.UpdatedAtUtc);
    }

    private static Employee CreateEmployee()
    {
        var id = Guid.NewGuid();
        return new Employee(
            id,
            Guid.NewGuid(),
            $"ACME-{id:N}".ToUpperInvariant(),
            "Alex",
            "Employee",
            " alex@example.test ",
            null,
            "Engineering",
            "Developer",
            null,
            EmploymentType.FullTime,
            new DateOnly(2024, 1, 1),
            "admin-id");
    }
}
