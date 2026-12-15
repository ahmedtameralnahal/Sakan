using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Identity;
using Sakan.DAL.Repositories.Abstraction;
using Sakan.DAL.Repositories.Implementaion;
using Sakan.DAL.Repositories.Implementation;

namespace Sakan.DAL
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddDataAccess(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found in appsettings.");

            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));

            services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
            })
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddClaimsPrincipalFactory<ApplicationUserClaimsPrincipalFactory>()
                .AddDefaultTokenProviders();

            services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/AccessDenied";
            });

            // ----- M1 -----
            services.AddScoped<IApplicationUserRepo, ApplicationUserRepo>();
            services.AddScoped<IIdentityVerificationRepo, IdentityVerificationRepo>();
            services.AddScoped<IPaymentMethodRepo, PaymentMethodRepo>();
            services.AddScoped<IAuditLogRepo, AuditLogRepo>();
            services.AddScoped<ITransactionManager, TransactionManager>();

            // ----- M2 -----
            services.AddScoped<IPropertyRepository, PropertyRepository>();
            services.AddScoped<ICancellationPolicyRepository, CancellationPolicyRepository>();
            services.AddScoped<IAmenityRepository, AmenityRepository>();
            services.AddScoped<IExploreRepository, ExploreRepository>();
            services.AddScoped<IListingDetailsRepository, ListingDetailsRepository>();
            services.AddScoped<IHostPropertyRepository, HostPropertyRepository>();
            services.AddScoped<IHostListingRepository, HostListingRepository>();


            // ----- M3 (add your repos here) -----
            services.AddScoped<IAvailabilityBlockRepository, AvailabilityBlockRepository>();
            services.AddScoped<IBookingRepository, BookingRepository>();
            services.AddScoped<IBookingInstallmentRepository, BookingInstallmentRepository>();
            services.AddScoped<IListingRepository, ListingRepository>();


            // ----- M4 (add your repos here) -----
            services.AddScoped<IFinancialTransactionRepository, FinancialTransactionRepository>();
            services.AddScoped<IPaymentAuthorizationRepository, PaymentAuthorizationRepository>();
            services.AddScoped<ISecurityDepositRepository, SecurityDepositRepository>();
            services.AddScoped<IHostPayoutRepository, HostPayoutRepository>();
            services.AddScoped<IHostPenaltyRepository, HostPenaltyRepository>();
            services.AddScoped<IHostPenaltyDeductionRepository, HostPenaltyDeductionRepository>();
            services.AddScoped<IDisputeResolutionReadRepository, DisputeResolutionReadRepository>();

            services.AddScoped<IFinanceBookingRepository, FinanceBookingRepository>();

            // ----- M5 (add your repos here) -----

            services.AddScoped<IDisputeRepository, DisputeRepository>();
            services.AddScoped<IDisputeEvidenceRepository, DisputeEvidenceRepository>();
            services.AddScoped<IDisputeResolutionRepository, DisputeResolutionRepository>();
            services.AddScoped<IConversationRepository, ConversationRepository>();
            services.AddScoped<IMessageRepository, MessageRepository>();
            services.AddScoped<IUserReviewRepository, UserReviewRepository>();
            services.AddScoped<IListingReviewRepository, ListingReviewRepository>();

            return services;
        }
    }
}