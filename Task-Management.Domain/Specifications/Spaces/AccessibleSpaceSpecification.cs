using Task_Management.Domain.Entities;

namespace Task_Management.Domain.Specifications.Spaces;

// Resolves a single space only if the user owns it or is a member —
// a null result doubles as the access check.
public class AccessibleSpaceSpecification : BaseSpecification<Space>
{
    // seeAll: the Super Admin, who can open any space except a Personal List.
    public AccessibleSpaceSpecification(int spaceId, int userId, bool seeAll = false)
        : base(s => s.Id == spaceId && (
            (seeAll && !s.IsPersonal) || s.OwnerId == userId || s.Members.Any(m => m.Id == userId)))
    {
    }
}
