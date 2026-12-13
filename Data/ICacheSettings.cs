namespace CustomAdoNetDataService.Data;
public interface ICacheSettings { TimeSpan Expiration { get; } }
public sealed class CacheSettings(IConfiguration configuration) : ICacheSettings
{
    public TimeSpan Expiration => TimeSpan.FromSeconds(Math.Max(1, configuration.GetValue<int>("Cache:ExpirationSeconds", 60)));
}