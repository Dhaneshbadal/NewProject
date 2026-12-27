using REPL.Domain.Entities;

namespace MqttBroker.Services;

public interface ITopicTemplateResolver
{
    Task<string?> ResolveAsync(
        string template,
        User user);
    Task<string?> ResolveHierarchyTopicAsync(
        User user,
        CancellationToken cancellationToken = default);
}