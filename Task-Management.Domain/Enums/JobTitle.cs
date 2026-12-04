namespace Task_Management.Domain.Enums;

// A person's position in the organisation. A label only: it is shown next to
// their name and grants no permissions (those come from UserRole).
public enum JobTitle
{
    None = 0,
    Pmo = 1,
    ProjectManager = 2,
    SoftwareDevelopmentLead = 3,
    SoftwareDeveloper = 4,
    AiDeveloper = 5,
    OdooImplementor = 6
}
