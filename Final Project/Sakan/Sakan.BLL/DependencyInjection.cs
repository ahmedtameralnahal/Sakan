using Microsoft.Extensions.DependencyInjection;
using Sakan.BLL.Service.Abstraction;
using Sakan.BLL.Service.Implementation;



namespace Sakan.BLL 
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddBusinessLogic(this IServiceCollection services)
        {
            // ----- M1 -----
            services.AddScoped<IAuditService, AuditService>();
            services.AddScoped<IFileStorageService, FileStorageService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IUserAdminService, UserAdminService>();
            services.AddScoped<IVerificationAdminService, VerificationAdminService>();
            services.AddScoped<IAuditLogAdminService, AuditLogAdminService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IUserProfileService, UserProfileService>();
            services.AddScoped<IMyPaymentMethodService, MyPaymentMethodService>();
            services.AddScoped<IProfileService, ProfileService>();
            services.AddScoped<IMyVerificationService, MyVerificationService>();

            // ----- M2 (add your services here) -----
            services.AddScoped<IAmenityService, AmenityService>();
            services.AddScoped<ICancellationPolicyService, CancellationPolicyService>();
            services.AddScoped<IPropertyService, PropertyService>();
            services.AddScoped<IPropertiesStatsService, PropertiesStatsService>();
            services.AddScoped<IRefundRuleService, RefundRuleService>();
            services.AddScoped<IAddressService, AddressService>();
            services.AddScoped<IExploreService, ExploreService>();
            services.AddScoped<IListingDetailsService, ListingDetailsService>();
            services.AddScoped<IListingImageService, ListingImageService>();
            services.AddScoped<IHostPropertyService, HostPropertyService>();
            services.AddScoped<IHostUnitService, HostUnitService>();
            services.AddScoped<IHostListingService, HostListingService>();
            


            // ----- M3 (add your services here) -----
            services.AddScoped<IBlockService, BlockService>();
            services.AddScoped<IBookingService, BookingService>();
            services.AddScoped<IListingService, ListingService>();
            services.AddScoped<IBookingsStatsService, BookingsStatsService>();
            services.AddScoped<IBlockManagementService, BlockManagementService>();
            services.AddScoped<IPricingService, PricingService>();
            services.AddScoped<IAvailabilityService, AvailabilityService>();
            services.AddScoped<IBookingCommandService, BookingCommandService>();
            services.AddScoped<IBookingInstallmentService, BookingInstallmentService>();
            services.AddScoped<ITripsService, TripsService>();
            services.AddScoped<BookingStateMachine>();
            services.AddScoped<ExpirePendingBookingsTask>();
            services.AddScoped<IMaintenanceTask, ExpirePendingBookingsTask>();
            services.AddScoped<ProcessBookingInstallmentsTask>();
            services.AddScoped<IMaintenanceTask, ProcessBookingInstallmentsTask>();
            services.AddScoped<StartStaysTask>();
            services.AddScoped<IMaintenanceTask, StartStaysTask>();
            services.AddScoped<CompleteStaysTask>();
            services.AddScoped<IMaintenanceTask, CompleteStaysTask>();
            services.AddScoped<IHostBookingCommandService, HostBookingCommandService>();
            services.AddScoped<IHostRequestsService, HostRequestsService>();
            services.AddScoped<IHostBookingsService, HostBookingsService>();

            // ----- M4 (add your services here) 

            services.AddScoped<ILedgerService, LedgerService>();
            services.AddScoped<ILedgerBalanceService, LedgerBalanceService>();
            services.AddScoped<IPayoutService, PayoutService>();
            services.AddScoped<IPenaltyService, PenaltyService>();
            services.AddScoped<IDepositService, DepositService>();
            services.AddScoped<IResolutionFinanceService, ResolutionFinanceService>();
            services.AddScoped<IFinanceStatsService, FinanceStatsService>();

            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<IHostPenaltyService, HostPenaltyService>();
            services.AddScoped<IHostEarningsService, HostEarningsService>();
            services.AddScoped<IBookingPaymentsService, BookingPaymentsService>();

                    // The hosted service resolves each task by its concrete type, so register both
            services.AddScoped<ReleasePayoutsTask>();
            services.AddScoped<IMaintenanceTask, ReleasePayoutsTask>();
            services.AddScoped<ReleaseDepositsTask>();
            services.AddScoped<IMaintenanceTask, ReleaseDepositsTask>();

            // ----- M5 (add your services here) -----
            services.AddScoped<IDisputeService, DisputeService>();
            services.AddScoped<IResolutionService, ResolutionService>();
            services.AddScoped<IReviewService, ReviewService>();
            services.AddScoped<ITrustStatsService, TrustStatsService>();
            services.AddScoped<IConversationService, ConversationService>();
            services.AddScoped<IReviewQueryService, ReviewQueryService>();
            services.AddScoped<IMessageService, MessageService>();
            services.AddScoped<IUserTrustService, UserTrustService>();
            services.AddScoped<IUserReviewService, UserReviewService>();

            return services;
        }
    }
}