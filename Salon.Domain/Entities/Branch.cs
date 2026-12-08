using Salon.Domain.Common;

namespace Salon.Domain.Entities;

public class Branch
{
    public int Id { get; private set; }
    public string Name { get; private set; } = "";
    public string? Address { get; private set; }
    public string? Phone { get; private set; }
    public bool IsActive { get; private set; } = true;

    protected Branch() { }

    public Branch(string name, string? address, string? phone)
    {
        Rename(name, address, phone);
        IsActive = true;
    }

    public void Update(string name, string? address, string? phone) => Rename(name, address, phone);

    public void Deactivate()
    {
        IsActive = false;
    }

    public void Activate()
    {
        IsActive = true;
    }

    private void Rename(string name, string? address, string? phone)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Branch name is required.", "La sucursal necesita un nombre.");
        if (name.Trim().Length > 120)
            throw new DomainException("Branch name is too long.", "El nombre de la sucursal no puede pasar de 120 caracteres.");

        Name = name.Trim();
        Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
    }
}
