namespace Task_Management.Application.Features.Users.DTOs;

// A user as seen on the user-management screen.
public class ManagedUserDto
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int Role { get; set; } // UserRole: Member=0, Admin=1, SuperAdmin=2
    public int JobTitle { get; set; } // JobTitle: None=0, Pmo=1, ProjectManager=2, SoftwareDevelopmentLead=3, SoftwareDeveloper=4, AiDeveloper=5, OdooImplementor=6
    public bool IsActive { get; set; }
    public bool MustChangePassword { get; set; }
    public string? AvatarUrl { get; set; }
    // Whether the current user may manage this user (activate/deactivate,
    // reset password). The frontend uses it to show or hide the actions.
    public bool CanManage { get; set; }
}

public class UpdateUserRoleDto
{
    public int Role { get; set; } // 0 = Member, 1 = Admin
}

public class UpdateUserJobTitleDto
{
    public int JobTitle { get; set; } // 0 = None, 1 = PMO, 2 = Project Manager, 3 = Software Development Lead, 4 = Software Developer, 5 = AI Developer, 6 = Odoo Implementor
}

// What deleting a user would do (shown in the confirmation before deleting).
public class UserDeletionPreviewDto
{
    // Tasks in their Personal List: deleted for good with the account.
    public int PersonalTasks { get; set; }
    // How many of those are subtasks.
    public int PersonalSubtasks { get; set; }
    // Moved to the person deleting them.
    public int SpacesToTransfer { get; set; }
    public int TasksToTransfer { get; set; }
    // Stay, shown as "Deleted user".
    public int CommentsKept { get; set; }
}

public class SetUserStatusDto
{
    public bool IsActive { get; set; }
}

public class ResetUserPasswordDto
{
    public string NewPassword { get; set; } = string.Empty;
}
