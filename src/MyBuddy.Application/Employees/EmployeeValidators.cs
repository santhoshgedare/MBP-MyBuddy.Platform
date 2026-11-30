using FluentValidation;

namespace MyBuddy.Application.Employees;

public sealed class CreateEmployeeRequestValidator : AbstractValidator<CreateEmployeeRequest>
{
    public CreateEmployeeRequestValidator()
    {
        RuleFor(request => request.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.LastName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(request => request.PhoneNumber).MaximumLength(32);
        RuleFor(request => request.Department).NotEmpty().MaximumLength(100);
        RuleFor(request => request.Designation).NotEmpty().MaximumLength(100);
        RuleFor(request => request.ManagerId).Must(id => id != Guid.Empty).When(request => request.ManagerId.HasValue);
        RuleFor(request => request.EmploymentType).IsInEnum();
        RuleFor(request => request.HireDate).Must(date => date != DateOnly.MinValue);
    }
}

public sealed class UpdateEmployeeRequestValidator : AbstractValidator<UpdateEmployeeRequest>
{
    public UpdateEmployeeRequestValidator()
    {
        RuleFor(request => request.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.LastName).NotEmpty().MaximumLength(100);
        RuleFor(request => request.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(request => request.PhoneNumber).MaximumLength(32);
        RuleFor(request => request.Department).NotEmpty().MaximumLength(100);
        RuleFor(request => request.Designation).NotEmpty().MaximumLength(100);
        RuleFor(request => request.ManagerId).Must(id => id != Guid.Empty).When(request => request.ManagerId.HasValue);
        RuleFor(request => request.EmploymentType).IsInEnum();
        RuleFor(request => request.HireDate).Must(date => date != DateOnly.MinValue);
    }
}

public sealed class ChangeEmployeeStatusRequestValidator : AbstractValidator<ChangeEmployeeStatusRequest>
{
    public ChangeEmployeeStatusRequestValidator()
    {
        RuleFor(request => request.Status).IsInEnum();
        RuleFor(request => request.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class EmployeeListRequestValidator : AbstractValidator<EmployeeListRequest>
{
    public EmployeeListRequestValidator()
    {
        RuleFor(request => request.Search).MaximumLength(100);
        RuleFor(request => request.Department).MaximumLength(100);
        RuleFor(request => request.Status).IsInEnum().When(request => request.Status.HasValue);
        RuleFor(request => request.Page).InclusiveBetween(1, 1_000_000);
        RuleFor(request => request.PageSize).InclusiveBetween(1, 100);
    }
}
