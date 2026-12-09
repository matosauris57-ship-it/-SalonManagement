using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;
using Salon.Infrastructure.Identity;

namespace Salon.Infrastructure.Persistence;

/// <summary>
/// EF Core database context with ASP.NET Core Identity stores.
/// </summary>
public class SalonDbContext : IdentityDbContext<ApplicationUser>
{
    private readonly ICurrentUserService _currentUser;
    private readonly ICurrentBranch _currentBranch;

    public int ActiveBranchId => _currentBranch.BranchId;

    public SalonDbContext(
        DbContextOptions<SalonDbContext> options,
        ICurrentUserService currentUser,
        ICurrentBranch currentBranch)
        : base(options)
    {
        _currentUser = currentUser;
        _currentBranch = currentBranch;
    }

    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerPhoto> CustomerPhotos => Set<CustomerPhoto>();
    public DbSet<Sale> Sales => Set<Sale>();
    /// <summary>Domain salon login accounts (table: Users). Distinct from Identity AspNetUsers.</summary>
    public DbSet<User> DomainUsers => Set<User>();
    public DbSet<StaffSchedule> StaffSchedules => Set<StaffSchedule>();
    public DbSet<Commission> Commissions => Set<Commission>();
    public DbSet<CommissionRule> CommissionRules => Set<CommissionRule>();
    public DbSet<CommissionTier> CommissionTiers => Set<CommissionTier>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<CashDrawerSession> CashDrawerSessions => Set<CashDrawerSession>();
    public DbSet<DailyReconciliation> DailyReconciliations => Set<DailyReconciliation>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<LookPost> LookPosts => Set<LookPost>();
    public DbSet<AccessCode> AccessCodes => Set<AccessCode>();
    public DbSet<PlanService> PlanServices => Set<PlanService>();
    public DbSet<BlogCategory> BlogCategories => Set<BlogCategory>();
    public DbSet<BlogPost> BlogPosts => Set<BlogPost>();
    public DbSet<BlogComment> BlogComments => Set<BlogComment>();
    public DbSet<BlogSetting> BlogSettings => Set<BlogSetting>();
    public DbSet<RewardOffer> RewardOffers => Set<RewardOffer>();
    public DbSet<RewardRedemption> RewardRedemptions => Set<RewardRedemption>();
    public DbSet<RewardSession> RewardSessions => Set<RewardSession>();
    public DbSet<Promotion> Promotions => Set<Promotion>();

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId;

        foreach (var entry in ChangeTracker.Entries<IBelongsToBranch>())
        {
            if (entry.State == EntityState.Added && entry.Entity.BranchId == 0 && ActiveBranchId > 0)
                entry.Entity.AssignBranch(ActiveBranchId);
        }

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.SetCreated(userId);
                    break;

                case EntityState.Modified:
                    entry.Entity.SetUpdated(userId);
                    entry.Property(nameof(AuditableEntity.CreatedAt)).IsModified = false;
                    entry.Property(nameof(AuditableEntity.CreatedBy)).IsModified = false;
                    break;

                case EntityState.Deleted:
                    if (entry.Entity is ISoftDeletable softDeletable)
                    {
                        entry.State = EntityState.Modified;
                        softDeletable.SoftDelete(userId);
                    }
                    break;
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SalonDbContext).Assembly);

        modelBuilder.Entity<Booking>().HasQueryFilter(e => !e.IsDeleted && e.BranchId == ActiveBranchId);
        modelBuilder.Entity<Customer>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<Staff>().HasQueryFilter(e => !e.IsDeleted && e.BranchId == ActiveBranchId);
        modelBuilder.Entity<Service>().HasQueryFilter(e => !e.IsDeleted && e.BranchId == ActiveBranchId);
        modelBuilder.Entity<Plan>().HasQueryFilter(e => !e.IsDeleted && e.BranchId == ActiveBranchId);
        modelBuilder.Entity<Product>().HasQueryFilter(e => e.BranchId == ActiveBranchId);
        modelBuilder.Entity<Sale>().HasQueryFilter(e => e.BranchId == ActiveBranchId);
        modelBuilder.Entity<CashDrawerSession>().HasQueryFilter(e => e.BranchId == ActiveBranchId);
        modelBuilder.Entity<DailyReconciliation>().HasQueryFilter(e => e.BranchId == ActiveBranchId);
    }
}
