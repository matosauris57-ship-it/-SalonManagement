using Salon.Domain.Common;

namespace Salon.Domain.Entities;

public class BlogSetting
{
    public int Id { get; private set; }
    public string About { get; private set; } = string.Empty;

    protected BlogSetting() { }

    public BlogSetting(string about)
    {
        Apply(about);
    }

    public void Update(string about) => Apply(about);

    private void Apply(string about)
    {
        var text = (about ?? string.Empty).Trim();
        if (text.Length > 800)
            throw new DomainException("About text is too long.", "El texto no puede superar 800 caracteres.");
        About = text;
    }
}
