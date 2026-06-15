namespace Zurvan.Audit;

public interface IAuditUserContext
{
    AuditUserInfo GetCurrent();
}
