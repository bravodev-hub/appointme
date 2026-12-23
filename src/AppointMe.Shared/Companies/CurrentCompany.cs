namespace AppointMe.Shared.Companies;

public sealed class CurrentCompany : ICurrentCompany
{
    private static readonly AsyncLocal<CompanyResolution?> Current = new();

    public CompanyResolution Resolution
    {
        get => Current.Value ?? new UnresolvedCompany();
        private set => Current.Value = value;
    }

    public IDisposable Change(CompanyResolution resolution)
    {
        var previous = Resolution;
        Resolution = resolution;
        return new Scope(() => Resolution = previous);
    }

    private sealed class Scope(Action restore) : IDisposable
    {
        public void Dispose() => restore();
    }
}
