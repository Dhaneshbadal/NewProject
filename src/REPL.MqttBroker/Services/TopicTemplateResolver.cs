using REPL.Application.Users;
using REPL.Domain.Entities;

namespace MqttBroker.Services;

public sealed class TopicTemplateResolver : ITopicTemplateResolver
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TopicTemplateResolver> _logger;

    public TopicTemplateResolver(
        IServiceScopeFactory scopeFactory,
        ILogger<TopicTemplateResolver> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task<string?> ResolveAsync(
        string topicTemplate,
        User user)
    {
        using var scope = _scopeFactory.CreateScope();

        var userRepository = scope.ServiceProvider
            .GetRequiredService<IUserRepository>();

        var parts = topicTemplate.Split('/');

        for (int i = parts.Length - 1; i >= 0; i--)
        {
            switch (parts[i])
            {
                case "%u":
                    parts[i] = user.Username;
                    break;

                case "%h":
                {
                    if (user.HierarchyId is null)
                    {
                        _logger.LogWarning(
                            "User {Username} has no hierarchy parent.",
                            user.Username);

                        return null;
                    }

                    var parent = await userRepository.GetByIdAsync(
                        user.HierarchyId.Value);

                    if (parent is null)
                    {
                        _logger.LogWarning(
                            "Hierarchy user {HierarchyId} was not found for user {Username}.",
                            user.HierarchyId,
                            user.Username);

                        return null;
                    }

                    parts[i] = parent.Username;

                    // Continue resolving the topic using
                    // the parent as the current user.
                    user = parent;

                    break;
                }
            }
        }

        return string.Join('/', parts);
    }


    public async Task<string?> ResolveHierarchyTopicAsync(
        User user,
        CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();

        var userRepository =
            scope.ServiceProvider
                .GetRequiredService<IUserRepository>();

        var hierarchy = new List<string>();
        var visited = new HashSet<Guid>();

        var currentUser = user;

        // ---------------------------------------------------------
        // Walk upward until the root user.
        //
        // Example:
        //
        // Device1
        //    ↓
        // School1
        //    ↓
        // CompanyA
        //    ↓
        // Admin (HierarchyId == null)
        // ---------------------------------------------------------
        while (true)
        {
            hierarchy.Add(currentUser.Username);

            if (currentUser.HierarchyId is null)
            {
                break;
            }

            if (!visited.Add(currentUser.Id))
            {
                _logger.LogError(
                    "Hierarchy cycle detected while resolving MQTT topic for user {Username}.",
                    user.Username);

                return null;
            }


            var parent =
                await userRepository.GetByIdAsync(
                    currentUser.HierarchyId.Value,
                    cancellationToken);
            if (parent is null)
            {
                _logger.LogWarning(
                    "Hierarchy parent {HierarchyId} was not found for user {Username}.",
                    currentUser.HierarchyId,
                    currentUser.Username);

                return null;
            }

            currentUser = parent;
        }



        // We collected:
        //
        // Device1
        // School1
        // CompanyA
        //
        // Reverse it to:
        //
        // CompanyA
        // School1
        // Device1
        hierarchy.Reverse();

        return $"root/{string.Join('/', hierarchy)}/#";
    }
}