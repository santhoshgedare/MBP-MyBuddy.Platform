using FluentValidation;

namespace MyBuddy.Application.Organizations;

public sealed class UpdateOrganizationRequestValidator : AbstractValidator<UpdateOrganizationRequest>
{
    public UpdateOrganizationRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(200);
    }
}

public sealed class AddOrganizationMemberRequestValidator : AbstractValidator<AddOrganizationMemberRequest>
{
    public AddOrganizationMemberRequestValidator()
    {
        RuleFor(request => request.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(request => request.Role).IsInEnum();
    }
}

public sealed class UpdateOrganizationMemberRoleRequestValidator : AbstractValidator<UpdateOrganizationMemberRoleRequest>
{
    public UpdateOrganizationMemberRoleRequestValidator()
    {
        RuleFor(request => request.Role).IsInEnum();
    }
}
