using Microsoft.AspNetCore.Identity;

namespace QueeProject.Models.Entities
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
        public UserRole Role { get; set; } = UserRole.Agent;
        public int? CounterId { get; set; }
        public Counter? Counter { get; set; }
    }

    public enum UserRole
    {
        Admin = 0,
        Agent = 1
    }
}
