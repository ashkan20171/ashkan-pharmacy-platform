using Microsoft.AspNetCore.Identity;
namespace Ashkan.Pharmacy.Infrastructure;
public sealed class ApplicationUser : IdentityUser { public string FullName { get; set; } = ""; }
