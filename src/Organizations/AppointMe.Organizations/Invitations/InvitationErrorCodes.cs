namespace AppointMe.Organizations.Invitations;

public static class InvitationErrorCodes
{
    public static readonly ErrorCode EmployeeAlreadyExists = new("employee_already_exists");
    public static readonly ErrorCode InvitationAlreadyExists = new("invitation_already_exists");
    public static readonly ErrorCode InvitationSentRecently = new("invitation_sent_recently");
}
