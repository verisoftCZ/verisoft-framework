namespace Verisoft.Core.Authentication;

/// <summary>Describes the authenticated caller without requiring a human user record.</summary>
public interface ICurrentActor
{
    bool IsAuthenticated { get; }
    bool IsServiceAccount { get; }
    bool IsUser { get; }
    string? SubjectId { get; }
    string? ClientId { get; }
    string AuditName { get; }
}
