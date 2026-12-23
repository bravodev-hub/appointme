namespace AppointMe.Shared.Authentication;

public readonly union Identity(AnonymousIdentity, SystemIdentity, UserIdentity);
