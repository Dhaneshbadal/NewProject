using REPL.Application.Common.Messaging;
using REPL.Application.Common.Security;
using REPL.Application.Roles;
using REPL.Domain.Entities;

namespace REPL.Application.Users;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IClientConnectionManager _connectionManager;

    public UserService(
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IPasswordHasher passwordHasher,
        IClientConnectionManager connectionManager)
    {
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _passwordHasher = passwordHasher;
        _connectionManager = connectionManager;
    }

    public async Task<User?> GetByIdAsync(
        Guid currentUserId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var currentUser =
            await GetCurrentUserAsync(
                currentUserId,
                cancellationToken);

        var user =
            await _userRepository.GetByIdAsync(
                id,
                cancellationToken);

        if (user is null)
        {
            return null;
        }

        await EnsureCanManageUserAsync(
            currentUser,
            user,
            cancellationToken);

        return user;
    }

    public async Task<User?> GetByUsernameAsync(
        string username,
        CancellationToken cancellationToken = default)
    {
        return await _userRepository.GetByUsernameAsync(
            username,
            cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        var currentUser =
            await GetCurrentUserAsync(
                currentUserId,
                cancellationToken);

        // Admin can see everyone.
        if (currentUser.Role.Name == "Admin")
        {
            return await _userRepository.GetAllAsync(
                cancellationToken);
        }

        // Company can see itself and everyone below it.
        if (currentUser.Role.Name == "Company")
        {
            return await _userRepository
                .GetDescendantsIncludingSelfAsync(
                    currentUserId,
                    cancellationToken);
        }

        throw new UnauthorizedAccessException(
            "Only Admin and Company users can access users.");
    }

    public async Task<User> CreateAsync(
        Guid currentUserId,
        string username,
        string password,
        string roleName,
        string? hierarchyUsername,
        CancellationToken cancellationToken = default)
    {
        var currentUser =
            await GetCurrentUserAsync(
                currentUserId,
                cancellationToken);

        var isAdmin =
            currentUser.Role.Name == "Admin";

        var isCompany =
            currentUser.Role.Name == "Company";

        if (!isAdmin && !isCompany)
        {
            throw new UnauthorizedAccessException(
                "Only Admin and Company users can create users.");
        }

        if (string.IsNullOrWhiteSpace(username))
        {
            throw new InvalidOperationException(
                "Username is required.");
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Password is required.");
        }

        if (string.IsNullOrWhiteSpace(roleName))
        {
            throw new InvalidOperationException(
                "Role name is required.");
        }

        username = username.Trim();
        roleName = roleName.Trim();

        /*
         * Company-created username:
         *
         *     company_username_requested_username
         *
         * Example:
         *
         *     CompanyA + school1
         *
         * becomes:
         *
         *     CompanyA_school1
         */
        var finalUsername = isCompany
            ? $"{currentUser.Username}_{username}"
            : username;

        var usernameExists =
            await _userRepository.ExistsByUsernameAsync(
                finalUsername,
                cancellationToken);

        if (usernameExists)
        {
            throw new InvalidOperationException(
                "Username already exists.");
        }

        /*
         * Resolve the role.
         *
         * Admin can use the role name directly.
         *
         * Company must use a role created by itself.
         *
         * Company requests:
         *
         *     Manager
         *
         * stored role:
         *
         *     CompanyA_Manager
         */
        // var finalRoleName = isCompany
        //     ? $"{currentUser.Username}_{roleName}"
        //     : roleName;

        var role =
            await _roleRepository.GetByNameAsync(
                roleName,
                cancellationToken);

        if (role is null)
        {
            throw new InvalidOperationException(
                $"Role '{roleName}' does not exist.");
        }

        if (isCompany &&
            role.CreatedByUserId != currentUserId)
        {
            throw new UnauthorizedAccessException(
                "You can only assign roles created by you.");
        }

        Guid? hierarchyId = null;

        if (isCompany)
        {
            /*
             * A Company-created user must belong
             * somewhere inside the Company's hierarchy.
             *
             * If no parent is supplied, make the Company
             * itself the parent.
             */
            if (string.IsNullOrWhiteSpace(hierarchyUsername))
            {
                hierarchyId = currentUser.Id;
            }
            else
            {
                var hierarchyUser =
                    await _userRepository.GetByUsernameAsync(
                        hierarchyUsername.Trim(),
                        cancellationToken);

                if (hierarchyUser is null)
                {
                    throw new InvalidOperationException(
                        $"Hierarchy user '{hierarchyUsername}' does not exist.");
                }

                await EnsureUserIsInHierarchyAsync(
                    currentUser,
                    hierarchyUser,
                    cancellationToken);

                hierarchyId = hierarchyUser.Id;
            }
        }
        else if (!string.IsNullOrWhiteSpace(hierarchyUsername))
        {
            /*
             * Admin can choose any existing user as
             * the hierarchy parent.
             */
            var hierarchyUser =
                await _userRepository.GetByUsernameAsync(
                    hierarchyUsername.Trim(),
                    cancellationToken);

            if (hierarchyUser is null)
            {
                throw new InvalidOperationException(
                    $"Hierarchy user '{hierarchyUsername}' does not exist.");
            }

            hierarchyId = hierarchyUser.Id;
        }

        var passwordHash =
            _passwordHasher.Hash(password);

        var user = new User(
            finalUsername,
            passwordHash,
            role.Id,
            hierarchyId);

        await _userRepository.AddAsync(
            user,
            cancellationToken);

        /*
         * Reload the user so Role is populated.
         */
        var createdUser =
            await _userRepository.GetByIdAsync(
                user.Id,
                cancellationToken);

        if (createdUser is null)
        {
            throw new InvalidOperationException(
                "User was created but could not be reloaded.");
        }

        return createdUser;
    }

    public async Task UpdateAsync(
        Guid currentUserId,
        Guid id,
        string username,
        string? password,
        string roleName,
        string? hierarchyUsername,
        CancellationToken cancellationToken = default)
    {
        var currentUser =
            await GetCurrentUserAsync(
                currentUserId,
                cancellationToken);

        var user =
            await _userRepository.GetByIdAsync(
                id,
                cancellationToken);

        if (user is null)
        {
            throw new InvalidOperationException(
                "User not found.");
        }

        await EnsureCanManageUserAsync(
            currentUser,
            user,
            cancellationToken);

        var isAdmin =
            currentUser.Role.Name == "Admin";

        var isCompany =
            currentUser.Role.Name == "Company";

        username = username.Trim();
        roleName = roleName.Trim();

        /*
         * Company cannot rename a user outside
         * its own username namespace.
         */
        var finalUsername = isCompany
            ? $"{currentUser.Username}_{username}"
            : username;

        var existingUser =
            await _userRepository.GetByUsernameAsync(
                finalUsername,
                cancellationToken);

        if (existingUser is not null &&
            existingUser.Id != id)
        {
            throw new InvalidOperationException(
                "Username already exists.");
        }

        /*
         * Resolve role.
         */
        var finalRoleName = isCompany
            ? $"{currentUser.Username}_{roleName}"
            : roleName;

        var role =
            await _roleRepository.GetByNameAsync(
                finalRoleName,
                cancellationToken);

        if (role is null)
        {
            throw new InvalidOperationException(
                $"Role '{finalRoleName}' does not exist.");
        }

        if (isCompany &&
            role.CreatedByUserId != currentUserId)
        {
            throw new UnauthorizedAccessException(
                "You can only assign roles created by you.");
        }

        Guid? hierarchyId = null;

        if (isCompany)
        {
            /*
             * If no parent is supplied, put the user
             * directly under the Company.
             */
            if (string.IsNullOrWhiteSpace(hierarchyUsername))
            {
                hierarchyId = currentUser.Id;
            }
            else
            {
                var hierarchyUser =
                    await _userRepository.GetByUsernameAsync(
                        hierarchyUsername.Trim(),
                        cancellationToken);

                if (hierarchyUser is null)
                {
                    throw new InvalidOperationException(
                        $"Hierarchy user '{hierarchyUsername}' does not exist.");
                }

                /*
                 * Direct cycle.
                 */
                if (hierarchyUser.Id == id)
                {
                    throw new InvalidOperationException(
                        "A user cannot be their own hierarchy parent.");
                }

                /*
                 * Company may only move the user inside
                 * its own hierarchy.
                 */
                await EnsureUserIsInHierarchyAsync(
                    currentUser,
                    hierarchyUser,
                    cancellationToken);

                /*
                 * Indirect cycle.
                 *
                 * Example:
                 *
                 * Company
                 *   └── A
                 *       └── B
                 *
                 * A cannot have B as its parent.
                 */
                var descendants =
                    await _userRepository
                        .GetDescendantsIncludingSelfAsync(
                            id,
                            cancellationToken);

                if (descendants.Any(
                        x => x.Id == hierarchyUser.Id))
                {
                    throw new InvalidOperationException(
                        "A user cannot have one of its descendants as its hierarchy parent.");
                }

                hierarchyId = hierarchyUser.Id;
            }
        }
        else if (!string.IsNullOrWhiteSpace(hierarchyUsername))
        {
            /*
             * Admin can choose any existing user as
             * the hierarchy parent.
             */
            var hierarchyUser =
                await _userRepository.GetByUsernameAsync(
                    hierarchyUsername.Trim(),
                    cancellationToken);

            if (hierarchyUser is null)
            {
                throw new InvalidOperationException(
                    $"Hierarchy user '{hierarchyUsername}' does not exist.");
            }

            /*
             * Direct cycle.
             */
            if (hierarchyUser.Id == id)
            {
                throw new InvalidOperationException(
                    "A user cannot be their own hierarchy parent.");
            }

            /*
             * Indirect cycle.
             *
             * Prevent:
             *
             * A → B → C
             *
             * from becoming:
             *
             * A → B → C → A
             */
            var descendants =
                await _userRepository
                    .GetDescendantsIncludingSelfAsync(
                        id,
                        cancellationToken);

            if (descendants.Any(
                    x => x.Id == hierarchyUser.Id))
            {
                throw new InvalidOperationException(
                    "A user cannot have one of its descendants as its hierarchy parent.");
            }

            hierarchyId = hierarchyUser.Id;
        }

        var oldUsername = user.Username;
        var oldRoleId = user.RoleId;
        var oldPasswordHash = user.PasswordHash;

        user.UpdateProfile(
            finalUsername,
            role.Id,
            hierarchyId);

        if (!string.IsNullOrWhiteSpace(password))
        {
            var passwordHash =
                _passwordHasher.Hash(password);

            user.ChangePassword(passwordHash);
        }

        await _userRepository.UpdateAsync(
            user,
            cancellationToken);

        var credentialsOrAuthorizationChanged =
            !string.Equals(
                oldUsername,
                user.Username,
                StringComparison.Ordinal)
            || oldRoleId != user.RoleId
            || !string.Equals(
                oldPasswordHash,
                user.PasswordHash,
                StringComparison.Ordinal);

        if (credentialsOrAuthorizationChanged)
        {
            var affectedUsers =
                await _userRepository
                    .GetDescendantsIncludingSelfAsync(
                        user.Id,
                        cancellationToken);

            await _connectionManager
                .DisconnectUserAsync(
                    oldUsername);

            foreach (var affectedUser in affectedUsers)
            {
                await _connectionManager
                    .DisconnectUserAsync(
                        affectedUser.Username);
            }
        }
    }

    public async Task DeleteAsync(
        Guid currentUserId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var currentUser =
            await GetCurrentUserAsync(
                currentUserId,
                cancellationToken);

        var user =
            await _userRepository.GetByIdAsync(
                id,
                cancellationToken);

        if (user is null)
        {
            throw new InvalidOperationException(
                "User not found.");
        }

        await EnsureCanManageUserAsync(
            currentUser,
            user,
            cancellationToken);

        /*
         * Do not allow a user to delete itself.
         */
        if (user.Id == currentUser.Id)
        {
            throw new UnauthorizedAccessException(
                "You cannot delete your own account.");
        }

        await _userRepository.DeleteAsync(
            user,
            cancellationToken);

        await _connectionManager
            .DisconnectUserAsync(
                user.Username);
    }

    private async Task<User> GetCurrentUserAsync(
        Guid currentUserId,
        CancellationToken cancellationToken)
    {
        var currentUser =
            await _userRepository.GetByIdAsync(
                currentUserId,
                cancellationToken);

        if (currentUser is null)
        {
            throw new UnauthorizedAccessException(
                "Current user not found.");
        }

        return currentUser;
    }

    private async Task EnsureCanManageUserAsync(
        User currentUser,
        User targetUser,
        CancellationToken cancellationToken)
    {
        /*
         * Admin has unrestricted access.
         */
        if (currentUser.Role.Name == "Admin")
        {
            return;
        }

        /*
         * Only Company can manage users besides Admin.
         */
        if (currentUser.Role.Name != "Company")
        {
            throw new UnauthorizedAccessException(
                "Only Admin and Company users can manage users.");
        }

        /*
         * Company can only manage itself and
         * users below it in the hierarchy.
         */
        var descendants =
            await _userRepository
                .GetDescendantsIncludingSelfAsync(
                    currentUser.Id,
                    cancellationToken);

        var isInHierarchy =
            descendants.Any(
                x => x.Id == targetUser.Id);

        if (!isInHierarchy)
        {
            throw new UnauthorizedAccessException(
                "The selected user is outside your hierarchy.");
        }
    }

    private async Task EnsureUserIsInHierarchyAsync(
        User currentUser,
        User targetUser,
        CancellationToken cancellationToken)
    {
        /*
         * Admin does not need hierarchy restrictions.
         */
        if (currentUser.Role.Name == "Admin")
        {
            return;
        }

        /*
         * This method is primarily for Company users.
         */
        if (currentUser.Role.Name != "Company")
        {
            throw new UnauthorizedAccessException(
                "Only Admin and Company users can manage users.");
        }

        /*
         * The selected hierarchy parent must be
         * inside the Company's subtree.
         */
        var descendants =
            await _userRepository
                .GetDescendantsIncludingSelfAsync(
                    currentUser.Id,
                    cancellationToken);

        var isInHierarchy =
            descendants.Any(
                x => x.Id == targetUser.Id);

        if (!isInHierarchy)
        {
            throw new UnauthorizedAccessException(
                "The selected hierarchy parent is outside your hierarchy.");
        }
    }
}