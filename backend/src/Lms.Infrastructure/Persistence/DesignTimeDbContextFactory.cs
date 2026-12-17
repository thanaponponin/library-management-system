using Lms.Application.Abstractions.Security;
using Lms.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Lms.Infrastructure.Persistence;

/// <summary>Used only by the "dotnet ef" tooling to create migrations without starting the API host.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<LmsDbContext>
{
    public LmsDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<LmsDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=LibraryManagement;Trusted_Connection=True;")
            .Options;
        return new LmsDbContext(options, new DesignTimeUser(), TimeProvider.System);
    }

    private sealed class DesignTimeUser : ICurrentUser
    {
        public int? UserId => null;
        public string? Username => "design-time";
        public UserRole? Role => null;
    }
}
