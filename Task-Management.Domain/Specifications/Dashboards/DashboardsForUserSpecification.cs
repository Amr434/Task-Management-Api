using Task_Management.Domain.Entities;

namespace Task_Management.Domain.Specifications.Dashboards;

public class DashboardsForUserSpecification : BaseSpecification<Dashboard>
{
    // seeAll: the Super Admin, who sees the dashboards of every shared space.
    public DashboardsForUserSpecification(int userId, bool seeAll = false)
        : base(d =>
            d.Space != null &&
            ((seeAll && !d.Space.IsPersonal) || d.Space.OwnerId == userId || d.Space.Members.Any(m => m.Id == userId)))
    {
        AddInclude(d => d.Space!);
        AddInclude(d => d.Owner!);
        AddOrderByDescending(d => d.UpdatedAt);
    }
}
