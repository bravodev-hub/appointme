namespace AppointMe.Shared.Authentication;

public readonly union Identity(AnonymousIdentity, UserIdentity, SystemIdentity);
