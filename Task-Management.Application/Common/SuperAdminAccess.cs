using Task_Management.Domain.Entities;
using Task_Management.Domain.Enums;
using Task_Management.Domain.Interfaces;

namespace Task_Management.Application.Common;

// The Super Admin can see and change everything in every shared space and
// project (not other people's Personal Lists), whether or not they're a
// member. Nobody else gets this. Read from the database, not the login token,
// so a role change takes effect at once.
internal static class SuperAdminAccess
{
    public static async Task<bool> IsSuperAdminAsync(IUnitOfWork unitOfWork, int userId)
    {
        var user = await unitOfWork.Repository<User>().GetByIdAsync(userId);
        return user is { Role: UserRole.SuperAdmin, IsActive: true, IsDeleted: false };
    }
}
