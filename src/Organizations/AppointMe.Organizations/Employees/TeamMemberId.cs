using AppointMe.Organizations.Invitations;

namespace AppointMe.Organizations.Employees;

/// <summary>The id of an employee, or of the invitation of a person who hasn't joined yet.</summary>
public readonly union TeamMemberId(ResourceId<EmployeeId>, ResourceId<EmployeeInvitationId>);
