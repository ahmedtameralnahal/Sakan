using Microsoft.AspNetCore.Identity;
using Sakan.BLL.ModelVM.Accounts;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Constants;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ITransactionManager _transactions;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ITransactionManager transactions)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _transactions = transactions;
        }

        public async Task<(bool Success, string Message)> Register(RegisterVM vm)
        {
            try
            {
                if (vm.Role != Roles.Guest && vm.Role != Roles.Host)
                    return (false, "Please choose a valid account type.");

                var existing = await _userManager.FindByEmailAsync(vm.Email);
                if (existing != null)
                    return (false, "This email is already registered.");

                using var transaction = _transactions.Begin();
                var user = new ApplicationUser
                {
                    UserName = vm.Email,
                    Email = vm.Email,
                    FullName = vm.FullName.Trim(),
                    DisplayName = vm.DisplayName.Trim(),
                    Gender = vm.Gender,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                var created = await _userManager.CreateAsync(user, vm.Password);
                if (!created.Succeeded)
                {
                    transaction.Rollback();
                    return (false, string.Join(" ", created.Errors.Select(e => e.Description)));
                }

                if (vm.Role == Roles.Host)
                {
                    var guestRoleAdded = await _userManager.AddToRoleAsync(user, Roles.Guest);
                    if (!guestRoleAdded.Succeeded)
                    {
                        transaction.Rollback();
                        return (false, "Could not set up the Guest role. Please try again.");
                    }
                }

                var roleAdded = await _userManager.AddToRoleAsync(user, vm.Role);
                if (!roleAdded.Succeeded)
                {
                    transaction.Rollback();
                    return (false, "Could not set up the account type. Please try again.");
                }

                transaction.Commit();
                return (true, "Account created. You can log in now.");
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error: " + ex.Message);
            }
        }

        public async Task<(bool Success, string Message, bool IsAdmin)> Login(LoginVM vm)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(vm.Email);
                if (user == null)
                    return (false, "Invalid email or password.", false);

                if (!await _userManager.CheckPasswordAsync(user, vm.Password))
                    return (false, "Invalid email or password.", false);

                if (!user.IsActive)
                    return (false, "This account is deactivated. Please contact support.", false);

                var result = await _signInManager.PasswordSignInAsync(user, vm.Password, vm.RememberMe, lockoutOnFailure: false);
                if (!result.Succeeded)
                    return (false, "Invalid email or password.", false);

                var isAdmin = await _userManager.IsInRoleAsync(user, Roles.Admin);
                return (true, "", isAdmin);
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error: " + ex.Message, false);
            }
        }

        public async Task<(bool Success, string Message)> BecomeHost(string userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null || !user.IsActive)
                    return (false, "Account not found.");

                if (await _userManager.IsInRoleAsync(user, Roles.Host))
                    return (false, "You are already a host.");

                using var transaction = _transactions.Begin();
                if (!await _userManager.IsInRoleAsync(user, Roles.Guest))
                {
                    var guestResult = await _userManager.AddToRoleAsync(user, Roles.Guest);
                    if (!guestResult.Succeeded)
                    {
                        transaction.Rollback();
                        return (false, string.Join(" ", guestResult.Errors.Select(e => e.Description)));
                    }
                }

                var hostResult = await _userManager.AddToRoleAsync(user, Roles.Host);
                if (!hostResult.Succeeded)
                {
                    transaction.Rollback();
                    return (false, string.Join(" ", hostResult.Errors.Select(e => e.Description)));
                }

                transaction.Commit();
                await _signInManager.SignOutAsync();

                return (true, "You are now a host. Log out and log in again to refresh your permissions.");
            }
            catch (Exception ex)
            {
                return (false, "Unexpected error: " + ex.Message);
            }
        }

        public async Task Logout()
        {
            await _signInManager.SignOutAsync();
        }
    }
}
