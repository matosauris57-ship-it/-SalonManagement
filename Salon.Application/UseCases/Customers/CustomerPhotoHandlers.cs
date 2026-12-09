using Salon.Application.DTOs.Customers;
using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Customers;

public class AddCustomerPhotoCommand
{
    public int CustomerId { get; set; }
    public string Caption { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public DateTime TakenOn { get; set; }
}

public class AddCustomerPhotoHandler
{
    private readonly ICustomerRepository _customers;
    private readonly ICustomerPhotoRepository _photos;

    public AddCustomerPhotoHandler(ICustomerRepository customers, ICustomerPhotoRepository photos)
    {
        _customers = customers;
        _photos = photos;
    }

    public async Task<CustomerPhotoDto> Handle(AddCustomerPhotoCommand command)
    {
        var customer = await _customers.GetByIdAsync(command.CustomerId)
            ?? throw new NotFoundException("Customer", command.CustomerId);

        if (customer.IsDeleted)
            throw new DomainException("Customer is deleted.", "Este cliente ya no está activo.");

        var photo = new CustomerPhoto(
            command.CustomerId,
            command.Caption,
            command.StoredFileName,
            command.ContentType,
            command.TakenOn == default ? DateTime.UtcNow : command.TakenOn);

        await _photos.AddAsync(photo);
        return ToDto(photo);
    }

    internal static CustomerPhotoDto ToDto(CustomerPhoto photo) => new()
    {
        Id = photo.Id,
        CustomerId = photo.CustomerId,
        Caption = photo.Caption,
        TakenOn = photo.TakenOn,
        CreatedAt = photo.CreatedAt
    };
}

public class GetCustomerPhotosHandler
{
    private readonly ICustomerRepository _customers;
    private readonly ICustomerPhotoRepository _photos;

    public GetCustomerPhotosHandler(ICustomerRepository customers, ICustomerPhotoRepository photos)
    {
        _customers = customers;
        _photos = photos;
    }

    public async Task<List<CustomerPhotoDto>> Handle(int customerId)
    {
        _ = await _customers.GetByIdAsync(customerId)
            ?? throw new NotFoundException("Customer", customerId);

        var photos = await _photos.GetByCustomerIdAsync(customerId);
        return photos.Select(AddCustomerPhotoHandler.ToDto).ToList();
    }
}

public class GetCustomerPhotoFileHandler
{
    private readonly ICustomerPhotoRepository _photos;

    public GetCustomerPhotoFileHandler(ICustomerPhotoRepository photos) => _photos = photos;

    public async Task<CustomerPhoto> Handle(int customerId, int photoId)
    {
        var photo = await _photos.GetByIdAsync(photoId)
            ?? throw new NotFoundException("CustomerPhoto", photoId);

        if (photo.CustomerId != customerId)
            throw new NotFoundException("CustomerPhoto", photoId);

        return photo;
    }
}

public class DeleteCustomerPhotoHandler
{
    private readonly ICustomerPhotoRepository _photos;

    public DeleteCustomerPhotoHandler(ICustomerPhotoRepository photos) => _photos = photos;

    public async Task<CustomerPhoto> Handle(int customerId, int photoId)
    {
        var photo = await _photos.GetByIdAsync(photoId)
            ?? throw new NotFoundException("CustomerPhoto", photoId);

        if (photo.CustomerId != customerId)
            throw new NotFoundException("CustomerPhoto", photoId);

        await _photos.DeleteAsync(photo);
        return photo;
    }
}
