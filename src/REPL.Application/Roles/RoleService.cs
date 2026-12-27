using REPL.Application.Users;
using REPL.Domain.Entities;

namespace REPL.Application.Roles;

public sealed class RoleService : IRoleService
{
    private readonly IRoleRepository _repository;
    private readonly IUserRepository _userRepository;

    public RoleService(
        IRoleRepository repository,
        IUserRepository userRepository)
    {
        _repository = repository;
        _userRepository = userRepository;
    }

    public async Task<Role?> GetByIdAsync(
        Guid currentUserId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var currentUser =
            await _userRepository.GetByIdAsync(
                currentUserId,
                cancellationToken);

        if (currentUser is null)
        {
            throw new InvalidOperationException(
                "Current user not found.");
        }

        var role =
            await _repository.GetByIdAsync(
                id,
                cancellationToken);

        if (role is null)
        {
            return null;
        }

        // Admin can see every role.
        if (currentUser.Role.Name == "Admin")
        {
            return role;
        }

        // Company can only see roles created by itself.
        if (currentUser.Role.Name == "Company" &&
            role.CreatedByUserId == currentUserId)
        {
            return role;
        }

        throw new UnauthorizedAccessException(
            "You are not allowed to access this role.");
    }

    public async Task<Role?> GetByNameAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        return await _repository.GetByNameAsync(
            name,
            cancellationToken);
    }

    public async Task<IReadOnlyList<Role>> GetAllAsync(
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        var currentUser =
            await _userRepository.GetByIdAsync(
                currentUserId,
                cancellationToken);

        if (currentUser is null)
        {
            throw new InvalidOperationException(
                "Current user not found.");
        }

        // Admin sees all roles.
        if (currentUser.Role.Name == "Admin")
        {
            return await _repository.GetAllAsync(
                cancellationToken);
        }

        // Company sees only roles created by itself.
        if (currentUser.Role.Name == "Company")
        {
            return await _repository.GetByCreatedByUserIdAsync(
                currentUserId,
                cancellationToken);
        }

        throw new UnauthorizedAccessException(
            "You are not allowed to access roles.");
    }

    public async Task<IReadOnlyList<Role>> GetCreatedByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _repository.GetByCreatedByUserIdAsync(
            userId,
            cancellationToken);
    }

    public async Task<Role> CreateAsync(
        Guid currentUserId,
        string name,
        string? description,
        CancellationToken cancellationToken = default)
    {
        var currentUser =
            await _userRepository.GetByIdAsync(
                currentUserId,
                cancellationToken);

        if (currentUser is null)
        {
            throw new InvalidOperationException(
                "Current user not found.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException(
                "Role name is required.");
        }

        name = name.Trim();

        var isAdmin =
            currentUser.Role.Name == "Admin";

        var isCompany =
            currentUser.Role.Name == "Company";

        if (!isAdmin && !isCompany)
        {
            throw new UnauthorizedAccessException(
                "Only Admin and Company users can create roles.");
        }

        /*
         * Admin:
         *
         *     Manager
         *
         * Company:
         *
         *     company_username_Manager
         */
        var roleName = isAdmin
            ? name
            : $"{currentUser.Username}_{name}";

        var exists =
            await _repository.ExistsByNameAsync(
                roleName,
                cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException(
                $"A role with the name '{roleName}' already exists.");
        }

        var role = new Role(
            roleName,
            currentUserId,
            description);

        await _repository.AddAsync(
            role,
            cancellationToken);

        return role;
    }

    public async Task UpdateAsync(
        Guid currentUserId,
        Guid id,
        string name,
        string? description,
        CancellationToken cancellationToken = default)
    {
        var currentUser =
            await _userRepository.GetByIdAsync(
                currentUserId,
                cancellationToken);

        if (currentUser is null)
        {
            throw new InvalidOperationException(
                "Current user not found.");
        }

        var role =
            await _repository.GetByIdAsync(
                id,
                cancellationToken);

        if (role is null)
        {
            throw new InvalidOperationException(
                "Role not found.");
        }

        var isAdmin =
            currentUser.Role.Name == "Admin";

        var isCompany =
            currentUser.Role.Name == "Company";

        if (!isAdmin && !isCompany)
        {
            throw new UnauthorizedAccessException(
                "Only Admin and Company users can modify roles.");
        }

        /*
         * Company can only modify roles
         * created by that Company.
         */
        if (isCompany &&
            role.CreatedByUserId != currentUserId)
        {
            throw new UnauthorizedAccessException(
                "You can only modify roles created by you.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException(
                "Role name is required.");
        }

        name = name.Trim();

        var newRoleName = isAdmin
            ? name
            : $"{currentUser.Username}_{name}";

        var existingRole =
            await _repository.GetByNameAsync(
                newRoleName,
                cancellationToken);

        if (existingRole is not null &&
            existingRole.Id != id)
        {
            throw new InvalidOperationException(
                $"A role with the name '{newRoleName}' already exists.");
        }

        role.Update(
            newRoleName,
            description);

        await _repository.UpdateAsync(
            role,
            cancellationToken);
    }

    public async Task DeleteAsync(
        Guid currentUserId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var currentUser =
            await _userRepository.GetByIdAsync(
                currentUserId,
                cancellationToken);

        if (currentUser is null)
        {
            throw new InvalidOperationException(
                "Current user not found.");
        }

        var role =
            await _repository.GetByIdAsync(
                id,
                cancellationToken);

        if (role is null)
        {
            throw new InvalidOperationException(
                "Role not found.");
        }

        var isAdmin =
            currentUser.Role.Name == "Admin";

        var isCompany =
            currentUser.Role.Name == "Company";

        if (!isAdmin && !isCompany)
        {
            throw new UnauthorizedAccessException(
                "Only Admin and Company users can delete roles.");
        }

        if (isCompany &&
            role.CreatedByUserId != currentUserId)
        {
            throw new UnauthorizedAccessException(
                "You can only delete roles created by you.");
        }

        if (await _userRepository.ExistsByRoleIdAsync(
                id,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "This role cannot be deleted because it is assigned to one or more users. Reassign those users first.");
        }

        await _repository.DeleteAsync(
            role,
            cancellationToken);
    }
}