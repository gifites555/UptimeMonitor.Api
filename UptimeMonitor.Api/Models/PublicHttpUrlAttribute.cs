using System.ComponentModel.DataAnnotations;
using UptimeMonitor.Api.Services;

namespace UptimeMonitor.Api.Models;

public sealed class PublicHttpUrlAttribute : ValidationAttribute
{
    public PublicHttpUrlAttribute() : base("Enter a public HTTP/HTTPS URL without credentials or a fragment, using the default port (80 or 443).") { }
    public override bool IsValid(object? value) => value is string url && PublicUrlPolicy.TryValidate(url, out _);
}
