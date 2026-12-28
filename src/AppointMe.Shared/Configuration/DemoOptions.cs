namespace AppointMe.Shared.Configuration;

public sealed class DemoOptions
{
    public bool Enabled { get; init; }

    public DemoUserOptions? User { get; init; }
}
