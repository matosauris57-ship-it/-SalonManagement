namespace Salon.Application.Email;

public interface IEmailTemplateStore
{
    EmailCatalog Get();
    EmailTemplateItem Add(EmailTemplateDraft draft);
    EmailTemplateItem Update(string id, EmailTemplateDraft draft);
    void Delete(string id);
    void SaveSmtp(SmtpSettingsDraft draft);
    EmailDispatchPlan Plan(EmailPurpose purpose);
}
