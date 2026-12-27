using AppointMe.Organizations.Contracts.Employees.Events;
using AppointMe.Organizations.Employees;
using AppointMe.Organizations.Employees.DeleteEmployee;
using AppointMe.Shared.Domain.Common;
using AppointMe.Shared.Domain.Errors;
using AppointMe.Shared.Users;

namespace AppointMe.Organizations.Tests.Employees;

public class DeleteEmployeeTests
{
    private static Employee EmployeeWithRoles(params Role[] roles) =>
        new()
        {
            Id = new EmployeeId(Guid.NewGuid()),
            CompanyId = new CompanyId(Guid.NewGuid()),
            Name = new PersonName("Ada", "Lovelace"),
            Email = new Email("ada@example.com"),
            Roles = roles,
            UserId = new UserId(Guid.NewGuid()),
            RegistrationDate = DateTimeOffset.UnixEpoch,
            IsDeleted = false,
        };

    [Fact]
    public void should_throw_when_the_member_holds_a_locked_role_even_for_an_actor_who_manages_owners()
    {
        var primaryOwner = EmployeeWithRoles(Role.Owner);

        var act = () => primaryOwner.Delete(new HashSet<Role> { Role.Owner }, canManageSystemRoles: true);

        Assert.Throws<ValidationException>(act);
        Assert.False(primaryOwner.IsDeleted);
        Assert.Empty(primaryOwner.Events);
    }

    [Fact]
    public void should_throw_when_an_owner_is_removed_by_actor_without_manage_owners()
    {
        var owner = EmployeeWithRoles(Role.Owner, Role.Staff);

        var act = () => owner.Delete(new HashSet<Role>(), canManageSystemRoles: false);

        var exception = Assert.Throws<ValidationException>(act);
        Assert.Equal(EmployeeErrorCodes.SystemRoleNotAssignable, exception.Code);
        Assert.False(owner.IsDeleted);
        Assert.Empty(owner.Events);
    }

    [Fact]
    public void should_remove_an_owner_when_actor_manages_owners()
    {
        var owner = EmployeeWithRoles(Role.Owner);

        owner.Delete(new HashSet<Role>(), canManageSystemRoles: true);

        Assert.True(owner.IsDeleted);
        Assert.Contains(owner.Events, @event => @event is EmployeeDeleted);
    }

    [Fact]
    public void should_remove_a_member_without_system_roles_when_actor_lacks_manage_owners()
    {
        var staff = EmployeeWithRoles(Role.Staff, Role.Manager);

        staff.Delete(new HashSet<Role>(), canManageSystemRoles: false);

        Assert.True(staff.IsDeleted);
        Assert.Contains(staff.Events, @event => @event is EmployeeDeleted);
    }
}
